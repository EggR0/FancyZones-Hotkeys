using System;
using System.IO;
using FancyZonesHotkeys.Core;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace FancyZonesHotkeys.UI
{
    internal sealed class WindowsNotificationService : IDisposable
    {
        private readonly AppNotificationManager? _manager;
        private readonly Uri? _logoUri;
        private bool _registered;

        public WindowsNotificationService()
        {
            string logoPath = AppPaths.NotificationLogo;
            if (File.Exists(logoPath))
            {
                _logoUri = new Uri(logoPath);
            }

            AppNotificationManager? manager = null;
            try
            {
                var notificationManager = AppNotificationManager.Default;
                manager = notificationManager;
                notificationManager.NotificationInvoked += OnNotificationInvoked;
                notificationManager.Register();
                _registered = true;
            }
            catch
            {
                if (manager is not null)
                {
                    manager.NotificationInvoked -= OnNotificationInvoked;
                }

                _registered = false;
            }

            _manager = manager;
        }

        public bool Show(string title, string message)
        {
            var manager = _manager;
            if (!_registered || manager is null)
            {
                return false;
            }

            try
            {
                var builder = new AppNotificationBuilder()
                    .AddText(title)
                    .AddText(message);

                if (_logoUri is not null)
                {
                    builder.SetAppLogoOverride(_logoUri);
                }

                manager.Show(builder.BuildNotification());
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void OnNotificationInvoked(
            AppNotificationManager sender,
            AppNotificationActivatedEventArgs args)
        {
            // This tray-only app has no window to bring forward when a notification is clicked.
        }

        public void Dispose()
        {
            var manager = _manager;
            if (!_registered || manager is null)
            {
                return;
            }

            try
            {
                manager.NotificationInvoked -= OnNotificationInvoked;
                manager.Unregister();
            }
            catch
            {
                // Notification cleanup must not prevent the tray app from exiting.
            }
            finally
            {
                _registered = false;
            }
        }
    }
}
