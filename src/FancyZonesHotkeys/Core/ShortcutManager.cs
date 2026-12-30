using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace FancyZonesHotkeys.Core
{
    internal static class ShortcutManager
    {
        // Null leaves the current Windows preference untouched.
        public static void Sync(string shortcutPath, bool? enabled)
        {
            if (enabled == null || enabled.Value == File.Exists(shortcutPath)) return;
            string? directory = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("Windows shortcut service is unavailable.");

            object? shell = null;
            object? shortcut = null;

            try
            {
                shell = Activator.CreateInstance(shellType)
                    ?? throw new InvalidOperationException("Windows shortcut service could not be started.");
                shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                if (shortcut is null)
                {
                    throw new InvalidOperationException("The shortcut could not be created.");
                }

                Type shortcutType = shortcut.GetType();
                if (!enabled.Value)
                {
                    var target = shortcutType.InvokeMember("TargetPath", BindingFlags.GetProperty, null, shortcut, null) as string;
                    if (!string.Equals(target, AppPaths.ExecutableFile, StringComparison.OrdinalIgnoreCase))
                        throw new IOException($"다른 파일을 가리키는 바로가기는 유지했습니다. {shortcutPath}");
                    File.Delete(shortcutPath);
                    return;
                }
                SetProperty(shortcutType, shortcut, "TargetPath", AppPaths.ExecutableFile);
                SetProperty(shortcutType, shortcut, "WorkingDirectory", AppPaths.ExecutableDirectory);
                SetProperty(shortcutType, shortcut, "IconLocation", $"{AppPaths.ExecutableFile},0");
                SetProperty(shortcutType, shortcut, "Description", "FancyZones Hotkeys window placement manager");
                shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                ReleaseComObject(shortcut);
                ReleaseComObject(shell);
            }
        }

        private static void SetProperty(Type type, object target, string name, string value)
        {
            type.InvokeMember(name, BindingFlags.SetProperty, null, target, new object[] { value });
        }

        private static void ReleaseComObject(object? value)
        {
            if (value is not null && Marshal.IsComObject(value))
            {
                Marshal.FinalReleaseComObject(value);
            }
        }
    }
}
