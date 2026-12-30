using FancyZonesHotkeys.Config;
using FancyZonesHotkeys.Core;
using FancyZonesHotkeys.FancyZones;
using FancyZonesHotkeys.Interop;
using FancyZonesHotkeys.UI;
using System.Runtime.InteropServices;

Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
int passed = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    passed++;
}

var gesture = new ShiftTapGesture();
bool Tap(uint start, int side = 1, int hwnd = 42, bool modified = false)
{
    Check(!gesture.Input(side, false, start, hwnd, modified), "early firing");
    return gesture.Input(side, true, unchecked(start + 20), hwnd, modified);
}
Check(!Tap(0) && !Tap(180, 2) && Tap(480), "500 ms inclusive, mixed Shift keys");
Check(!Tap(600) && !Tap(800) && !Tap(1081) && Tap(1190), "501 ms and rolling window");
Check(!Tap(1300) && !Tap(1400) && !Tap(1450, hwnd: 43), "different target");
gesture.Reset();
Check(!Tap(0) && !Tap(100) && !Tap(200, modified: true), "modifier chord");
Check(!Tap(300) && !Tap(400), "reset after chord");
gesture.Input(0, false, 410, 0, false);
Check(!Tap(420), "ordinary typing resets taps");
gesture.Reset();
for (uint t = 0; t < 300; t += 50)
    Check(!gesture.Input(1, false, t, 42, false), "autorepeat");
Check(!gesture.Input(1, true, 310, 42, false) && !Tap(330), "one press only");
gesture.Reset();
Check(!Tap(uint.MaxValue - 150) && !Tap(0) && Tap(80), "timer wrap");
gesture.Reset();
Check(!Tap(0) && !Tap(100), "two taps");
gesture.Input(1, false, 200, 42, false);
gesture.Input(2, false, 205, 42, false);
Check(!gesture.Input(2, true, 220, 42, false) && !gesture.Input(1, true, 240, 42, false), "overlap");
var primary = new MonitorInfo { DisplayNumber = 11, DeviceName = "DISPLAY11", IsPrimary = true,
    Bounds = new(0, 0, 2560, 1440), WorkArea = new(0, 0, 2560, 1392) };
var left = new MonitorInfo { DisplayNumber = 12, DeviceName = "DISPLAY12", Model = "panel", Instance = "left",
    Bounds = new(-1280, -100, 1280, 1440), WorkArea = new(-1280, -100, 1280, 1440) };
var right = new MonitorInfo { DisplayNumber = 13, DeviceName = "DISPLAY13", Bounds = new(2560, 0, 1280, 1440) };
List<MonitorInfo> displays = [right, primary, left];
var filename = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
var assignments = new DisplayAssignments(filename);
var keys = new[] { "2", "1", "3" }.Select((value, i) =>
    new ActionDefinition { Monitor = value, Action = "monitor", Hotkey = $"Alt+{i+1}" }).ToList();
