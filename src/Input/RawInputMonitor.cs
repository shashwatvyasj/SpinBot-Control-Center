using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.Input
{
    public class RawInputMonitor : NativeWindow, IDisposable
    {
        #region Win32 Definitions

        private const int WM_INPUT = 0x00FF;
        private const uint RIDEV_INPUTSINK = 0x00000100;
        private const uint RID_INPUT = 0x10000003;

        private const ushort RI_MOUSE_LEFT_BUTTON_DOWN = 0x0001;
        private const ushort RI_MOUSE_LEFT_BUTTON_UP = 0x0002;
        private const ushort RI_MOUSE_RIGHT_BUTTON_DOWN = 0x0004;
        private const ushort RI_MOUSE_RIGHT_BUTTON_UP = 0x0008;
        private const ushort RI_MOUSE_MIDDLE_BUTTON_DOWN = 0x0010;
        private const ushort RI_MOUSE_MIDDLE_BUTTON_UP = 0x0020;
        private const ushort RI_MOUSE_BUTTON_4_DOWN = 0x0040; // Side 1
        private const ushort RI_MOUSE_BUTTON_4_UP = 0x0080;
        private const ushort RI_MOUSE_BUTTON_5_DOWN = 0x0100; // Side 2
        private const ushort RI_MOUSE_BUTTON_5_UP = 0x0200;
        private const ushort RI_MOUSE_WHEEL = 0x0400;

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RAWINPUTHEADER
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct RAWMOUSE
        {
            [FieldOffset(0)]
            public ushort usFlags;
            [FieldOffset(4)]
            public uint ulButtons;
            [FieldOffset(4)]
            public ushort usButtonFlags;
            [FieldOffset(6)]
            public ushort usButtonData;
            [FieldOffset(8)]
            public uint ulRawButtons;
            [FieldOffset(12)]
            public int lLastX;
            [FieldOffset(16)]
            public int lLastY;
            [FieldOffset(20)]
            public uint ulExtraInformation;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct RAWINPUT
        {
            [FieldOffset(0)]
            public RAWINPUTHEADER header;
            [FieldOffset(16)] // 24 on 64-bit, 16 on 32-bit. In 64-bit process: IntPtr is 8 bytes, so header = 4+4+8+8 = 24
            public RAWMOUSE mouse;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] RAWINPUTDEVICE[] pRawInputDevices,
            uint uiNumDevices,
            uint cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, uint cbSizeHeader);

        #endregion

        public event Action<PhysicalMouseButton, bool> OnMouseButtonEvent; // button, isDown
        public event Action<int> OnMouseWheelScrolled;                     // delta
        public event Action<int, int> OnMouseMoveDelta;                    // dx, dy
        public event Action<string> OnInputLog;

        public bool IsRemappingEnabled { get; set; }
        public bool DelegateToHook { get; set; }
        public Profile ActiveProfile { get; set; }
        public MacroEngine MacroEngine { get; set; }

        private bool _isDisposed = false;

        public RawInputMonitor()
        {
            IsRemappingEnabled = true;
            CreateHandle(new CreateParams());
            RegisterMouseSink();
        }

        private void RegisterMouseSink()
        {
            try
            {
                RAWINPUTDEVICE[] rid = new RAWINPUTDEVICE[1];
                rid[0].usUsagePage = 0x01; // Generic Desktop Controls
                rid[0].usUsage = 0x02;     // Mouse
                rid[0].dwFlags = RIDEV_INPUTSINK;
                rid[0].hwndTarget = this.Handle;

                bool registered = RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)));
                if (!registered)
                {
                    int err = Marshal.GetLastWin32Error();
                    Log("RawInput registration notice: code " + err);
                }
                else
                {
                    Log("RawInput mouse listener registered successfully.");
                }
            }
            catch (Exception ex)
            {
                Log("RawInput register exception: " + ex.Message);
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_INPUT)
            {
                ProcessRawInput(m.LParam);
            }
            base.WndProc(ref m);
        }

        private void ProcessRawInput(IntPtr hRawInput)
        {
            uint dwSize = 0;
            uint headerSize = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER));

            GetRawInputData(hRawInput, RID_INPUT, IntPtr.Zero, ref dwSize, headerSize);
            if (dwSize <= 0) return;

            IntPtr pData = Marshal.AllocHGlobal((int)dwSize);
            try
            {
                if (GetRawInputData(hRawInput, RID_INPUT, pData, ref dwSize, headerSize) == dwSize)
                {
                    // Check header type
                    uint dwType = (uint)Marshal.ReadInt32(pData, 0);
                    if (dwType == 0) // RIM_TYPEMOUSE
                    {
                        // In 64-bit, header size with alignment is 24 bytes; in 32-bit it's 16 bytes
                        int mouseOffset = (IntPtr.Size == 8) ? 24 : 16;
                        IntPtr pMouse = (IntPtr)(pData.ToInt64() + mouseOffset);

                        ushort usButtonFlags = (ushort)Marshal.ReadInt16(pMouse, 4);
                        short usButtonData = (short)Marshal.ReadInt16(pMouse, 6);
                        int lastX = Marshal.ReadInt32(pMouse, 12);
                        int lastY = Marshal.ReadInt32(pMouse, 16);
                        uint extraInfo = (uint)Marshal.ReadInt32(pMouse, 20);

                        // Ignore synthetic inputs injected by our own simulator
                        if (extraInfo == (uint)InputSimulator.INJECTED_SIGNATURE.ToUInt64())
                        {
                            return;
                        }

                        if (lastX != 0 || lastY != 0)
                        {
                            if (OnMouseMoveDelta != null) OnMouseMoveDelta(lastX, lastY);
                        }

                        HandleButtonFlags(usButtonFlags, usButtonData);
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(pData);
            }
        }

        private void HandleButtonFlags(ushort flags, short buttonData)
        {
            if (flags == 0) return;

            // Left Button
            if ((flags & RI_MOUSE_LEFT_BUTTON_DOWN) != 0) HandleButton(PhysicalMouseButton.LeftClick, true);
            if ((flags & RI_MOUSE_LEFT_BUTTON_UP) != 0) HandleButton(PhysicalMouseButton.LeftClick, false);

            // Right Button
            if ((flags & RI_MOUSE_RIGHT_BUTTON_DOWN) != 0) HandleButton(PhysicalMouseButton.RightClick, true);
            if ((flags & RI_MOUSE_RIGHT_BUTTON_UP) != 0) HandleButton(PhysicalMouseButton.RightClick, false);

            // Middle Button
            if ((flags & RI_MOUSE_MIDDLE_BUTTON_DOWN) != 0) HandleButton(PhysicalMouseButton.MiddleClick, true);
            if ((flags & RI_MOUSE_MIDDLE_BUTTON_UP) != 0) HandleButton(PhysicalMouseButton.MiddleClick, false);

            // Side Button 1 (XButton1 / Back)
            if ((flags & RI_MOUSE_BUTTON_4_DOWN) != 0) HandleButton(PhysicalMouseButton.SideButton1, true);
            if ((flags & RI_MOUSE_BUTTON_4_UP) != 0) HandleButton(PhysicalMouseButton.SideButton1, false);

            // Side Button 2 (XButton2 / Forward)
            if ((flags & RI_MOUSE_BUTTON_5_DOWN) != 0) HandleButton(PhysicalMouseButton.SideButton2, true);
            if ((flags & RI_MOUSE_BUTTON_5_UP) != 0) HandleButton(PhysicalMouseButton.SideButton2, false);

            // Wheel
            if ((flags & RI_MOUSE_WHEEL) != 0)
            {
                if (OnMouseWheelScrolled != null) OnMouseWheelScrolled(buttonData);
            }
        }

        private void HandleButton(PhysicalMouseButton button, bool isDown)
        {
            // Notify UI Button visualizer / tester
            if (OnMouseButtonEvent != null)
            {
                OnMouseButtonEvent(button, isDown);
            }

            // Only trigger mapped actions on button down to prevent double execution (unless MouseGestureHook handles it)
            if (DelegateToHook || !isDown || !IsRemappingEnabled || ActiveProfile == null) return;

            if (ActiveProfile.ButtonMappings != null && ActiveProfile.ButtonMappings.ContainsKey(button))
            {
                var action = ActiveProfile.ButtonMappings[button];
                if (action != null && action.Category != ActionCategory.Default)
                {
                    Log(string.Format("Mapped input triggered: {0} -> {1}", button, action.DisplayName));
                    InputSimulator.ExecuteAction(action, macroId =>
                    {
                        if (MacroEngine != null) MacroEngine.ExecuteMacro(macroId);
                    });
                }
            }
        }

        private void Log(string msg)
        {
            if (OnInputLog != null) OnInputLog(msg);
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                DestroyHandle();
            }
        }
    }
}
