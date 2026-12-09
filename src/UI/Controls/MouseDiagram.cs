using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.UI.Controls
{
    public class MouseDiagram : Canvas
    {
        private readonly Dictionary<PhysicalMouseButton, Path> _buttonPaths;
        private readonly Dictionary<PhysicalMouseButton, Border> _pinBadges;
        private readonly Dictionary<PhysicalMouseButton, TextBlock> _pinTexts;
        private PhysicalMouseButton _selectedButton = PhysicalMouseButton.SideButton1;

        public event Action<PhysicalMouseButton> OnButtonSelected;

        public PhysicalMouseButton SelectedButton
        {
            get { return _selectedButton; }
            set
            {
                _selectedButton = value;
                UpdateHighlightStyles();
            }
        }

        public MouseDiagram()
        {
            this.Width = 460;
            this.Height = 440;
            this.Background = Brushes.Transparent;

            _buttonPaths = new Dictionary<PhysicalMouseButton, Path>();
            _pinBadges = new Dictionary<PhysicalMouseButton, Border>();
            _pinTexts = new Dictionary<PhysicalMouseButton, TextBlock>();

            RenderChassis();
        }

        private void RenderChassis()
        {
            double cx = 230;
            double cy = 200;

            // 1. Subtle Ambient Forest Under-Glow
            var shadow = new Ellipse
            {
                Width = 178,
                Height = 296,
                Fill = new RadialGradientBrush(Color.FromArgb(46, 32, 89, 44), Colors.Transparent),
                Opacity = 0.65
            };
            Canvas.SetLeft(shadow, cx - 89);
            Canvas.SetTop(shadow, cy - 144);
            this.Children.Add(shadow);

            // 2. Left Thumb Lime-Green Grip Wing (Signature SpinBot Clutch 500 accent)
            var leftWingGeom = new PathGeometry();
            var leftWingFig = new PathFigure { StartPoint = new Point(cx - 67, cy - 48), IsClosed = true, IsFilled = true };
            leftWingFig.Segments.Add(new BezierSegment(new Point(cx - 78, cy - 18), new Point(cx - 78, cy + 44), new Point(cx - 66, cy + 72), true));
            leftWingFig.Segments.Add(new LineSegment(new Point(cx - 56, cy + 68), true));
            leftWingFig.Segments.Add(new LineSegment(new Point(cx - 58, cy - 44), true));
            leftWingGeom.Figures.Add(leftWingFig);

            this.Children.Add(new Path
            {
                Data = leftWingGeom,
                Fill = new SolidColorBrush(Color.FromRgb(0x49, 0x71, 0x4D)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x2E, 0x52, 0x37)),
                StrokeThickness = 1
            });

            // Subtle Right Botanical Sage Edge Accent
            var rightEdgeGeom = new PathGeometry();
            var rightEdgeFig = new PathFigure { StartPoint = new Point(cx + 66, cy - 36), IsClosed = true, IsFilled = true };
            rightEdgeFig.Segments.Add(new BezierSegment(new Point(cx + 75, cy - 8), new Point(cx + 74, cy + 44), new Point(cx + 65, cy + 66), true));
            rightEdgeFig.Segments.Add(new LineSegment(new Point(cx + 60, cy + 62), true));
            rightEdgeFig.Segments.Add(new LineSegment(new Point(cx + 62, cy - 34), true));
            rightEdgeGeom.Figures.Add(rightEdgeFig);

            this.Children.Add(new Path
            {
                Data = rightEdgeGeom,
                Fill = new SolidColorBrush(Color.FromRgb(0x41, 0x6A, 0x4F))
            });

            // 3. Main Stealth Matte AMOLED Ergonomic Body (No honeycomb holes)
            var bodyGeom = new PathGeometry();
            var bodyFigure = new PathFigure { StartPoint = new Point(cx, cy - 140), IsClosed = true, IsFilled = true };
            bodyFigure.Segments.Add(new BezierSegment(new Point(cx + 58, cy - 135), new Point(cx + 72, cy - 58), new Point(cx + 67, cy), true));
            bodyFigure.Segments.Add(new BezierSegment(new Point(cx + 72, cy + 68), new Point(cx + 62, cy + 125), new Point(cx, cy + 135), true));
            bodyFigure.Segments.Add(new BezierSegment(new Point(cx - 62, cy + 125), new Point(cx - 72, cy + 68), new Point(cx - 67, cy), true));
            bodyFigure.Segments.Add(new BezierSegment(new Point(cx - 72, cy - 58), new Point(cx - 58, cy - 135), new Point(cx, cy - 140), true));
            bodyGeom.Figures.Add(bodyFigure);

            var bodyGradient = new LinearGradientBrush(
                Color.FromRgb(0x16, 0x1D, 0x18),
                Color.FromRgb(0x07, 0x0A, 0x08),
                90.0);
            bodyGradient.Freeze();

            var bodyPath = new Path
            {
                Data = bodyGeom,
                Fill = bodyGradient,
                Stroke = new SolidColorBrush(Color.FromRgb(0x2E, 0x3C, 0x31)),
                StrokeThickness = 2
            };
            this.Children.Add(bodyPath);

            // 4. Left Click Button Trigger
            var leftGeom = new PathGeometry();
            var leftFig = new PathFigure { StartPoint = new Point(cx - 10, cy - 46), IsClosed = true, IsFilled = true };
            leftFig.Segments.Add(new LineSegment(new Point(cx - 63, cy - 46), true));
            leftFig.Segments.Add(new BezierSegment(new Point(cx - 65, cy - 92), new Point(cx - 54, cy - 130), new Point(cx - 10, cy - 136), true));
            leftGeom.Figures.Add(leftFig);

            var leftBtn = CreateInteractivePath(PhysicalMouseButton.LeftClick, leftGeom);
            _buttonPaths[PhysicalMouseButton.LeftClick] = leftBtn;
            this.Children.Add(leftBtn);

            // 5. Right Click Button Trigger
            var rightGeom = new PathGeometry();
            var rightFig = new PathFigure { StartPoint = new Point(cx + 10, cy - 46), IsClosed = true, IsFilled = true };
            rightFig.Segments.Add(new LineSegment(new Point(cx + 63, cy - 46), true));
            rightFig.Segments.Add(new BezierSegment(new Point(cx + 65, cy - 92), new Point(cx + 54, cy - 130), new Point(cx + 10, cy - 136), true));
            rightGeom.Figures.Add(rightFig);

            var rightBtn = CreateInteractivePath(PhysicalMouseButton.RightClick, rightGeom);
            _buttonPaths[PhysicalMouseButton.RightClick] = rightBtn;
            this.Children.Add(rightBtn);

            // 6. Signature Lime-Green T-Shaped Center Bridge (Real Clutch 500 detail)
            var tTrimGeom = new PathGeometry();
            var tFig = new PathFigure { StartPoint = new Point(cx - 10, cy - 138), IsClosed = true, IsFilled = true };
            tFig.Segments.Add(new LineSegment(new Point(cx + 10, cy - 138), true));
            tFig.Segments.Add(new LineSegment(new Point(cx + 10, cy - 38), true));
            tFig.Segments.Add(new LineSegment(new Point(cx + 38, cy - 26), true));
            tFig.Segments.Add(new BezierSegment(new Point(cx + 42, cy - 18), new Point(cx + 38, cy - 8), new Point(cx + 28, cy - 8), true));
            tFig.Segments.Add(new LineSegment(new Point(cx - 28, cy - 8), true));
            tFig.Segments.Add(new BezierSegment(new Point(cx - 38, cy - 8), new Point(cx - 42, cy - 18), new Point(cx - 38, cy - 26), true));
            tFig.Segments.Add(new LineSegment(new Point(cx - 10, cy - 38), true));
            tTrimGeom.Figures.Add(tFig);

            this.Children.Add(new Path
            {
                Data = tTrimGeom,
                Fill = new SolidColorBrush(Color.FromRgb(0x54, 0x76, 0x49)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x3A, 0x65, 0x3E)),
                StrokeThickness = 1,
                IsHitTestVisible = false
            });

            // 7. Authentic Chassis Markings ('GT PRECISION', '<<<<', 'GAMING UNLIMITED', Chevron)
            var chevronsTop = new TextBlock
            {
                Text = "<<<<",
                FontSize = 8,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x83, 0x9D, 0x73)),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(chevronsTop, cx - 34);
            Canvas.SetTop(chevronsTop, cy - 122);
            this.Children.Add(chevronsTop);

            var gtText = new TextBlock
            {
                Text = "GT PRECISION",
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x83, 0x9D, 0x73)),
                RenderTransform = new RotateTransform(90),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(gtText, cx - 44);
            Canvas.SetTop(gtText, cy - 102);
            this.Children.Add(gtText);

            var gamingText = new TextBlock
            {
                Text = "GAMING UNLIMITED",
                FontSize = 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x83, 0x9D, 0x73)),
                RenderTransform = new RotateTransform(90),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(gamingText, cx + 22);
            Canvas.SetTop(gamingText, cy - 128);
            this.Children.Add(gamingText);

            // Center Geometric Palm Chevron (/^\)
            var palmChevron = new PathGeometry();
            var pcFig = new PathFigure { StartPoint = new Point(cx - 20, cy + 12), IsClosed = false };
            pcFig.Segments.Add(new LineSegment(new Point(cx, cy - 2), true));
            pcFig.Segments.Add(new LineSegment(new Point(cx + 20, cy + 12), true));
            palmChevron.Figures.Add(pcFig);
            this.Children.Add(new Path
            {
                Data = palmChevron,
                Stroke = new SolidColorBrush(Color.FromRgb(0x5A, 0x62, 0x6E)),
                StrokeThickness = 3,
                IsHitTestVisible = false
            });

            // 8. Glowing SpinBot 'SB' Shield Crest on Lower Palm
            var shieldGeom = new PathGeometry();
            var sFig = new PathFigure { StartPoint = new Point(cx, cy + 68), IsClosed = true, IsFilled = true };
            sFig.Segments.Add(new LineSegment(new Point(cx + 18, cy + 74), true));
            sFig.Segments.Add(new BezierSegment(new Point(cx + 18, cy + 92), new Point(cx + 10, cy + 104), new Point(cx, cy + 109), true));
            sFig.Segments.Add(new BezierSegment(new Point(cx - 10, cy + 104), new Point(cx - 18, cy + 92), new Point(cx - 18, cy + 74), true));
            shieldGeom.Figures.Add(sFig);

            this.Children.Add(new Path
            {
                Data = shieldGeom,
                Fill = new SolidColorBrush(Color.FromArgb(0x48, 0x3A, 0x65, 0x3E)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x83, 0x9D, 0x73)),
                StrokeThickness = 2,
                IsHitTestVisible = false
            });

            var sbLogo = new TextBlock
            {
                Text = "SB",
                FontSize = 13,
                FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x89, 0xA1, 0x79)),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(sbLogo, cx - 9);
            Canvas.SetTop(sbLogo, cy + 78);
            this.Children.Add(sbLogo);

            // 9. Scroll Wheel Cavity with Sage-Moss Rim & Wheel (Middle Click)
            var wheelRgb = new Rectangle
            {
                Width = 18,
                Height = 48,
                RadiusX = 9,
                RadiusY = 9,
                Fill = new SolidColorBrush(Color.FromRgb(0x07, 0x0B, 0x08)),
                Stroke = new LinearGradientBrush(Color.FromRgb(0x83, 0x9D, 0x73), Color.FromRgb(0x49, 0x71, 0x4D), 0.0),
                StrokeThickness = 2
            };
            Canvas.SetLeft(wheelRgb, cx - 9);
            Canvas.SetTop(wheelRgb, cy - 122);
            this.Children.Add(wheelRgb);

            var wheelGeom = new PathGeometry();
            wheelGeom.AddGeometry(new RectangleGeometry(new Rect(cx - 6, cy - 118, 12, 40), 6, 6));
            var midBtn = CreateInteractivePath(PhysicalMouseButton.MiddleClick, wheelGeom);
            _buttonPaths[PhysicalMouseButton.MiddleClick] = midBtn;
            this.Children.Add(midBtn);

            // 10. Black Pill DPI Button behind Wheel (inside lime T-bridge)
            var dpiGeom = new PathGeometry();
            dpiGeom.AddGeometry(new RectangleGeometry(new Rect(cx - 5, cy - 58, 10, 22), 5, 5));
            var dpiBtn = CreateInteractivePath(PhysicalMouseButton.DpiCycle, dpiGeom);
            _buttonPaths[PhysicalMouseButton.DpiCycle] = dpiBtn;
            this.Children.Add(dpiBtn);

            // 11. Side Button 2 (Forward - Upper Left Thumb)
            var side2Geom = new PathGeometry();
            side2Geom.AddGeometry(new RectangleGeometry(new Rect(cx - 75, cy - 42, 8, 28), 3, 3));
            var side2Btn = CreateInteractivePath(PhysicalMouseButton.SideButton2, side2Geom);
            _buttonPaths[PhysicalMouseButton.SideButton2] = side2Btn;
            this.Children.Add(side2Btn);

            // 12. Side Button 1 (Back - Lower Left Thumb)
            var side1Geom = new PathGeometry();
            side1Geom.AddGeometry(new RectangleGeometry(new Rect(cx - 75, cy - 8, 8, 28), 3, 3));
            var side1Btn = CreateInteractivePath(PhysicalMouseButton.SideButton1, side1Geom);
            _buttonPaths[PhysicalMouseButton.SideButton1] = side1Btn;
            this.Children.Add(side1Btn);

            // 13. Callout Pins & Labels
            CreateCalloutPin(PhysicalMouseButton.LeftClick, cx - 38, cy - 90, 8, cy - 110, "Left Click", false);
            CreateCalloutPin(PhysicalMouseButton.RightClick, cx + 38, cy - 90, 344, cy - 110, "Right Click", true);
            CreateCalloutPin(PhysicalMouseButton.MiddleClick, cx, cy - 100, 344, cy - 40, "Middle Click", true);
            CreateCalloutPin(PhysicalMouseButton.DpiCycle, cx, cy - 47, 344, cy + 20, "DPI Cycle", true);
            CreateCalloutPin(PhysicalMouseButton.SideButton2, cx - 75, cy - 28, 8, cy - 40, "Forward (Side 2)", false);
            CreateCalloutPin(PhysicalMouseButton.SideButton1, cx - 75, cy + 6, 8, cy + 20, "Back (Side 1)", false);

            UpdateHighlightStyles();
        }

        private Path CreateInteractivePath(PhysicalMouseButton btn, Geometry geom)
        {
            var p = new Path
            {
                Data = geom,
                Fill = new SolidColorBrush(Color.FromRgb(0x14, 0x1A, 0x16)),
                Stroke = new SolidColorBrush(Color.FromRgb(0x2D, 0x3A, 0x30)),
                StrokeThickness = 1.5,
                Cursor = Cursors.Hand
            };

            p.MouseEnter += (s, e) =>
            {
                if (_selectedButton != btn)
                {
                    p.Fill = new SolidColorBrush(Color.FromRgb(0x1E, 0x2A, 0x21));
                }
            };

            p.MouseLeave += (s, e) => UpdateHighlightStyles();

            p.MouseLeftButtonDown += (s, e) =>
            {
                SelectedButton = btn;
                if (OnButtonSelected != null) OnButtonSelected(btn);
            };

            return p;
        }

        private void CreateCalloutPin(PhysicalMouseButton btn, double startX, double startY, double badgeX, double badgeY, string defaultText, bool isRightSide)
        {
            var line = new Line
            {
                X1 = startX,
                Y1 = startY,
                X2 = isRightSide ? badgeX - 4 : badgeX + 112,
                Y2 = badgeY + 12,
                Stroke = new SolidColorBrush(Color.FromRgb(0x42, 0x52, 0x48)),
                StrokeDashArray = new DoubleCollection(new double[] { 3, 2 }),
                StrokeThickness = 1
            };
            this.Children.Add(line);

            var badge = new Border
            {
                Background = ThemeColors.DefaultGlassCardBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 4, 8, 4),
                Width = 108,
                Cursor = Cursors.Hand
            };

            var tb = new TextBlock
            {
                Text = defaultText,
                Foreground = ThemeColors.TextPrimaryBrush,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextAlignment = isRightSide ? TextAlignment.Left : TextAlignment.Right
            };

            badge.Child = tb;
            Canvas.SetLeft(badge, badgeX);
            Canvas.SetTop(badge, badgeY);

            badge.MouseLeftButtonDown += (s, e) =>
            {
                SelectedButton = btn;
                if (OnButtonSelected != null) OnButtonSelected(btn);
            };

            _pinBadges[btn] = badge;
            _pinTexts[btn] = tb;
            this.Children.Add(badge);
        }

        public void UpdateHighlightStyles()
        {
            foreach (var kvp in _buttonPaths)
            {
                bool isSel = (kvp.Key == _selectedButton);
                kvp.Value.Fill = isSel ? new SolidColorBrush(Color.FromRgb(0x12, 0x45, 0x23)) : new SolidColorBrush(Color.FromRgb(0x14, 0x1A, 0x16));
                kvp.Value.Stroke = isSel ? ThemeColors.AccentCyanBrush : new SolidColorBrush(Color.FromRgb(0x2D, 0x3A, 0x30));
                kvp.Value.StrokeThickness = isSel ? 2.0 : 1.5;
            }

            foreach (var kvp in _pinBadges)
            {
                bool isSel = (kvp.Key == _selectedButton);
                kvp.Value.BorderBrush = isSel ? ThemeColors.HoverCyanBorderBrush : ThemeColors.DefaultGlassBorderBrush;
                kvp.Value.Background = isSel ? ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x12, 0x45, 0x23), true) : ThemeColors.DefaultGlassCardBrush;
            }
        }

        public void FlashButtonPress(PhysicalMouseButton btn)
        {
            if (_buttonPaths.ContainsKey(btn))
            {
                var p = _buttonPaths[btn];
                bool isSel = (btn == _selectedButton);
                Color restColor = isSel ? Color.FromRgb(0x12, 0x45, 0x23) : Color.FromRgb(0x14, 0x1A, 0x16);

                SolidColorBrush animBrush = new SolidColorBrush(ThemeColors.AccentCyanColor);
                p.Fill = animBrush;

                ColorAnimation fadeOut = new ColorAnimation(
                    ThemeColors.AccentCyanColor,
                    restColor,
                    TimeSpan.FromMilliseconds(240))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                animBrush.BeginAnimation(SolidColorBrush.ColorProperty, fadeOut);
            }
        }

        public void UpdateMappingLabels(Profile profile)
        {
            if (profile == null || profile.ButtonMappings == null) return;

            foreach (var kvp in _pinTexts)
            {
                if (profile.ButtonMappings.ContainsKey(kvp.Key))
                {
                    var action = profile.ButtonMappings[kvp.Key];
                    kvp.Value.Text = action.DisplayName;
                }
            }
        }
    }
}