try
{
    assignments.Save(keys.Zip(new[] { left, primary, right }).ToDictionary(pair => pair.First.Hotkey,
        pair => DisplayBinding.Capture(pair.First.Monitor, pair.Second, 3)));
    assignments.Load(keys);
    Check(assignments.Target(keys[0], displays) == left && assignments.Target(keys[1], displays) == primary &&
        assignments.Target(keys[2], displays) == right, "persistent bindings");
    left.DisplayNumber = 37;
    left.Bounds = new(-17, -1440, 1280, 1440);
    Check(assignments.Target(keys[0], displays) == left, "renumbered and stacked");
    Check(assignments.Resolve(new() { Monitor = "next" }, primary, displays) == right &&
        assignments.Resolve(new() { Monitor = "previous" }, primary, displays) == left &&
        assignments.Resolve(new() { Monitor = "next" }, right, displays) == left, "custom order and wrap");
    displays.Remove(left);
    Check(assignments.Target(keys[0], displays) == null, "do not move to another connected display");
    var twin = new MonitorInfo { Instance = "changed&UID77", Model = "panel" };
    var port = new DisplayBinding("1", 22, "panel", "old&UID77", 0, 0, false, 3);
    Check(port.Match([twin, left]) == twin, "same connector after reset");
    Check(port.Match([left, primary, right]) == left, "single matching model");
    Check(new DisplayBinding("2", 8, "old", "old", 0, 0, true, 3).Match([left, primary, right]) == primary, "replacement");
    keys[0].Monitor = "13";
    Check(assignments.Target(keys[0], displays) == right, "YAML selector change is respected");
}
finally { File.Delete(filename); }
left.Bounds = left.WorkArea;
Check(WindowManager.CenterOnScreen(primary, new(800, 600)) == new Rectangle(880, 420, 800, 600), "physical center");
Check(WindowManager.CenterOnScreen(left, new(800, 600)) == new Rectangle(-1040, 320, 800, 600), "negative origin");
Check(WindowManager.CenterOnScreen(primary, new(3000, 2000)) == primary.WorkArea, "oversize");
var data = new FancyZonesData("", [], [
    new() { Device = new() { Monitor = "panel", Instance = "left", MonitorNumber = 60 }, AppliedLayout = new() { Type = "rows", ZoneCount = 3 } },
    new() { Device = new() { Monitor = "panel", Instance = "right", MonitorNumber = 3 }, AppliedLayout = new() { Type = "columns", ZoneCount = 2 } }
]);
Check(ZoneCalculator.FindApplied(data, left)?.Type == "rows", "instance over stale number");
var defaults = ConfigManager.Parse("settings: {auto-generate-hotkeys: false}");
Check(defaults.Settings.CenterWindow is { Enabled: true, Key: "Shift", Count: 3, IntervalMs: 500 }, "old defaults");
var sample = ConfigManager.Parse("""
settings:
  center-window: {enabled: true, key: F8, count: 2, interval-ms: 800, use-work-area: true, restore-maximized: false}
  display-refresh: {on-device-change: false, delay-ms: 2510, retry-count: 0}
  displays: {use-saved-bindings: false, cycle-order: [13, 11], wrap: false, show-badges: false}
  auto-generate-hotkeys: true
  auto-hotkey-modifiers: Ctrl+Shift
  auto-hotkey-start: 5
  auto-hotkey-end: 7
  notifications: false
  run-on-startup: null
  add-to-start-menu: false
targets:
  - {id: custom, monitor: 11, placement: custom, x: 100, y: 105, width: 700, height: 501}
presets:
  - {hotkey: 'Ctrl+Alt+M', target: custom, height: 650}
  - {hotkey: 'Ctrl+Alt+M', enabled: false}
""");
var options = sample.Settings;
Check(options.CenterWindow is { Key: "F8", Count: 2, IntervalMs: 800, UseWorkArea: true, RestoreMaximized: false }, "center config");
Check(options.DisplayRefresh is { OnDeviceChange: false, RetryCount: 0, DelayMs: 2510 }, "refresh config");
Check(!options.Notifications && options.RunOnStartup == null && options.AddToStartMenu == false, "tray config");
Check(options.AutoGenerateHotkeys && options.AutoHotkeyModifiers == "Ctrl+Shift" &&
    options.AutoHotkeyStart == 5 && options.AutoHotkeyEnd == 7, "auto config");
var custom = sample.Actions().Single();
Check(WindowManager.GetMonitorPlacementRect(primary, primary, new(5, 5, 300, 300), custom)
    == new Rectangle(100, 105, 700, 650), "custom coordinates and overrides");
Check(WindowManager.CenterOnScreen(primary, new(800, 600), true).Y == 396, "work area");
assignments.Load([custom], options.Displays);
Check(assignments.Resolve(new() { Monitor = "next" }, right, displays) == primary &&
    assignments.Resolve(new() { Monitor = "next" }, primary, displays) == primary, "manual order and stopping");
Check(ShiftInput.Side(KeyNames.Single("RShift"), Keys.ShiftKey, 0x36, 0) == 1 &&
    ShiftInput.Side(KeyNames.Single("RShift"), Keys.ShiftKey, 0x2a, 0) == 0, "right only");
Check(ShiftInput.Side(KeyNames.Single("Ctrl"), Keys.ControlKey, 0, 2) == 2 &&
    ShiftInput.Side(KeyNames.Single("alt"), Keys.Menu, 0, 0) == 1, "Ctrl/Alt");
Check(ShiftInput.Side(KeyNames.Single("F8"), Keys.F8, 0, 0) == 1 &&
    ShiftInput.Side(KeyNames.Single("F8"), Keys.ShiftKey, 0, 0) == 0, "function key");
