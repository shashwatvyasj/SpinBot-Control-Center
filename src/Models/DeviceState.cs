using System;

namespace SpinBotControlCenter.Models
{
    public class DeviceState
    {
        public bool IsConnected { get; set; }
        public ConnectionMode ConnectionMode { get; set; }
        public bool IsBluetoothAdapterPresent { get; set; }
        public bool IsBluetoothEnabled { get; set; }
        public int ActiveMouseDeviceCount { get; set; }
        public string DeviceName { get; set; }
        public string ModelName { get; set; }
        public string MacAddress { get; set; }
        public string HardwareId { get; set; }
        public string VendorIdHex { get; set; }
        public string ProductIdHex { get; set; }
        public int BatteryPercentage { get; set; } // -1 when not exposed by OS/firmware
        public string BatteryStatusText { get; set; }
        public string ActiveProfileName { get; set; }
        public int CurrentHardwareDpiStage { get; set; }
        public int TotalButtonsDetected { get; set; }
        public string SensorDpiRange { get; set; }
        public string FirmwareLighting { get; set; }
        public DateTime LastSeen { get; set; }

        public DeviceState()
        {
            IsConnected = false;
            ConnectionMode = ConnectionMode.Disconnected;
            IsBluetoothAdapterPresent = false;
            IsBluetoothEnabled = false;
            ActiveMouseDeviceCount = 0;
            DeviceName = "SpinBot Clutch 500 Wireless";
            ModelName = "ClutchGT500";
            MacAddress = "Not Paired";
            HardwareId = "Waiting for live SpinBot HID/BLE interface";
            VendorIdHex = "0x1235";
            ProductIdHex = "0xAA22";
            BatteryPercentage = -1;
            BatteryStatusText = "Checking device...";
            ActiveProfileName = "Daily Productivity";
            CurrentHardwareDpiStage = 1600;
            TotalButtonsDetected = 6;
            SensorDpiRange = "800 - 4800 DPI (6 Stages)";
            FirmwareLighting = "Rainbow Breathing (Hardware Switch)";
            LastSeen = DateTime.Now;
        }
    }
}
