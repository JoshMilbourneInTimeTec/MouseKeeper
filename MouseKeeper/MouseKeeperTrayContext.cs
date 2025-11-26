using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MouseKeeper
{
    /// <summary>
    /// Application context that keeps the computer awake by preventing system sleep and display timeout.
    /// Uses Windows SetThreadExecutionState API to inform the OS that the system is in use.
    /// </summary>
    public class MouseKeeperTrayContext : ApplicationContext
    {
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _contextMenu;
        private Icon _customIcon;
        private ToolStripMenuItem _startWithWindowsMenuItem;
        private ToolStripMenuItem _keepTeamsActiveMenuItem;
        private System.Windows.Forms.Timer _activityTimer;
        private Random _random;

        // Tracks whether we loaded a custom icon from a file (so we know if we need to dispose it)
        // SystemIcons.Application doesn't need disposal, but file-loaded icons do
        private bool _isCustomIconLoaded;

        // Registry key and value name for Windows startup
        private const string StartupRegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "MouseKeeper";

        // P/Invoke: Windows API to prevent sleep/screen timeout
        // SetLastError = true allows Marshal.GetLastWin32Error() if debugging is needed
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);

        // ES_CONTINUOUS: Informs the system that the state being set should remain in effect
        // until the next call that uses ES_CONTINUOUS and one of the other state flags is cleared
        private const uint ES_CONTINUOUS = 0x80000000;

        // ES_SYSTEM_REQUIRED: Forces the system to be in the working state by resetting the system idle timer
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;

        // ES_DISPLAY_REQUIRED: Forces the display to be on by resetting the display idle timer
        private const uint ES_DISPLAY_REQUIRED = 0x00000002;

        // P/Invoke: Windows API for keyboard input simulation
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private const byte VK_SHIFT = 0x10;  // Virtual key code for Shift key
        private const uint KEYEVENTF_KEYUP = 2;  // Flag for key release

        // Registry key for storing user preferences
        private const string PreferencesRegistryKey = @"Software\MouseKeeper";
        private const string KeepTeamsActiveValueName = "KeepTeamsActive";

        /// <summary>
        /// Initializes the tray application and prevents the system from sleeping.
        /// </summary>
        public MouseKeeperTrayContext()
        {
            // Build context menu with startup option and exit
            _contextMenu = new ContextMenuStrip()
            {
                AutoClose = true
            };

            // "Start with Windows" checkbox menu item
            _startWithWindowsMenuItem = new ToolStripMenuItem("Start with Windows", null, ToggleStartWithWindows);
            _startWithWindowsMenuItem.Checked = IsStartupEnabled();
            _contextMenu.Items.Add(_startWithWindowsMenuItem);

            // "Keep Teams Active" checkbox menu item
            bool keepTeamsActiveEnabled = IsKeepTeamsActiveEnabled();
            _keepTeamsActiveMenuItem = new ToolStripMenuItem("Keep Teams Active", null, ToggleKeepTeamsActive);
            _keepTeamsActiveMenuItem.Checked = keepTeamsActiveEnabled;
            _contextMenu.Items.Add(_keepTeamsActiveMenuItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit", null, Exit);
            _contextMenu.Items.Add(exitItem);

            // Create system tray icon with custom icon if available, otherwise use system default
            _trayIcon = new NotifyIcon();
            _customIcon = LoadIcon();
            _trayIcon.Icon = _customIcon;
            _trayIcon.ContextMenuStrip = _contextMenu;
            _trayIcon.Visible = true;
            _trayIcon.Text = "MouseKeeper - keeps your PC awake";

            // Allow left-click to show menu (in addition to right-click which is default)
            _trayIcon.MouseUp += OnTrayIconMouseUp;

            // Initialize random number generator for variable timer intervals
            _random = new Random();

            // Initialize activity timer for keeping Teams active
            _activityTimer = new System.Windows.Forms.Timer();
            _activityTimer.Interval = GetRandomInterval(); // Random interval between 30 seconds and 3 minutes
            _activityTimer.Tick += OnActivityTimerTick;

            // Subscribe to Windows session switch events (lock/unlock)
            Microsoft.Win32.SystemEvents.SessionSwitch += OnSessionSwitch;

            // Start the activity timer if the feature is enabled
            if (keepTeamsActiveEnabled)
            {
                _activityTimer.Start();
                UpdateTrayTooltip(true);
            }
            else
            {
                UpdateTrayTooltip(false);
            }

            // Call Windows API to prevent system sleep and display timeout
            // This remains in effect continuously until we clear it on exit
            PreventSleep();
        }

        /// <summary>
        /// Informs Windows that the system and display are required to stay active.
        /// This prevents automatic sleep and screen timeout.
        /// </summary>
        private void PreventSleep()
        {
            SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED);
        }

        /// <summary>
        /// Clears the execution state flags to allow normal power management.
        /// Called on application exit to restore system's normal sleep behavior.
        /// </summary>
        private void AllowSleep()
        {
            // Calling with only ES_CONTINUOUS clears the previous state
            SetThreadExecutionState(ES_CONTINUOUS);
        }

        /// <summary>
        /// Generates a random interval between 30 seconds and 3 minutes.
        /// </summary>
        /// <returns>Random interval in milliseconds between 30000 and 180000</returns>
        private int GetRandomInterval()
        {
            // 30 seconds = 30,000 ms
            // 3 minutes = 180,000 ms
            return _random.Next(30000, 180001);
        }

        /// <summary>
        /// Performs a subtle keyboard input to keep Teams status active.
        /// Presses and releases the Shift key, which is barely noticeable to the user
        /// but reliably detected by Teams as activity.
        /// </summary>
        private void SimulateActivity()
        {
            try
            {
                // Press Shift key (dwFlags=0 means key down)
                keybd_event(VK_SHIFT, 0, 0, UIntPtr.Zero);

                // Small delay between press and release
                System.Threading.Thread.Sleep(50);

                // Release Shift key (dwFlags=KEYEVENTF_KEYUP means key up)
                keybd_event(VK_SHIFT, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            catch
            {
                // Silently ignore any errors
            }
        }

        /// <summary>
        /// Attempts to load a custom icon from the application directory.
        /// Falls back to a system icon if the custom icon is not found or cannot be loaded.
        /// </summary>
        /// <returns>Either a custom icon loaded from awake.ico or SystemIcons.Application</returns>
        private Icon LoadIcon()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string iconPath = System.IO.Path.Combine(exeDir, "awake.ico");

                if (System.IO.File.Exists(iconPath))
                {
                    // Mark that we loaded from file so we know to dispose it later
                    // (SystemIcons don't need disposal, but file-loaded icons do)
                    _isCustomIconLoaded = true;
                    return new Icon(iconPath);
                }
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                // File access issues (permissions, invalid path, etc.) - fall back to system icon
            }

            // No custom icon available or failed to load - use system default
            _isCustomIconLoaded = false;
            return SystemIcons.Application;
        }

        /// <summary>
        /// Handles left-click on the tray icon to show the context menu.
        /// Right-click already shows the menu by default, this adds left-click support for convenience.
        /// </summary>
        private void OnTrayIconMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (_contextMenu != null)
                {
                    // Show the menu at cursor position
                    _contextMenu.Show(Cursor.Position);

                    // Use a timer to close the menu if user clicks outside
                    var closeTimer = new System.Windows.Forms.Timer();
                    closeTimer.Interval = 100;
                    int elapsedTime = 0;
                    const int delayBeforeChecking = 300; // 300ms delay before checking for mouse outside

                    closeTimer.Tick += (s, args) =>
                    {
                        elapsedTime += closeTimer.Interval;

                        // Check if menu is still visible and if mouse is outside of it (after delay)
                        if (_contextMenu.Visible)
                        {
                            var menuBounds = _contextMenu.Bounds;
                            var mousePos = Cursor.Position;

                            // Only close if enough time has passed and mouse is outside
                            if (elapsedTime >= delayBeforeChecking && !menuBounds.Contains(mousePos))
                            {
                                _contextMenu.Hide();
                                closeTimer.Stop();
                                closeTimer.Dispose();
                            }
                        }
                        else
                        {
                            closeTimer.Stop();
                            closeTimer.Dispose();
                        }
                    };
                    closeTimer.Start();
                }
            }
        }

        /// <summary>
        /// Handles the "Start with Windows" menu item click.
        /// Toggles the registry entry to enable/disable automatic startup.
        /// </summary>
        private void ToggleStartWithWindows(object sender, EventArgs e)
        {
            try
            {
                if (IsStartupEnabled())
                {
                    // Remove from startup
                    DisableStartup();
                    _startWithWindowsMenuItem.Checked = false;
                }
                else
                {
                    // Add to startup
                    EnableStartup();
                    _startWithWindowsMenuItem.Checked = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to change startup settings: {ex.Message}",
                    "MouseKeeper",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Checks if the application is registered to start with Windows.
        /// </summary>
        /// <returns>True if startup is enabled, false otherwise</returns>
        private bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, false))
                {
                    if (key == null)
                        return false;

                    string value = key.GetValue(AppName) as string;
                    return !string.IsNullOrEmpty(value);
                }
            }
            catch
            {
                // If we can't read the registry, assume not enabled
                return false;
            }
        }

        /// <summary>
        /// Adds the application to Windows startup by creating a registry entry.
        /// Uses HKEY_CURRENT_USER so no admin rights are required.
        /// </summary>
        private void EnableStartup()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, true))
            {
                if (key != null)
                {
                    string exePath = Application.ExecutablePath;
                    key.SetValue(AppName, $"\"{exePath}\"", RegistryValueKind.String);
                }
            }
        }

        /// <summary>
        /// Removes the application from Windows startup by deleting the registry entry.
        /// </summary>
        private void DisableStartup()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, true))
            {
                if (key != null)
                {
                    key.DeleteValue(AppName, false);
                }
            }
        }

        /// <summary>
        /// Checks if the "Keep Teams Active" feature is enabled.
        /// Returns true by default if the registry value doesn't exist (first run).
        /// </summary>
        private bool IsKeepTeamsActiveEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PreferencesRegistryKey, false))
                {
                    if (key == null)
                        return true; // Default to enabled on first run

                    object value = key.GetValue(KeepTeamsActiveValueName);
                    if (value == null)
                        return true; // Default to enabled if value doesn't exist

                    return (int)value == 1;
                }
            }
            catch
            {
                // If we can't read the registry, assume enabled
                return true;
            }
        }

        /// <summary>
        /// Saves the "Keep Teams Active" feature preference to registry.
        /// </summary>
        private void SaveKeepTeamsActivePreference(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PreferencesRegistryKey, true)
                    ?? Registry.CurrentUser.CreateSubKey(PreferencesRegistryKey))
                {
                    if (key != null)
                    {
                        key.SetValue(KeepTeamsActiveValueName, enabled ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch
            {
                // Silently fail - preference not saved, but app continues
            }
        }

        /// <summary>
        /// Updates the tray icon tooltip to reflect whether "Keep Teams Active" is enabled.
        /// </summary>
        private void UpdateTrayTooltip(bool keepTeamsActive)
        {
            _trayIcon.Text = keepTeamsActive
                ? "MouseKeeper - keeps your PC awake + Teams active"
                : "MouseKeeper - keeps your PC awake";
        }

        /// <summary>
        /// Called when the timer ticks to simulate user activity and set the next random interval.
        /// </summary>
        private void OnActivityTimerTick(object sender, EventArgs e)
        {
            SimulateActivity();
            // Set next interval to a random value between 30 seconds and 3 minutes
            _activityTimer.Interval = GetRandomInterval();
        }

        /// <summary>
        /// Handles Windows session lock and unlock events.
        /// Pauses the activity timer when locked, resumes when unlocked.
        /// </summary>
        private void OnSessionSwitch(object sender, Microsoft.Win32.SessionSwitchEventArgs e)
        {
            switch (e.Reason)
            {
                case Microsoft.Win32.SessionSwitchReason.SessionLock:
                    // Stop jiggling when Windows is locked
                    _activityTimer?.Stop();
                    break;

                case Microsoft.Win32.SessionSwitchReason.SessionUnlock:
                    // Resume jiggling when Windows is unlocked (if feature is enabled)
                    if (_keepTeamsActiveMenuItem.Checked)
                    {
                        _activityTimer?.Start();
                    }
                    break;
            }
        }

        /// <summary>
        /// Handles the "Keep Teams Active" menu item click.
        /// Toggles the feature on/off and updates UI accordingly.
        /// </summary>
        private void ToggleKeepTeamsActive(object sender, EventArgs e)
        {
            bool newState = !_keepTeamsActiveMenuItem.Checked;
            _keepTeamsActiveMenuItem.Checked = newState;

            if (newState)
            {
                _activityTimer.Start();
                UpdateTrayTooltip(true);
            }
            else
            {
                _activityTimer.Stop();
                UpdateTrayTooltip(false);
            }

            // Save preference to registry
            SaveKeepTeamsActivePreference(newState);
        }

        /// <summary>
        /// Handles the Exit menu item click.
        /// Restores normal power management and shuts down the application.
        /// </summary>
        private void Exit(object sender, EventArgs e)
        {
            // Restore normal power management behavior before exiting
            AllowSleep();

            // Clean up all managed resources
            Cleanup();

            // Exit the application message loop (proper way to exit when using ApplicationContext)
            ExitThread();
        }

        /// <summary>
        /// Implements the standard IDisposable pattern.
        /// Ensures resources are cleaned up even if Exit is not called explicitly.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Dispose managed resources
                Cleanup();
            }
            // Note: We don't have unmanaged resources to clean up here
            // (SetThreadExecutionState is already cleared by AllowSleep in Exit)
            base.Dispose(disposing);
        }

        /// <summary>
        /// Centralized cleanup method to dispose all resources.
        /// Safe to call multiple times (idempotent).
        /// </summary>
        private void Cleanup()
        {
            // Unsubscribe from static SystemEvents to prevent memory leaks
            // CRITICAL: Static events must be unsubscribed to avoid memory leaks
            Microsoft.Win32.SystemEvents.SessionSwitch -= OnSessionSwitch;

            // Stop and dispose activity timer
            if (_activityTimer != null)
            {
                _activityTimer.Stop();
                _activityTimer.Tick -= OnActivityTimerTick;
                _activityTimer.Dispose();
                _activityTimer = null;
            }

            // Unsubscribe from tray icon events
            if (_trayIcon != null)
            {
                _trayIcon.MouseUp -= OnTrayIconMouseUp;
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }

            // Dispose context menu and its items
            if (_contextMenu != null)
            {
                _contextMenu.Dispose();
                _contextMenu = null;
            }

            // Only dispose icon if we loaded it from a file
            // SystemIcons.Application is managed by the framework and should not be disposed
            if (_customIcon != null && _isCustomIconLoaded)
            {
                _customIcon.Dispose();
                _customIcon = null;
            }
        }
    }
}