gesture = new ShiftTapGesture(2, 800);
Check(!Tap(0) && Tap(780) && !Tap(1200) && !Tap(1981), "two taps in 800 ms");
gesture = new ShiftTapGesture(1, 100);
Check(Tap(1), "one tap");
foreach (var invalid in new[] { "settings: {center-window: {key: Bogus}}", "settings: {center-window: {key: Shift+F}}",
    "settings: {center-window: {count: 0}}", "settings: {center-window: {interval-ms: -10}}",
    "settings: {display-refresh: {delay-ms: 0}}", "settings: {displays: {cycle-order: [foo]}}",
    "settings: {typo: true}", "settings: {notifications: false, notifications: true}",
    "presets: [{hotkey: Ctrl+K, target: missing}]", "presets: [{hotkey: Alt+1}, {hotkey: alt+d1}]",
    "presets: [{hotkey: Ctrl+NotAKey}]", "presets: [{hotkey: F1, placement: bad}]",
    "presets: [{hotkey: F1, action: zone, zone: 0}]", "presets: [{hotkey: F1, width: -2}]" })
{
    bool rejected = false;
    try { ConfigManager.Parse(invalid); }
    catch (Exception ex) when (ex is InvalidDataException or YamlDotNet.Core.YamlException) { rejected = true; }
    Check(rejected, "expected rejection " + invalid);
}
var yamlTest = Path.GetTempFileName();
try
{
    const string original = "# auto-generate-hotkeys: false\r\nsettings:\r\n  auto-generate-hotkeys:   false  # 유지\r\n  run-on-startup: null\r\n";
    File.WriteAllText(yamlTest, original);
    ConfigManager.SetSwitch(yamlTest, "auto-generate-hotkeys", true);
    ConfigManager.SetSwitch(yamlTest, "run-on-startup", false);
    Check(File.ReadAllText(yamlTest) == original.Replace("   false", "   true").Replace("null", "false"), "preserve comments");
}
finally { File.Delete(yamlTest); }
Console.WriteLine($"PASS {passed} checks");
if (args.Length > 0 && args[0] == "--validate")
{
    foreach (string file in args.Skip(1))
    {
        var document = ConfigManager.LoadConfig(file);
        Console.WriteLine($"Valid {file}: {document.Actions().Count()} hotkeys / {document.Settings.CenterWindow.Key}");
    }
    return;
}

if (args.Length == 0) return;
int events = 0;
using var receiver = new TaskbarRecoveryWindow(() => {}, () => events++);
SendMessage(receiver.Handle, 0x7e, 0, 0);
SendMessage(receiver.Handle, 0x219, 7, 0);
SendMessage(receiver.Handle, 0x218, 18, 0);
Check(events == 3, "display / hardware / resume");
receiver.Options = new() { OnDeviceChange = false, OnResume = false };
SendMessage(receiver.Handle, 0x219, 7, 0);
SendMessage(receiver.Handle, 0x218, 18, 0);
SendMessage(receiver.Handle, 0x7e, 0, 0);
Check(events == 4, "individual refresh triggers");
receiver.Options.Enabled = false;
SendMessage(receiver.Handle, 0x7e, 0, 0);
Check(events == 4, "automatic refresh off");
using var hook = new KeyboardHook();
Check(hook.ConfigureCenter(options.CenterWindow) && hook.ConfigureCenter(new() { Enabled = false }), "change / disable gesture");
Check(hook.ConfigureCenter(new()) && hook.ConfigureCenter(new()), "raw keyboard registration and refresh");
var live = MonitorManager.GetAllMonitors();
var current = live.Single(m => m.IsPrimary);
var config = ConfigManager.LoadConfig(args[0]);
var layouts = FancyZonesData.Load();
foreach (var m in live.OrderBy(m => m.Bounds.Left))
    Console.WriteLine($"{m.DeviceName} {m.Bounds} {m.Model} layout={ZoneCalculator.FindApplied(layouts, m)?.Type}");
var actions = config.Actions().Where(a => a.Action is "monitor" or "zone").ToList();
Check(actions.Count == config.Presets.Count(p => p.Enabled && p.Action is not ("refresh" or "reload")), "only enabled shortcuts");
var mapping = new DisplayAssignments(args.Length > 1 ? args[1] : null);
mapping.Load(actions, config.Settings.Displays);
foreach (var action in actions)
    Console.WriteLine($"{action.Hotkey} -> {mapping.Resolve(action, current, live).DeviceName}");
Console.WriteLine($"PASS {passed} checks including desktop integration");
[DllImport("user32.dll")]
static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
