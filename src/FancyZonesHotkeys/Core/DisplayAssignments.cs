using System.Text.Json;
using FancyZonesHotkeys.Config;

namespace FancyZonesHotkeys.Core;

internal sealed record DisplayBinding(string Selector, int Number, string Model, string Instance,
    int X, int Y, bool Primary, int ScreenCount)
{
    public static DisplayBinding Capture(string selector, MonitorInfo screen, int count) =>
        new(selector, screen.DisplayNumber, screen.Model, screen.Instance,
            screen.Bounds.X, screen.Bounds.Y, screen.IsPrimary, count);

    public MonitorInfo? Match(List<MonitorInfo> screens)
    {
        // Driver resets can change the adapter prefix while retaining the connector UID.
        var panels = screens.Where(m => string.Equals(m.Model, Model, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrEmpty(Instance))
        {
            var exact = panels.Find(m => string.Equals(m.Instance, Instance, StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;
            int uid = Instance.LastIndexOf("&UID", StringComparison.OrdinalIgnoreCase);
            if (uid >= 0)
            {
                var ports = panels.Where(m => m.Instance.EndsWith(Instance[uid..], StringComparison.OrdinalIgnoreCase)).ToList();
                if (ports.Count == 1) return ports[0];
            }
        }
        // Do not redirect an unplugged screen's shortcuts to a different remaining panel.
        if (screens.Count != ScreenCount) return null;
        if (panels.Count == 1 && !string.IsNullOrEmpty(Model)) return panels[0];
        var sameSlot = screens.Where(m => m.Bounds.X == X && m.Bounds.Y == Y && m.IsPrimary == Primary).ToList();
        return sameSlot.Count == 1 ? sameSlot[0] : null;
    }
}

internal sealed class DisplayAssignments
{
    private readonly string _path;
    private Dictionary<string, DisplayBinding> _saved = new();
    public List<ActionDefinition> Shortcuts { get; private set; } = new();

    public DisplayAssignments(string? path = null)
    {
        _path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FancyZonesHotkeys", "display-bindings.json");
    }

    public DisplayOptions Options { get; private set; } = new();

    public void Load(IEnumerable<ActionDefinition> actions, DisplayOptions? options = null)
    {
        Options = options ?? new();
        Shortcuts = actions.Where(a => int.TryParse(a.Monitor, out _)).ToList();
        if (!Options.UseSavedBindings || !File.Exists(_path)) { _saved.Clear(); return; }
        var parsed = JsonSerializer.Deserialize<Dictionary<string, DisplayBinding>>(File.ReadAllText(_path));
        _saved = parsed ?? throw new InvalidDataException("Empty display assignments.");
    }

    public Dictionary<string, DisplayBinding> CopyBindings() => new(_saved);

    public void Save(Dictionary<string, DisplayBinding> bindings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temp = _path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(bindings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, _path, true);
            _saved = bindings;
        }
        finally { File.Delete(temp); }
    }

    public DisplayBinding? Get(ActionDefinition action) =>
        _saved.TryGetValue(action.Hotkey, out var b) && b != null &&
        (b.Selector == action.Monitor || b.Number.ToString() == action.Monitor) ? b : null;

    public MonitorInfo? Target(ActionDefinition action, List<MonitorInfo> screens)
    {
        if (Get(action) is { } binding) return binding.Match(screens);
        return int.TryParse(action.Monitor, out int number) ? screens.Find(m => m.DisplayNumber == number) : null;
    }

    public MonitorInfo Resolve(ActionDefinition action, MonitorInfo current, List<MonitorInfo> screens)
    {
        if (int.TryParse(action.Monitor, out _))
            return Target(action, screens) ?? throw new InvalidOperationException($"Reassign {action.Hotkey} in the tray menu.");

        bool next = action.Monitor.Equals("next", StringComparison.OrdinalIgnoreCase);
        if (next || action.Monitor.Equals("previous", StringComparison.OrdinalIgnoreCase))
        {
            IEnumerable<MonitorInfo> preferred = Shortcuts.Where(a => a.Hotkey.Length == 5 && a.Hotkey.StartsWith("Alt+", StringComparison.OrdinalIgnoreCase)
                    && char.IsAsciiDigit(a.Hotkey[4]) && a.Action.Equals("monitor", StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.Hotkey[4]).Select(a => Target(a, screens)).OfType<MonitorInfo>();
            if (Options.CycleOrder.Count > 0)
                preferred = Options.CycleOrder.Select(number => screens.Find(m => m.DisplayNumber == int.Parse(number))).OfType<MonitorInfo>();
            var ordered = preferred.Concat(screens.OrderBy(m => m.DisplayNumber)).Distinct().ToList();
            int index = ordered.FindIndex(m => m.DeviceName == current.DeviceName);
            if (index >= 0)
            {
                int destination = index + (next ? 1 : -1);
                if (!Options.Wrap && (destination < 0 || destination >= ordered.Count)) return current;
                return ordered[(destination + ordered.Count) % ordered.Count];
            }
        }
        return MonitorManager.ResolveMonitorSelector(action.Monitor, current, screens);
    }
}
