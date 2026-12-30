using FancyZonesHotkeys.Config;
using FancyZonesHotkeys.Interop;
using FancyZonesHotkeys.FancyZones;

namespace FancyZonesHotkeys.Core;

public class HotkeyActionHandler
{
    private readonly KeyboardHook _hook;
    private Dictionary<(ModifierKeys, Keys), ActionDefinition> _actions = new();
    internal DisplayAssignments Displays { get; } = new();
    internal event Action? RefreshRequested;
    internal event Action? ReloadRequested;

    public HotkeyActionHandler(KeyboardHook hook)
    {
        _hook = hook;
        _hook.KeyPressed += OnHotkey;
    }

    public List<string> LoadConfig(PresetConfig config)
    {
        var s = config.Settings;
        var failed = new List<string>();
        var actions = new Dictionary<(ModifierKeys, Keys), ActionDefinition>();
        if (s.HotkeysEnabled && s.AutoGenerateHotkeys)
        {
            try
            {
                foreach (var action in GenerateAutoHotkeys(s))
                    actions[KeyNames.Hotkey(action.Hotkey)] = action;
            }
            catch (Exception ex)
            {
                failed.Add("auto-hotkeys");
                Console.Error.WriteLine(ex.Message);
            }
        }
        if (s.HotkeysEnabled)
            foreach (var action in config.Actions()) actions[KeyNames.Hotkey(action.Hotkey)] = action;
        Displays.Load(actions.Values, s.Displays);
        _hook.UnregisterAll();
        _actions = actions;
        foreach (var (key, action) in actions)
        {
            try { _hook.RegisterHotKey(key.Item1, key.Item2); }
            catch (InvalidOperationException) { failed.Add(action.Hotkey); }
        }
        if (!_hook.ConfigureCenter(s.CenterWindow)) failed.Add("center-window");
        return failed;
    }

    private static IEnumerable<ActionDefinition> GenerateAutoHotkeys(SettingsConfig s)
    {
        var data = FancyZonesData.Load();
        int number = s.AutoHotkeyStart;
        foreach (var monitor in MonitorManager.GetAllMonitors().OrderBy(m => m.WorkArea.Left).ThenBy(m => m.WorkArea.Top))
        {
            var applied = ZoneCalculator.FindApplied(data, monitor);
            if (applied == null || !applied.Type.Equals("custom", StringComparison.OrdinalIgnoreCase)) continue;
            var layout = data.CustomLayouts.FirstOrDefault(c => c.Uuid.Equals(applied.Uuid, StringComparison.OrdinalIgnoreCase));
            if (layout == null) continue;
            int count = ZoneCalculator.GetZoneCount(layout);
            for (int i = 1; i <= count && number <= s.AutoHotkeyEnd; i++)
                yield return new ActionDefinition { Hotkey = $"{s.AutoHotkeyModifiers}+{number++}", Action = "zone",
                    Monitor = monitor.DeviceName, Layout = "@applied", Zone = i };
        }
    }

    private void OnHotkey(object? sender, KeyPressedEventArgs e)
    {
        if (!_actions.TryGetValue((e.Modifier, e.Key), out var action)) return;
        try
        {
            if (action.Action == "refresh") RefreshRequested?.Invoke();
            else if (action.Action == "reload") ReloadRequested?.Invoke();
            else WindowManager.ApplyAction(action, assignments: Displays);
        }
        catch (Exception ex) { Console.Error.WriteLine($"Hotkey {action.Hotkey}: {ex.Message}"); }
    }
}
