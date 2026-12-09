using System;
using System.Management;
using System.Runtime.InteropServices;

namespace SpinBotControlCenter.Hardware
{
    public static class SystemControlManager
    {
        private static readonly object _brightnessLock = new object();
        private static int _cachedBrightness = -1;
        private static DateTime _lastBrightnessRead = DateTime.MinValue;

        #region DDC/CI External Monitor Brightness (dxva2.dll)

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szPhysicalMonitorDescription;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        private static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

        #endregion

        #region CoreAudio Master Volume Query (COM)

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject { }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr pNotify);
            int UnregisterControlChangeNotify(IntPtr pNotify);
            int GetChannelCount(out uint pnChannelCount);
            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
            int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
            int GetMasterVolumeLevel(out float pfLevelDB);
            [PreserveSig]
            int GetMasterVolumeLevelScalar(out float pfLevel);
        }

        public static int? GetMasterVolumePercent()
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            IAudioEndpointVolume endpoint = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) == 0 && device != null)
                {
                    Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
                    object obj;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out obj) == 0 && obj != null)
                    {
                        endpoint = obj as IAudioEndpointVolume;
                        if (endpoint != null)
                        {
                            float level;
                            if (endpoint.GetMasterVolumeLevelScalar(out level) == 0)
                            {
                                return (int)Math.Round(Math.Max(0.0f, Math.Min(1.0f, level)) * 100.0f);
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (endpoint != null) Marshal.ReleaseComObject(endpoint);
                if (device != null) Marshal.ReleaseComObject(device);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
            return null;
        }

        #endregion

        public static int AdjustBrightness(int deltaPercent)
        {
            lock (_brightnessLock)
            {
                int current = GetBrightness();
                if (current < 0) current = 50;
                int target = Math.Max(0, Math.Min(100, current + deltaPercent));
                if (SetBrightness(target))
                {
                    _cachedBrightness = target;
                    _lastBrightnessRead = DateTime.UtcNow;
                    return target;
                }
                return current;
            }
        }

        public static int GetBrightness()
        {
            if (_cachedBrightness >= 0 && (DateTime.UtcNow - _lastBrightnessRead).TotalSeconds < 2.0)
            {
                return _cachedBrightness;
            }

            int wmi = GetWmiBrightness();
            if (wmi >= 0)
            {
                _cachedBrightness = wmi;
                _lastBrightnessRead = DateTime.UtcNow;
                return wmi;
            }

            int ddcci = GetDdcBrightness();
            if (ddcci >= 0)
            {
                _cachedBrightness = ddcci;
                _lastBrightnessRead = DateTime.UtcNow;
                return ddcci;
            }

            return -1;
        }

        public static bool SetBrightness(int targetPercent)
        {
            targetPercent = Math.Max(0, Math.Min(100, targetPercent));
            if (SetWmiBrightness((byte)targetPercent))
            {
                return true;
            }
            return SetDdcBrightness((uint)targetPercent);
        }

        private static int GetWmiBrightness()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher(new ManagementScope("root\\WMI"), new SelectQuery("WmiMonitorBrightness")))
                using (var results = searcher.Get())
                {
                    foreach (ManagementObject mObj in results)
                    {
                        using (mObj)
                        {
                            object val = mObj.GetPropertyValue("CurrentBrightness");
                            if (val != null) return Convert.ToInt32(val);
                        }
                    }
                }
            }
            catch { }
            return -1;
        }

        private static bool SetWmiBrightness(byte brightness)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher(new ManagementScope("root\\WMI"), new SelectQuery("WmiMonitorBrightnessMethods")))
                using (var results = searcher.Get())
                {
                    foreach (ManagementObject mObj in results)
                    {
                        using (mObj)
                        {
                            mObj.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, brightness });
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private static int GetDdcBrightness()
        {
            try
            {
                IntPtr hMon = MonitorFromPoint(new POINT { x = 100, y = 100 }, 2);
                uint count;
                if (GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) && count > 0)
                {
                    PHYSICAL_MONITOR[] mons = new PHYSICAL_MONITOR[count];
                    if (GetPhysicalMonitorsFromHMONITOR(hMon, count, mons))
                    {
                        try
                        {
                            uint minB, curB, maxB;
                            if (GetMonitorBrightness(mons[0].hPhysicalMonitor, out minB, out curB, out maxB) && maxB > minB)
                            {
                                return (int)Math.Round(((double)(curB - minB) / (maxB - minB)) * 100.0);
                            }
                        }
                        finally
                        {
                            DestroyPhysicalMonitors(count, mons);
                        }
                    }
                }
            }
            catch { }
            return -1;
        }

        private static bool SetDdcBrightness(uint percent)
        {
            try
            {
                IntPtr hMon = MonitorFromPoint(new POINT { x = 100, y = 100 }, 2);
                uint count;
                if (GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) && count > 0)
                {
                    PHYSICAL_MONITOR[] mons = new PHYSICAL_MONITOR[count];
                    if (GetPhysicalMonitorsFromHMONITOR(hMon, count, mons))
                    {
                        try
                        {
                            uint minB, curB, maxB;
                            if (GetMonitorBrightness(mons[0].hPhysicalMonitor, out minB, out curB, out maxB) && maxB >= minB)
                            {
                                uint mapped = minB + (uint)Math.Round(((double)percent / 100.0) * (maxB - minB));
                                return SetMonitorBrightness(mons[0].hPhysicalMonitor, mapped);
                            }
                        }
                        finally
                        {
                            DestroyPhysicalMonitors(count, mons);
                        }
                    }
                }
            }
            catch { }
            return false;
        }
    }
}
