using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.RepresentationModel;

namespace FancyZonesHotkeys.Config;

public static class ConfigManager
{
    public static PresetConfig LoadConfig(string path) => Parse(File.ReadAllText(path));

    internal static PresetConfig Parse(string yaml)
    {
        var config = new DeserializerBuilder().WithNamingConvention(HyphenatedNamingConvention.Instance)
            .WithDuplicateKeyChecking().Build().Deserialize<PresetConfig>(yaml)
            ?? throw new InvalidDataException("설정 파일이 비어 있습니다.");
        var s = config.Settings ?? throw new InvalidDataException("settings 항목이 비어 있습니다.");
        if (s.CenterWindow == null || s.DisplayRefresh == null || s.Displays?.CycleOrder == null ||
            config.Targets == null || config.Presets == null)
            throw new InvalidDataException("빈 설정 그룹을 확인하세요. 빈 목록은 []로 적으세요.");
        var c = s.CenterWindow;
        KeyNames.Single(c.Key);
        Range("center-window.count", c.Count, 1, 10);
        Range("center-window.interval-ms", c.IntervalMs, 1, 60000);
        Range("display-refresh.delay-ms", s.DisplayRefresh.DelayMs, 1, 60000);
        Range("display-refresh.retry-delay-ms", s.DisplayRefresh.RetryDelayMs, 1, 60000);
        Range("display-refresh.retry-count", s.DisplayRefresh.RetryCount, 0, 10);
        Range("auto-hotkey-start", s.AutoHotkeyStart, 1, 9);
        Range("auto-hotkey-end", s.AutoHotkeyEnd, s.AutoHotkeyStart, 9);
        KeyNames.Hotkey(s.AutoHotkeyModifiers + "+1");
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var target in config.Targets)
            if (target == null || string.IsNullOrWhiteSpace(target.Id) || !ids.Add(target.Id))
                throw new InvalidDataException("targets에 비어 있거나 중복된 id가 있습니다.");
        if (config.Presets.Any(p => p == null || string.IsNullOrWhiteSpace(p.Hotkey)))
            throw new InvalidDataException("presets에 hotkey가 없는 항목이 있습니다.");
        var used = new HashSet<(Interop.ModifierKeys, Keys)>();
        foreach (var a in config.Actions())
        {
            if (!used.Add(KeyNames.Hotkey(a.Hotkey))) throw new InvalidDataException($"중복 단축키 {a.Hotkey}");
            if (a.Action is "refresh" or "reload") continue;
            if (a.Action is not ("monitor" or "zone")) throw new InvalidDataException($"{a.Hotkey} — action 값을 확인하세요.");
            if (a.Action == "zone" && a.Zone <= 0) throw new InvalidDataException($"{a.Hotkey} — zone은 1 이상입니다.");
            if (a.Placement.ToLowerInvariant() is not ("maximize" or "fill" or "center" or "preserve-size" or
                "preserve-relative" or "top-left" or "custom") || a.Width is <= 0 || a.Height is <= 0)
                throw new InvalidDataException($"{a.Hotkey} — placement, width, height 값을 확인하세요.");
            if (!(int.TryParse(a.Monitor, out int n) && n > 0) &&
                a.Monitor.ToLowerInvariant() is not ("primary" or "next" or "previous" or "active" or "current") &&
                !a.Monitor.StartsWith(@"\\.\DISPLAY", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{a.Hotkey} — monitor 값을 확인하세요.");
        }
        if (s.Displays.CycleOrder.Distinct().Count() != s.Displays.CycleOrder.Count)
            throw new InvalidDataException("cycle-order에 같은 화면을 두 번 적을 수 없습니다.");
        foreach (var item in s.Displays.CycleOrder)
            if (!int.TryParse(item, out int n) || n <= 0)
                throw new InvalidDataException("cycle-order에는 양의 모니터 번호를 입력하세요.");
        return config;
    }

    private static void Range(string name, int value, int min, int max)
    {
        if (value < min || value > max) throw new InvalidDataException($"{name} 허용 범위는 {min}~{max}입니다.");
    }

    // Replace only the chosen scalar. Re-serializing the document would discard comments.
    internal static void SetSwitch(string path, string name, bool enabled)
    {
        var text = File.ReadAllText(path);
        Parse(text);
        var doc = new YamlStream();
        doc.Load(new StringReader(text));
        if (doc.Documents[0].RootNode is not YamlMappingNode root ||
            !root.Children.TryGetValue("settings", out var settings) || settings is not YamlMappingNode map ||
            !map.Children.TryGetValue(name, out var node) || node is not YamlScalarNode scalar)
            throw new InvalidDataException($"settings 아래에 {name} 항목을 먼저 추가하세요.");
        int start = (int)scalar.Start.Index;
        var changed = text[..start] + (enabled ? "true" : "false") + text[(int)scalar.End.Index..];
        Parse(changed);
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temp, changed);
            if (File.ReadAllText(path) != text) throw new IOException("설정 파일이 변경되었습니다. 다시 불러오세요.");
            File.Move(temp, path, true);
        }
        finally { File.Delete(temp); }
    }
}
