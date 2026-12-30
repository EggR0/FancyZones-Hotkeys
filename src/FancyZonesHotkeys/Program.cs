using System;
using System.Windows.Forms;
using FancyZonesHotkeys.Config;
using FancyZonesHotkeys.Core;
using FancyZonesHotkeys.Interop;
using FancyZonesHotkeys.UI;

namespace FancyZonesHotkeys
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string configPath = AppPaths.ConfigFile;
            PresetConfig config;

            try
            {
                config = ConfigManager.LoadConfig(configPath) ?? throw new InvalidDataException("Empty configuration.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load configuration:\n{ex.Message}", "FancyZones Hotkeys Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (var hook = new KeyboardHook())
            {
                var actionHandler = new HotkeyActionHandler(hook);
                using (var trayIcon = new TrayIconManager(actionHandler, hook))
                {
                    trayIcon.Initialize(config);
                    Application.Run();
                }
            }
        }
    }
}
