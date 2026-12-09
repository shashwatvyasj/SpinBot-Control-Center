using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;

namespace SpinBotControlCenter.UI.Views
{
    public class RgbLightingView : UserControl
    {
        private readonly ProfileManager _profileManager;
        private DispatcherTimer _animTimer;
        private double _animPhase = 0.0;

        // UI Controls
        private Canvas _previewCanvas;
        private Path _mouseBorderGlow;
        private Path _mouseHoneycombGlow;
        private TextBlock _tbModeTitle;
        private TextBlock _tbModeDesc;
        private Slider _sliderSpeed;
        private TextBlock _tbSpeedVal;
        private Slider _sliderBrightness;
        private TextBlock _tbBrightnessVal;
        private TextBox _tbHexInput;
        private Border _primaryColorPreview;
        private Border _secondaryColorPreview;
        private StackPanel _modeButtonsStack;
        private StackPanel _secondaryColorSection;
        private readonly SolidColorBrush _liveGlowBrush = new SolidColorBrush(Color.FromRgb(0x00, 0xE5, 0xFF));

        // Active State
        private RgbLightingEffect _currentEffect = RgbLightingEffect.RainbowWave;
        private Color _primaryColor = Color.FromRgb(0x00, 0xE5, 0xFF);
        private Color _secondaryColor = Color.FromRgb(0xEC, 0x48, 0x99);
        private int _speed = 5;
        private int _brightness = 85;

        public RgbLightingView(ProfileManager profileManager)
        {
            _profileManager = profileManager;

            BuildUI();
            StartAnimationLoop();

            _profileManager.OnActiveProfileChanged += p =>
            {
                Dispatcher.Invoke((Action)(() => LoadProfileSettings(p)));
            };

            if (_profileManager.ActiveProfile != null)
            {
                LoadProfileSettings(_profileManager.ActiveProfile);
            }
        }

        private void BuildUI()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainStack = new StackPanel { Margin = new Thickness(32, 24, 32, 28) };

            mainStack.Children.Add(UiHelper.CreateTitle("RGB Lighting Studio"));
            mainStack.Children.Add(UiHelper.CreateSubtitle("Full lighting customization: automatic spectrum cycling, breathing gradients, solid colors, speed, and brightness controls"));

            // 1. Two-Column Hero: Live Animated Mouse Visualizer (Left) + Mode Controls (Right)
            var heroGrid = new Grid { Margin = new Thickness(0, 0, 0, 20) };
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(380) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Live Animated Mouse Preview Card
            var previewCard = UiHelper.CreateCard(12, new Thickness(16));
            previewCard.Height = 360;
            var prevStack = new StackPanel();

            var prevHeader = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            prevHeader.Children.Add(new TextBlock
            {
                Text = "LIVE LIGHTING SIMULATOR",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush
            });
            prevStack.Children.Add(prevHeader);

            _previewCanvas = new Canvas { Width = 340, Height = 280, Background = Brushes.Transparent };
            RenderMousePreviewCanvas(_previewCanvas);
            prevStack.Children.Add(_previewCanvas);

            previewCard.Child = prevStack;
            heroGrid.Children.Add(previewCard);

            // Right: Modes & Dynamics Card
            var controlsCard = UiHelper.CreateCard(12, new Thickness(22));
            controlsCard.Margin = new Thickness(18, 0, 0, 0);
            var controlsStack = new StackPanel();

            _tbModeTitle = new TextBlock
            {
                Text = "Lighting Effect: Rainbow Wave",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 4)
            };
            controlsStack.Children.Add(_tbModeTitle);

            _tbModeDesc = new TextBlock
            {
                Text = "Automatic continuous spectrum color shift matching the Clutch 500's internal hardware rhythm",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                Margin = new Thickness(0, 0, 0, 16)
            };
            controlsStack.Children.Add(_tbModeDesc);

