using System;
using System.Runtime.InteropServices;

namespace SpinBotControlCenter.Hardware
{
    public class PointerSpeedManager
    {
        private const uint SPI_GETMOUSESPEED = 0x0070;
        private const uint SPI_SETMOUSESPEED = 0x0071;
        private const uint SPI_GETMOUSE = 0x0003;
        private const uint SPI_SETMOUSE = 0x0004;
        private const uint SPI_GETWHEELSCROLLLINES = 0x0068;
        private const uint SPI_SETWHEELSCROLLLINES = 0x0069;
        private const uint SPI_GETWHEELSCROLLCHARS = 0x006C;
        private const uint SPI_SETWHEELSCROLLCHARS = 0x006D;

        private const uint SPIF_UPDATEINIFILE = 0x01;
        // Avoid synchronous SPIF_SENDCHANGE which blocks on every hung top-level window
        private const uint SPIF_APPLY = SPIF_UPDATEINIFILE;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref int pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, [In, Out] int[] pvParam, uint fWinIni);

        public static int GetWindowsPointerSpeed()
        {
            try
            {
                int speed = 10;
                if (SystemParametersInfo(SPI_GETMOUSESPEED, 0, ref speed, 0))
                {
                    return Math.Max(1, Math.Min(20, speed));
                }
            }
            catch { }
            return 10;
        }

        public static bool SetWindowsPointerSpeed(int speed)
        {
            try
            {
                int clamped = Math.Max(1, Math.Min(20, speed));
                return SystemParametersInfo(SPI_SETMOUSESPEED, 0, (IntPtr)clamped, SPIF_APPLY);
            }
            catch
            {
                return false;
            }
        }

        public static bool GetEnhancePointerPrecision()
        {
            try
            {
                int[] mouseParams = new int[3];
                if (SystemParametersInfo(SPI_GETMOUSE, 0, mouseParams, 0))
                {
                    return mouseParams[2] != 0;
                }
            }
            catch { }
            return false;
        }

        public static bool SetEnhancePointerPrecision(bool enabled)
        {
            try
            {
                int[] mouseParams = new int[3];
                if (SystemParametersInfo(SPI_GETMOUSE, 0, mouseParams, 0))
                {
                    mouseParams[2] = enabled ? 1 : 0;
                    return SystemParametersInfo(SPI_SETMOUSE, 0, mouseParams, SPIF_APPLY);
                }
            }
            catch { }
            return false;
        }

        public static int GetWheelScrollLines(out bool oneScreenAtATime)
        {
            oneScreenAtATime = false;
            try
            {
                int lines = 3;
                if (SystemParametersInfo(SPI_GETWHEELSCROLLLINES, 0, ref lines, 0))
                {
                    if ((uint)lines == 0xFFFFFFFF)
                    {
                        oneScreenAtATime = true;
                        return 3;
                    }
                    return Math.Max(1, Math.Min(20, lines));
                }
            }
            catch { }
            return 3;
        }

        public static bool SetWheelScrollLines(int lines, bool oneScreenAtATime)
        {
            try
            {
                uint val = oneScreenAtATime ? 0xFFFFFFFF : (uint)Math.Max(1, Math.Min(20, lines));
                return SystemParametersInfo(SPI_SETWHEELSCROLLLINES, val, IntPtr.Zero, SPIF_APPLY);
            }
            catch
            {
                return false;
            }
        }

        public static int GetWheelScrollChars()
        {
            try
            {
                int chars = 3;
                if (SystemParametersInfo(SPI_GETWHEELSCROLLCHARS, 0, ref chars, 0))
                {
                    return Math.Max(1, Math.Min(20, chars));
                }
            }
            catch { }
            return 3;
        }

        public static bool SetWheelScrollChars(int chars)
        {
            try
            {
                uint clamped = (uint)Math.Max(1, Math.Min(20, chars));
                return SystemParametersInfo(SPI_SETWHEELSCROLLCHARS, clamped, IntPtr.Zero, SPIF_APPLY);
            }
            catch
            {
                return false;
            }
        }
    }
}
