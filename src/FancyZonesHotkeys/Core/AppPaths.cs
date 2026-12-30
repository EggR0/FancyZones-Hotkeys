using System;
using System.IO;

namespace FancyZonesHotkeys.Core
{
    internal static class AppPaths
    {
        public static string ExecutableDirectory { get; } = ResolveExecutableDirectory();

        public static string ExecutableFile { get; } = Environment.ProcessPath
            ?? Path.Combine(ExecutableDirectory, "FancyZonesHotkeys.exe");

        public static string ConfigFile => Path.Combine(ExecutableDirectory, "presets.yaml");

        public static string NotificationLogo => Path.Combine(ExecutableDirectory, "AppIcon.png");

        public static string StartupShortcut => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            "FancyZones Hotkeys.lnk");

        public static string StartMenuShortcut => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            "FancyZones Hotkeys.lnk");

        private static string ResolveExecutableDirectory()
        {
            string? executablePath = Environment.ProcessPath;
            string? executableDirectory = executablePath is null
                ? null
                : Path.GetDirectoryName(executablePath);

            return string.IsNullOrWhiteSpace(executableDirectory)
                ? AppContext.BaseDirectory
                : executableDirectory;
        }
    }
}