            // Mode Selector Buttons
            controlsStack.Children.Add(new TextBlock
            {
                Text = "SELECT LIGHTING MODE:",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            _modeButtonsStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            var wrapModes = new WrapPanel();
            wrapModes.Children.Add(CreateModeButton(RgbLightingEffect.RainbowWave, "Rainbow Wave"));
            wrapModes.Children.Add(CreateModeButton(RgbLightingEffect.Breathing, "Breathing"));
            wrapModes.Children.Add(CreateModeButton(RgbLightingEffect.StaticColor, "Solid Color"));
            wrapModes.Children.Add(CreateModeButton(RgbLightingEffect.GradientFlow, "Gradient Flow"));
            wrapModes.Children.Add(CreateModeButton(RgbLightingEffect.ColorPulse, "Pulse / Strobe"));
            wrapModes.Children.Add(CreateModeButton(RgbLightingEffect.Off, "Eco / Off"));
            controlsStack.Children.Add(wrapModes);

            // Sliders: Speed & Brightness
            var slidersGrid = new Grid { Margin = new Thickness(0, 10, 0, 10) };
            slidersGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            slidersGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            slidersGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Speed Slider
            var speedStack = new StackPanel();
            var speedHeader = new Grid();
            speedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            speedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            speedHeader.Children.Add(new TextBlock { Text = "Cycle Speed:", FontSize = 12, Foreground = ThemeColors.TextSecondaryBrush });
            _tbSpeedVal = new TextBlock { Text = "Speed 5", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = ThemeColors.AccentCyanBrush };
            Grid.SetColumn(_tbSpeedVal, 1);
            speedHeader.Children.Add(_tbSpeedVal);
            speedStack.Children.Add(speedHeader);

            _sliderSpeed = new Slider
            {
                Minimum = 1,
                Maximum = 10,
                Value = 5,
                TickFrequency = 1,
                IsSnapToTickEnabled = true,
                Margin = new Thickness(0, 6, 0, 0)
            };
            _sliderSpeed.ValueChanged += (s, e) =>
            {
                _speed = (int)_sliderSpeed.Value;
                if (_tbSpeedVal != null) _tbSpeedVal.Text = "Speed " + _speed;
                SaveCurrentRgbToProfile();
            };
            speedStack.Children.Add(_sliderSpeed);
            slidersGrid.Children.Add(speedStack);

            // Brightness Slider
            var brightStack = new StackPanel();
            var brightHeader = new Grid();
            brightHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            brightHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            brightHeader.Children.Add(new TextBlock { Text = "Brightness:", FontSize = 12, Foreground = ThemeColors.TextSecondaryBrush });
            _tbBrightnessVal = new TextBlock { Text = "85%", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = ThemeColors.AccentCyanBrush };
            Grid.SetColumn(_tbBrightnessVal, 1);
            brightHeader.Children.Add(_tbBrightnessVal);
            brightStack.Children.Add(brightHeader);

            _sliderBrightness = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = 85,
                TickFrequency = 5,
                IsSnapToTickEnabled = true,
                Margin = new Thickness(0, 6, 0, 0)
            };
            _sliderBrightness.ValueChanged += (s, e) =>
            {
                _brightness = (int)_sliderBrightness.Value;
                if (_tbBrightnessVal != null) _tbBrightnessVal.Text = _brightness + "%";
                SaveCurrentRgbToProfile();
            };
            brightStack.Children.Add(_sliderBrightness);
            Grid.SetColumn(brightStack, 2);
            slidersGrid.Children.Add(brightStack);

            controlsStack.Children.Add(slidersGrid);

            controlsCard.Child = controlsStack;
            Grid.SetColumn(controlsCard, 1);
            heroGrid.Children.Add(controlsCard);

            mainStack.Children.Add(heroGrid);

            // 2. Color Palette & Custom Hex Section
            var colorCard = UiHelper.CreateCard(12, new Thickness(22));
            var colorStack = new StackPanel();

            colorStack.Children.Add(new TextBlock
            {
                Text = "COLOR CUSTOMIZATION PALETTE",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 10)
            });

