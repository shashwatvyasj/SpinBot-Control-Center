using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Shell;
using SpinBotControlCenter.Hardware;
using SpinBotControlCenter.Input;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;
using SpinBotControlCenter.UI.Views;

namespace SpinBotControlCenter.UI
{
    public class MainWindow : Window
    {
        private readonly HardwareDetector _detector;
        private readonly ProfileManager _profileManager;
        private readonly MacroEngine _macroEngine;
        private readonly RawInputMonitor _inputMonitor;
        private readonly MouseGestureHook _gestureHook;
        private readonly FloatingHudWindow _floatingHud;
        private readonly AppWatcher _appWatcher;
        private TrayManager _trayManager;

        private Grid _rootLayerGrid;
        private Border _tintLayer;
        private SolidColorBrush _tintBrush;
        private Canvas _auroraCanvas;
        private Ellipse _orbPrimary;
        private Ellipse _orbSecondary;
        private Ellipse _orbTertiary;

        private Grid _mainGrid;
        private ContentControl _viewContainer;
        private StackPanel _navStack;
        private Border _navActivePill;
        private Border _logoDot;
        private TextBlock _tbStatusDevice;
        private TextBlock _tbStatusBattery;
        private TextBlock _tbStatusProfile;
        private Button _btnTintPreset;
        private Button _btnBackdropMode;

        private GlassTintPreset _currentTintPreset = GlassTintPreset.ProfileSync;
        private GlassBackdropMode _currentBackdrop = GlassBackdropMode.Mica;

        private readonly Dictionary<string, UserControl> _views;
        private readonly Dictionary<string, Border> _navButtons;
        private readonly List<string> _navOrder;
        private string _currentViewKey = "dashboard";

