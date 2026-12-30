using System;
using FancyZonesHotkeys.Config;
using System.Windows.Forms;
using FancyZonesHotkeys.Interop;

namespace FancyZonesHotkeys.UI
{
    internal sealed class TaskbarRecoveryWindow : NativeWindow, IDisposable
    {
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private readonly uint _taskbarCreatedMessage;
        private readonly Action _onTaskbarCreated;

        private readonly Action _onDisplayChange;
        public RefreshOptions Options { get; set; } = new();

        public TaskbarRecoveryWindow(Action onTaskbarCreated, Action onDisplayChange)
        {
            _onDisplayChange = onDisplayChange;
            _onTaskbarCreated = onTaskbarCreated;
            _taskbarCreatedMessage = NativeMethods.RegisterWindowMessage("TaskbarCreated");

            CreateHandle(new CreateParams
            {
                Caption = "FancyZonesHotkeys.TaskbarRecovery",
                ExStyle = WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
            });
        }

        protected override void WndProc(ref Message message)
        {
            if (_taskbarCreatedMessage != 0 && (uint)message.Msg == _taskbarCreatedMessage)
            {
                _onTaskbarCreated();
            }

            const int WM_DISPLAYCHANGE = 0x7E, WM_DEVICECHANGE = 0x219, WM_POWERBROADCAST = 0x218;
            if (Options.Enabled && ((Options.OnDisplayChange && message.Msg == WM_DISPLAYCHANGE) ||
                (Options.OnDeviceChange && message.Msg == WM_DEVICECHANGE && message.WParam.ToInt64() == 7) || // DBT_DEVNODES_CHANGED
                (Options.OnResume && message.Msg == WM_POWERBROADCAST && message.WParam.ToInt64() == 18))) // automatic resume
                _onDisplayChange();

            base.WndProc(ref message);
        }

        public void Dispose()
        {
            DestroyHandle();
        }
    }
}
