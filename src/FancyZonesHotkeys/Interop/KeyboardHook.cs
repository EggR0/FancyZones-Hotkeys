using System;
using FancyZonesHotkeys.Config;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FancyZonesHotkeys.Interop
{
    public class KeyboardHook : IDisposable
    {
        private class Window : NativeWindow, IDisposable
        {
            private readonly ShiftInput _shift = new();
            public bool ConfigureCenter(CenterOptions options) => _shift.Configure(Handle, options);

            private const int WM_HOTKEY = 0x0312;
            private static readonly IntPtr HWND_MESSAGE = new(-3);

            public Window()
            {
                // A message-only window can receive WM_HOTKEY without ever becoming
                // a visible/foreground window that the placement logic might move.
                CreateHandle(new CreateParams { Parent = HWND_MESSAGE });
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x00FF) // WM_INPUT must be read before DefWindowProc.
                {
                    try { _shift.Read(m.LParam); }
                    catch (Exception ex) { Console.Error.WriteLine($"Centering failed: {ex.Message}"); }
                }
                base.WndProc(ref m);
                if (m.Msg == WM_HOTKEY)
                {
                    Keys key = (Keys)(((int)m.LParam >> 16) & 0xFFFF);
                    ModifierKeys modifier = (ModifierKeys)((int)m.LParam & 0xFFFF);
                    if (KeyPressed != null)
                    {
                        KeyPressed(this, new KeyPressedEventArgs(modifier, key));
                    }
                }
            }

            public event EventHandler<KeyPressedEventArgs>? KeyPressed;

            public void Dispose()
            {
                _shift.Register(IntPtr.Zero);
                DestroyHandle();
            }
        }

        private Window _window = new Window();
        private int _currentId;

        public KeyboardHook()
        {
            _window.KeyPressed += delegate (object? sender, KeyPressedEventArgs args)
            {
                if (KeyPressed != null)
                {
                    KeyPressed(this, args);
                }
            };
        }

        public bool ConfigureCenter(CenterOptions options) => _window.ConfigureCenter(options);

        public void RegisterHotKey(ModifierKeys modifier, Keys key)
        {
            _currentId++;
            if (!NativeMethods.RegisterHotKey(_window.Handle, _currentId, (uint)modifier, (uint)key))
            {
                throw new InvalidOperationException("Couldn’t register the hot key.");
            }
        }

        public event EventHandler<KeyPressedEventArgs>? KeyPressed;

        public void UnregisterAll()
        {
            for (int i = _currentId; i > 0; i--)
            {
                NativeMethods.UnregisterHotKey(_window.Handle, i);
            }
            _currentId = 0;
        }

        public void Dispose()
        {
            UnregisterAll();
            _window.Dispose();
        }
    }

    public class KeyPressedEventArgs : EventArgs
    {
        public ModifierKeys Modifier { get; }
        public Keys Key { get; }

        internal KeyPressedEventArgs(ModifierKeys modifier, Keys key)
        {
            Modifier = modifier;
            Key = key;
        }
    }

    [Flags]
    public enum ModifierKeys : uint
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Win = 8
    }
}