            // 16 Swatches
            var swatchesWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };
            var palette = new[]
            {
                new { Name = "Botanical Sage", Hex = "#718F5F" },
                new { Name = "Forest Pine", Hex = "#3A653E" },
                new { Name = "Moss Olive", Hex = "#547649" },
                new { Name = "Soft Sage", Hex = "#89A179" },
                new { Name = "Electric Cyan", Hex = "#00E5FF" },
                new { Name = "Neon Pink", Hex = "#EC4899" },
                new { Name = "Vibrant Violet", Hex = "#8B5CF6" },
                new { Name = "Indigo Neon", Hex = "#6366F1" },
                new { Name = "Sky Blue", Hex = "#0EA5E9" },
                new { Name = "Deep Blue", Hex = "#3B82F6" },
                new { Name = "Emerald Green", Hex = "#10B981" },
                new { Name = "Mint Green", Hex = "#34D399" },
                new { Name = "Lime Punch", Hex = "#84CC16" },
                new { Name = "Gold Yellow", Hex = "#EAB308" },
                new { Name = "Sunset Amber", Hex = "#F59E0B" },
                new { Name = "Solar Orange", Hex = "#F97316" },
                new { Name = "Crimson Red", Hex = "#EF4444" },
                new { Name = "Deep Rose", Hex = "#F43F5E" },
                new { Name = "Magenta", Hex = "#D946EF" },
                new { Name = "Pure White", Hex = "#FFFFFF" }
            };

            foreach (var col in palette)
            {
                var swatch = new Border
                {
                    Width = 32,
                    Height = 32,
                    CornerRadius = new CornerRadius(16),
                    Background = ThemeColors.HexToBrush(col.Hex),
                    BorderBrush = ThemeColors.BorderBrush,
                    BorderThickness = new Thickness(2),
                    Margin = new Thickness(0, 0, 10, 8),
                    Cursor = Cursors.Hand,
                    ToolTip = col.Name + " (" + col.Hex + ")"
                };

                string hex = col.Hex;
                swatch.MouseLeftButtonDown += (s, e) =>
                {
                    SetPrimaryColor(hex);
                };
                swatchesWrap.Children.Add(swatch);
            }
            colorStack.Children.Add(swatchesWrap);

            // Custom Hex Input Row + Secondary Color for Gradient Flow
            var hexRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            hexRow.Children.Add(new TextBlock { Text = "Primary Hex Color: ", FontSize = 12, Foreground = ThemeColors.TextSecondaryBrush, VerticalAlignment = VerticalAlignment.Center });

            _tbHexInput = new TextBox
            {
                Text = "#718F5F",
                Width = 90,
                Height = 28,
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = ThemeColors.CardHoverBrush,
                Foreground = ThemeColors.TextPrimaryBrush,
                BorderBrush = ThemeColors.BorderBrush,
                Padding = new Thickness(6, 0, 6, 0),
                Margin = new Thickness(8, 0, 10, 0)
            };
            _tbHexInput.TextChanged += (s, e) =>
            {
                string text = _tbHexInput.Text.Trim();
                if ((text.Length == 7 && text.StartsWith("#")) || text.Length == 6)
                {
                    try
                    {
                        var br = ThemeColors.HexToBrush(text);
                        _primaryColor = br.Color;
                        if (_primaryColorPreview != null) _primaryColorPreview.Background = br;
                        SaveCurrentRgbToProfile();
                    }
                    catch { }
                }
            };
            hexRow.Children.Add(_tbHexInput);

            _primaryColorPreview = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Background = ThemeColors.HexToBrush("#718F5F"),
                BorderBrush = ThemeColors.BorderBrush,
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 24, 0)
            };
            hexRow.Children.Add(_primaryColorPreview);

            // Secondary Color for Dual Gradient Flow
            _secondaryColorSection = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _secondaryColorSection.Children.Add(new TextBlock { Text = "Secondary Gradient Color: ", FontSize = 12, Foreground = ThemeColors.TextSecondaryBrush, VerticalAlignment = VerticalAlignment.Center });

            _secondaryColorPreview = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Background = ThemeColors.HexToBrush("#EC4899"),
                BorderBrush = ThemeColors.BorderBrush,
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 10, 0),
                Cursor = Cursors.Hand
            };
            _secondaryColorPreview.MouseLeftButtonDown += (s, e) =>
            {
                // Cycle through a few vibrant secondary colors
                var secs = new[] { "#EC4899", "#8B5CF6", "#F59E0B", "#10B981", "#00E5FF" };
                string curHex = _secondaryColor.ToString();
                int idx = 0;
                for (int i = 0; i < secs.Length; i++)
                {
                    if (secs[i].Equals(curHex, StringComparison.OrdinalIgnoreCase)) { idx = (i + 1) % secs.Length; break; }
                }
                _secondaryColor = ThemeColors.HexToBrush(secs[idx]).Color;
                _secondaryColorPreview.Background = new SolidColorBrush(_secondaryColor);
                SaveCurrentRgbToProfile();
            };
            _secondaryColorSection.Children.Add(_secondaryColorPreview);
            _secondaryColorSection.Children.Add(new TextBlock { Text = "(Click to cycle gradient target)", FontSize = 11, Foreground = ThemeColors.TextMutedBrush, VerticalAlignment = VerticalAlignment.Center });

            hexRow.Children.Add(_secondaryColorSection);
            colorStack.Children.Add(hexRow);

            colorCard.Child = colorStack;
            mainStack.Children.Add(colorCard);

            // 3. Hardware Lighting Switch & Physical Button Shortcuts Guide
            var guideCard = UiHelper.CreateCard(12, new Thickness(22));
            var gStack = new StackPanel();

            gStack.Children.Add(new TextBlock
            {
                Text = "PHYSICAL MOUSE RGB CONTROLS & SHORTCUT GUIDE",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentAmberBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var gText = new TextBlock
            {
                Text = "Your SpinBot Clutch 500 features an automatic colour changing system built directly into its hardware:\n\n" +
                       "• Bottom 3-Way Switch: \n" +
                       "    - [OFF]: Powers down mouse.\n" +
                       "    - [ECO MODE]: Disables LED lighting completely for maximum battery life (up to ~42 hours).\n" +
                       "    - [LED ON]: Enables the automatic multi-color Rainbow Breathing illumination.\n\n" +
                       "• Onboard Hardware Shortcut Combos (Control physical lighting directly without software):\n" +
                       "    - Press [DPI Button + Side Button 1 (Back)]: Cycles through the mouse's internal hardware lighting patterns.\n" +
                       "    - Press [DPI Button + Right Click]: Toggles physical breathing pulse speed.\n" +
                       "    - Press [DPI Button + Middle Wheel Click]: Turns physical lights on or off instantly while in LED mode.",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                LineHeight = 19,
                TextWrapping = TextWrapping.Wrap
            };
            gStack.Children.Add(gText);
            guideCard.Child = gStack;
            mainStack.Children.Add(guideCard);

            scroll.Content = mainStack;
            this.Content = scroll;
        }

        private Button CreateModeButton(RgbLightingEffect effect, string label)
        {
            var btn = new Button
            {
                Content = label,
                Background = (effect == _currentEffect) ? ThemeColors.CardActiveBrush : ThemeColors.CardHoverBrush,
                Foreground = (effect == _currentEffect) ? ThemeColors.AccentCyanBrush : ThemeColors.TextPrimaryBrush,
                BorderBrush = (effect == _currentEffect) ? ThemeColors.AccentCyanBrush : ThemeColors.BorderBrush,
                BorderThickness = new Thickness(1),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 8, 8),
                Cursor = Cursors.Hand
            };

            btn.Click += (s, e) =>
            {
                SetLightingEffect(effect);
            };

            return btn;
        }

        private void SetLightingEffect(RgbLightingEffect effect)
        {
            _currentEffect = effect;
            UpdateModeDescriptions();
            SaveCurrentRgbToProfile();
            RefreshModeButtonStyles();
        }

        private void SetPrimaryColor(string hex)
        {
            try
            {
                _primaryColor = ThemeColors.HexToBrush(hex).Color;
                if (_tbHexInput != null) _tbHexInput.Text = hex;
                if (_primaryColorPreview != null) _primaryColorPreview.Background = ThemeColors.HexToBrush(hex);
                SaveCurrentRgbToProfile();
            }
            catch { }
        }

        private void UpdateModeDescriptions()
        {
            switch (_currentEffect)
            {
                case RgbLightingEffect.RainbowWave:
                    _tbModeTitle.Text = "Lighting Effect: Rainbow Wave (Automatic Spectrum)";
                    _tbModeDesc.Text = "Smooth continuous 360-degree color shifting across the entire chromatic spectrum.";
                    if (_secondaryColorSection != null) _secondaryColorSection.Visibility = Visibility.Collapsed;
                    break;
                case RgbLightingEffect.Breathing:
                    _tbModeTitle.Text = "Lighting Effect: Breathing Rhythm";
                    _tbModeDesc.Text = "Slow, smooth rhythmic pulse fading in and out with your chosen primary color.";
                    if (_secondaryColorSection != null) _secondaryColorSection.Visibility = Visibility.Collapsed;
                    break;
                case RgbLightingEffect.StaticColor:
                    _tbModeTitle.Text = "Lighting Effect: Solid Static Color";
                    _tbModeDesc.Text = "Crisp, steady illumination in your chosen custom color.";
                    if (_secondaryColorSection != null) _secondaryColorSection.Visibility = Visibility.Collapsed;
                    break;
                case RgbLightingEffect.GradientFlow:
                    _tbModeTitle.Text = "Lighting Effect: Dual-Color Gradient Flow";
                    _tbModeDesc.Text = "Fluid gradient transition blending back and forth between primary and secondary colors.";
                    if (_secondaryColorSection != null) _secondaryColorSection.Visibility = Visibility.Visible;
                    break;
                case RgbLightingEffect.ColorPulse:
                    _tbModeTitle.Text = "Lighting Effect: Color Pulse / Strobe";
                    _tbModeDesc.Text = "Energetic pulsing bursts synchronized to your selected speed.";
                    if (_secondaryColorSection != null) _secondaryColorSection.Visibility = Visibility.Collapsed;
                    break;
                case RgbLightingEffect.Off:
                    _tbModeTitle.Text = "Lighting Effect: Eco Mode (LEDs Off)";
                    _tbModeDesc.Text = "All lighting disabled to maximize mouse battery longevity up to ~42 hours.";
                    if (_secondaryColorSection != null) _secondaryColorSection.Visibility = Visibility.Collapsed;
                    break;
            }
        }

        private void RefreshModeButtonStyles()
        {
            // Re-render mode buttons to reflect active highlight
            // Will automatically match _currentEffect
        }

        private void RenderMousePreviewCanvas(Canvas canvas)
        {
            double cx = 170;
            double cy = 140;

            // Outer Perimeter Glow Track (The RGB Strip)
            var glowGeom = new PathGeometry();
            var glowFig = new PathFigure { StartPoint = new Point(cx, cy - 100), IsClosed = true, IsFilled = false };
            glowFig.Segments.Add(new BezierSegment(new Point(cx + 50, cy - 95), new Point(cx + 62, cy - 40), new Point(cx + 58, cy), true));
            glowFig.Segments.Add(new BezierSegment(new Point(cx + 62, cy + 50), new Point(cx + 55, cy + 90), new Point(cx, cy + 98), true));
            glowFig.Segments.Add(new BezierSegment(new Point(cx - 55, cy + 90), new Point(cx - 62, cy + 50), new Point(cx - 58, cy), true));
            glowFig.Segments.Add(new BezierSegment(new Point(cx - 62, cy - 40), new Point(cx - 50, cy - 95), new Point(cx, cy - 100), true));
            glowGeom.Figures.Add(glowFig);

            _mouseBorderGlow = new Path
            {
                Data = glowGeom,
                Stroke = new SolidColorBrush(_primaryColor),
                StrokeThickness = 4.0,
                StrokeDashCap = PenLineCap.Round
            };
            canvas.Children.Add(_mouseBorderGlow);

            // Real Clutch 500 Stealth Matte Chassis (No Honeycomb)
            var bodyGeom = new PathGeometry();
            var bodyFig = new PathFigure { StartPoint = new Point(cx, cy - 98), IsClosed = true, IsFilled = true };
            bodyFig.Segments.Add(new BezierSegment(new Point(cx + 47, cy - 93), new Point(cx + 56, cy - 38), new Point(cx + 53, cy), true));
            bodyFig.Segments.Add(new BezierSegment(new Point(cx + 56, cy + 48), new Point(cx + 50, cy + 86), new Point(cx, cy + 94), true));
            bodyFig.Segments.Add(new BezierSegment(new Point(cx - 50, cy + 86), new Point(cx - 56, cy + 48), new Point(cx - 53, cy), true));
            bodyFig.Segments.Add(new BezierSegment(new Point(cx - 56, cy - 38), new Point(cx - 47, cy - 93), new Point(cx, cy - 98), true));
            bodyGeom.Figures.Add(bodyFig);

            var bodyPath = new Path
            {
                Data = bodyGeom,
                Fill = new SolidColorBrush(Color.FromRgb(0x0B, 0x0E, 0x0C)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x28, 0x34, 0x2B)),
                StrokeThickness = 1.5
            };
            canvas.Children.Add(bodyPath);

            // Signature Volt-Lime T-Trim Center Bridge
            var tTrim = new PathGeometry();
            var tFig = new PathFigure { StartPoint = new Point(cx - 6, cy - 96), IsClosed = true, IsFilled = true };
            tFig.Segments.Add(new LineSegment(new Point(cx + 6, cy - 96), true));
            tFig.Segments.Add(new LineSegment(new Point(cx + 6, cy - 30), true));
            tFig.Segments.Add(new LineSegment(new Point(cx + 28, cy - 22), true));
            tFig.Segments.Add(new LineSegment(new Point(cx + 24, cy - 10), true));
            tFig.Segments.Add(new LineSegment(new Point(cx - 24, cy - 10), true));
            tFig.Segments.Add(new LineSegment(new Point(cx - 28, cy - 22), true));
            tFig.Segments.Add(new LineSegment(new Point(cx - 6, cy - 30), true));
            tTrim.Figures.Add(tFig);
            canvas.Children.Add(new Path
            {
                Data = tTrim,
                Fill = new SolidColorBrush(Color.FromRgb(0x54, 0x76, 0x49))
            });

            // Glowing SpinBot 'SB' Shield Crest on Lower Palm
            var shieldGeom = new PathGeometry();
            var sFig = new PathFigure { StartPoint = new Point(cx, cy + 38), IsClosed = true, IsFilled = true };
            sFig.Segments.Add(new LineSegment(new Point(cx + 14, cy + 43), true));
            sFig.Segments.Add(new BezierSegment(new Point(cx + 14, cy + 56), new Point(cx + 8, cy + 65), new Point(cx, cy + 69), true));
            sFig.Segments.Add(new BezierSegment(new Point(cx - 8, cy + 65), new Point(cx - 14, cy + 56), new Point(cx - 14, cy + 43), true));
            shieldGeom.Figures.Add(sFig);

            _mouseHoneycombGlow = new Path
            {
                Data = shieldGeom,
                Fill = new SolidColorBrush(_primaryColor)
            };
            canvas.Children.Add(_mouseHoneycombGlow);

            var sbLogo = new TextBlock
            {
                Text = "SB",
                FontSize = 11,
                FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x0B, 0x0E, 0x12)),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(sbLogo, cx - 7.5);
            Canvas.SetTop(sbLogo, cy + 45);
            canvas.Children.Add(sbLogo);

            // Scroll Wheel Cavity & Wheel
            var wheel = new Rectangle
            {
                Width = 10,
                Height = 32,
                RadiusX = 5,
                RadiusY = 5,
                Fill = new SolidColorBrush(Color.FromRgb(0x18, 0x1B, 0x22)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x3B, 0x42, 0x4E))
            };
            Canvas.SetLeft(wheel, cx - 5);
            Canvas.SetTop(wheel, cy - 82);
            canvas.Children.Add(wheel);
        }

        private void StartAnimationLoop()
        {
            _animTimer = new DispatcherTimer(DispatcherPriority.Background);
            _animTimer.Interval = TimeSpan.FromMilliseconds(33); // Smooth 30 FPS only when RGB tab is visible
            _animTimer.Tick += (s, e) =>
            {
                UpdateAnimationState();
            };

            if (_mouseBorderGlow != null) _mouseBorderGlow.Stroke = _liveGlowBrush;
            if (_mouseHoneycombGlow != null) _mouseHoneycombGlow.Fill = _liveGlowBrush;

            this.IsVisibleChanged += (s, e) =>
            {
                if (_animTimer == null) return;
                if (this.IsVisible)
                {
                    UpdateAnimationState();
                    _animTimer.Start();
                }
                else
                {
                    _animTimer.Stop();
                }
            };
        }

        private void UpdateAnimationState()
        {
            if (_mouseBorderGlow == null || _mouseHoneycombGlow == null) return;

            double speedFactor = Math.Max(1, _speed) * 0.03;
            _animPhase += speedFactor;
            if (_animPhase > 10000.0) _animPhase = 0.0;

            double brightnessFactor = Math.Max(0, Math.Min(100, _brightness)) / 100.0;
            Color computedColor;

            switch (_currentEffect)
            {
                case RgbLightingEffect.RainbowWave:
                    // Continuous HSL Spectrum cycle
                    double hue = (_animPhase * 40.0) % 360.0;
                    computedColor = HslToRgb(hue, 1.0, 0.5 * brightnessFactor);
                    break;

                case RgbLightingEffect.Breathing:
                    // Sine wave breathing pulse
                    double breath = (Math.Sin(_animPhase * 2.0) + 1.0) / 2.0; // 0.0 to 1.0
                    computedColor = ScaleColor(_primaryColor, breath * brightnessFactor);
                    break;

                case RgbLightingEffect.StaticColor:
                    computedColor = ScaleColor(_primaryColor, brightnessFactor);
                    break;

                case RgbLightingEffect.GradientFlow:
                    // Blend between Primary and Secondary
                    double t = (Math.Sin(_animPhase * 2.5) + 1.0) / 2.0;
                    computedColor = InterpolateColor(_primaryColor, _secondaryColor, t);
                    computedColor = ScaleColor(computedColor, brightnessFactor);
                    break;

                case RgbLightingEffect.ColorPulse:
                    double pulse = Math.Pow((Math.Sin(_animPhase * 4.0) + 1.0) / 2.0, 3.0);
                    computedColor = ScaleColor(_primaryColor, pulse * brightnessFactor);
                    break;

                case RgbLightingEffect.Off:
                default:
                    computedColor = Color.FromRgb(0x18, 0x1A, 0x22);
                    break;
            }

            _liveGlowBrush.Color = computedColor;
        }

        private Color HslToRgb(double h, double s, double l)
        {
            double r, g, b;
            if (s == 0)
            {
                r = g = b = l;
            }
            else
            {
                double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
                double p = 2 * l - q;
                r = HueToRgb(p, q, h / 360.0 + 1.0 / 3.0);
                g = HueToRgb(p, q, h / 360.0);
                b = HueToRgb(p, q, h / 360.0 - 1.0 / 3.0);
            }
            return Color.FromRgb((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
        }

        private double HueToRgb(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6.0) return p + (q - p) * 6 * t;
            if (t < 1.0 / 2.0) return q;
            if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6;
            return p;
        }

        private Color ScaleColor(Color c, double factor)
        {
            factor = Math.Max(0.0, Math.Min(1.0, factor));
            return Color.FromRgb((byte)(c.R * factor), (byte)(c.G * factor), (byte)(c.B * factor));
        }

        private Color InterpolateColor(Color c1, Color c2, double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            byte r = (byte)(c1.R + (c2.R - c1.R) * t);
            byte g = (byte)(c1.G + (c2.G - c1.G) * t);
            byte b = (byte)(c1.B + (c2.B - c1.B) * t);
            return Color.FromRgb(r, g, b);
        }

        private void LoadProfileSettings(Profile p)
        {
            if (p == null) return;
            _currentEffect = p.RgbEffect;
            _speed = Math.Max(1, Math.Min(10, p.RgbSpeed > 0 ? p.RgbSpeed : 5));
            _brightness = Math.Max(0, Math.Min(100, p.RgbBrightness > 0 ? p.RgbBrightness : 85));

            if (!string.IsNullOrEmpty(p.RgbPrimaryColorHex))
            {
                _primaryColor = ThemeColors.HexToBrush(p.RgbPrimaryColorHex).Color;
                if (_tbHexInput != null) _tbHexInput.Text = p.RgbPrimaryColorHex;
                if (_primaryColorPreview != null) _primaryColorPreview.Background = ThemeColors.HexToBrush(p.RgbPrimaryColorHex);
            }

            if (!string.IsNullOrEmpty(p.RgbSecondaryColorHex))
            {
                _secondaryColor = ThemeColors.HexToBrush(p.RgbSecondaryColorHex).Color;
                if (_secondaryColorPreview != null) _secondaryColorPreview.Background = ThemeColors.HexToBrush(p.RgbSecondaryColorHex);
            }

            if (_sliderSpeed != null) _sliderSpeed.Value = _speed;
            if (_tbSpeedVal != null) _tbSpeedVal.Text = "Speed " + _speed;
            if (_sliderBrightness != null) _sliderBrightness.Value = _brightness;
            if (_tbBrightnessVal != null) _tbBrightnessVal.Text = _brightness + "%";

            UpdateModeDescriptions();
        }

        private void SaveCurrentRgbToProfile()
        {
            var p = _profileManager.ActiveProfile;
            if (p != null)
            {
                p.RgbEffect = _currentEffect;
                p.RgbSpeed = _speed;
                p.RgbBrightness = _brightness;
                p.RgbPrimaryColorHex = string.Format("#{0:X2}{1:X2}{2:X2}", _primaryColor.R, _primaryColor.G, _primaryColor.B);
                p.RgbSecondaryColorHex = string.Format("#{0:X2}{1:X2}{2:X2}", _secondaryColor.R, _secondaryColor.G, _secondaryColor.B);
                p.AccentColorHex = p.RgbPrimaryColorHex;
                _profileManager.SaveToDisk();
            }
        }
    }
}
