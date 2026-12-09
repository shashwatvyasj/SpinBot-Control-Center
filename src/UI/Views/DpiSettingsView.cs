using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using SpinBotControlCenter.Hardware;
using SpinBotControlCenter.Models;
using SpinBotControlCenter.Profiles;

namespace SpinBotControlCenter.UI.Views
{
    public class DpiSettingsView : UserControl
    {
        private readonly ProfileManager _profileManager;

        private Slider _sliderPointerSpeed;
        private TextBlock _tbPointerSpeedVal;
        private Slider _sliderSoftwareMultiplier;
        private TextBlock _tbMultiplierVal;
        private CheckBox _cbEnhancePrecision;
        private Slider _sliderScrollLines;
        private TextBlock _tbScrollLinesVal;
        private Slider _sliderScrollChars;
        private TextBlock _tbScrollCharsVal;
        private CheckBox _cbScrollOnePage;
        private bool _isLoadingProfile = false;

        public DpiSettingsView(ProfileManager profileManager)
        {
            _profileManager = profileManager;

            BuildUI();

            _profileManager.OnActiveProfileChanged += p =>
            {
                Dispatcher.BeginInvoke((Action)(() => LoadProfileSettings(p)));
            };
        }

        private void BuildUI()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainStack = new StackPanel { Margin = new Thickness(32, 28, 32, 32) };

            mainStack.Children.Add(UiHelper.CreateTitle("DPI & Sensor Customization"));
            mainStack.Children.Add(UiHelper.CreateSubtitle("Configure hardware sensor preset stages, Windows cursor velocity, and precision scaling"));

