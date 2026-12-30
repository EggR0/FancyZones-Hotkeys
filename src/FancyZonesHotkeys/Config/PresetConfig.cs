using FancyZonesHotkeys.Core;
using YamlDotNet.Serialization;

namespace FancyZonesHotkeys.Config;

public class PresetConfig
{
    public SettingsConfig Settings { get; set; } = new();
    public List<Target> Targets { get; set; } = new();
    public List<Preset> Presets { get; set; } = new();

    public IEnumerable<ActionDefinition> Actions()
    {
        var targets = Targets.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var p in Presets)
        {
            if (!p.Enabled) continue;
            Target? t = null;
            if (p.TargetId != null && !targets.TryGetValue(p.TargetId, out t))
                throw new InvalidDataException($"{p.Hotkey} — targets에서 '{p.TargetId}'를 찾을 수 없습니다.");
            int zone = p.Zone ?? t?.Zone ?? 0;
            yield return new ActionDefinition
            {
                Hotkey = p.Hotkey, Action = (p.Action ?? t?.Action ?? (zone > 0 ? "zone" : "monitor")).ToLowerInvariant(),
                Monitor = p.Monitor ?? t?.Monitor ?? "active", Layout = p.Layout ?? t?.Layout ?? "@applied", Zone = zone,
                Placement = p.Placement ?? t?.Placement ?? "preserve-relative",
                X = p.X ?? t?.X, Y = p.Y ?? t?.Y, Width = p.Width ?? t?.Width, Height = p.Height ?? t?.Height
            };
        }
    }
}

public class SettingsConfig
{
    public CenterOptions CenterWindow { get; set; } = new();
    public RefreshOptions DisplayRefresh { get; set; } = new();
    public DisplayOptions Displays { get; set; } = new();
    public bool HotkeysEnabled { get; set; } = true;
    public bool AutoGenerateHotkeys { get; set; }
    public string AutoHotkeyModifiers { get; set; } = "Alt";
    public int AutoHotkeyStart { get; set; } = 1;
    public int AutoHotkeyEnd { get; set; } = 9;
    public bool? RunOnStartup { get; set; }
    public bool? AddToStartMenu { get; set; }
    public bool Notifications { get; set; } = true;
    public bool StartupNotification { get; set; } = true;
    public bool ExitNotification { get; set; } = true;
}

public class CenterOptions
{
    public bool Enabled { get; set; } = true;
    public string Key { get; set; } = "Shift";
    public int Count { get; set; } = 3;
    public int IntervalMs { get; set; } = 500;
    public bool RestoreMaximized { get; set; } = true;
    public bool UseWorkArea { get; set; }
}

public class RefreshOptions
{
    public bool Enabled { get; set; } = true;
    public bool OnDisplayChange { get; set; } = true;
    public bool OnDeviceChange { get; set; } = true;
    public bool OnResume { get; set; } = true;
    public int DelayMs { get; set; } = 1200;
    public int RetryDelayMs { get; set; } = 3500;
    public int RetryCount { get; set; } = 1;
}

public class DisplayOptions
{
    public bool UseSavedBindings { get; set; } = true;
    public bool ShowBadges { get; set; } = true;
    public bool Wrap { get; set; } = true;
    public List<string> CycleOrder { get; set; } = new();
}

public class PlacementOptions
{
    public string? Action { get; set; }
    public string? Monitor { get; set; }
    public string? Layout { get; set; }
    public int? Zone { get; set; }
    public string? Placement { get; set; }
    public int? X { get; set; }
    public int? Y { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
}

public class Target : PlacementOptions
{
    public string Id { get; set; } = "";
}

public class Preset : PlacementOptions
{
    public string Hotkey { get; set; } = "";
    public bool Enabled { get; set; } = true;
    [YamlMember(Alias = "target")]
    public string? TargetId { get; set; }
}
