using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.Hardware
{
    public class HardwareDetector
    {
        private const uint DIGCF_PRESENT = 0x00000002;
        private const uint SPDRP_DEVICEDESC = 0x00000000;
        private const uint SPDRP_HARDWAREID = 0x00000001;
        private const uint SPDRP_FRIENDLYNAME = 0x0000000C;

        private static readonly Guid GUID_DEVCLASS_BLUETOOTH = new Guid("e0cbf06c-cd8b-4647-bb8a-263b43f0f974");
        private static readonly Guid GUID_DEVCLASS_HIDCLASS = new Guid("745a17a0-74d3-11d0-b6fe-00a0c90f57da");
        private static readonly DEVPROPKEY DEVPKEY_Device_IsConnected = new DEVPROPKEY { fmtid = new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), pid = 15 };
        private static readonly DEVPROPKEY DEVPKEY_Bluetooth_Battery = new DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 };

        [StructLayout(LayoutKind.Sequential)]
        private struct BLUETOOTH_FIND_RADIO_PARAMS
        {
            public uint dwSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTDEVICELIST
        {
            public IntPtr hDevice;
            public uint dwType;
        }

        [DllImport("bthprops.cpl", SetLastError = true)]
        private static extern IntPtr BluetoothFindFirstRadio(ref BLUETOOTH_FIND_RADIO_PARAMS pbtfrp, out IntPtr phRadio);

        [DllImport("bthprops.cpl", SetLastError = true)]
        private static extern bool BluetoothFindRadioClose(IntPtr hFind);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, string Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInstanceId(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, StringBuilder DeviceInstanceId, uint DeviceInstanceIdSize, out uint RequiredSize);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceRegistryProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint Property, out uint PropertyRegDataType, StringBuilder PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDevicePropertyW(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[] PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize, uint Flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputDeviceList(IntPtr pRawInputDeviceList, ref uint puiNumDevices, uint cbSize);

        public event Action<DeviceState> OnDeviceStateUpdated;
        public event Action<DeviceState> OnSpinBotConnected;
        public event Action<string> OnHardwareLog;

        private Timer _pollTimer;
        private readonly DeviceState _currentState;
        private bool _isScanning = false;
        private bool _hasNotifiedOnce = false;
        private bool _lastConnected = false;
        private bool _lastBtEnabled = false;
        private ConnectionMode _lastMode = ConnectionMode.Disconnected;
        private string _lastBatteryText = "";
        private string _lastMac = "";
        private int _lastRawMouseCount = -1;
        private DateTime _fastScanUntilUtc = DateTime.MinValue;
        private int _currentIntervalMs = 2500;

        public DeviceState CurrentState
        {
            get { return _currentState; }
        }

        public HardwareDetector()
        {
            _currentState = new DeviceState();
        }

        public void StartMonitoring(int intervalMs = 2500)
        {
            _currentIntervalMs = Math.Max(800, intervalMs);
            PerformFullScan();
            _pollTimer = new Timer(OnPollTimerTick, null, _currentIntervalMs, _currentIntervalMs);
        }

        public void BoostScanForPairing(int durationSeconds = 45)
        {
            _fastScanUntilUtc = DateTime.UtcNow.AddSeconds(durationSeconds);
            try
            {
                if (_pollTimer != null)
                {
                    _pollTimer.Change(250, 1000);
                }
            }
            catch { }
            PerformFullScan();
        }

        public void StopMonitoring()
        {
            if (_pollTimer != null)
            {
                _pollTimer.Dispose();
                _pollTimer = null;
            }
        }

        private void OnPollTimerTick(object state)
        {
            if (_isScanning) return;
            try
            {
                _isScanning = true;
                PerformFullScan();

                if (_fastScanUntilUtc != DateTime.MinValue && DateTime.UtcNow > _fastScanUntilUtc)
                {
                    _fastScanUntilUtc = DateTime.MinValue;
                    try
                    {
                        if (_pollTimer != null)
                        {
                            _pollTimer.Change(_currentIntervalMs, _currentIntervalMs);
                        }
                    }
                    catch { }
                }
            }
            finally
            {
                _isScanning = false;
            }
        }

        public DeviceState PerformFullScan()
        {
            bool btAdapterPresent = false;
            bool btRadioEnabled = ProbeBluetoothRadio(out btAdapterPresent);
            int rawMouseCount = CountRawInputMice();

            bool foundBthLe = false;
            bool foundDongle = false;
            string devName = "SpinBot Clutch 500 Wireless";
            string mac = "Not Paired";
            string vid = "0x1235";
            string pid = "0xAA22";
            string hwId = "Waiting for active SpinBot HID / Bluetooth LE interface";
            int detectedBattery = -1;

            // 1. Live Bluetooth LE PnP Scan (uses DEVPKEY_Device_IsConnected so offline paired devices do NOT false-positive)
            try
            {
                ScanBluetoothDevices(btRadioEnabled, ref btAdapterPresent, ref foundBthLe, ref devName, ref mac, ref hwId, ref detectedBattery);
            }
            catch (Exception ex)
            {
                Log("Bluetooth PnP scan error: " + ex.Message);
            }

            // 2. Live HID Class Scan for 2.4GHz Wireless Dongle / USB-C Wired / Bluetooth HID Fallback
            try
            {
                ScanHidDevices(btRadioEnabled, ref foundBthLe, ref foundDongle, ref devName, ref mac, ref vid, ref pid, ref hwId, ref detectedBattery);
            }
            catch (Exception ex)
            {
                Log("HID PnP scan error: " + ex.Message);
            }

            bool connected = foundBthLe || foundDongle;
            ConnectionMode mode = ConnectionMode.Disconnected;
            if (foundBthLe) mode = ConnectionMode.BluetoothLE;
            else if (foundDongle) mode = ConnectionMode.Wireless24G;

            _currentState.IsBluetoothAdapterPresent = btAdapterPresent;
            _currentState.IsBluetoothEnabled = btRadioEnabled;
            _currentState.ActiveMouseDeviceCount = rawMouseCount;
            _currentState.IsConnected = connected;
            _currentState.ConnectionMode = mode;
            _currentState.DeviceName = NormalizeDeviceName(devName);
            _currentState.ModelName = "ClutchGT500";
            _currentState.MacAddress = mac;
            _currentState.HardwareId = hwId;
            _currentState.VendorIdHex = vid;
            _currentState.ProductIdHex = pid;
            _currentState.LastSeen = DateTime.Now;
            _currentState.TotalButtonsDetected = 6;
            _currentState.SensorDpiRange = "800 - 4800 DPI (6 Stages)";
            _currentState.FirmwareLighting = "Rainbow Breathing (Hardware Switch)";

            if (connected)
            {
                _currentState.BatteryPercentage = detectedBattery;
                if (detectedBattery >= 0)
                {
                    _currentState.BatteryStatusText = string.Format("{0}% ({1})", detectedBattery, mode == ConnectionMode.BluetoothLE ? "Bluetooth LE" : "Live");
                }
                else
                {
                    _currentState.BatteryStatusText = (mode == ConnectionMode.BluetoothLE) ? "Active (BLE GATT)" : "Active (2.4GHz / USB)";
                }
            }
            else
            {
                _currentState.BatteryPercentage = -1;
                if (btAdapterPresent && !btRadioEnabled)
                {
                    _currentState.BatteryStatusText = "Bluetooth Turned Off";
                }
                else if (rawMouseCount > 0)
                {
                    _currentState.BatteryStatusText = "Universal Mouse Ready";
                }
                else
                {
                    _currentState.BatteryStatusText = "Mouse Not Detected";
                }
            }

            bool becameConnected = _hasNotifiedOnce && !_lastConnected && connected;
            bool changed = !_hasNotifiedOnce ||
                           _lastConnected != connected ||
                           _lastBtEnabled != btRadioEnabled ||
                           _lastMode != mode ||
                           _lastMac != mac ||
                           _lastBatteryText != _currentState.BatteryStatusText ||
                           _lastRawMouseCount != rawMouseCount;

            if (changed)
            {
                _hasNotifiedOnce = true;
                _lastConnected = connected;
                _lastBtEnabled = btRadioEnabled;
                _lastMode = mode;
                _lastMac = mac;
                _lastBatteryText = _currentState.BatteryStatusText;
                _lastRawMouseCount = rawMouseCount;

                if (OnDeviceStateUpdated != null)
                {
                    OnDeviceStateUpdated(_currentState);
                }

                if (becameConnected && OnSpinBotConnected != null)
                {
                    OnSpinBotConnected(_currentState);
                }
            }

            return _currentState;
        }

        private bool ProbeBluetoothRadio(out bool adapterPresent)
        {
            adapterPresent = false;
            try
            {
                var p = new BLUETOOTH_FIND_RADIO_PARAMS { dwSize = 4 };
                IntPtr hRadio;
                IntPtr hFind = BluetoothFindFirstRadio(ref p, out hRadio);
                if (hFind != IntPtr.Zero)
                {
                    adapterPresent = true;
                    if (hRadio != IntPtr.Zero) CloseHandle(hRadio);
                    BluetoothFindRadioClose(hFind);
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void ScanBluetoothDevices(
            bool btRadioEnabled,
            ref bool btAdapterPresent,
            ref bool foundBthLe,
            ref string devName,
            ref string mac,
            ref string hwId,
            ref int detectedBattery)
        {
            Guid btGuid = GUID_DEVCLASS_BLUETOOTH;
            IntPtr set = SetupDiGetClassDevs(ref btGuid, null, IntPtr.Zero, DIGCF_PRESENT);
            if (set == IntPtr.Zero || set.ToInt64() == -1) return;

            try
            {
                var knownSpinBotMacs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var bthLeNodes = new List<Tuple<string, bool, int, string, string>>();
                var data = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA)) };
                uint idx = 0;

                while (SetupDiEnumDeviceInfo(set, idx++, ref data))
                {
                    string instanceId = GetInstanceId(set, ref data);
                    if (string.IsNullOrEmpty(instanceId)) continue;

                    string desc = GetRegistryProp(set, ref data, SPDRP_FRIENDLYNAME);
                    if (string.IsNullOrEmpty(desc)) desc = GetRegistryProp(set, ref data, SPDRP_DEVICEDESC);

                    if (instanceId.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase) ||
                        instanceId.StartsWith("BTH\\MS_BTH", StringComparison.OrdinalIgnoreCase) ||
                        instanceId.StartsWith("ACPI\\", StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrEmpty(desc) && desc.IndexOf("Bluetooth", StringComparison.OrdinalIgnoreCase) >= 0 &&
                         desc.IndexOf("Adapter", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        btAdapterPresent = true;
                    }

                    bool? isConn = ReadBoolProperty(set, ref data, DEVPKEY_Device_IsConnected);
                    int batt = ReadByteProperty(set, ref data, DEVPKEY_Bluetooth_Battery);

                    if (IsSpinBotMatch(instanceId, desc))
                    {
                        string extractedMac = ExtractMacFromPath(instanceId);
                        if (!string.IsNullOrEmpty(extractedMac)) knownSpinBotMacs.Add(extractedMac);

                        if (batt >= 0 && batt <= 100 && detectedBattery < 0 && isConn == true)
                        {
                            detectedBattery = batt;
                        }

                        if (isConn == true && btRadioEnabled)
                        {
                            foundBthLe = true;
                            if (!string.IsNullOrEmpty(extractedMac)) mac = FormatMac(extractedMac);
                            if (!string.IsNullOrEmpty(desc) && desc.IndexOf("Service", StringComparison.OrdinalIgnoreCase) < 0 && desc.IndexOf("Profile", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                devName = desc;
                            }
                            hwId = instanceId;
                        }
                    }

                    if (instanceId.StartsWith("BTHLE\\DEV_", StringComparison.OrdinalIgnoreCase))
                    {
                        string devMac = ExtractMacFromPath(instanceId);
                        bthLeNodes.Add(Tuple.Create(devMac, isConn == true, batt, desc, instanceId));
                    }
                }

                // Match parent BTHLE\DEV_<MAC> (where Windows exposes DEVPKEY_Device_IsConnected & FriendlyName)
                foreach (var node in bthLeNodes)
                {
                    if (!string.IsNullOrEmpty(node.Item1) && knownSpinBotMacs.Contains(node.Item1))
                    {
                        if (node.Item2 && btRadioEnabled)
                        {
                            foundBthLe = true;
                            mac = FormatMac(node.Item1);
                            if (!string.IsNullOrEmpty(node.Item4) && node.Item4.IndexOf("Bluetooth LE Device", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                devName = node.Item4;
                            }
                            hwId = node.Item5;
                            if (node.Item3 >= 0 && node.Item3 <= 100)
                            {
                                detectedBattery = node.Item3;
                            }
                        }
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(set);
            }
        }

        private void ScanHidDevices(
            bool btRadioEnabled,
            ref bool foundBthLe,
            ref bool foundDongle,
            ref string devName,
            ref string mac,
            ref string vid,
            ref string pid,
            ref string hwId,
            ref int detectedBattery)
        {
            Guid hidGuid = GUID_DEVCLASS_HIDCLASS;
            IntPtr set = SetupDiGetClassDevs(ref hidGuid, null, IntPtr.Zero, DIGCF_PRESENT);
            if (set == IntPtr.Zero || set.ToInt64() == -1) return;

            try
            {
                var data = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA)) };
                uint idx = 0;

                while (SetupDiEnumDeviceInfo(set, idx++, ref data))
                {
                    string instanceId = GetInstanceId(set, ref data);
                    if (string.IsNullOrEmpty(instanceId)) continue;

                    string desc = GetRegistryProp(set, ref data, SPDRP_FRIENDLYNAME);
                    if (string.IsNullOrEmpty(desc)) desc = GetRegistryProp(set, ref data, SPDRP_DEVICEDESC);
                    string hwIdsProp = GetRegistryProp(set, ref data, SPDRP_HARDWAREID);

                    if (!IsSpinBotMatch(instanceId, desc) && !IsSpinBotMatch(hwIdsProp, desc)) continue;

                    bool? isConn = ReadBoolProperty(set, ref data, DEVPKEY_Device_IsConnected);
                    if (isConn == false) continue;

                    bool isBlePath = instanceId.IndexOf("BTHLE", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     instanceId.IndexOf("00001812", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (isBlePath)
                    {
                        if (!btRadioEnabled) continue;
                        foundBthLe = true;
                        string rawMac = ExtractMacFromPath(instanceId);
                        if (!string.IsNullOrEmpty(rawMac)) mac = FormatMac(rawMac);
                        hwId = instanceId;
                    }
                    else
                    {
                        foundDongle = true;
                        mac = "2.4GHz / Wired USB";
                        hwId = instanceId;
                    }

                    ExtractVidPid(instanceId, ref vid, ref pid);
                    int batt = ReadByteProperty(set, ref data, DEVPKEY_Bluetooth_Battery);
                    if (batt >= 0 && batt <= 100 && detectedBattery < 0)
                    {
                        detectedBattery = batt;
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(set);
            }
        }

        private static int CountRawInputMice()
        {
            try
            {
                uint numDevs = 0;
                uint cbSize = (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICELIST));
                GetRawInputDeviceList(IntPtr.Zero, ref numDevs, cbSize);
                if (numDevs == 0) return 0;

                IntPtr pList = Marshal.AllocHGlobal((int)(numDevs * cbSize));
                try
                {
                    if (GetRawInputDeviceList(pList, ref numDevs, cbSize) == uint.MaxValue) return 0;
                    int mice = 0;
                    for (int i = 0; i < (int)numDevs; i++)
                    {
                        RAWINPUTDEVICELIST item = (RAWINPUTDEVICELIST)Marshal.PtrToStructure(
                            (IntPtr)(pList.ToInt64() + (i * cbSize)),
                            typeof(RAWINPUTDEVICELIST));
                        if (item.dwType == 0) mice++; // RIM_TYPEMOUSE
                    }
                    return mice;
                }
                finally
                {
                    Marshal.FreeHGlobal(pList);
                }
            }
            catch
            {
                return 0;
            }
        }

        private static bool IsSpinBotMatch(string path, string desc)
        {
            if (!string.IsNullOrEmpty(path))
            {
                if (path.IndexOf("VID&021235_PID&AA22", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("VID_1235&PID_AA22", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("1305AA000", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("Clutch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    path.IndexOf("SpinBot", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            if (!string.IsNullOrEmpty(desc))
            {
                if (desc.IndexOf("Clutch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    desc.IndexOf("SpinBot", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static string ExtractMacFromPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            Match m = Regex.Match(path, @"([0-9A-Fa-f]{12})(?:\\|&|$)");
            if (m.Success) return m.Groups[1].Value.ToUpperInvariant();
            Match m2 = Regex.Match(path, @"DEV_([0-9A-Fa-f]{12})");
            if (m2.Success) return m2.Groups[1].Value.ToUpperInvariant();
            return "";
        }

        private static string FormatMac(string raw12)
        {
            if (string.IsNullOrEmpty(raw12) || raw12.Length != 12) return raw12;
            return string.Format("{0}:{1}:{2}:{3}:{4}:{5}",
                raw12.Substring(0, 2), raw12.Substring(2, 2), raw12.Substring(4, 2),
                raw12.Substring(6, 2), raw12.Substring(8, 2), raw12.Substring(10, 2));
        }

        private static void ExtractVidPid(string path, ref string vid, ref string pid)
        {
            if (string.IsNullOrEmpty(path)) return;
            Match mv = Regex.Match(path, @"VID(?:_|&02)([0-9A-Fa-f]{4})", RegexOptions.IgnoreCase);
            if (mv.Success) vid = "0x" + mv.Groups[1].Value.ToUpperInvariant();
            Match mp = Regex.Match(path, @"PID(?:_|&)([0-9A-Fa-f]{4})", RegexOptions.IgnoreCase);
            if (mp.Success) pid = "0x" + mp.Groups[1].Value.ToUpperInvariant();
        }

        private static string NormalizeDeviceName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "SpinBot Clutch 500 Wireless";
            if (raw.IndexOf("SpinBot", StringComparison.OrdinalIgnoreCase) >= 0) return raw;
            if (raw.IndexOf("Clutch", StringComparison.OrdinalIgnoreCase) >= 0) return "SpinBot " + raw;
            return "SpinBot Clutch 500 Wireless";
        }

        private static string GetInstanceId(IntPtr set, ref SP_DEVINFO_DATA data)
        {
            uint req = 0;
            var sb = new StringBuilder(512);
            if (SetupDiGetDeviceInstanceId(set, ref data, sb, 512, out req))
            {
                return sb.ToString();
            }
            return "";
        }

        private static string GetRegistryProp(IntPtr set, ref SP_DEVINFO_DATA data, uint prop)
        {
            uint req = 0;
            uint regType = 0;
            var sb = new StringBuilder(512);
            if (SetupDiGetDeviceRegistryProperty(set, ref data, prop, out regType, sb, 512, out req))
            {
                return sb.ToString();
            }
            return "";
        }

        private static bool? ReadBoolProperty(IntPtr set, ref SP_DEVINFO_DATA data, DEVPROPKEY key)
        {
            byte[] buf = new byte[8];
            uint pt = 0;
            uint req = 0;
            if (SetupDiGetDevicePropertyW(set, ref data, ref key, out pt, buf, 8, out req, 0) && req >= 1)
            {
                return buf[0] != 0;
            }
            return null;
        }

        private static int ReadByteProperty(IntPtr set, ref SP_DEVINFO_DATA data, DEVPROPKEY key)
        {
            byte[] buf = new byte[8];
            uint pt = 0;
            uint req = 0;
            if (SetupDiGetDevicePropertyW(set, ref data, ref key, out pt, buf, 8, out req, 0) && req >= 1)
            {
                return (int)buf[0];
            }
            return -1;
        }

        private void Log(string msg)
        {
            if (OnHardwareLog != null) OnHardwareLog(msg);
        }
    }
}
