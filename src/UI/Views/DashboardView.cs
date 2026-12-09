using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using SpinBotControlCenter.Hardware;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;

namespace SpinBotControlCenter.UI.Views
{
    public class DashboardView : UserControl
    {
        private readonly ProfileManager _profileManager;
        private readonly HardwareDetector _detector;
        private readonly Action<string> _navCallback;

        private Border _connectionAlertCard;
        private TextBlock _tbAlertTitle;
        private TextBlock _tbAlertDesc;
        private Button _btnAlertAction;
        private Button _btnAlertScan;
        private DispatcherTimer _bannerHideTimer;
        private bool _showingConnectedBanner = false;

        private TextBlock _devTitle;
        private Border _connBadge;
        private Border _btBadge;
        private TextBlock _tbDeviceStatus;
        private TextBlock _tbConnSub;
        private TextBlock _tbBattery;
        private TextBlock _tbBatterySub;
        private TextBlock _tbDpi;
        private TextBlock _tbProfile;
        private TextBlock _tbLastInput;
        private TextBlock _tbClickCounter;
        private Border _monitorCard;
        private SolidColorBrush _monitorRippleBrush;
        private UniformGrid _profilesGrid;
        private TextBlock _tbRingPercent;
        private Path _batteryRingArc;
        private TextBlock _artIcon;
        private TextBlock _artSub;
        private int _totalClicks = 0;

