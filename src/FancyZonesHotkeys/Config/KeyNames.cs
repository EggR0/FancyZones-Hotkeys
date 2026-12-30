using FancyZonesHotkeys.Interop;
using System.Windows.Forms;

namespace FancyZonesHotkeys.Config;

internal static class KeyNames
{
    internal static Keys Single(string input)
    {
        string text = input?.Trim().ToUpperInvariant() ?? "";
        if (text.Length == 1 && char.IsAsciiDigit(text[0])) text = "D" + text;
        Keys key = text switch
        {
            "SHIFT" => Keys.ShiftKey, "LSHIFT" => Keys.LShiftKey, "RSHIFT" => Keys.RShiftKey,
            "CTRL" or "CONTROL" => Keys.ControlKey, "LCTRL" => Keys.LControlKey, "RCTRL" => Keys.RControlKey,
            "ALT" => Keys.Menu, "LALT" => Keys.LMenu, "RALT" => Keys.RMenu,
            "WIN" or "WINDOWS" => WinBoth,
            "ESC" => Keys.Escape,
            _ => text.Length > 0 && char.IsAsciiLetter(text[0]) && !text.Contains(',') &&
                 Enum.TryParse<Keys>(text, true, out var parsed) && Enum.IsDefined(parsed) &&
                 (int)parsed is >= 8 and <= 254 ? parsed : Keys.None
        };
        if (key == Keys.None) throw new InvalidDataException($"사용할 수 없는 키 '{input}'");
        return key;
    }

    internal static (ModifierKeys Mod, Keys Key) Hotkey(string input)
    {
        ModifierKeys mods = ModifierKeys.None;
        Keys key = Keys.None;
        foreach (var token in input.Split('+', StringSplitOptions.TrimEntries))
        {
            var item = Single(token);
            var mod = item switch
            {
                Keys.ShiftKey => ModifierKeys.Shift,
                Keys.ControlKey => ModifierKeys.Control,
                Keys.Menu => ModifierKeys.Alt,
                WinBoth => ModifierKeys.Win,
                _ => ModifierKeys.None
            };
            if (mod != ModifierKeys.None && (mods & mod) == 0) mods |= mod;
            else if (mod == ModifierKeys.None && key == Keys.None && item is not (Keys.LWin or Keys.RWin)
                && ((int)item < 160 || (int)item > 165)) key = item;
            else throw new InvalidDataException($"조합이 잘못된 단축키 '{input}'");
        }
        if (key == Keys.None) throw new InvalidDataException($"일반 키가 필요한 단축키 '{input}'");
        return (mods, key);
    }
    internal const Keys WinBoth = (Keys)0x1000;
}
