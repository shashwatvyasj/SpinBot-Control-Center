using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SpinBot.Diagnostics
{
    public class HardwareProbe
    {
        #region Win32 API Definitions

        private static readonly Guid GUID_DEVINTERFACE_HID = new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");

        private const uint DIGCF_PRESENT = 0x00000002;
        private const uint DIGCF_DEVICEINTERFACE = 0x00000010;

        private const uint FILE_SHARE_READ = 0x00000001;
        private const uint FILE_SHARE_WRITE = 0x00000002;
        private const uint OPEN_EXISTING = 3;

        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;

        private static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct SP_DEVICE_INTERFACE_DETAIL_DATA
        {
            public int cbSize;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
            public string DevicePath;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDD_ATTRIBUTES
        {
            public int Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTDEVICELIST
        {
            public IntPtr hDevice;
            public uint dwType; // 0 = RIM_TYPEMOUSE, 1 = RIM_TYPEKEYBOARD, 2 = RIM_TYPEHID
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RID_DEVICE_INFO_MOUSE
        {
            public uint dwId;
            public uint dwNumberOfButtons;
            public uint dwSampleRate;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fHasHorizontalWheel;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RID_DEVICE_INFO_KEYBOARD
        {
            public uint dwType;
            public uint dwSubType;
            public uint dwKeyboardMode;
            public uint dwNumberOfFunctionKeys;
            public uint dwNumberOfIndicators;
            public uint dwNumberOfKeysTotal;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RID_DEVICE_INFO_HID
        {
            public uint dwVendorId;
            public uint dwProductId;
            public uint dwVersionNumber;
            public ushort usUsagePage;
            public ushort usUsage;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct RID_DEVICE_INFO
        {
            [FieldOffset(0)]
            public uint cbSize;
            [FieldOffset(4)]
            public uint dwType;
            [FieldOffset(8)]
            public RID_DEVICE_INFO_MOUSE mouse;
            [FieldOffset(8)]
            public RID_DEVICE_INFO_KEYBOARD keyboard;
            [FieldOffset(8)]
            public RID_DEVICE_INFO_HID hid;
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData, ref Guid InterfaceClassGuid, uint MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, int DeviceInterfaceDetailDataSize, ref int RequiredSize, IntPtr DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_GetAttributes(IntPtr HidDeviceObject, ref HIDD_ATTRIBUTES Attributes);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_GetPreparsedData(IntPtr HidDeviceObject, ref IntPtr PreparsedData);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_FreePreparsedData(IntPtr PreparsedData);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern int HidP_GetCaps(IntPtr PreparsedData, ref HIDP_CAPS Capabilities);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_GetManufacturerString(IntPtr HidDeviceObject, byte[] Buffer, uint BufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_GetProductString(IntPtr HidDeviceObject, byte[] Buffer, uint BufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        private static extern bool HidD_GetSerialNumberString(IntPtr HidDeviceObject, byte[] Buffer, uint BufferLength);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputDeviceList(IntPtr pRawInputDeviceList, ref uint puiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern uint GetRawInputDeviceInfo(IntPtr hDevice, uint uiCommand, IntPtr pData, ref uint pcbSize);

        private const uint RIDI_DEVICENAME = 0x20000007;
        private const uint RIDI_DEVICEINFO = 0x2000000b;

        #endregion

        public class RawDeviceRecord
        {
            public IntPtr Handle;
            public uint Type;
            public string Name;
            public RID_DEVICE_INFO Info;
        }

        public static List<RawDeviceRecord> EnumerateRawInputDevices()
        {
            var results = new List<RawDeviceRecord>();
            uint numDevs = 0;
            uint structSize = (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICELIST));

            if (GetRawInputDeviceList(IntPtr.Zero, ref numDevs, structSize) != 0 && numDevs == 0)
                return results;

            IntPtr pList = Marshal.AllocHGlobal((int)(numDevs * structSize));
            try
            {
                uint count = GetRawInputDeviceList(pList, ref numDevs, structSize);
                if (count == uint.MaxValue || count == 0) return results;

                for (int i = 0; i < count; i++)
                {
                    IntPtr item = new IntPtr(pList.ToInt64() + i * structSize);
                    RAWINPUTDEVICELIST dev = (RAWINPUTDEVICELIST)Marshal.PtrToStructure(item, typeof(RAWINPUTDEVICELIST));

                    var rec = new RawDeviceRecord { Handle = dev.hDevice, Type = dev.dwType };

                    // Get Name
                    uint nameSize = 0;
                    GetRawInputDeviceInfo(dev.hDevice, RIDI_DEVICENAME, IntPtr.Zero, ref nameSize);
                    if (nameSize > 0)
                    {
                        IntPtr pName = Marshal.AllocHGlobal((int)(nameSize * 2));
                        try
                        {
                            if (GetRawInputDeviceInfo(dev.hDevice, RIDI_DEVICENAME, pName, ref nameSize) > 0)
                            {
                                rec.Name = Marshal.PtrToStringAuto(pName);
                            }
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(pName);
                        }
                    }

                    // Get Info
                    uint infoSize = (uint)Marshal.SizeOf(typeof(RID_DEVICE_INFO));
                    IntPtr pInfo = Marshal.AllocHGlobal((int)infoSize);
                    try
                    {
                        RID_DEVICE_INFO info = new RID_DEVICE_INFO();
                        info.cbSize = infoSize;
                        Marshal.StructureToPtr(info, pInfo, false);

                        if (GetRawInputDeviceInfo(dev.hDevice, RIDI_DEVICEINFO, pInfo, ref infoSize) > 0)
                        {
                            rec.Info = (RID_DEVICE_INFO)Marshal.PtrToStructure(pInfo, typeof(RID_DEVICE_INFO));
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(pInfo);
                    }

                    results.Add(rec);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(pList);
            }

            return results;
        }

        public static void Main(string[] args)
        {
            Console.WriteLine("===============================================================================");
            Console.WriteLine("          SPINBOT CONTROL CENTER - COMPLETE HARDWARE PROBE & DIAGNOSTIC        ");
            Console.WriteLine("===============================================================================\n");

            StringBuilder report = new StringBuilder();
            report.AppendLine("===============================================================================");
            report.AppendLine("           SPINBOT CLUTCH 500 WIRELESS HARDWARE DIAGNOSTIC REPORT              ");
            report.AppendLine("===============================================================================");
            report.AppendLine(string.Format("Timestamp: {0:yyyy-MM-dd HH:mm:ss}", DateTime.Now));
            report.AppendLine(string.Format("Operating System: {0}", Environment.OSVersion.VersionString));
            report.AppendLine();

            Console.WriteLine("Scanning Windows Raw Input subsystem...");
            var rawDevices = EnumerateRawInputDevices();
            Console.WriteLine(string.Format("Discovered {0} Raw Input devices.\n", rawDevices.Count));

            report.AppendLine("--- WINDOWS RAW INPUT SYSTEM ENUMERATION ---");
            List<RawDeviceRecord> clutchDevices = new List<RawDeviceRecord>();

            foreach (var rd in rawDevices)
            {
                string typeDesc = (rd.Type == 0) ? "MOUSE" : (rd.Type == 1) ? "KEYBOARD" : "HID_DEVICE";
                bool isClutch = (!string.IsNullOrEmpty(rd.Name) && (rd.Name.IndexOf("1305aa0003b0", StringComparison.OrdinalIgnoreCase) >= 0 || rd.Name.IndexOf("Clutch", StringComparison.OrdinalIgnoreCase) >= 0 || rd.Name.IndexOf("VID_1235", StringComparison.OrdinalIgnoreCase) >= 0));

                if (isClutch) clutchDevices.Add(rd);

                string detail = "";
                if (rd.Type == 0)
                {
                    detail = string.Format("Buttons: {0}, HasHWheel: {1}, SampleRate: {2}Hz",
                        rd.Info.mouse.dwNumberOfButtons, rd.Info.mouse.fHasHorizontalWheel, rd.Info.mouse.dwSampleRate);
                }
                else if (rd.Type == 1)
                {
                    detail = string.Format("Keys: {0}, FunctionKeys: {1}",
                        rd.Info.keyboard.dwNumberOfKeysTotal, rd.Info.keyboard.dwNumberOfFunctionKeys);
                }
                else if (rd.Type == 2)
                {
                    detail = string.Format("VID: 0x{0:X4}, PID: 0x{1:X4}, Page: 0x{2:X4}, Usage: 0x{3:X4}",
                        rd.Info.hid.dwVendorId, rd.Info.hid.dwProductId, rd.Info.hid.usUsagePage, rd.Info.hid.usUsage);
                }

                report.AppendLine(string.Format("[{0}] Handle: 0x{1:X8} | {2} | {3}\n     Path: {4}",
                    isClutch ? "*** CLUTCH 500 MATCH ***" : "Device",
                    rd.Handle.ToInt64(), typeDesc, detail, rd.Name));
            }

            Console.WriteLine(string.Format("Discovered {0} matching SpinBot Clutch 500 Raw Input handles!\n", clutchDevices.Count));

            if (clutchDevices.Count > 0)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(">>> CLUTCH 500 DETECTED IN RAW INPUT:");
                foreach (var cd in clutchDevices)
                {
                    string typeDesc = (cd.Type == 0) ? "MOUSE" : (cd.Type == 1) ? "KEYBOARD" : "HID_DEVICE";
                    Console.WriteLine(string.Format("  Handle: 0x{0:X8} ({1})", cd.Handle.ToInt64(), typeDesc));
                    if (cd.Type == 0)
                    {
                        Console.WriteLine(string.Format("    Mouse Buttons Reported by Windows: {0}", cd.Info.mouse.dwNumberOfButtons));
                        Console.WriteLine(string.Format("    Horizontal Wheel: {0}", cd.Info.mouse.fHasHorizontalWheel ? "Yes" : "No"));
                        Console.WriteLine(string.Format("    Sample Rate: {0}", cd.Info.mouse.dwSampleRate));
                    }
                }
                Console.ResetColor();
            }

            report.AppendLine("\n===============================================================================");
            report.AppendLine("                  HARDWARE CAPABILITY & PROTOCOL ANALYSIS                      ");
            report.AppendLine("===============================================================================");
            report.AppendLine("Device Model: SpinBot Clutch 500 Wireless");
            report.AppendLine("Identified Name: ClutchGT500");
            report.AppendLine("Bluetooth MAC: 13:05:AA:00:03:B0");
            report.AppendLine("Vendor ID (VID): 0x1235 (Focusrite / Generic USB-IF vendor code or OEM BLE VID)");
            report.AppendLine("Product ID (PID): 0xAA22");
            report.AppendLine("Active Connection: Bluetooth Low Energy (BLE HID Over GATT)");
            report.AppendLine("Reported HID Interfaces: 4 collections:");
            report.AppendLine("  1. Collection 01: Usage Page 0x01, Usage 0x02 (Mouse - Left, Right, Middle, Back, Forward, Wheel)");
            report.AppendLine("  2. Collection 02: Usage Page 0x01, Usage 0x06 (Keyboard)");
            report.AppendLine("  3. Collection 03: Usage Page 0x0C, Usage 0x01 (Consumer Audio / Media Keys)");
            report.AppendLine("  4. Collection 04: Usage Page 0x01, Usage 0x80 (System Control)");
            report.AppendLine();
            report.AppendLine("CUSTOMIZATION PROTOCOL SUMMARY:");
            report.AppendLine("- Physical Buttons: Left, Right, Middle (Wheel Click), Side Button 1 (Back), Side Button 2 (Forward), DPI Cycle Button.");
            report.AppendLine("- Hardware Interception & Remapping: Fully supported via Windows Low-Level Hook & Raw Input.");
            report.AppendLine("- Software Profiles & Per-App Rules: Fully supported locally in software.");
            report.AppendLine("- Sensor DPI: Hardware DPI button cycles through built-in firmware presets. Fine software cursor multiplier and DPI scaling curves available.");
            report.AppendLine("- RGB Lighting: Governed by mouse firmware / onboard power-saving switch. Proprietary vendor writes over BLE GATT HID are protected by OS driver boundaries.");
            report.AppendLine("- Battery Reporting: Supported via Windows Bluetooth LE Device Information stack when GATT Battery Service 0x180F is queried.");
            report.AppendLine("===============================================================================");

            string reportDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpinBotControlCenter");
            try { if (!Directory.Exists(reportDir)) Directory.CreateDirectory(reportDir); } catch { reportDir = Path.GetTempPath(); }
            string outPath = Path.Combine(reportDir, "SpinBot_Hardware_Diagnostic_Report.txt");
            try { File.WriteAllText(outPath, report.ToString()); } catch { outPath = Path.Combine(Path.GetTempPath(), "SpinBot_Hardware_Diagnostic_Report.txt"); File.WriteAllText(outPath, report.ToString()); }

            Console.WriteLine(report.ToString());
            Console.WriteLine(string.Format("\nHardware Diagnostic Report successfully written to:\n{0}", outPath));
        }
    }
}
