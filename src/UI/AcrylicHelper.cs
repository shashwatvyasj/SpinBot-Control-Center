// AcrylicHelper.cs - Enables Windows 10+ acrylic blur via SetWindowCompositionAttribute
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SpinBotControlCenter.UI
{
    public static class AcrylicHelper
    {
        private enum AccentState
        {
            ACCENT_DISABLED = 0,
            ACCENT_ENABLE_GRADIENT = 1,
            ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
            ACCENT_ENABLE_BLURBEHIND = 3,
            ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
            ACCENT_ENABLE_HOSTBACKDROP = 5,
            ACCENT_INVALID_STATE = 6
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public AccentState AccentState;
            public uint AccentFlags;
            public uint GradientColor; // AABBGGRR format
            public uint AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        private const int WCA_ACCENT_POLICY = 19;

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        /// <summary>
        /// Enables acrylic blur behind the specified WPF window.
        /// Returns true when SetWindowCompositionAttribute succeeds (non-zero).
        /// </summary>
        public static bool EnableAcrylic(Window window, Color? tintColor = null)
        {
            if (window == null) return false;

            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return false;

            Color bg = tintColor.HasValue ? tintColor.Value : ThemeColors.BackgroundColor;
            byte alpha = tintColor.HasValue ? tintColor.Value.A : (byte)0x88;
            uint gradientColor = (uint)((alpha << 24) | (bg.B << 16) | (bg.G << 8) | bg.R);

            AccentPolicy accent = new AccentPolicy
            {
                AccentState = AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                AccentFlags = 2, // Draw all borders
                GradientColor = gradientColor,
                AnimationId = 0
            };

            int accentStructSize = Marshal.SizeOf(accent);
            IntPtr accentPtr = Marshal.AllocHGlobal(accentStructSize);
            try
            {
                Marshal.StructureToPtr(accent, accentPtr, false);
                WindowCompositionAttributeData data = new WindowCompositionAttributeData
                {
                    Attribute = WCA_ACCENT_POLICY,
                    SizeOfData = accentStructSize,
                    Data = accentPtr
                };
                int result = SetWindowCompositionAttribute(hwnd, ref data);
                return result != 0;
            }
            finally
            {
                Marshal.FreeHGlobal(accentPtr);
            }
        }
    }
}
