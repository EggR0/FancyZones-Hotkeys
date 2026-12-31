using System.Diagnostics;
using FancyZonesHotkeys.Config;
using FancyZonesHotkeys.Core;
using FancyZonesHotkeys.Interop;
using Timer = System.Windows.Forms.Timer;

namespace FancyZonesHotkeys.UI;

public sealed class TrayIconManager : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu = new();
    private readonly HotkeyActionHandler _actions;
    private readonly KeyboardHook _hook;
    private readonly WindowsNotificationService _notifications = new();
    private readonly TaskbarRecoveryWindow _listener;
    private readonly Timer _refresh = new();
    private readonly Timer _startup = new() { Interval = 1000 };
    private readonly ToolStripMenuItem _auto = new();
    private readonly ToolStripMenuItem _login = new("Run on Startup");
    private readonly ToolStripMenuItem _startMenu = new("Add to Start Menu");
    private PresetConfig _config = new();
    private int _attempt;
    private bool _closing;
    private SettingsConfig Settings => _config.Settings;

    public TrayIconManager(HotkeyActionHandler actions, KeyboardHook hook)
    {
        _actions = actions;
        _hook = hook;
        _icon = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application,
            ContextMenuStrip = _menu, Text = "FancyZones Hotkeys", Visible = true
        };
        _listener = new TaskbarRecoveryWindow(() => { _icon.Visible = false; _icon.Visible = true; },
            () => Schedule(Settings.DisplayRefresh.DelayMs, 0));
        _refresh.Tick += (_, _) => { _refresh.Stop(); RefreshDisplays(false); };
        _actions.RefreshRequested += RefreshNow;
        _actions.ReloadRequested += ReloadSettings;
        _startup.Tick += (_, _) =>
        {
            _startup.Stop();
            var c = Settings.CenterWindow;
            if (!_closing && Settings.StartupNotification)
                Notify(c.Enabled ? $"중앙 정렬  ·  {c.Key} {c.Count}회 / {c.IntervalMs}ms" : "실행 중입니다.");
        };
    }

    public void Initialize(PresetConfig config)
    {
        _config = config;
        _menu.Items.Add(new ToolStripMenuItem($"FancyZones Hotkeys (v{Application.ProductVersion.Split('+')[0]})") { Enabled = false });
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Open Settings (presets.yaml)", null, (_, _) =>
        {
            try
            {
                var info = new ProcessStartInfo("notepad.exe") { UseShellExecute = true };
                info.ArgumentList.Add(AppPaths.ConfigFile);
                Process.Start(info);
            }
            catch (Exception ex) { Error(ex); }
        });
        _menu.Items.Add("모니터 번호 및 단축키 지정...", null, (_, _) =>
        {
            try
            {
                using var dialog = new DisplayAssignmentForm(_actions.Displays);
                if (dialog.ShowDialog() == DialogResult.OK) RefreshNow();
            }
            catch (Exception ex) { Error(ex); }
        });
        _menu.Items.Add("Refresh Displays && Hotkeys", null, (_, _) => RefreshNow());
        _menu.Items.Add("Reload Settings", null, (_, _) => ReloadSettings());
        _menu.Items.Add(new ToolStripSeparator());
        _auto.Click += (_, _) => SetSwitch("auto-generate-hotkeys", !_auto.Checked);
        _login.Click += (_, _) => SetSwitch("run-on-startup", !_login.Checked);
        _startMenu.Click += (_, _) => SetSwitch("add-to-start-menu", !_startMenu.Checked);
        _menu.Items.AddRange(new ToolStripItem[] { _auto, _login, _startMenu, new ToolStripSeparator() });
        _menu.Items.Add("Exit", null, (_, _) => ExitApplication());
        ApplyPreferences();
        RefreshDisplays(false);
        _startup.Start();
    }

    private void ApplyPreferences()
    {
        _listener.Options = Settings.DisplayRefresh;
        _auto.Text = $"Enable Auto-Hotkeys ({Settings.AutoHotkeyModifiers}+{Settings.AutoHotkeyStart}~{Settings.AutoHotkeyEnd})";
        _auto.Checked = Settings.AutoGenerateHotkeys;
        try
        {
            ShortcutManager.Sync(AppPaths.StartupShortcut, Settings.RunOnStartup);
            ShortcutManager.Sync(AppPaths.StartMenuShortcut, Settings.AddToStartMenu);
        }
        catch (Exception ex) { Error(ex); }
        _login.Checked = File.Exists(AppPaths.StartupShortcut);
        _startMenu.Checked = File.Exists(AppPaths.StartMenuShortcut);
    }

    private void SetSwitch(string key, bool value)
    {
        try
        {
            ConfigManager.SetSwitch(AppPaths.ConfigFile, key, value);
            ReloadSettings();
        }
        catch (Exception ex) { Error(ex); }
    }

    private void ReloadSettings()
    {
        if (_closing) return;
        try
        {
            var next = ConfigManager.LoadConfig(AppPaths.ConfigFile);
            var monitors = MonitorManager.GetAllMonitors();
            var previous = _config;
            try
            {
                var failed = _actions.LoadConfig(next);
                if (failed.Count != 0)
                    throw new InvalidDataException("단축키 등록 실패 — " + string.Join(", ", failed));
            }
            catch
            {
                _actions.LoadConfig(previous);
                throw;
            }
            _refresh.Stop();
            _attempt = 0;
            _config = next;
            ApplyPreferences();
            Report(monitors, new(), true);
        }
        catch (Exception ex) { Error(ex); }
    }

    private void Schedule(int delay, int attempt)
    {
        if (_closing) return;
        _refresh.Stop();
        _attempt = attempt;
        _refresh.Interval = delay;
        _refresh.Start();
    }

    private void RefreshNow()
    {
        _refresh.Stop();
        _attempt = 0;
        RefreshDisplays(true);
    }

    private void RefreshDisplays(bool manual)
    {
        if (_closing) return;
        try
        {
            var screens = MonitorManager.GetAllMonitors();
            Report(screens, _actions.LoadConfig(_config), manual);
        }
        catch (Exception ex) { RetryOrReport(ex.Message, manual); }
    }

    private void Report(List<MonitorInfo> screens, List<string> failed, bool manual)
    {
        foreach (var a in _actions.Displays.Shortcuts)
            if (_actions.Displays.Target(a, screens) == null)
                failed.Add(a.Hotkey + " (모니터 미연결)");
        if (failed.Count > 0)
        {
            RetryOrReport("사용 불가 — " + string.Join(", ", failed), manual);
            return;
        }
        string summary = "모니터 번호 — " + string.Join(", ", screens.OrderBy(m => m.DisplayNumber).Select(m => m.DisplayNumber));
        Console.WriteLine(summary);
        if (manual) Notify(summary);
        if (Settings.AutoGenerateHotkeys && Settings.HotkeysEnabled && _attempt == 0 &&
            Settings.DisplayRefresh.Enabled && Settings.DisplayRefresh.RetryCount > 0)
            Schedule(Settings.DisplayRefresh.RetryDelayMs, 1);
    }

    private void RetryOrReport(string problem, bool manual)
    {
        Console.Error.WriteLine(problem);
        var opts = Settings.DisplayRefresh;
        bool retry = opts.Enabled && _attempt < opts.RetryCount;
        if (manual || !retry) Notify(problem);
        if (retry) Schedule(opts.RetryDelayMs, _attempt + 1);
    }

    private static void Error(Exception ex) => MessageBox.Show(ex.GetBaseException().Message,
        "FancyZones Hotkeys — 설정 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void Notify(string text)
    {
        if (Settings.Notifications && !_notifications.Show("FancyZones Hotkeys", text))
            _icon.ShowBalloonTip(3000, "FancyZones Hotkeys", text, ToolTipIcon.None);
    }

    private void ExitApplication()
    {
        _closing = true;
        _refresh.Stop();
        _hook.UnregisterAll();
        _hook.ConfigureCenter(new CenterOptions { Enabled = false });
        if (Settings.ExitNotification && Settings.Notifications)
        {
            Notify("프로그램을 종료합니다.");
            var timer = new Timer { Interval = 500 };
            timer.Tick += (_, _) => { timer.Dispose(); Application.Exit(); };
            timer.Start();
        }
        else Application.Exit();
    }

    public void Dispose()
    {
        _actions.RefreshRequested -= RefreshNow;
        _actions.ReloadRequested -= ReloadSettings;
        _icon.Visible = false;
        _startup.Dispose();
        _refresh.Dispose();
        _listener.Dispose();
        _notifications.Dispose();
        _icon.Dispose();
        _menu.Dispose();
    }
}
