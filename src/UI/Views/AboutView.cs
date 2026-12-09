using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpinBotControlCenter.UI.Views
{
    public class AboutView : UserControl
    {
        public AboutView()
        {
            BuildUI();
        }

        private void BuildUI()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var mainStack = new StackPanel { Margin = new Thickness(32, 28, 32, 32) };

            mainStack.Children.Add(UiHelper.CreateTitle("About SpinBot Control Center"));
            mainStack.Children.Add(UiHelper.CreateSubtitle("High-performance Dark Liquid Glass suite engineered for SpinBot Clutch 500 Wireless"));

            // 1. App Summary Card
            var appCard = UiHelper.CreateCard(14, new Thickness(24));
            var aStack = new StackPanel();

            var appTitle = new TextBlock
            {
                Text = "SpinBot Control Center",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.TextPrimaryBrush,
                Margin = new Thickness(0, 0, 0, 6)
            };
            aStack.Children.Add(appTitle);

            var versionPill = UiHelper.CreateBadge("VERSION 2.0 • LIQUID GLASS EDITION", ThemeColors.CardActiveBrush, ThemeColors.AccentCyanBrush, 11);
            versionPill.Margin = new Thickness(0, 0, 0, 16);
            aStack.Children.Add(versionPill);

            var aDesc = new TextBlock
            {
                Text = "SpinBot Control Center delivers a fast, zero-lag customization experience specifically tailored for the SpinBot Clutch 500 Wireless mouse.\n\n" +
                       "Includes real-time Windows hardware inspection, Hold+Scroll Brightness & Volume gestures, Multi-Trigger remapping (Single-Click, Double-Click, Long-Press & 2-Button Chords), toggleable Floating Glass HUD, mouse scroll speed levers, macro automation, and automatic app-specific profile switching.",
                FontSize = 13,
                Foreground = ThemeColors.TextSecondaryBrush,
                LineHeight = 20,
                TextWrapping = TextWrapping.Wrap
            };
            aStack.Children.Add(aDesc);

            appCard.Child = aStack;
            mainStack.Children.Add(appCard);

            // 1.5. Author & Creator Credits Card
            var creditCard = UiHelper.CreateCard(14, new Thickness(24));
            var cStack = new StackPanel();

            cStack.Children.Add(new TextBlock
            {
                Text = "CREATED & ENGINEERED BY SHASHWAT VYAS",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentGreenBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            cStack.Children.Add(new TextBlock
            {
                Text = "Designed and built independently by Shashwat Vyas for the SpinBot Clutch 500 Wireless gaming mouse.\n" +
                       "GitHub: https://github.com/shashwatvyasj   •   Instagram: https://www.instagram.com/shashwat2865/",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                LineHeight = 19,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 14)
            });

            var linksRow = new StackPanel { Orientation = Orientation.Horizontal };
            linksRow.Children.Add(UiHelper.CreatePrimaryButton("GitHub (@shashwatvyasj)", () => OpenUrl("https://github.com/shashwatvyasj"), 185));
            linksRow.Children.Add(new Border { Width = 12 });
            linksRow.Children.Add(UiHelper.CreateSecondaryButton("Instagram (@shashwat2865)", () => OpenUrl("https://www.instagram.com/shashwat2865/"), 195));
            cStack.Children.Add(linksRow);

            creditCard.Child = cStack;
            mainStack.Children.Add(creditCard);

            // 2. The Zero-Deception Hardware Engineering Guarantee
            var pledgeCard = UiHelper.CreateCard(14, new Thickness(24));
            var pStack = new StackPanel();

            pStack.Children.Add(new TextBlock
            {
                Text = "THE ZERO-DECEPTION ENGINEERING GUARANTEE",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentGreenBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var pText = new TextBlock
            {
                Text = "1. Pure Hardware Honesty: We never pretend a hardware setting has changed when it has not.\n" +
                       "2. Sensor DPI vs. Pointer Speed: Hardware sensor presets (800-4800 DPI) and Windows cursor/scroll velocity are clearly distinguished and independently calibrated.\n" +
                       "3. RGB Architecture: Fixed firmware lighting modes are accurately documented without fabricating non-existent EEPROM write commands.\n" +
                       "4. Device Safety: All remapping operates through standard, non-blocking Windows APIs without requiring risky third-party kernel drivers.",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                LineHeight = 19,
                TextWrapping = TextWrapping.Wrap
            };
            pStack.Children.Add(pText);

            pledgeCard.Child = pStack;
            mainStack.Children.Add(pledgeCard);

            // 3. Quick Start Tips
            var tipsCard = UiHelper.CreateCard(14, new Thickness(24));
            var tStack = new StackPanel();

            tStack.Children.Add(new TextBlock
            {
                Text = "QUICK START & GESTURE GUIDE",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeColors.AccentCyanBrush,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var tText = new TextBlock
            {
                Text = "• Hold + Scroll Gestures: Hold Backward + Scroll for System Volume, or Forward + Scroll for Screen Brightness.\n" +
                       "• Multi-Trigger Studio: Assign Single-Click, Double-Click, Long-Press, and 2-Button Chords (like Back + Right) in 'Button Customization'.\n" +
                       "• Scroll & Pointer Levers: Fine-tune Windows pointer speed and scroll wheel lines/notch in 'DPI Settings'.\n" +
                       "• Glass Tints & Backdrop: Click the top-right titlebar pills to cycle Liquid Glass tint colors and Mica/Frosted backdrop modes.\n" +
                       "• Background Service: Closing the window minimizes quietly to your Windows system tray.",
                FontSize = 12,
                Foreground = ThemeColors.TextSecondaryBrush,
                LineHeight = 19,
                TextWrapping = TextWrapping.Wrap
            };
            tStack.Children.Add(tText);

            tipsCard.Child = tStack;
            mainStack.Children.Add(tipsCard);

            scroll.Content = mainStack;
            this.Content = scroll;
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
            }
        }
    }
}
