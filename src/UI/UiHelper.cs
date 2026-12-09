using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace SpinBotControlCenter.UI
{
    public static class UiHelper
    {
        private static readonly CubicEase SharedEaseOut = CreateFrozenEase();
        private static readonly BackEase SharedSpringOut = CreateFrozenSpringEase();
        private static readonly LinearGradientBrush ShimmerSheenBrush = CreateFrozenShimmerBrush();

        private static CubicEase CreateFrozenEase()
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            ease.Freeze();
            return ease;
        }

        private static BackEase CreateFrozenSpringEase()
        {
            BackEase ease = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 };
            ease.Freeze();
            return ease;
        }

        private static LinearGradientBrush CreateFrozenShimmerBrush()
        {
            LinearGradientBrush b = new LinearGradientBrush();
            b.StartPoint = new Point(0, 0);
            b.EndPoint = new Point(1, 0);
            b.GradientStops.Add(new GradientStop(Colors.Transparent, 0.0));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0x58, 0xFF, 0xFF, 0xFF), 0.5));
            b.GradientStops.Add(new GradientStop(Colors.Transparent, 1.0));
            b.Freeze();
            return b;
        }

        public static Border CreateCard(double cornerRadius = 14, Thickness? padding = null, Thickness? margin = null)
        {
            double radius = cornerRadius < 12 ? 12 : cornerRadius;
            return new Border
            {
                Background = ThemeColors.DefaultGlassCardBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(radius),
                Padding = padding ?? new Thickness(20),
                Margin = margin ?? new Thickness(0, 0, 0, 16)
            };
        }

        public static Border CreateInteractiveCard(double cornerRadius = 14, Thickness? padding = null, Action onClick = null)
        {
            var card = CreateCard(cornerRadius, padding);
            card.Cursor = Cursors.Hand;
            card.RenderTransformOrigin = new Point(0.5, 0.5);
            card.RenderTransform = new ScaleTransform(1.0, 1.0);

            card.MouseEnter += (s, e) =>
            {
                card.Background = ThemeColors.HoverGlassCardBrush;
                card.BorderBrush = ThemeColors.HoverCyanBorderBrush;
                AnimateScale(card, 1.015, 140);
            };

            card.MouseLeave += (s, e) =>
            {
                card.Background = ThemeColors.DefaultGlassCardBrush;
                card.BorderBrush = ThemeColors.DefaultGlassBorderBrush;
                AnimateScale(card, 1.0, 160);
            };

            card.PreviewMouseLeftButtonDown += (s, e) => AnimateScale(card, 0.985, 70);
            card.PreviewMouseLeftButtonUp += (s, e) => AnimateScale(card, 1.015, 100);

            if (onClick != null)
            {
                card.MouseLeftButtonDown += (s, e) => onClick();
            }

            return card;
        }

        public static TextBlock CreateTitle(string text, double fontSize = 23)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 6)
            };
        }

        public static TextBlock CreateSubtitle(string text, double fontSize = 13)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = fontSize,
                Foreground = ThemeColors.TextSecondaryBrush,
                Margin = new Thickness(0, 0, 0, 16),
                TextWrapping = TextWrapping.Wrap
            };
        }

        public static Border CreateBadge(string text, Brush bgBrush, Brush fgBrush, double fontSize = 11)
        {
            var border = new Border
            {
                Background = bgBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            var tb = new TextBlock
            {
                Text = text,
                Foreground = fgBrush,
                FontSize = fontSize,
                FontWeight = FontWeights.SemiBold
            };

            border.Child = tb;
            return border;
        }

        public static Button CreatePrimaryButton(string text, Action onClick, double width = double.NaN, double height = 36)
        {
            var btn = new Button
            {
                Content = text,
                Width = width,
                Height = height,
                Background = ThemeColors.PrimaryGlassButtonBrush,
                Foreground = ThemeColors.PrimaryButtonTextBrush,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                BorderThickness = new Thickness(1),
                BorderBrush = ThemeColors.CreateGlassSpecularBorder(ThemeColors.AccentCyanColor, true),
                Cursor = Cursors.Hand,
                Padding = new Thickness(16, 0, 16, 0),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(1.0, 1.0)
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.ClipToBoundsProperty, true);

            FrameworkElementFactory innerGrid = new FrameworkElementFactory(typeof(Grid));
            innerGrid.SetValue(Grid.ClipToBoundsProperty, true);

            FrameworkElementFactory shimmer = new FrameworkElementFactory(typeof(Rectangle));
            shimmer.Name = "ShimmerRect";
            shimmer.SetValue(Rectangle.WidthProperty, 44.0);
            shimmer.SetValue(Rectangle.FillProperty, ShimmerSheenBrush);
            shimmer.SetValue(Rectangle.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            shimmer.SetValue(Rectangle.IsHitTestVisibleProperty, false);
            shimmer.SetValue(UIElement.OpacityProperty, 0.0);

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            presenter.SetValue(ContentPresenter.MarginProperty, new TemplateBindingExtension(Button.PaddingProperty));

            innerGrid.AppendChild(shimmer);
            innerGrid.AppendChild(presenter);
            border.AppendChild(innerGrid);

            template.VisualTree = border;
            btn.Template = template;

            btn.MouseEnter += (s, e) =>
            {
                AnimateScale(btn, 1.025, 130);
                TriggerButtonShimmer(btn, template);
            };
            btn.MouseLeave += (s, e) => AnimateScale(btn, 1.0, 150);
            btn.PreviewMouseLeftButtonDown += (s, e) => AnimateScale(btn, 0.96, 70);
            btn.PreviewMouseLeftButtonUp += (s, e) => AnimateScale(btn, 1.025, 100);

            if (onClick != null)
            {
                btn.Click += (s, e) => onClick();
            }

            return btn;
        }

        private static void TriggerButtonShimmer(Button btn, ControlTemplate template)
        {
            if (btn == null || template == null || !btn.IsLoaded) return;
            try
            {
                Rectangle rect = template.FindName("ShimmerRect", btn) as Rectangle;
                if (rect == null) return;

                TransformGroup tg = rect.RenderTransform as TransformGroup;
                if (tg == null || tg.IsFrozen || tg.Children.Count < 2 || tg.Children[1].IsFrozen)
                {
                    tg = new TransformGroup();
                    tg.Children.Add(new SkewTransform(-20, 0));
                    tg.Children.Add(new TranslateTransform(-90, 0));
                    rect.RenderTransform = tg;
                }

                TranslateTransform tt = tg.Children[1] as TranslateTransform;
                if (tt == null || tt.IsFrozen) return;

                rect.Opacity = 1.0;
                double targetX = Math.Max(180.0, btn.ActualWidth + 70.0);
                DoubleAnimation sweep = new DoubleAnimation(-80.0, targetX, TimeSpan.FromMilliseconds(360))
                {
                    EasingFunction = SharedEaseOut
                };
                tt.BeginAnimation(TranslateTransform.XProperty, sweep);
            }
            catch { }
        }

        public static Button CreateSecondaryButton(string text, Action onClick, double width = double.NaN, double height = 36)
        {
            var btn = new Button
            {
                Content = text,
                Width = width,
                Height = height,
                Background = ThemeColors.DefaultGlassCardBrush,
                Foreground = ThemeColors.TextPrimaryBrush,
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                BorderThickness = new Thickness(1),
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                Cursor = Cursors.Hand,
                Padding = new Thickness(16, 0, 16, 0),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(1.0, 1.0)
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            template.VisualTree = border;
            btn.Template = template;

            btn.MouseEnter += (s, e) =>
            {
                btn.Background = ThemeColors.HoverGlassCardBrush;
                btn.BorderBrush = ThemeColors.HoverCyanBorderBrush;
                AnimateScale(btn, 1.02, 130);
            };
            btn.MouseLeave += (s, e) =>
            {
                btn.Background = ThemeColors.DefaultGlassCardBrush;
                btn.BorderBrush = ThemeColors.DefaultGlassBorderBrush;
                AnimateScale(btn, 1.0, 150);
            };
            btn.PreviewMouseLeftButtonDown += (s, e) => AnimateScale(btn, 0.96, 70);
            btn.PreviewMouseLeftButtonUp += (s, e) => AnimateScale(btn, 1.02, 100);

            if (onClick != null)
            {
                btn.Click += (s, e) => onClick();
            }

            return btn;
        }

        public static void StyleInputControl(Control ctrl)
        {
            if (ctrl == null) return;
            ctrl.Background = ThemeColors.CardHoverBrush;
            ctrl.BorderBrush = ThemeColors.InsetGlassBorderBrush;
            ctrl.Foreground = ThemeColors.TextPrimaryBrush;
        }

        public static CheckBox CreateToggle(string labelText, bool isChecked, Action<bool> onToggle)
        {
            var cb = new CheckBox
            {
                Content = labelText,
                IsChecked = isChecked,
                Foreground = ThemeColors.TextPrimaryBrush,
                FontSize = 13,
                Cursor = Cursors.Hand,
                VerticalContentAlignment = VerticalAlignment.Center
            };

            Color offColor = Color.FromArgb(0x66, 0x3A, 0x45, 0x5E);
            Color onColor = ThemeColors.AccentCyanColor;
            Color knobOnColor = Color.FromRgb(0x06, 0x10, 0x1A);

            ControlTemplate tpl = new ControlTemplate(typeof(CheckBox));
            FrameworkElementFactory root = new FrameworkElementFactory(typeof(StackPanel));
            root.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);

            FrameworkElementFactory track = new FrameworkElementFactory(typeof(Border));
            track.Name = "Track";
            track.SetValue(Border.WidthProperty, 44.0);
            track.SetValue(Border.HeightProperty, 24.0);
            track.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            track.SetValue(Border.BorderBrushProperty, ThemeColors.InsetGlassBorderBrush);
            track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            track.SetValue(Border.MarginProperty, new Thickness(0, 0, 10, 0));
            track.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);

            FrameworkElementFactory knobCanvas = new FrameworkElementFactory(typeof(Canvas));
            knobCanvas.SetValue(Canvas.WidthProperty, 42.0);
            knobCanvas.SetValue(Canvas.HeightProperty, 22.0);

            FrameworkElementFactory knob = new FrameworkElementFactory(typeof(Ellipse));
            knob.Name = "Knob";
            knob.SetValue(Ellipse.WidthProperty, 16.0);
            knob.SetValue(Ellipse.HeightProperty, 16.0);
            knob.SetValue(Canvas.TopProperty, 3.0);
            knob.SetValue(Canvas.LeftProperty, 3.0);

            knobCanvas.AppendChild(knob);
            track.AppendChild(knobCanvas);
            root.AppendChild(track);

            FrameworkElementFactory content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            root.AppendChild(content);

            tpl.VisualTree = root;
            cb.Template = tpl;

            Action<bool, bool> applyToggleVisual = (state, animate) =>
            {
                if (!cb.IsLoaded) return;
                try
                {
                    Border trackEl = tpl.FindName("Track", cb) as Border;
                    Ellipse knobEl = tpl.FindName("Knob", cb) as Ellipse;
                    if (trackEl == null || knobEl == null) return;

                    SolidColorBrush trackBrush = trackEl.Background as SolidColorBrush;
                    if (trackBrush == null || trackBrush.IsFrozen)
                    {
                        trackBrush = new SolidColorBrush(state ? onColor : offColor);
                        trackEl.Background = trackBrush;
                    }

                    SolidColorBrush knobBrush = knobEl.Fill as SolidColorBrush;
                    if (knobBrush == null || knobBrush.IsFrozen)
                    {
                        knobBrush = new SolidColorBrush(state ? knobOnColor : Colors.White);
                        knobEl.Fill = knobBrush;
                    }

                    TranslateTransform kt = knobEl.RenderTransform as TranslateTransform;
                    if (kt == null || kt.IsFrozen)
                    {
                        kt = new TranslateTransform(state ? 20.0 : 0.0, 0.0);
                        knobEl.RenderTransform = kt;
                    }

                    if (!animate)
                    {
                        kt.BeginAnimation(TranslateTransform.XProperty, null);
                        kt.X = state ? 20.0 : 0.0;
                        trackBrush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                        trackBrush.Color = state ? onColor : offColor;
                        knobBrush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                        knobBrush.Color = state ? knobOnColor : Colors.White;
                        return;
                    }

                    DoubleAnimation slide = new DoubleAnimation(state ? 20.0 : 0.0, TimeSpan.FromMilliseconds(180))
                    {
                        EasingFunction = SharedSpringOut
                    };
                    ColorAnimation trackAnim = new ColorAnimation(state ? onColor : offColor, TimeSpan.FromMilliseconds(160))
                    {
                        EasingFunction = SharedEaseOut
                    };
                    ColorAnimation knobColorAnim = new ColorAnimation(state ? knobOnColor : Colors.White, TimeSpan.FromMilliseconds(160))
                    {
                        EasingFunction = SharedEaseOut
                    };

                    kt.BeginAnimation(TranslateTransform.XProperty, slide);
                    trackBrush.BeginAnimation(SolidColorBrush.ColorProperty, trackAnim);
                    knobBrush.BeginAnimation(SolidColorBrush.ColorProperty, knobColorAnim);
                }
                catch { }
            };

            cb.Loaded += (s, e) => applyToggleVisual(cb.IsChecked == true, false);
            cb.Checked += (s, e) =>
            {
                applyToggleVisual(true, true);
                if (onToggle != null) onToggle(true);
            };
            cb.Unchecked += (s, e) =>
            {
                applyToggleVisual(false, true);
                if (onToggle != null) onToggle(false);
            };

            return cb;
        }

        public static void AnimateScale(UIElement element, double targetScale, int durationMs = 140)
        {
            if (element == null) return;
            ScaleTransform st = element.RenderTransform as ScaleTransform;
            if (st == null || st.IsFrozen)
            {
                st = new ScaleTransform(1.0, 1.0);
                element.RenderTransformOrigin = new Point(0.5, 0.5);
                element.RenderTransform = st;
            }

            DoubleAnimation anim = new DoubleAnimation(targetScale, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SharedEaseOut
            };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }

        public static void AnimateFadeSlideIn(UIElement element, double offsetY = 12, int durationMs = 170)
        {
            if (element == null) return;

            TranslateTransform tt = element.RenderTransform as TranslateTransform;
            if (tt == null || tt.IsFrozen)
            {
                tt = new TranslateTransform(0, offsetY);
                element.RenderTransform = tt;
            }

            element.Opacity = 0;

            DoubleAnimation fadeAnim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SharedEaseOut
            };
            DoubleAnimation slideAnim = new DoubleAnimation(offsetY, 0, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = SharedEaseOut
            };

            element.BeginAnimation(UIElement.OpacityProperty, fadeAnim);
            tt.BeginAnimation(TranslateTransform.YProperty, slideAnim);
        }
    }
}