        public DashboardView(ProfileManager profileManager, HardwareDetector detector, Action<string> navCallback)
        {
            _profileManager = profileManager;
            _detector = detector;
            _navCallback = navCallback;

            _bannerHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            _bannerHideTimer.Tick += (s, e) =>
            {
                _bannerHideTimer.Stop();
                _showingConnectedBanner = false;
                UpdateState(_detector.CurrentState);
            };

            BuildUI();

            _detector.OnDeviceStateUpdated += state =>
            {
                Dispatcher.BeginInvoke((Action)(() => UpdateState(state)));
            };

            _profileManager.OnActiveProfileChanged += p =>
            {
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (_tbProfile != null && p != null) _tbProfile.Text = p.Name;
                    if (_tbDpi != null && p != null) _tbDpi.Text = p.HardwareDpiPreset + " DPI";
                    RefreshProfileCards();
                }));
            };

            UpdateState(_detector.CurrentState);
        }

        private void BuildUI()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainStack = new StackPanel { Margin = new Thickness(32, 28, 32, 32) };

            // Title Header
            mainStack.Children.Add(UiHelper.CreateTitle("Device Dashboard"));
            mainStack.Children.Add(UiHelper.CreateSubtitle("Real-time hardware & Bluetooth status, active profiles, and quick device controls"));

            // 0. Live Bluetooth / Mouse Connection Action Card (visible when BT is OFF, mouse not found, or freshly connected)
            _connectionAlertCard = new Border
            {
                Background = ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x1E, 0x1A, 0x0E), true),
                BorderBrush = ThemeColors.AccentAmberBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18, 14, 18, 14),
                Margin = new Thickness(0, 0, 0, 16),
                Visibility = Visibility.Collapsed
            };
            var alertGrid = new Grid();
            alertGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            alertGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var alertTextStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _tbAlertTitle = new TextBlock
            {
                Text = "SpinBot Mouse Not Detected",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentAmberBrush,
                Margin = new Thickness(0, 0, 0, 3)
            };
            alertTextStack.Children.Add(_tbAlertTitle);

            _tbAlertDesc = new TextBlock
            {
                Text = "Turn on Bluetooth or connect your wireless receiver. Software gestures also work with any active mouse.",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                TextWrapping = TextWrapping.Wrap
            };
            alertTextStack.Children.Add(_tbAlertDesc);
            alertGrid.Children.Add(alertTextStack);

            var alertBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            _btnAlertAction = UiHelper.CreatePrimaryButton("Connect Mouse", OnConnectActionClicked, 155, 34);
            alertBtns.Children.Add(_btnAlertAction);
            alertBtns.Children.Add(new Border { Width = 8 });
            _btnAlertScan = UiHelper.CreateSecondaryButton("Re-Scan", () => _detector.BoostScanForPairing(20), 90, 34);
            alertBtns.Children.Add(_btnAlertScan);
            Grid.SetColumn(alertBtns, 1);
            alertGrid.Children.Add(alertBtns);

            _connectionAlertCard.Child = alertGrid;
            mainStack.Children.Add(_connectionAlertCard);

            // 1. Hero Device Card
            var heroCard = UiHelper.CreateCard(12, new Thickness(24));
            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(184) });

            var infoStack = new StackPanel();

            // Device Name + Connection & Bluetooth Badges
            var titleRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            _devTitle = new TextBlock
            {
                Text = "SpinBot Clutch 500 Wireless",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 14, 4),
                VerticalAlignment = VerticalAlignment.Center
            };
            titleRow.Children.Add(_devTitle);

            _connBadge = UiHelper.CreateBadge("Checking...", ThemeColors.AccentGreenBrush, ThemeColors.BadgeInverseTextBrush);
            _connBadge.Margin = new Thickness(0, 0, 8, 4);
            titleRow.Children.Add(_connBadge);

            _btBadge = UiHelper.CreateBadge("Bluetooth: Checking", ThemeColors.CardBrush, ThemeColors.TextSecondaryBrush);
            _btBadge.Margin = new Thickness(0, 0, 0, 4);
            titleRow.Children.Add(_btBadge);
            infoStack.Children.Add(titleRow);

            var devDesc = new TextBlock
            {
                Text = "Ergonomic Wireless Gaming Mouse (Tri-Mode: Bluetooth LE / 2.4GHz / Type-C • Universal Mode Compatible)",
                FontSize = 13,
                Foreground = ThemeColors.TextSecondaryBrush,
                Margin = new Thickness(0, 0, 0, 20)
            };
            infoStack.Children.Add(devDesc);

            // Metrics Bar
            var metricsGrid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };

            metricsGrid.Children.Add(CreateMetricItem("Connection", "Checking...", "Live PnP Probe", out _tbDeviceStatus, out _tbConnSub));
            metricsGrid.Children.Add(CreateMetricItem("Power / Status", "Checking...", "GATT / Hardware Link", out _tbBattery, out _tbBatterySub));

            int initDpi = _profileManager.ActiveProfile != null ? _profileManager.ActiveProfile.HardwareDpiPreset : 1600;
            TextBlock dpiSubUnused;
            metricsGrid.Children.Add(CreateMetricItem("Sensor DPI Preset", initDpi + " DPI", "6 Hardware Stages (800-4800)", out _tbDpi, out dpiSubUnused));

            TextBlock profSubUnused;
            metricsGrid.Children.Add(CreateMetricItem("Active Profile", _profileManager.ActiveProfile != null ? _profileManager.ActiveProfile.Name : "Daily Productivity", "Auto-switching active", out _tbProfile, out profSubUnused));

            infoStack.Children.Add(metricsGrid);

            // Quick Actions Buttons Row
            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            btnRow.Children.Add(UiHelper.CreatePrimaryButton("Customize Buttons", () => _navCallback("buttons"), 150));
            btnRow.Children.Add(new Border { Width = 12 });
            btnRow.Children.Add(UiHelper.CreateSecondaryButton("DPI Settings", () => _navCallback("dpi"), 130));
            btnRow.Children.Add(new Border { Width = 12 });
            btnRow.Children.Add(UiHelper.CreateSecondaryButton("Hardware Report", () => _navCallback("diagnostics"), 140));
            infoStack.Children.Add(btnRow);

            heroGrid.Children.Add(infoStack);

            // Right side dark glass hardware card with circular Status/Battery Ring Gauge
            var rightArt = new Border
            {
                Background = ThemeColors.SubtlePanelGlassBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(20, 0, 0, 0),
                Padding = new Thickness(16)
            };
            var artStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };

            // Vector Ring Gauge (76x76)
            var ringHost = new Grid { Width = 76, Height = 76, Margin = new Thickness(0, 0, 0, 10), HorizontalAlignment = HorizontalAlignment.Center };
            ringHost.Children.Add(new Ellipse
            {
                Width = 76,
                Height = 76,
                Stroke = new SolidColorBrush(Color.FromArgb(0x2A, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = 6
            });
            _batteryRingArc = new Path
            {
                Stroke = ThemeColors.PrimaryGlassButtonBrush,
                StrokeThickness = 6,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = BuildRingArcGeometry(38, 38, 35, 100)
            };
            ringHost.Children.Add(_batteryRingArc);

            _tbRingPercent = new TextBlock
            {
                Text = "SCAN",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            ringHost.Children.Add(_tbRingPercent);
            artStack.Children.Add(ringHost);

            _artIcon = new TextBlock
            {
                Text = "ClutchGT500",
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = ThemeColors.AccentCyanBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            _artSub = new TextBlock
            {
                Text = "VID 0x1235 • PID 0xAA22\n68g • 4800 DPI Sensor",
                FontSize = 10,
                Foreground = ThemeColors.TextMutedBrush,
                TextAlignment = TextAlignment.Center,
                LineHeight = 15,
                Margin = new Thickness(0, 4, 0, 0)
            };
            artStack.Children.Add(_artIcon);
            artStack.Children.Add(_artSub);
            rightArt.Child = artStack;
            Grid.SetColumn(rightArt, 1);
            heroGrid.Children.Add(rightArt);

            heroCard.Child = heroGrid;
            mainStack.Children.Add(heroCard);

            // 2. Profile Quick Switcher Row
            mainStack.Children.Add(UiHelper.CreateTitle("Active Profiles", 18));
            mainStack.Children.Add(UiHelper.CreateSubtitle("Switch configurations or assign programs to trigger automatic switching", 12));

            _profilesGrid = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, 0, 24) };
            RefreshProfileCards();
            mainStack.Children.Add(_profilesGrid);

            // 3. Hardware Responsiveness & Input Monitor Card
            mainStack.Children.Add(UiHelper.CreateTitle("Real-Time Input Monitor & Safety", 18));
            _monitorCard = UiHelper.CreateCard(10, new Thickness(20));
            _monitorRippleBrush = new SolidColorBrush(Color.FromArgb(0x38, 0x83, 0x9D, 0x73));
            _monitorCard.BorderBrush = _monitorRippleBrush;
            var monitorStack = new StackPanel();

            var monRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            _tbLastInput = new TextBlock
            {
                Text = "Last Button Detected: None (Click any mouse button to test)",
                FontSize = 13,
                Foreground = ThemeColors.AccentCyanBrush,
                FontWeight = FontWeights.SemiBold
            };
            monRow.Children.Add(_tbLastInput);
            monitorStack.Children.Add(monRow);

            var statRow = new StackPanel { Orientation = Orientation.Horizontal };
            _tbClickCounter = new TextBlock
            {
                Text = "Total Live Clicks Registered: 0",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                Margin = new Thickness(0, 0, 24, 0)
            };
            statRow.Children.Add(_tbClickCounter);

            var safetyNotice = new TextBlock
            {
                Text = "Remapping Protocol: Low-Level Hook & Non-blocking Raw Input (Zero Lag)",
                FontSize = 12,
                Foreground = ThemeColors.AccentGreenBrush
            };
            statRow.Children.Add(safetyNotice);
            monitorStack.Children.Add(statRow);

            // Quick Smart Gesture Reference Pills
            var gestureRow = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
            gestureRow.Children.Add(CreateGestureChip("🔊 Back + Scroll", "Volume"));
            gestureRow.Children.Add(CreateGestureChip("☀ Forward + Scroll", "Brightness"));
            gestureRow.Children.Add(CreateGestureChip("🔇 Back + Forward", "Mute"));
            gestureRow.Children.Add(CreateGestureChip("✂ Back + Right", "Screen Snip"));
            monitorStack.Children.Add(gestureRow);

            _monitorCard.Child = monitorStack;
            mainStack.Children.Add(_monitorCard);

            scroll.Content = mainStack;
            this.Content = scroll;
        }

        private void OnConnectActionClicked()
        {
            try
            {
                Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
            }
            catch
            {
                try
                {
                    Process.Start(new ProcessStartInfo("control.exe", "bthprops.cpl") { UseShellExecute = true });
                }
                catch { }
            }

            if (_tbAlertDesc != null)
            {
                _tbAlertDesc.Text = "Opened Windows Bluetooth Settings. Toggle Bluetooth ON / connect 'ClutchGT500' — live auto-detect active...";
            }
            _detector.BoostScanForPairing(45);
        }

        public void ShowConnectedBanner(DeviceState state)
        {
            if (_connectionAlertCard == null) return;
            _showingConnectedBanner = true;
            _connectionAlertCard.Background = ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x12, 0x45, 0x23), true);
            _connectionAlertCard.BorderBrush = ThemeColors.AccentCyanBrush;
            _tbAlertTitle.Text = "✓ SpinBot Mouse Connected!";
            _tbAlertTitle.Foreground = ThemeColors.AccentCyanBrush;
            _tbAlertDesc.Text = string.Format("Detected via {0} ({1}). All buttons, Hold+Scroll gestures, and profiles are active.",
                state.ConnectionMode == ConnectionMode.BluetoothLE ? "Bluetooth LE" : "2.4GHz / Wired USB",
                state.MacAddress);
            if (_btnAlertAction != null) _btnAlertAction.Visibility = Visibility.Collapsed;
            if (_btnAlertScan != null) _btnAlertScan.Visibility = Visibility.Collapsed;
            _connectionAlertCard.Visibility = Visibility.Visible;

            _bannerHideTimer.Stop();
            _bannerHideTimer.Start();
        }

        private Border CreateMetricItem(string label, string value, string subtext, out TextBlock valBlock, out TextBlock subBlock)
        {
            var card = new Border
            {
                Background = ThemeColors.SubtlePanelGlassBrush,
                BorderBrush = ThemeColors.InsetGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 10, 0)
            };

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = label.ToUpperInvariant(),
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 4)
            });

            valBlock = new TextBlock
            {
                Text = value,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 2)
            };
            stack.Children.Add(valBlock);

            subBlock = new TextBlock
            {
                Text = subtext,
                FontSize = 10,
                Foreground = ThemeColors.TextSecondaryBrush,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            stack.Children.Add(subBlock);

            card.Child = stack;
            return card;
        }

        private Border CreateProfileSwitcherCard(Profile profile)
        {
            bool isActive = (_profileManager.ActiveProfile != null && _profileManager.ActiveProfile.Id == profile.Id);

            var card = UiHelper.CreateInteractiveCard(10, new Thickness(14), () =>
            {
                _profileManager.SetActiveProfile(profile);
            });
            card.Margin = new Thickness(0, 0, 10, 0);

            if (isActive)
            {
                card.Background = ThemeColors.CreateGlassCardBrush(ThemeColors.HexToBrush(profile.AccentColorHex).Color, true);
                card.BorderBrush = ThemeColors.HexToBrush(profile.AccentColorHex);
            }

            var stack = new StackPanel();

            var bar = new Border
            {
                Height = 3,
                Width = 24,
                CornerRadius = new CornerRadius(1.5),
                Background = ThemeColors.HexToBrush(profile.AccentColorHex),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 8)
            };
            stack.Children.Add(bar);

            stack.Children.Add(new TextBlock
            {
                Text = profile.Name,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 4)
            });

            stack.Children.Add(new TextBlock
            {
                Text = string.Format("DPI: {0} | Speed: {1}", profile.HardwareDpiPreset, profile.WindowsPointerSpeed),
                FontSize = 11,
                Foreground = ThemeColors.TextMutedBrush
            });

            card.Child = stack;
            return card;
        }

        public void RecordInputEvent(PhysicalMouseButton btn)
        {
            _totalClicks++;
            Dispatcher.BeginInvoke((Action)(() =>
            {
                if (!this.IsVisible) return;
                if (_tbLastInput != null)
                {
                    _tbLastInput.Text = string.Format("Last Button Detected: {0} ({1:HH:mm:ss.fff})", btn, DateTime.Now);
                }
                if (_tbClickCounter != null)
                {
                    _tbClickCounter.Text = string.Format("Total Live Clicks Registered: {0}", _totalClicks);
                }
                if (_monitorRippleBrush != null)
                {
                    ColorAnimation flash = new ColorAnimation(
                        ThemeColors.AccentCyanColor,
                        ThemeColors.BorderColor,
                        TimeSpan.FromMilliseconds(260))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Timeline.SetDesiredFrameRate(flash, 90);
                    _monitorRippleBrush.BeginAnimation(SolidColorBrush.ColorProperty, flash);
                }
            }));
        }

        private void RefreshProfileCards()
        {
            if (_profilesGrid == null) return;
            _profilesGrid.Children.Clear();
            foreach (var p in _profileManager.Profiles)
            {
                _profilesGrid.Children.Add(CreateProfileSwitcherCard(p));
            }
        }

        private Border CreateGestureChip(string trigger, string action)
        {
            var chip = new Border
            {
                Background = ThemeColors.SubtlePanelGlassBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 0, 8, 6)
            };
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock
            {
                Text = trigger + "  →  ",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.TextSecondaryBrush
            });
            sp.Children.Add(new TextBlock
            {
                Text = action,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush
            });
            chip.Child = sp;
            return chip;
        }

        private Geometry BuildRingArcGeometry(double cx, double cy, double radius, int percent)
        {
            if (percent <= 0) return Geometry.Empty;
            double pct = Math.Max(2, Math.Min(99.5, percent));
            double angleRad = (pct / 100.0) * 2.0 * Math.PI;
            double startX = cx;
            double startY = cy - radius;
            double endX = cx + radius * Math.Sin(angleRad);
            double endY = cy - radius * Math.Cos(angleRad);
            bool isLarge = pct > 50.0;

            PathFigure fig = new PathFigure { StartPoint = new Point(startX, startY), IsClosed = false };
            fig.Segments.Add(new ArcSegment(new Point(endX, endY), new Size(radius, radius), 0, isLarge, SweepDirection.Clockwise, true));
            PathGeometry geom = new PathGeometry();
            geom.Figures.Add(fig);
            geom.Freeze();
            return geom;
        }

        public void UpdateState(DeviceState state)
        {
            if (state == null) return;

            if (_devTitle != null)
            {
                _devTitle.Text = !string.IsNullOrEmpty(state.DeviceName) ? state.DeviceName : "SpinBot Clutch 500 Wireless";
            }

            if (_tbDeviceStatus != null && _tbConnSub != null)
            {
                if (state.IsConnected)
                {
                    _tbDeviceStatus.Text = (state.ConnectionMode == ConnectionMode.BluetoothLE) ? "Bluetooth LE" : "2.4GHz / USB";
                    _tbConnSub.Text = (state.ConnectionMode == ConnectionMode.BluetoothLE) ? ("MAC: " + state.MacAddress) : (state.VendorIdHex + " • " + state.ProductIdHex);
                }
                else
                {
                    _tbDeviceStatus.Text = (state.IsBluetoothAdapterPresent && !state.IsBluetoothEnabled) ? "Bluetooth Off" : "Not Connected";
                    _tbConnSub.Text = state.ActiveMouseDeviceCount > 0 ? (state.ActiveMouseDeviceCount + " generic mouse active") : "No SpinBot hardware";
                }
            }

            if (_tbBattery != null && _tbBatterySub != null)
            {
                _tbBattery.Text = state.BatteryStatusText;
                if (state.IsConnected)
                {
                    _tbBatterySub.Text = (state.BatteryPercentage >= 0) ? "Live GATT Battery" : "500mAh Li-Po • Active";
                }
                else
                {
                    _tbBatterySub.Text = (state.ActiveMouseDeviceCount > 0) ? "Software hooks active" : "Waiting for mouse";
                }
            }

            if (_tbRingPercent != null && _batteryRingArc != null)
            {
                if (state.IsConnected)
                {
                    if (state.BatteryPercentage >= 0)
                    {
                        _tbRingPercent.Text = state.BatteryPercentage + "%";
                        _batteryRingArc.Data = BuildRingArcGeometry(38, 38, 35, state.BatteryPercentage);
                    }
                    else
                    {
                        _tbRingPercent.Text = "LIVE";
                        _batteryRingArc.Data = BuildRingArcGeometry(38, 38, 35, 100);
                    }
                }
                else if (state.ActiveMouseDeviceCount > 0)
                {
                    _tbRingPercent.Text = "HID";
                    _batteryRingArc.Data = BuildRingArcGeometry(38, 38, 35, 35);
                }
                else
                {
                    _tbRingPercent.Text = "OFF";
                    _batteryRingArc.Data = BuildRingArcGeometry(38, 38, 35, 0);
                }
            }

            if (_artSub != null)
            {
                _artSub.Text = string.Format("{0} • {1}\n68g • 4800 DPI Sensor", state.VendorIdHex, state.ProductIdHex);
            }

            if (_connBadge != null)
            {
                var badgeText = _connBadge.Child as TextBlock;
                if (state.IsConnected)
                {
                    _connBadge.Background = ThemeColors.AccentGreenBrush;
                    if (badgeText != null)
                    {
                        badgeText.Text = (state.ConnectionMode == ConnectionMode.BluetoothLE) ? "Connected (Bluetooth LE)" : "Connected (2.4GHz / USB)";
                    }
                }
                else if (state.ActiveMouseDeviceCount > 0)
                {
                    _connBadge.Background = ThemeColors.AccentIndigoBrush;
                    if (badgeText != null) badgeText.Text = "Universal Mode (Mouse Not Paired)";
                }
                else
                {
                    _connBadge.Background = ThemeColors.AccentAmberBrush;
                    if (badgeText != null) badgeText.Text = "Mouse Not Detected";
                }
            }

            if (_btBadge != null)
            {
                var btText = _btBadge.Child as TextBlock;
                if (!state.IsBluetoothAdapterPresent)
                {
                    _btBadge.Background = ThemeColors.CardBrush;
                    if (btText != null)
                    {
                        btText.Text = "BT Adapter: None (2.4GHz/USB)";
                        btText.Foreground = ThemeColors.TextSecondaryBrush;
                    }
                }
                else if (state.IsBluetoothEnabled)
                {
                    _btBadge.Background = ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x12, 0x45, 0x23), true);
                    if (btText != null)
                    {
                        btText.Text = "Bluetooth: ON";
                        btText.Foreground = ThemeColors.AccentCyanBrush;
                    }
                }
                else
                {
                    _btBadge.Background = ThemeColors.AccentAmberBrush;
                    if (btText != null)
                    {
                        btText.Text = "Bluetooth: OFF";
                        btText.Foreground = ThemeColors.BadgeInverseTextBrush;
                    }
                }
            }

            // Update contextual Bluetooth / Mouse Not Detected prompt banner
            if (!_showingConnectedBanner && _connectionAlertCard != null)
            {
                if (state.IsConnected)
                {
                    _connectionAlertCard.Visibility = Visibility.Collapsed;
                }
                else
                {
                    _connectionAlertCard.Background = ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x1C, 0x18, 0x0D), true);
                    _connectionAlertCard.BorderBrush = ThemeColors.AccentAmberBrush;
                    if (_btnAlertAction != null) _btnAlertAction.Visibility = Visibility.Visible;
                    if (_btnAlertScan != null) _btnAlertScan.Visibility = Visibility.Visible;

                    if (state.IsBluetoothAdapterPresent && !state.IsBluetoothEnabled)
                    {
                        _tbAlertTitle.Text = "Bluetooth Is Turned Off — SpinBot Mouse Not Detected";
                        _tbAlertTitle.Foreground = ThemeColors.AccentAmberBrush;
                        _tbAlertDesc.Text = "Turn on Windows Bluetooth to connect your Clutch 500 mouse (or plug in the 2.4GHz receiver). Software gestures remain active on any mouse.";
                        if (_btnAlertAction != null) _btnAlertAction.Content = "Turn On Bluetooth";
                    }
                    else
                    {
                        _tbAlertTitle.Text = "SpinBot Clutch 500 Mouse Not Detected";
                        _tbAlertTitle.Foreground = ThemeColors.AccentAmberBrush;
                        _tbAlertDesc.Text = state.ActiveMouseDeviceCount > 0
                            ? "Running in Universal Mouse Mode (remaps, Hold+Scroll & chords work). Click 'Connect Mouse' to pair/wake your SpinBot via Bluetooth."
                            : "Power on your SpinBot mouse or plug in the USB receiver, then click 'Connect Mouse' to pair via Bluetooth.";
                        if (_btnAlertAction != null) _btnAlertAction.Content = "Connect Mouse";
                    }
                    _connectionAlertCard.Visibility = Visibility.Visible;
                }
            }
        }
    }
}