            // 1. Honesty & Protocol Disclosure Banner
            var banner = new Border
            {
                Background = ThemeColors.SubtlePanelGlassBrush,
                BorderBrush = ThemeColors.DefaultGlassBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 20)
            };
            var bStack = new StackPanel();
            bStack.Children.Add(new TextBlock
            {
                Text = "HARDWARE ARCHITECTURE NOTE: SENSOR DPI VS. POINTER SPEED",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 4)
            });
            bStack.Children.Add(new TextBlock
            {
                Text = "The SpinBot Clutch 500 contains an internal optical sensor with 6 factory hardware stages. Hardware DPI is stepped by pressing the physical DPI button behind the scroll wheel. Real-time fine tuning, pointer velocity, and acceleration are controlled below through Windows SystemParametersInfo and saved into your active profile.",
                FontSize = 11,
                Foreground = ThemeColors.TextSecondaryBrush,
                TextWrapping = TextWrapping.Wrap
            });
            banner.Child = bStack;
            mainStack.Children.Add(banner);

            // 2. Hardware Sensor Presets Visualizer
            mainStack.Children.Add(UiHelper.CreateTitle("Hardware Optical Sensor Stages (Physical Button)", 16));
            mainStack.Children.Add(UiHelper.CreateSubtitle("Pressing the top DPI button cycles sequentially through these onboard presets:", 12));

            var stagesGrid = new UniformGrid { Columns = 6, Margin = new Thickness(0, 0, 0, 24) };
            var stages = new[]
            {
                new { Stage = 1, Dpi = 800, Color = "#10B981", Desc = "Sniper / Precision" },
                new { Stage = 2, Dpi = 1200, Color = "#3B82F6", Desc = "Standard Office" },
                new { Stage = 3, Dpi = 1600, Color = "#00E5FF", Desc = "Balanced (Default)" },
                new { Stage = 4, Dpi = 2400, Color = "#F59E0B", Desc = "Fast Action Gaming" },
                new { Stage = 5, Dpi = 3200, Color = "#EC4899", Desc = "High-Res 1440p" },
                new { Stage = 6, Dpi = 4800, Color = "#8B5CF6", Desc = "Max Speed 4K" }
            };

            foreach (var st in stages)
            {
                stagesGrid.Children.Add(CreateStageCard(st.Stage, st.Dpi, st.Color, st.Desc));
            }
            mainStack.Children.Add(stagesGrid);

            // 3. Windows Cursor Speed (Live SystemParametersInfo)
            var configCard = UiHelper.CreateCard(12, new Thickness(24));
            var cfgStack = new StackPanel();

            cfgStack.Children.Add(new TextBlock
            {
                Text = "Windows Pointer Speed (System-Level Calibration)",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 4)
            });
            cfgStack.Children.Add(new TextBlock
            {
                Text = "Calibrate cursor movement speed in Windows (1 = Slowest, 10 = Normal 1:1, 20 = Fastest)",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                Margin = new Thickness(0, 0, 0, 16)
            });

            // Slider Row
            var sliderGrid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            sliderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sliderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

            _sliderPointerSpeed = new Slider
            {
                Minimum = 1,
                Maximum = 20,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Value = PointerSpeedManager.GetWindowsPointerSpeed(),
                VerticalAlignment = VerticalAlignment.Center
            };
            _sliderPointerSpeed.ValueChanged += (s, e) =>
            {
                int val = (int)_sliderPointerSpeed.Value;
                if (_tbPointerSpeedVal != null) _tbPointerSpeedVal.Text = val.ToString();
                if (_isLoadingProfile) return;

                var cur = _profileManager.ActiveProfile;
                if (cur != null) cur.WindowsPointerSpeed = val;
                System.Threading.ThreadPool.QueueUserWorkItem(st =>
                {
                    PointerSpeedManager.SetWindowsPointerSpeed(val);
                    _profileManager.SaveToDisk();
                });
            };
            sliderGrid.Children.Add(_sliderPointerSpeed);

            _tbPointerSpeedVal = new TextBlock
            {
                Text = ((int)_sliderPointerSpeed.Value).ToString(),
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_tbPointerSpeedVal, 1);
            sliderGrid.Children.Add(_tbPointerSpeedVal);
            cfgStack.Children.Add(sliderGrid);

            // Enhance Pointer Precision Checkbox
            _cbEnhancePrecision = UiHelper.CreateToggle("Enhance Pointer Precision (Windows Mouse Acceleration)", PointerSpeedManager.GetEnhancePointerPrecision(), isChecked =>
            {
                if (_isLoadingProfile) return;
                PointerSpeedManager.SetEnhancePointerPrecision(isChecked);
                var cur = _profileManager.ActiveProfile;
                if (cur != null)
                {
                    cur.EnhancePointerPrecision = isChecked;
                    _profileManager.SaveToDisk();
                }
            });
            _cbEnhancePrecision.Margin = new Thickness(0, 0, 0, 20);
            cfgStack.Children.Add(_cbEnhancePrecision);

            // Fine Software Sensitivity Multiplier
            cfgStack.Children.Add(new TextBlock
            {
                Text = "Software Sensitivity Multiplier",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 4)
            });
            cfgStack.Children.Add(new TextBlock
            {
                Text = "Profile multiplier for sub-pixel sniper precision (0.25x - 4.0x)",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var multGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            multGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            multGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

            _sliderSoftwareMultiplier = new Slider
            {
                Minimum = 0.25,
                Maximum = 4.0,
                TickFrequency = 0.05,
                Value = 1.0,
                VerticalAlignment = VerticalAlignment.Center
            };
            _sliderSoftwareMultiplier.ValueChanged += (s, e) =>
            {
                double val = Math.Round(_sliderSoftwareMultiplier.Value, 2);
                if (_tbMultiplierVal != null) _tbMultiplierVal.Text = val.ToString("0.00") + "x";
                if (_isLoadingProfile) return;

                var cur = _profileManager.ActiveProfile;
                if (cur != null)
                {
                    cur.SoftwareSensitivityMultiplier = val;
                    _profileManager.SaveToDisk();
                }
            };
            multGrid.Children.Add(_sliderSoftwareMultiplier);

            _tbMultiplierVal = new TextBlock
            {
                Text = "1.00x",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentGreenBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_tbMultiplierVal, 1);
            multGrid.Children.Add(_tbMultiplierVal);
            cfgStack.Children.Add(multGrid);

            configCard.Child = cfgStack;
            mainStack.Children.Add(configCard);

            // 3b. Mouse Scrolling Sensitivity Levers (Vertical + Horizontal + One-Screen Toggle)
            var scrollCard = UiHelper.CreateCard(14, new Thickness(24));
            var scStack = new StackPanel();

            scStack.Children.Add(new TextBlock
            {
                Text = "Mouse Scrolling Sensitivity (Wheel Speed Calibration)",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 4)
            });
            scStack.Children.Add(new TextBlock
            {
                Text = "Adjust how many lines or characters Windows scrolls per scroll-wheel notch, saved per profile",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                Margin = new Thickness(0, 0, 0, 16)
            });

            // Vertical Scroll Lines Lever
            bool initOnePage;
            int initLines = PointerSpeedManager.GetWheelScrollLines(out initOnePage);
            scStack.Children.Add(new TextBlock
            {
                Text = "Vertical Scroll Speed (Lines per Notch)",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 6)
            });

            var vScrollGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            vScrollGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            vScrollGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });

            _sliderScrollLines = new Slider
            {
                Minimum = 1,
                Maximum = 20,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Value = initLines,
                IsEnabled = !initOnePage,
                VerticalAlignment = VerticalAlignment.Center
            };
            _sliderScrollLines.ValueChanged += (s, e) =>
            {
                int val = (int)_sliderScrollLines.Value;
                if (_tbScrollLinesVal != null) _tbScrollLinesVal.Text = val + " lines";
                if (_isLoadingProfile) return;

                var cur = _profileManager.ActiveProfile;
                bool oneScreen = cur != null ? cur.ScrollOneScreenAtATime : false;
                if (cur != null) cur.WheelScrollLines = val;
                System.Threading.ThreadPool.QueueUserWorkItem(st =>
                {
                    PointerSpeedManager.SetWheelScrollLines(val, oneScreen);
                    _profileManager.SaveToDisk();
                });
            };
            vScrollGrid.Children.Add(_sliderScrollLines);

            _tbScrollLinesVal = new TextBlock
            {
                Text = initOnePage ? "1 Page" : (initLines + " lines"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_tbScrollLinesVal, 1);
            vScrollGrid.Children.Add(_tbScrollLinesVal);
            scStack.Children.Add(vScrollGrid);

            // Quick Vertical Scroll Presets
            var presetRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            var presets = new[]
            {
                new { Label = "Precision (1)", Lines = 1 },
                new { Label = "Standard (3)", Lines = 3 },
                new { Label = "Fast (6)", Lines = 6 },
                new { Label = "Turbo (12)", Lines = 12 }
            };
            foreach (var pr in presets)
            {
                int targetLines = pr.Lines;
                var pBtn = UiHelper.CreateSecondaryButton(pr.Label, () =>
                {
                    if (_cbScrollOnePage != null) _cbScrollOnePage.IsChecked = false;
                    if (_sliderScrollLines != null) _sliderScrollLines.Value = targetLines;
                }, double.NaN, 28);
                pBtn.FontSize = 11;
                pBtn.Margin = new Thickness(0, 0, 8, 0);
                presetRow.Children.Add(pBtn);
            }
            scStack.Children.Add(presetRow);

            // One Screen at a Time Toggle
            _cbScrollOnePage = UiHelper.CreateToggle("Scroll One Full Screen at a Time (Page-by-Page)", initOnePage, isChecked =>
            {
                if (_sliderScrollLines != null) _sliderScrollLines.IsEnabled = !isChecked;
                if (_tbScrollLinesVal != null)
                {
                    _tbScrollLinesVal.Text = isChecked ? "1 Page" : ((int)_sliderScrollLines.Value + " lines");
                }
                if (_isLoadingProfile) return;

                var cur = _profileManager.ActiveProfile;
                int lines = cur != null ? cur.WheelScrollLines : (int)_sliderScrollLines.Value;
                PointerSpeedManager.SetWheelScrollLines(lines, isChecked);
                if (cur != null)
                {
                    cur.ScrollOneScreenAtATime = isChecked;
                    _profileManager.SaveToDisk();
                }
            });
            _cbScrollOnePage.Margin = new Thickness(0, 0, 0, 18);
            scStack.Children.Add(_cbScrollOnePage);

            // Horizontal Scroll Chars Lever
            int initChars = PointerSpeedManager.GetWheelScrollChars();
            scStack.Children.Add(new TextBlock
            {
                Text = "Horizontal Scroll Speed (Characters per Notch)",
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 6)
            });

            var hScrollGrid = new Grid();
            hScrollGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hScrollGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });

            _sliderScrollChars = new Slider
            {
                Minimum = 1,
                Maximum = 20,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                Value = initChars,
                VerticalAlignment = VerticalAlignment.Center
            };
            _sliderScrollChars.ValueChanged += (s, e) =>
            {
                int val = (int)_sliderScrollChars.Value;
                if (_tbScrollCharsVal != null) _tbScrollCharsVal.Text = val + " chars";
                if (_isLoadingProfile) return;

                PointerSpeedManager.SetWheelScrollChars(val);
                var cur = _profileManager.ActiveProfile;
                if (cur != null)
                {
                    cur.WheelScrollChars = val;
                    _profileManager.SaveToDisk();
                }
            };
            hScrollGrid.Children.Add(_sliderScrollChars);

            _tbScrollCharsVal = new TextBlock
            {
                Text = initChars + " chars",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentGreenBrush,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(_tbScrollCharsVal, 1);
            hScrollGrid.Children.Add(_tbScrollCharsVal);
            scStack.Children.Add(hScrollGrid);

            scrollCard.Child = scStack;
            mainStack.Children.Add(scrollCard);

            // 4. Interactive Test Pad
            mainStack.Children.Add(UiHelper.CreateTitle("Live Sensitivity Test Pad", 16));
            var padCard = UiHelper.CreateCard(14, new Thickness(16));
            padCard.Height = 120;
            padCard.Background = ThemeColors.SubtlePanelGlassBrush;

            var padStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            padStack.Children.Add(new TextBlock
            {
                Text = "Move your mouse cursor around this area to feel the response curve",
                FontSize = 12,
                Foreground = ThemeColors.TextMutedBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            });
            padStack.Children.Add(new TextBlock
            {
                Text = "[ Interactive Testing Surface ]",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            padCard.Child = padStack;
            mainStack.Children.Add(padCard);

            scroll.Content = mainStack;
            this.Content = scroll;

            if (_profileManager.ActiveProfile != null)
            {
                LoadProfileSettings(_profileManager.ActiveProfile);
            }
        }

        private Border CreateStageCard(int stage, int dpi, string colorHex, string desc)
        {
            var card = UiHelper.CreateCard(8, new Thickness(12, 10, 12, 10));
            card.Margin = new Thickness(0, 0, 8, 0);

            var stack = new StackPanel();

            var colorPill = new Border
            {
                Width = 20,
                Height = 4,
                CornerRadius = new CornerRadius(2),
                Background = ThemeColors.HexToBrush(colorHex),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 6)
            };
            stack.Children.Add(colorPill);

            stack.Children.Add(new TextBlock
            {
                Text = "Stage " + stage,
                FontSize = 11,
                Foreground = ThemeColors.TextMutedBrush,
                Margin = new Thickness(0, 0, 0, 2)
            });

            stack.Children.Add(new TextBlock
            {
                Text = dpi + " DPI",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 4)
            });

            stack.Children.Add(new TextBlock
            {
                Text = desc,
                FontSize = 10,
                Foreground = ThemeColors.TextSecondaryBrush
            });

            card.Child = stack;
            return card;
        }

        private void LoadProfileSettings(Profile p)
        {
            if (p == null) return;
            _isLoadingProfile = true;
            try
            {
                if (_sliderPointerSpeed != null) _sliderPointerSpeed.Value = p.WindowsPointerSpeed;
                if (_tbPointerSpeedVal != null) _tbPointerSpeedVal.Text = p.WindowsPointerSpeed.ToString();
                if (_cbEnhancePrecision != null) _cbEnhancePrecision.IsChecked = p.EnhancePointerPrecision;
                if (_sliderSoftwareMultiplier != null) _sliderSoftwareMultiplier.Value = p.SoftwareSensitivityMultiplier;
                if (_tbMultiplierVal != null) _tbMultiplierVal.Text = p.SoftwareSensitivityMultiplier.ToString("0.00") + "x";

                if (_sliderScrollLines != null)
                {
                    _sliderScrollLines.Value = Math.Max(1, Math.Min(20, p.WheelScrollLines > 0 ? p.WheelScrollLines : 3));
                    _sliderScrollLines.IsEnabled = !p.ScrollOneScreenAtATime;
                }
                if (_cbScrollOnePage != null) _cbScrollOnePage.IsChecked = p.ScrollOneScreenAtATime;
                if (_tbScrollLinesVal != null)
                {
                    _tbScrollLinesVal.Text = p.ScrollOneScreenAtATime ? "1 Page" : ((p.WheelScrollLines > 0 ? p.WheelScrollLines : 3) + " lines");
                }
                if (_sliderScrollChars != null) _sliderScrollChars.Value = Math.Max(1, Math.Min(20, p.WheelScrollChars > 0 ? p.WheelScrollChars : 3));
                if (_tbScrollCharsVal != null) _tbScrollCharsVal.Text = (p.WheelScrollChars > 0 ? p.WheelScrollChars : 3) + " chars";
            }
            finally
            {
                _isLoadingProfile = false;
            }
        }
    }
}
