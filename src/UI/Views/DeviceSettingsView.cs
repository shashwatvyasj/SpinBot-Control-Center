using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using SpinBotControlCenter.Input;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;

namespace SpinBotControlCenter.UI.Views
{
    public class DeviceSettingsView : UserControl
    {
        private readonly ProfileManager _profileManager;
        private readonly RawInputMonitor _inputMonitor;
        private readonly MouseGestureHook _gestureHook;
        private readonly FloatingHudWindow _floatingHud;

        private CheckBox _cbStartup;
        private CheckBox _cbRemapMaster;
        private CheckBox _cbSmartGestures;
        private CheckBox _cbFloatingHud;
        private Slider _sliderLongPress;
        private TextBlock _tbLongPressVal;

        public DeviceSettingsView(
            ProfileManager profileManager,
            RawInputMonitor inputMonitor,
            MouseGestureHook gestureHook = null,
            FloatingHudWindow floatingHud = null)
        {
            _profileManager = profileManager;
            _inputMonitor = inputMonitor;
            _gestureHook = gestureHook;
            _floatingHud = floatingHud;

            BuildUI();

            _profileManager.OnActiveProfileChanged += p =>
            {
                Dispatcher.BeginInvoke((Action)(() => SyncProfileControls(p)));
            };
        }

        private void BuildUI()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainStack = new StackPanel { Margin = new Thickness(32, 28, 32, 32) };

            mainStack.Children.Add(UiHelper.CreateTitle("Device & System Settings"));
            mainStack.Children.Add(UiHelper.CreateSubtitle("Manage wireless connections, smart gestures, floating Liquid Glass HUD, startup, and safety controls"));

            // 1. Master Input Remapping & System Integration
            var safetyCard = UiHelper.CreateCard(14, new Thickness(24));
            var sStack = new StackPanel();

            sStack.Children.Add(new TextBlock
            {
                Text = "INPUT REMAPPING, GESTURES & SYSTEM INTEGRATION",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 12)
            });

            _cbRemapMaster = UiHelper.CreateToggle("Enable Software Button Remapping & Macro Triggers", _inputMonitor != null ? _inputMonitor.IsRemappingEnabled : true, isChecked =>
            {
                if (_inputMonitor != null) _inputMonitor.IsRemappingEnabled = isChecked;
                if (_gestureHook != null) _gestureHook.IsEnabled = isChecked;
            });
            _cbRemapMaster.Margin = new Thickness(0, 0, 0, 14);
            sStack.Children.Add(_cbRemapMaster);

            bool smartInit = _profileManager.ActiveProfile != null ? _profileManager.ActiveProfile.EnableSmartGestures : true;
            _cbSmartGestures = UiHelper.CreateToggle("Enable Smart Gestures (Hold + Scroll, Double-Click, Long-Press & 2-Button Chords)", smartInit, isChecked =>
            {
                var p = _profileManager.ActiveProfile;
                if (p != null)
                {
                    p.EnableSmartGestures = isChecked;
                    _profileManager.SaveToDisk();
                }
            });
            _cbSmartGestures.Margin = new Thickness(0, 0, 0, 14);
            sStack.Children.Add(_cbSmartGestures);

            bool hudInit = _profileManager.ActiveProfile != null ? _profileManager.ActiveProfile.EnableFloatingHud : true;
            _cbFloatingHud = UiHelper.CreateToggle("Show Mini Liquid Glass Floating HUD (Brightness, Volume & Chord Popups)", hudInit, isChecked =>
            {
                if (_floatingHud != null) _floatingHud.IsHudEnabled = isChecked;
                var p = _profileManager.ActiveProfile;
                if (p != null)
                {
                    p.EnableFloatingHud = isChecked;
                    _profileManager.SaveToDisk();
                }
            });
            _cbFloatingHud.Margin = new Thickness(0, 0, 0, 14);
            sStack.Children.Add(_cbFloatingHud);

            _cbStartup = UiHelper.CreateToggle("Launch SpinBot Control Center automatically on Windows startup", IsStartupEnabled(), isChecked =>
            {
                SetStartupEnabled(isChecked);
            });
            _cbStartup.Margin = new Thickness(0, 0, 0, 14);
            sStack.Children.Add(_cbStartup);

