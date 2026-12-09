using System;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using SpinBotControlCenter.Input;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;

namespace SpinBotControlCenter.UI
{
    public class TrayManager : IDisposable
    {
        private readonly Window _mainWindow;
        private readonly ProfileManager _profileManager;
        private readonly RawInputMonitor _inputMonitor;
        private readonly MouseGestureHook _gestureHook;
        private readonly FloatingHudWindow _floatingHud;
        private NotifyIcon _notifyIcon;
        private ContextMenuStrip _contextMenu;
        private ToolStripMenuItem _profileSubmenu;
        private ToolStripMenuItem _remappingMenuItem;
        private ToolStripMenuItem _hudMenuItem;
        private bool _isDisposed = false;

        public TrayManager(
            Window mainWindow,
            ProfileManager profileManager,
            RawInputMonitor inputMonitor,
            MouseGestureHook gestureHook = null,
            FloatingHudWindow floatingHud = null)
        {
            _mainWindow = mainWindow;
            _profileManager = profileManager;
            _inputMonitor = inputMonitor;
            _gestureHook = gestureHook;
            _floatingHud = floatingHud;

            InitializeTray();

            _profileManager.OnActiveProfileChanged += p =>
            {
                if (_mainWindow != null)
                {
                    _mainWindow.Dispatcher.BeginInvoke((Action)(() =>
                    {
                        UpdateProfileSubmenu();
                        if (_hudMenuItem != null && p != null) _hudMenuItem.Checked = p.EnableFloatingHud;
                    }));
                }
                else
                {
                    UpdateProfileSubmenu();
                }
            };
        }

        private void InitializeTray()
        {
            _contextMenu = new ContextMenuStrip();

            var openItem = new ToolStripMenuItem("Open SpinBot Control Center");
            openItem.Font = new System.Drawing.Font(openItem.Font, System.Drawing.FontStyle.Bold);
            openItem.Click += (s, e) => ShowMainWindow();
            _contextMenu.Items.Add(openItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            _profileSubmenu = new ToolStripMenuItem("Active Profile");
            _contextMenu.Items.Add(_profileSubmenu);
            UpdateProfileSubmenu();

            _remappingMenuItem = new ToolStripMenuItem("Enable Button Remapping & Gestures");
            _remappingMenuItem.Checked = _inputMonitor != null ? _inputMonitor.IsRemappingEnabled : true;
            _remappingMenuItem.Click += (s, e) =>
            {
                bool newState = !_remappingMenuItem.Checked;
                _remappingMenuItem.Checked = newState;
                if (_inputMonitor != null) _inputMonitor.IsRemappingEnabled = newState;
                if (_gestureHook != null) _gestureHook.IsEnabled = newState;
            };
            _contextMenu.Items.Add(_remappingMenuItem);

            _hudMenuItem = new ToolStripMenuItem("Show Floating Glass HUD");
            _hudMenuItem.Checked = (_profileManager.ActiveProfile != null) ? _profileManager.ActiveProfile.EnableFloatingHud : true;
            _hudMenuItem.Click += (s, e) =>
            {
                bool newState = !_hudMenuItem.Checked;
                _hudMenuItem.Checked = newState;
                if (_floatingHud != null) _floatingHud.IsHudEnabled = newState;
                if (_profileManager.ActiveProfile != null)
                {
                    _profileManager.ActiveProfile.EnableFloatingHud = newState;
                    _profileManager.SaveToDisk();
                }
            };
            _contextMenu.Items.Add(_hudMenuItem);

            _contextMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (s, e) =>
            {
                Dispose();
                System.Windows.Application.Current.Shutdown();
            };
            _contextMenu.Items.Add(exitItem);

            // Create Icon (Cyan circle glyph on dark background)
            Icon icon = null;
            using (Bitmap bmp = new Bitmap(16, 16))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(System.Drawing.Color.Transparent);
                    using (Brush brush = new SolidBrush(System.Drawing.Color.FromArgb(111, 140, 102)))
                    {
                        g.FillEllipse(brush, 1, 1, 14, 14);
                    }
                    using (Pen pen = new Pen(System.Drawing.Color.FromArgb(6, 10, 7), 2))
                    {
                        g.DrawEllipse(pen, 2, 2, 12, 12);
                    }
                }
                IntPtr hIcon = bmp.GetHicon();
                icon = (Icon)Icon.FromHandle(hIcon).Clone();
                DestroyIcon(hIcon);
            }

            _notifyIcon = new NotifyIcon
            {
                Text = "SpinBot Control Center",
                Icon = icon,
                ContextMenuStrip = _contextMenu,
                Visible = true
            };

            _notifyIcon.DoubleClick += (s, e) => ShowMainWindow();
        }

        private void UpdateProfileSubmenu()
        {
            if (_profileSubmenu == null) return;
            _profileSubmenu.DropDownItems.Clear();

            var active = _profileManager.ActiveProfile;
            _profileSubmenu.Text = "Profile: " + (active != null ? active.Name : "None");

            foreach (var p in _profileManager.Profiles)
            {
                var pItem = new ToolStripMenuItem(p.Name);
                pItem.Checked = (active != null && active.Id == p.Id);
                var target = p;
                pItem.Click += (s, e) =>
                {
                    _profileManager.SetActiveProfile(target);
                };
                _profileSubmenu.DropDownItems.Add(pItem);
            }
        }

        public void ShowMainWindow()
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }

        public void ShowNotification(string title, string message)
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.ShowBalloonTip(3000, title, message, ToolTipIcon.Info);
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                    _notifyIcon = null;
                }
            }
        }
    }
}
