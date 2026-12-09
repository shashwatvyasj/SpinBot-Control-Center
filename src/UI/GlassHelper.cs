// GlassHelper.cs - Enables Windows 11 Acrylic/Mica frosted glass backdrop + rounded corners
// with seamless fallback to Windows 10 SetWindowCompositionAttribute acrylic blur.

using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SpinBotControlCenter.UI
{
    public enum GlassBackdropMode
    {
        Acrylic = 3, // DWMSBT_TRANSIENTWINDOW - true frosted glass blur (closest to Apple Liquid Glass)
        MicaAlt = 4, // DWMSBT_TABBEDWINDOW - deeper tinted glass
        Mica = 2     // DWMSBT_MAINWINDOW - subtle wallpaper tint
    }

    public static class GlassHelper
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        private const int DWMWCP_ROUND = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        /// <summary>
        /// Enables hardware-accelerated frosted glass on the WPF Window.
        /// Must be called on a Window with AllowsTransparency = false and Background = Brushes.Transparent.
        /// </summary>
        public static void EnableGlass(Window window, GlassBackdropMode mode = GlassBackdropMode.Acrylic)
        {
            if (window == null) return;

            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            // Ensure WPF HwndSource renders transparent pixels over the DWM glass surface
            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source != null && source.CompositionTarget != null)
            {
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
            }

            // Extend glass frame across entire client area
            MARGINS margins = new MARGINS
            {
                cxLeftWidth = -1,
                cxRightWidth = -1,
                cyTopHeight = -1,
                cyBottomHeight = -1
            };
            DwmExtendFrameIntoClientArea(hwnd, ref margins);

            // Enable dark/light frame and rounded corners
            SetThemeChrome(window, true);

            // Try Windows 11 22H2+ DWM System Backdrop (Build >= 22621)
            bool dwmApplied = false;
            if (Environment.OSVersion.Version.Build >= 22621)
            {
                int backdropType = (int)mode;
                int hr = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));
                if (hr == 0)
                {
                    dwmApplied = true;
                }
            }

            // Fallback to Windows 10 acrylic composition attribute if DWM backdrop is unavailable
            if (!dwmApplied)
            {
                AcrylicHelper.EnableAcrylic(window);
            }
        }

        public static void SetThemeChrome(Window window, bool isDark)
        {
            if (window == null) return;
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            int darkMode = isDark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

            int cornerPref = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

            int borderColor = isDark ? 0x00483B33 : 0x00E4DCD4;
            DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
        }

        public static void SetBackdropMode(Window window, GlassBackdropMode mode)
        {
            if (window == null) return;
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            if (Environment.OSVersion.Version.Build >= 22621)
            {
                int backdropType = (int)mode;
                DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdropType, sizeof(int));
            }
            else
            {
                AcrylicHelper.EnableAcrylic(window);
            }
        }
    }
}
