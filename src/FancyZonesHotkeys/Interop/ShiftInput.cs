using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FancyZonesHotkeys.Core;
using FancyZonesHotkeys.Config;

namespace FancyZonesHotkeys.Interop
{
    internal sealed class ShiftInput
    {
        private ShiftTapGesture _gesture = new();
        private CenterOptions _options = new();
        private Keys _key;
        private bool _registered;

        public bool Configure(IntPtr window, CenterOptions options)
        {
            _options = options;
            _key = KeyNames.Single(options.Key);
            _gesture = new ShiftTapGesture(options.Count, (uint)options.IntervalMs);
            return Register(options.Enabled ? window : IntPtr.Zero);
        }

        // Raw input is passive. Keep normal keyboard messages and global hotkeys intact.
        public bool Register(IntPtr target)
        {
            _gesture.Reset();
            if (target == IntPtr.Zero && !_registered) return true;
            var keyboard = new Device { Page = 1, Usage = 6, Flags = target == IntPtr.Zero ? 1u : 0x100u, Target = target };
            if (!RegisterRawInputDevices(ref keyboard, 1, (uint)Marshal.SizeOf<Device>())) return false;
            _registered = target != IntPtr.Zero;
            return true;
        }

        public void Read(IntPtr handle)
        {
            const uint RID_INPUT = 0x10000003, RIM_TYPEKEYBOARD = 1;
            uint size = (uint)Marshal.SizeOf<KeyboardPacket>();
            if (GetRawInputData(handle, RID_INPUT, out var packet, ref size, (uint)Marshal.SizeOf<Header>())
                != (uint)Marshal.SizeOf<KeyboardPacket>() || packet.Header.Type != RIM_TYPEKEYBOARD) return;

            if (!_registered || !_options.Enabled) return;
            int side = Side(_key, (Keys)packet.VirtualKey, packet.Scan, packet.Flags);
            var window = side == 0 ? IntPtr.Zero : NativeMethods.GetForegroundWindow();
            bool modified = side != 0 && (Other(Keys.ShiftKey) || Other(Keys.ControlKey) ||
                Other(Keys.Menu) || Other(Keys.LWin) || Other(Keys.RWin));
            if (_gesture.Input(side, (packet.Flags & 1) != 0, GetMessageTime(), window, modified))
                WindowManager.CenterForeground(window, _options);
        }

        private bool Other(Keys modifier)
        {
            // Generic modifier state includes both physical keys.
            bool same = modifier switch
            {
                Keys.ShiftKey => _key is Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey,
                Keys.ControlKey => _key is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey,
                Keys.Menu => _key is Keys.Menu or Keys.LMenu or Keys.RMenu,
                _ => _key == modifier || _key == KeyNames.WinBoth
            };
            return !same && Held(modifier);
        }

        internal static int Side(Keys target, Keys key, ushort scan, ushort flags)
        {
            var actual = key switch
            {
                Keys.ShiftKey => scan == 0x36 ? Keys.RShiftKey : Keys.LShiftKey,
                Keys.ControlKey => (flags & 2) != 0 ? Keys.RControlKey : Keys.LControlKey,
                Keys.Menu => (flags & 2) != 0 ? Keys.RMenu : Keys.LMenu,
                _ => key
            };
            return target switch
            {
                Keys.ShiftKey => actual == Keys.LShiftKey ? 1 : actual == Keys.RShiftKey ? 2 : 0,
                Keys.ControlKey => actual == Keys.LControlKey ? 1 : actual == Keys.RControlKey ? 2 : 0,
                Keys.Menu => actual == Keys.LMenu ? 1 : actual == Keys.RMenu ? 2 : 0,
                KeyNames.WinBoth => actual == Keys.LWin ? 1 : actual == Keys.RWin ? 2 : 0,
                _ => target == actual ? 1 : 0
            };
        }

        private static bool Held(Keys key) => GetAsyncKeyState((int)key) < 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct Device { public ushort Page, Usage; public uint Flags; public IntPtr Target; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Header { public uint Type, Size; public IntPtr Device, Parameter; }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardPacket
        {
            public Header Header;
            public ushort Scan, Flags, Reserved, VirtualKey;
            public uint Message, Extra;
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterRawInputDevices(ref Device device, uint count, uint size);
        [DllImport("user32.dll")]
        private static extern uint GetRawInputData(IntPtr input, uint command, out KeyboardPacket data, ref uint size, uint headerSize);
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")]
        private static extern uint GetMessageTime();
    }
}
