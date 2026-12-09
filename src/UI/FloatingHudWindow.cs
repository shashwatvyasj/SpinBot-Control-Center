using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SpinBotControlCenter.UI
{
    public class FloatingHudWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        private readonly DispatcherTimer _hideTimer;
        private Border _pillBorder;
        private TextBlock _tbIcon;
        private TextBlock _tbTitle;
        private TextBlock _tbSubtitle;
        private Grid _barContainer;
        private Border _barFill;
        private bool _isHudVisible = false;

        public bool IsHudEnabled { get; set; }

        public FloatingHudWindow()
        {
            IsHudEnabled = true;

            this.Width = 310;
            this.Height = 74;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ShowActivated = false;
            this.ResizeMode = ResizeMode.NoResize;
            this.IsHitTestVisible = false;

            BuildUI();

            this.SourceInitialized += (s, e) =>
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                    SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
                }
            };

            _hideTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _hideTimer.Interval = TimeSpan.FromMilliseconds(1350);
            _hideTimer.Tick += (s, e) =>
            {
                _hideTimer.Stop();
                FadeOutAndHide();
            };
        }

        private void BuildUI()
        {
            _pillBorder = new Border
            {
                CornerRadius = new CornerRadius(20),
                Background = ThemeColors.CreateGlassCardBrush(Color.FromRgb(0x0B, 0x18, 0x0E), true),
                BorderBrush = ThemeColors.HoverCyanBorderBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(4),
                Opacity = 0,
                RenderTransform = new TranslateTransform(0, 14)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var iconCircle = new Border
            {
                Width = 38,
                Height = 38,
                CornerRadius = new CornerRadius(19),
                Background = new SolidColorBrush(Color.FromArgb(0x46, 0x49, 0x71, 0x4D)),
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            _tbIcon = new TextBlock
            {
                Text = "☀",
                FontSize = 18,
                Foreground = ThemeColors.AccentCyanBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            iconCircle.Child = _tbIcon;
            grid.Children.Add(iconCircle);

            var rightStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

            var topRow = new Grid();
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _tbTitle = new TextBlock
            {
                Text = "Screen Brightness",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush
            };
            topRow.Children.Add(_tbTitle);

            _tbSubtitle = new TextBlock
            {
                Text = "75%",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(_tbSubtitle, 1);
            topRow.Children.Add(_tbSubtitle);

            rightStack.Children.Add(topRow);

            _barContainer = new Grid
            {
                Height = 6,
                Margin = new Thickness(0, 8, 0, 0)
            };
            var barTrack = new Border
            {
                CornerRadius = new CornerRadius(3),
                Background = new SolidColorBrush(Color.FromArgb(0x38, 0x83, 0x9D, 0x73))
            };
            _barFill = new Border
            {
                CornerRadius = new CornerRadius(3),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 100,
                Background = ThemeColors.PrimaryGlassButtonBrush
            };
            _barContainer.Children.Add(barTrack);
            _barContainer.Children.Add(_barFill);
            rightStack.Children.Add(_barContainer);

            Grid.SetColumn(rightStack, 1);
            grid.Children.Add(rightStack);

            _pillBorder.Child = grid;
            this.Content = _pillBorder;
        }

        public void ShowFeedback(string icon, string title, string subtitle, int? percent)
        {
            if (!IsHudEnabled) return;

            Dispatcher.BeginInvoke((Action)(() =>
            {
                if (!IsHudEnabled) return;

                PositionBottomCenter();

                _tbIcon.Text = string.IsNullOrEmpty(icon) ? "⚡" : icon;
                _tbTitle.Text = title ?? "SpinBot";

                if (percent.HasValue)
                {
                    int pct = Math.Max(0, Math.Min(100, percent.Value));
                    _tbSubtitle.Text = pct + "%";
                    _barContainer.Visibility = Visibility.Visible;

                    double targetWidth = Math.Max(4.0, (216.0 * pct) / 100.0);
                    DoubleAnimation barAnim = new DoubleAnimation(targetWidth, TimeSpan.FromMilliseconds(95))
                    {
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };
                    Timeline.SetDesiredFrameRate(barAnim, 90);
                    _barFill.BeginAnimation(FrameworkElement.WidthProperty, barAnim);
                }
                else
                {
                    _tbSubtitle.Text = subtitle ?? "";
                    _barContainer.Visibility = Visibility.Collapsed;
                }

                if (!_isHudVisible)
                {
                    _isHudVisible = true;
                    this.Show();
                    AnimateIn();
                }
                else
                {
                    // Keep visible cleanly if already showing
                    _pillBorder.BeginAnimation(UIElement.OpacityProperty, null);
                    _pillBorder.Opacity = 1.0;
                }

                _hideTimer.Stop();
                _hideTimer.Start();
            }));
        }

        private void PositionBottomCenter()
        {
            Rect workArea = SystemParameters.WorkArea;
            this.Left = workArea.Left + (workArea.Width - this.Width) / 2.0;
            this.Top = workArea.Bottom - this.Height - 36.0;
        }

        private void AnimateIn()
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            ease.Freeze();

            DoubleAnimation fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(150)) { EasingFunction = ease };
            DoubleAnimation slide = new DoubleAnimation(14.0, 0.0, TimeSpan.FromMilliseconds(170)) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(fade, 90);
            Timeline.SetDesiredFrameRate(slide, 90);

            _pillBorder.BeginAnimation(UIElement.OpacityProperty, fade);
            TranslateTransform tt = _pillBorder.RenderTransform as TranslateTransform;
            if (tt != null)
            {
                tt.BeginAnimation(TranslateTransform.YProperty, slide);
            }
        }

        private void FadeOutAndHide()
        {
            CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseIn };
            ease.Freeze();

            DoubleAnimation fade = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease };
            Timeline.SetDesiredFrameRate(fade, 90);
            fade.Completed += (s, e) =>
            {
                if (!_hideTimer.IsEnabled)
                {
                    _isHudVisible = false;
                    this.Hide();
                }
            };
            _pillBorder.BeginAnimation(UIElement.OpacityProperty, fade);
        }
    }
}