        public MainWindow(
            HardwareDetector detector,
            ProfileManager profileManager,
            MacroEngine macroEngine,
            RawInputMonitor inputMonitor,
            MouseGestureHook gestureHook,
            FloatingHudWindow floatingHud,
            AppWatcher appWatcher)
        {
            _detector = detector;
            _profileManager = profileManager;
            _macroEngine = macroEngine;
            _inputMonitor = inputMonitor;
            _gestureHook = gestureHook;
            _floatingHud = floatingHud;
            _appWatcher = appWatcher;

            _views = new Dictionary<string, UserControl>();
            _navButtons = new Dictionary<string, Border>();
            _navOrder = new List<string>();

            InitializeWindow();
            BuildUI();

            _trayManager = new TrayManager(this, _profileManager, _inputMonitor, _gestureHook, _floatingHud);

            if (_inputMonitor != null)
            {
                _inputMonitor.ActiveProfile = _profileManager.ActiveProfile;
                _inputMonitor.MacroEngine = _macroEngine;

                _inputMonitor.OnMouseButtonEvent += (btn, isDown) =>
                {
                    if (!isDown || !this.IsVisible) return;
                    if (_currentViewKey == "dashboard" && _views.ContainsKey("dashboard"))
                    {
                        var dashView = _views["dashboard"] as DashboardView;
                        if (dashView != null) dashView.RecordInputEvent(btn);
                    }
                    else if (_currentViewKey == "buttons" && _views.ContainsKey("buttons"))
                    {
                        var btnView = _views["buttons"] as ButtonCustomizationView;
                        if (btnView != null) btnView.FlashButton(btn);
                    }
                };
            }

            _profileManager.OnActiveProfileChanged += p =>
            {
                if (_inputMonitor != null) _inputMonitor.ActiveProfile = p;
                if (_gestureHook != null) _gestureHook.ActiveProfile = p;
                if (_floatingHud != null && p != null) _floatingHud.IsHudEnabled = p.EnableFloatingHud;
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (_tbStatusProfile != null && p != null) _tbStatusProfile.Text = "Profile: " + p.Name;
                    ApplyGlassTintAnimation();
                }));
            };

            _detector.OnDeviceStateUpdated += state =>
            {
                Dispatcher.BeginInvoke((Action)(() => UpdateStatusBar(state)));
            };

            _detector.OnSpinBotConnected += state =>
            {
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    string modeLabel = (state.ConnectionMode == ConnectionMode.BluetoothLE) ? "Bluetooth LE" : "2.4GHz / Wired USB";
                    if (_floatingHud != null)
                    {
                        _floatingHud.ShowFeedback("🖱️", "SpinBot Mouse Connected", modeLabel + " Ready", null);
                    }
                    if (_trayManager != null)
                    {
                        _trayManager.ShowNotification("SpinBot Mouse Connected", state.DeviceName + " connected via " + modeLabel + ".");
                    }
                    if (_views.ContainsKey("dashboard"))
                    {
                        var dashView = _views["dashboard"] as DashboardView;
                        if (dashView != null) dashView.ShowConnectedBanner(state);
                    }
                }));
            };

            _appWatcher.OnProfileAutoSwitched += (proc, prof) =>
            {
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (_trayManager != null)
                    {
                        _trayManager.ShowNotification("SpinBot Profile Switched", string.Format("Switched to '{0}' for process {1}", prof.Name, proc));
                    }
                    if (_floatingHud != null && prof != null)
                    {
                        _floatingHud.ShowFeedback("📁", prof.Name, "Auto-Switched (" + proc + ")", null);
                    }
                }));
            };

            ApplyGlassTintAnimation();
            UpdateStatusBar(_detector.CurrentState);
            SwitchView("dashboard", false);
        }

        private void UpdateStatusBar(DeviceState state)
        {
            if (state == null) return;
            if (_tbStatusDevice != null)
            {
                if (state.IsConnected)
                {
                    _tbStatusDevice.Text = string.Format("{0} • Connected ({1})", state.DeviceName, state.ConnectionMode);
                    _tbStatusDevice.Foreground = ThemeColors.AccentGreenBrush;
                }
                else if (state.IsBluetoothAdapterPresent && !state.IsBluetoothEnabled)
                {
                    _tbStatusDevice.Text = "Bluetooth Turned Off • Mouse Not Detected";
                    _tbStatusDevice.Foreground = ThemeColors.AccentAmberBrush;
                }
                else if (state.ActiveMouseDeviceCount > 0)
                {
                    _tbStatusDevice.Text = "Universal Mode (No SpinBot Detected • Gestures Active)";
                    _tbStatusDevice.Foreground = ThemeColors.AccentCyanBrush;
                }
                else
                {
                    _tbStatusDevice.Text = "SpinBot Mouse Not Detected";
                    _tbStatusDevice.Foreground = ThemeColors.AccentAmberBrush;
                }
            }
            if (_tbStatusBattery != null)
            {
                _tbStatusBattery.Text = state.BatteryStatusText;
            }
        }

        private void InitializeWindow()
        {
            this.Title = "SpinBot Control Center";
            this.Width = 1220;
            this.Height = 770;
            this.MinWidth = 1020;
            this.MinHeight = 660;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.Background = Brushes.Transparent;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = false;

            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && System.IO.File.Exists(exePath))
                {
                    using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null)
                        {
                            this.Icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                                ico.Handle,
                                Int32Rect.Empty,
                                System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                        }
                    }
                }
            }
            catch { }

            WindowChrome chrome = new WindowChrome
            {
                GlassFrameThickness = new Thickness(-1),
                CaptionHeight = 0,
                ResizeBorderThickness = new Thickness(6),
                CornerRadius = new CornerRadius(14)
            };
            WindowChrome.SetWindowChrome(this, chrome);

            this.SourceInitialized += (s, e) =>
            {
                GlassHelper.EnableGlass(this, _currentBackdrop);
                GlassHelper.SetThemeChrome(this, true);
            };
        }

        private void BuildUI()
        {
            _rootLayerGrid = new Grid();

            // Layer 0: Deep AMOLED Forest Obsidian Glass Wash
            _tintBrush = new SolidColorBrush(Color.FromArgb(0x78, 0x05, 0x08, 0x05));
            _tintLayer = new Border
            {
                Background = _tintBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1)
            };
            _rootLayerGrid.Children.Add(_tintLayer);

            // Layer 1: Subtle Atmospheric Forest Aurora Orbs (0% idle GPU/CPU cost)
            _auroraCanvas = new Canvas
            {
                IsHitTestVisible = false,
                ClipToBounds = true,
                Opacity = 0.65
            };
            BuildAuroraOrbs();
            _rootLayerGrid.Children.Add(_auroraCanvas);

            // Layer 2: Main Application Chrome & Views
            _mainGrid = new Grid();
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });

            _mainGrid.Children.Add(CreateTitlebar());

            var bodyGrid = new Grid();
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetRow(bodyGrid, 1);

            bodyGrid.Children.Add(CreateSidebar());

            _viewContainer = new ContentControl
            {
                Background = Brushes.Transparent,
                ClipToBounds = true
            };
            Grid.SetColumn(_viewContainer, 1);
            bodyGrid.Children.Add(_viewContainer);

            _mainGrid.Children.Add(bodyGrid);
            _mainGrid.Children.Add(CreateStatusBar());

            _rootLayerGrid.Children.Add(_mainGrid);
            this.Content = _rootLayerGrid;

            // Lazy-load views on demand for minimal startup RAM & zero background UI bloat
            _views["dashboard"] = new DashboardView(_profileManager, _detector, SwitchView);

            _rootLayerGrid.RenderTransformOrigin = new Point(0.5, 0.5);
            _rootLayerGrid.RenderTransform = new ScaleTransform(1.0, 1.0);
            this.IsVisibleChanged += (s, e) =>
            {
                if (_auroraCanvas != null)
                {
                    _auroraCanvas.Visibility = this.IsVisible ? Visibility.Visible : Visibility.Collapsed;
                }
                if (this.IsVisible)
                {
                    PlayWindowBloom();
                }
            };
        }

        private UserControl GetOrCreateView(string key)
        {
            if (_views.ContainsKey(key)) return _views[key];

            UserControl view = null;
            switch (key)
            {
                case "dashboard": view = new DashboardView(_profileManager, _detector, SwitchView); break;
                case "buttons": view = new ButtonCustomizationView(_profileManager, _macroEngine, _floatingHud, SwitchView); break;
                case "dpi": view = new DpiSettingsView(_profileManager); break;
                case "rgb": view = new RgbLightingView(_profileManager); break;
                case "macros": view = new MacroEditorView(_macroEngine, SwitchView); break;
                case "profiles": view = new ProfilesView(_profileManager, _appWatcher); break;
                case "settings": view = new DeviceSettingsView(_profileManager, _inputMonitor, _gestureHook, _floatingHud); break;
                case "diagnostics": view = new DiagnosticsView(_detector); break;
                case "about": view = new AboutView(); break;
            }
            if (view != null) _views[key] = view;
            return view;
        }

        private void BuildAuroraOrbs()
        {
            _orbPrimary = CreateAuroraOrb(540, Color.FromArgb(0x3E, 0x20, 0x59, 0x2C));
            Canvas.SetLeft(_orbPrimary, 140);
            Canvas.SetTop(_orbPrimary, -130);
            _auroraCanvas.Children.Add(_orbPrimary);

            _orbSecondary = CreateAuroraOrb(480, Color.FromArgb(0x32, 0x12, 0x45, 0x23));
            Canvas.SetLeft(_orbSecondary, 680);
            Canvas.SetTop(_orbSecondary, 240);
            _auroraCanvas.Children.Add(_orbSecondary);

            _orbTertiary = CreateAuroraOrb(440, Color.FromArgb(0x2A, 0x49, 0x71, 0x4D));
            Canvas.SetLeft(_orbTertiary, 280);
            Canvas.SetTop(_orbTertiary, 430);
            _auroraCanvas.Children.Add(_orbTertiary);
        }

        private Ellipse CreateAuroraOrb(double size, Color centerColor)
        {
            return new Ellipse
            {
                Width = size,
                Height = size,
                Fill = BuildSoftOrbBrush(centerColor)
            };
        }

        private RadialGradientBrush BuildSoftOrbBrush(Color centerColor)
        {
            RadialGradientBrush rgb = new RadialGradientBrush();
            rgb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(centerColor.A * 0.72), centerColor.R, centerColor.G, centerColor.B), 0.0));
            rgb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(centerColor.A * 0.36), centerColor.R, centerColor.G, centerColor.B), 0.35));
            rgb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(centerColor.A * 0.10), centerColor.R, centerColor.G, centerColor.B), 0.68));
            rgb.GradientStops.Add(new GradientStop(Colors.Transparent, 1.0));
            rgb.Freeze();
            return rgb;
        }

        private void PlayWindowBloom()
        {
            if (_rootLayerGrid == null) return;
            ScaleTransform st = _rootLayerGrid.RenderTransform as ScaleTransform;
            if (st == null || st.IsFrozen)
            {
                st = new ScaleTransform(1.0, 1.0);
                _rootLayerGrid.RenderTransformOrigin = new Point(0.5, 0.5);
                _rootLayerGrid.RenderTransform = st;
            }

            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            ease.Freeze();

            DoubleAnimation scaleAnim = new DoubleAnimation(0.98, 1.0, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease };
            DoubleAnimation fadeAnim = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(170)) { EasingFunction = ease };

            st.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
            _rootLayerGrid.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
        }

        private void ApplyGlassTintAnimation()
        {
            Color profileAccent = ThemeColors.AccentCyanColor;
            if (_profileManager != null && _profileManager.ActiveProfile != null)
            {
                profileAccent = ThemeColors.HexToBrush(_profileManager.ActiveProfile.AccentColorHex).Color;
            }

            Color baseTint = ThemeColors.GetPresetTintColor(_currentTintPreset, profileAccent);
            Color targetWash = Color.FromArgb(0x58, baseTint.R, baseTint.G, baseTint.B);

            if (_tintBrush != null)
            {
                ColorAnimation washAnim = new ColorAnimation(targetWash, TimeSpan.FromMilliseconds(350))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                _tintBrush.BeginAnimation(SolidColorBrush.ColorProperty, washAnim);
            }

            Color orbColor = (_currentTintPreset == GlassTintPreset.ProfileSync)
                ? profileAccent
                : GetOrbAccentForPreset(_currentTintPreset);

            if (_orbPrimary != null)
            {
                _orbPrimary.Fill = BuildSoftOrbBrush(Color.FromArgb(0x42, orbColor.R, orbColor.G, orbColor.B));
            }
        }

        private Color GetOrbAccentForPreset(GlassTintPreset preset)
        {
            switch (preset)
            {
                case GlassTintPreset.AppleClear: return Color.FromRgb(0x11, 0x3A, 0x1B);
                case GlassTintPreset.GlacierCyan: return Color.FromRgb(0x20, 0x59, 0x2C);
                case GlassTintPreset.DeepIndigo: return Color.FromRgb(0x3A, 0x65, 0x3E);
                case GlassTintPreset.RoseQuartz: return Color.FromRgb(0x4F, 0x72, 0x4B);
                case GlassTintPreset.EmeraldAurora: return Color.FromRgb(0x5A, 0x7E, 0x5D);
                default: return Color.FromRgb(0x29, 0x60, 0x34);
            }
        }

        private Border CreateTitlebar()
        {
            var titlebar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xB4, 0x05, 0x09, 0x06)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x34, 0x83, 0x9D, 0x73)),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            titlebar.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                {
                    this.WindowState = (this.WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
                }
                else
                {
                    this.DragMove();
                }
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

            _logoDot = new Border
            {
                Width = 9,
                Height = 9,
                CornerRadius = new CornerRadius(4.5),
                Background = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 10, 0)
            };
            titleStack.Children.Add(_logoDot);

            var titleText = new TextBlock
            {
                Text = "SPINBOT CONTROL CENTER",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush
            };
            titleStack.Children.Add(titleText);

            var deviceSub = new TextBlock
            {
                Text = " • CLUTCH 500 EDITION",
                FontSize = 11,
                Foreground = ThemeColors.AccentCyanBrush,
                FontWeight = FontWeights.SemiBold
            };
            titleStack.Children.Add(deviceSub);
            grid.Children.Add(titleStack);

            var rightStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _btnTintPreset = CreateGlassPillButton("◈ " + ThemeColors.GetPresetDisplayName(_currentTintPreset), CycleTintPreset);
            _btnTintPreset.Margin = new Thickness(0, 0, 8, 0);
            rightStack.Children.Add(_btnTintPreset);

            _btnBackdropMode = CreateGlassPillButton("◐ Mica Clear", CycleBackdropMode);
            _btnBackdropMode.Margin = new Thickness(0, 0, 12, 0);
            rightStack.Children.Add(_btnBackdropMode);

            var btnMin = CreateTitlebarButton("—", () => this.WindowState = WindowState.Minimized);
            var btnMax = CreateTitlebarButton("□", () => this.WindowState = (this.WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized);
            var btnClose = CreateTitlebarButton("✕", () => this.Hide(), true);

            rightStack.Children.Add(btnMin);
            rightStack.Children.Add(btnMax);
            rightStack.Children.Add(btnClose);
            Grid.SetColumn(rightStack, 2);
            grid.Children.Add(rightStack);

            titlebar.Child = grid;
            return titlebar;
        }

        private Button CreateGlassPillButton(string text, Action onClick)
        {
            var btn = new Button
            {
                Content = text,
                Height = 26,
                Padding = new Thickness(11, 0, 11, 0),
                Background = ThemeColors.DefaultGlassCardBrush,
                Foreground = ThemeColors.TextPrimaryBrush,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory b = new FrameworkElementFactory(typeof(Border));
            b.SetValue(Border.CornerRadiusProperty, new CornerRadius(13));
            b.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            b.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            b.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory p = new FrameworkElementFactory(typeof(ContentPresenter));
            p.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            p.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            b.AppendChild(p);
            tpl.VisualTree = b;
            btn.Template = tpl;

            btn.MouseEnter += (s, e) => UiHelper.AnimateScale(btn, 1.03, 130);
            btn.MouseLeave += (s, e) => UiHelper.AnimateScale(btn, 1.0, 130);
            btn.Click += (s, e) => { if (onClick != null) onClick(); };
            return btn;
        }

        private void CycleTintPreset()
        {
            int next = ((int)_currentTintPreset + 1) % 6;
            _currentTintPreset = (GlassTintPreset)next;
            if (_btnTintPreset != null)
            {
                _btnTintPreset.Content = "◈ " + ThemeColors.GetPresetDisplayName(_currentTintPreset);
            }
            ApplyGlassTintAnimation();
        }

        private void CycleBackdropMode()
        {
            if (_currentBackdrop == GlassBackdropMode.Mica)
            {
                _currentBackdrop = GlassBackdropMode.MicaAlt;
                _btnBackdropMode.Content = "✦ Mica Alt";
            }
            else if (_currentBackdrop == GlassBackdropMode.MicaAlt)
            {
                _currentBackdrop = GlassBackdropMode.Acrylic;
                _btnBackdropMode.Content = "❄ Frosted Glass";
            }
            else
            {
                _currentBackdrop = GlassBackdropMode.Mica;
                _btnBackdropMode.Content = "◐ Mica Clear";
            }
            GlassHelper.SetBackdropMode(this, _currentBackdrop);
        }

        private Button CreateTitlebarButton(string text, Action onClick, bool isClose = false)
        {
            var btn = new Button
            {
                Content = text,
                Width = 46,
                Height = 46,
                Background = Brushes.Transparent,
                Foreground = ThemeColors.TextSecondaryBrush,
                FontSize = 13,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };

            btn.MouseEnter += (s, e) =>
            {
                btn.Background = isClose ? ThemeColors.AccentRedBrush : ThemeColors.CardHoverBrush;
                btn.Foreground = isClose ? Brushes.White : ThemeColors.TextPrimaryBrush;
            };

            btn.MouseLeave += (s, e) =>
            {
                btn.Background = Brushes.Transparent;
                btn.Foreground = ThemeColors.TextSecondaryBrush;
            };

            btn.Click += (s, e) => onClick();
            return btn;
        }

        private Border CreateSidebar()
        {
            var sidebar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xB0, 0x06, 0x0A, 0x07)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0x83, 0x9D, 0x73)),
                BorderThickness = new Thickness(0, 0, 1, 0)
            };

            var navHost = new Grid { Margin = new Thickness(12, 16, 12, 16) };

            _navActivePill = new Border
            {
                Height = 38,
                VerticalAlignment = VerticalAlignment.Top,
                CornerRadius = new CornerRadius(10),
                Background = ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x12, 0x45, 0x23), true),
                BorderBrush = ThemeColors.HoverCyanBorderBrush,
                BorderThickness = new Thickness(1),
                IsHitTestVisible = false,
                RenderTransform = new TranslateTransform(0, 0)
            };
            navHost.Children.Add(_navActivePill);

            _navStack = new StackPanel();

            AddNavItem("dashboard", "Dashboard");
            AddNavItem("buttons", "Button Customization");
            AddNavItem("dpi", "DPI Settings");
            AddNavItem("rgb", "RGB Lighting");
            AddNavItem("macros", "Macro Editor");
            AddNavItem("profiles", "Profiles");
            AddNavItem("settings", "Device Settings");
            AddNavItem("diagnostics", "Diagnostics");
            AddNavItem("about", "About");

            navHost.Children.Add(_navStack);
            sidebar.Child = navHost;
            return sidebar;
        }

        private void AddNavItem(string key, string label)
        {
            var itemBorder = new Border
            {
                Height = 38,
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 0, 14, 0),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand,
                RenderTransform = new TranslateTransform(0, 0)
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var indicator = new Border
            {
                Width = 3,
                Height = 14,
                CornerRadius = new CornerRadius(1.5),
                Background = Brushes.Transparent,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var text = new TextBlock
            {
                Text = label,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.TextSecondaryBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Children.Add(indicator);
            row.Children.Add(text);
            itemBorder.Child = row;

            itemBorder.MouseEnter += (s, e) =>
            {
                if (_currentViewKey != key)
                {
                    itemBorder.Background = ThemeColors.DefaultGlassCardBrush;
                    itemBorder.BorderBrush = ThemeColors.DefaultGlassBorderBrush;
                    text.Foreground = ThemeColors.TextPrimaryBrush;
                    AnimateNavSlide(itemBorder, 4);
                }
            };

            itemBorder.MouseLeave += (s, e) =>
            {
                if (_currentViewKey != key)
                {
                    itemBorder.Background = Brushes.Transparent;
                    itemBorder.BorderBrush = Brushes.Transparent;
                    text.Foreground = ThemeColors.TextSecondaryBrush;
                    AnimateNavSlide(itemBorder, 0);
                }
            };

            itemBorder.MouseLeftButtonDown += (s, e) => SwitchView(key);

            _navButtons[key] = itemBorder;
            _navOrder.Add(key);
            _navStack.Children.Add(itemBorder);
        }

        private void AnimateNavSlide(Border item, double targetX)
        {
            TranslateTransform tt = item.RenderTransform as TranslateTransform;
            if (tt == null || tt.IsFrozen)
            {
                tt = new TranslateTransform(0, 0);
                item.RenderTransform = tt;
            }
            DoubleAnimation anim = new DoubleAnimation(targetX, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            tt.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        public void SwitchView(string key)
        {
            SwitchView(key, true);
        }

        public void SwitchView(string key, bool animateContent)
        {
            UserControl targetView = GetOrCreateView(key);
            if (targetView == null) return;
            _currentViewKey = key;

            foreach (var kvp in _navButtons)
            {
                bool isSel = (kvp.Key == key);
                kvp.Value.Background = Brushes.Transparent;
                kvp.Value.BorderBrush = Brushes.Transparent;

                var row = kvp.Value.Child as StackPanel;
                if (row != null && row.Children.Count >= 2)
                {
                    var indicator = row.Children[0] as Border;
                    var text = row.Children[1] as TextBlock;
                    if (indicator != null) indicator.Background = isSel ? ThemeColors.AccentCyanBrush : Brushes.Transparent;
                    if (text != null)
                    {
                        text.Foreground = isSel ? ThemeColors.AccentCyanBrush : ThemeColors.TextSecondaryBrush;
                        text.FontWeight = isSel ? FontWeights.Bold : FontWeights.SemiBold;
                    }
                }
                AnimateNavSlide(kvp.Value, isSel ? 4 : 0);
            }

            if (_navActivePill != null)
            {
                int idx = _navOrder.IndexOf(key);
                if (idx >= 0)
                {
                    double targetY = idx * 44.0;
                    TranslateTransform pillTt = _navActivePill.RenderTransform as TranslateTransform;
                    if (pillTt != null && !pillTt.IsFrozen)
                    {
                        BackEase spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.18 };
                        spring.Freeze();
                        DoubleAnimation glide = new DoubleAnimation(targetY, TimeSpan.FromMilliseconds(180))
                        {
                            EasingFunction = spring
                        };
                        pillTt.BeginAnimation(TranslateTransform.YProperty, glide);
                    }
                }
            }

            if (_viewContainer.Content != targetView)
            {
                _viewContainer.Content = targetView;
            }
            if (animateContent)
            {
                UiHelper.AnimateFadeSlideIn(targetView, 12, 170);
            }
        }

        private Border CreateStatusBar()
        {
            var bar = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xB4, 0x05, 0x09, 0x06)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0x83, 0x9D, 0x73)),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(18, 0, 18, 0)
            };
            Grid.SetRow(bar, 2);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _tbStatusDevice = new TextBlock
            {
                Text = "SpinBot Clutch 500 • Bluetooth LE (Connected)",
                FontSize = 11,
                Foreground = ThemeColors.AccentGreenBrush,
                VerticalAlignment = VerticalAlignment.Center
            };
            grid.Children.Add(_tbStatusDevice);

            _tbStatusBattery = new TextBlock
            {
                Text = "Battery: 90% (Optimal)",
                FontSize = 11,
                Foreground = ThemeColors.TextMutedBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(24, 0, 24, 0)
            };
            Grid.SetColumn(_tbStatusBattery, 1);
            grid.Children.Add(_tbStatusBattery);

            _tbStatusProfile = new TextBlock
            {
                Text = "Profile: " + (_profileManager.ActiveProfile != null ? _profileManager.ActiveProfile.Name : "Daily Productivity"),
                FontSize = 11,
                Foreground = ThemeColors.AccentCyanBrush,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_tbStatusProfile, 2);
            grid.Children.Add(_tbStatusProfile);

            bar.Child = grid;
            return bar;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
            if (_trayManager != null)
            {
                _trayManager.ShowNotification("SpinBot Control Center", "Minimized to tray. Click or double click icon to reopen.");
            }
        }
    }
}