            var shortcutRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 14) };
            shortcutRow.Children.Add(UiHelper.CreateSecondaryButton("Create Desktop & Start Menu Shortcut", CreateShortcutsFromApp, 260, 34));
            sStack.Children.Add(shortcutRow);

            // Long-Press Timing Slider
            var lpHeader = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            lpHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lpHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            lpHeader.Children.Add(new TextBlock
            {
                Text = "Long-Press Hold Threshold",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.TextSecondaryBrush
            });
            int lpInit = _profileManager.ActiveProfile != null ? _profileManager.ActiveProfile.LongPressDelayMs : 420;
            _tbLongPressVal = new TextBlock
            {
                Text = lpInit + " ms",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush
            };
            Grid.SetColumn(_tbLongPressVal, 1);
            lpHeader.Children.Add(_tbLongPressVal);
            sStack.Children.Add(lpHeader);

            _sliderLongPress = new Slider
            {
                Minimum = 250,
                Maximum = 900,
                TickFrequency = 25,
                IsSnapToTickEnabled = true,
                Value = lpInit,
                Margin = new Thickness(0, 0, 0, 18)
            };
            _sliderLongPress.ValueChanged += (s, e) =>
            {
                int val = (int)_sliderLongPress.Value;
                if (_tbLongPressVal != null) _tbLongPressVal.Text = val + " ms";
                var p = _profileManager.ActiveProfile;
                if (p != null && p.LongPressDelayMs != val)
                {
                    p.LongPressDelayMs = val;
                    _profileManager.SaveToDisk();
                }
            };
            sStack.Children.Add(_sliderLongPress);

            // Action Buttons Row
            var btnRow = new StackPanel { Orientation = Orientation.Horizontal };
            btnRow.Children.Add(UiHelper.CreatePrimaryButton("Preview Floating Glass HUD", () =>
            {
                if (_floatingHud != null)
                {
                    bool prev = _floatingHud.IsHudEnabled;
                    _floatingHud.IsHudEnabled = true;
                    _floatingHud.ShowFeedback("✨", "Liquid Glass HUD", "Previewing Floating Pill", 78);
                    if (!prev) _floatingHud.IsHudEnabled = false;
                }
            }, 220, 36));
            btnRow.Children.Add(new Border { Width = 12 });
            btnRow.Children.Add(UiHelper.CreateSecondaryButton("Emergency Reset: Restore Standard Mouse Input", () =>
            {
                if (_inputMonitor != null) _inputMonitor.IsRemappingEnabled = false;
                if (_gestureHook != null) _gestureHook.IsEnabled = false;
                _cbRemapMaster.IsChecked = false;
                MessageBox.Show("All custom software remappings and gestures have been suspended. Standard Windows mouse input is active.", "Input Remapping Suspended", MessageBoxButton.OK, MessageBoxImage.Information);
            }, 340, 36));
            sStack.Children.Add(btnRow);

            safetyCard.Child = sStack;
            mainStack.Children.Add(safetyCard);

            // 2. Wireless Connectivity Guide
            var connCard = UiHelper.CreateCard(14, new Thickness(24));
            var cStack = new StackPanel();

            cStack.Children.Add(new TextBlock
            {
                Text = "WIRELESS MODES & PAIRING GUIDE",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var cText = new TextBlock
            {
                Text = "The SpinBot Clutch 500 supports 3 wireless operation modes:\n\n" +
                       "1. Bluetooth Low Energy (Active Mode):\n" +
                       "   • Name in Windows: ClutchGT500 (MAC: 13:05:AA:00:03:B0)\n" +
                       "   • Supports multi-device pairing (BT1 and BT2 modes).\n" +
                       "   • Battery consumption is minimal and power status is reported via Bluetooth GATT.\n\n" +
                       "2. 2.4 GHz USB Nano Dongle:\n" +
                       "   • Plug the USB receiver into any open USB-A port.\n" +
                       "   • Delivers 1000Hz gaming polling rate with ultra-low latency wireless response.\n" +
                       "   • Switch bottom selector to 2.4G mode for competitive gaming.\n\n" +
                       "3. USB-C Wired Mode / Fast Charging:\n" +
                       "   • Connect the bundled lightweight paracord USB-C cable to recharge while in use.",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                LineHeight = 18,
                TextWrapping = TextWrapping.Wrap
            };
            cStack.Children.Add(cText);

            connCard.Child = cStack;
            mainStack.Children.Add(connCard);

            // 3. Battery Management & Longevity
            var battCard = UiHelper.CreateCard(14, new Thickness(24));
            var bStack = new StackPanel();

            bStack.Children.Add(new TextBlock
            {
                Text = "BATTERY CARE & OPTIMIZATION",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var bText = new TextBlock
            {
                Text = "• Capacity: 500mAh high-density rechargeable lithium polymer cell.\n" +
                       "• Battery Life in ECO Mode: Up to ~42 hours of continuous usage (LEDs disabled).\n" +
                       "• Battery Life in RGB Mode: ~18-24 hours depending on lighting brightness.\n" +
                       "• Smart Sleep: The mouse automatically enters deep sleep after 5 minutes of inactivity. Click any button to wake instantly.",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                LineHeight = 18,
                TextWrapping = TextWrapping.Wrap
            };
            bStack.Children.Add(bText);

            battCard.Child = bStack;
            mainStack.Children.Add(battCard);

            scroll.Content = mainStack;
            this.Content = scroll;
        }

        private void SyncProfileControls(Profile p)
        {
            if (p == null) return;
            if (_cbSmartGestures != null) _cbSmartGestures.IsChecked = p.EnableSmartGestures;
            if (_cbFloatingHud != null) _cbFloatingHud.IsChecked = p.EnableFloatingHud;
            if (_sliderLongPress != null) _sliderLongPress.Value = p.LongPressDelayMs;
            if (_tbLongPressVal != null) _tbLongPressVal.Text = p.LongPressDelayMs + " ms";
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    return key != null && key.GetValue("SpinBotControlCenter") != null;
                }
            }
            catch { return false; }
        }

        private void SetStartupEnabled(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                            if (string.IsNullOrEmpty(exePath))
                            {
                                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                                string candidate = Path.Combine(baseDir, "SpinBotControlCenter.exe");
                                if (!File.Exists(candidate))
                                {
                                    candidate = Path.Combine(baseDir, "bin", "SpinBotControlCenter.exe");
                                }
                                exePath = candidate;
                            }
                            if (!string.IsNullOrEmpty(exePath))
                            {
                                key.SetValue("SpinBotControlCenter", "\"" + exePath + "\" --tray");
                            }
                        }
                        else
                        {
                            key.DeleteValue("SpinBotControlCenter", false);
                        }
                    }
                }
            }
            catch { }
        }

        private void CreateShortcutsFromApp()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(exePath) || !exePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string candidate = Path.Combine(baseDir, "SpinBotControlCenter.exe");
                    if (!File.Exists(candidate)) candidate = Path.Combine(baseDir, "bin", "SpinBotControlCenter.exe");
                    exePath = candidate;
                }
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                {
                    MessageBox.Show("Standalone SpinBotControlCenter.exe was not found next to the app.", "Shortcut Creation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SpinBot Control Center.lnk");
                string startMenuDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                string startMenuLnk = Path.Combine(startMenuDir, "SpinBot Control Center.lnk");

                CreateWindowsShortcut(desktopLnk, exePath, "SpinBot Control Center — Clutch 500 Wireless");
                CreateWindowsShortcut(startMenuLnk, exePath, "SpinBot Control Center — Clutch 500 Wireless");

                MessageBox.Show("Desktop and Start Menu shortcuts created cleanly!\n\nTarget: " + exePath, "SpinBot Control Center", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not create shortcut: " + ex.Message, "SpinBot Control Center", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void CreateWindowsShortcut(string shortcutPath, string targetExePath, string description)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) throw new InvalidOperationException("WScript.Shell COM service is unavailable.");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { targetExePath });
            scType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(targetExePath) });
            scType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { targetExePath + ",0" });
            scType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { description });
            scType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);
        }
    }
}
