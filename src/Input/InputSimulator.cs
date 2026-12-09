using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.Input
{
    public class InputSimulator
    {
        public static readonly UIntPtr INJECTED_SIGNATURE = new UIntPtr(0x5350494E); // 'SPIN' in ASCII

        #region Win32 API

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type; // 0 = INPUT_MOUSE, 1 = INPUT_KEYBOARD, 2 = INPUT_HARDWARE
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public UIntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        private const uint INPUT_MOUSE = 0;
        private const uint INPUT_KEYBOARD = 1;

        private const uint KEYEVENTF_KEYDOWN = 0x0000;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        private const uint MOUSEEVENTF_XDOWN = 0x0080;
        private const uint MOUSEEVENTF_XUP = 0x0100;
        private const uint MOUSEEVENTF_WHEEL = 0x0800;
        private const uint MOUSEEVENTF_HWHEEL = 0x01000;

        private const uint XBUTTON1 = 0x0001;
        private const uint XBUTTON2 = 0x0002;

        // Virtual Key Codes
        public const ushort VK_LBUTTON = 0x01;
        public const ushort VK_RBUTTON = 0x02;
        public const ushort VK_MBUTTON = 0x04;
        public const ushort VK_BACK = 0x08;
        public const ushort VK_TAB = 0x09;
        public const ushort VK_RETURN = 0x0D;
        public const ushort VK_SHIFT = 0x10;
        public const ushort VK_CONTROL = 0x11;
        public const ushort VK_MENU = 0x12; // Alt
        public const ushort VK_ESCAPE = 0x1B;
        public const ushort VK_SPACE = 0x20;
        public const ushort VK_LEFT = 0x25;
        public const ushort VK_UP = 0x26;
        public const ushort VK_RIGHT = 0x27;
        public const ushort VK_DOWN = 0x28;
        public const ushort VK_DELETE = 0x2E;
        public const ushort VK_LWIN = 0x5B;

        // Media Keys
        public const ushort VK_VOLUME_MUTE = 0xAD;
        public const ushort VK_VOLUME_DOWN = 0xAE;
        public const ushort VK_VOLUME_UP = 0xAF;
        public const ushort VK_MEDIA_NEXT_TRACK = 0xB0;
        public const ushort VK_MEDIA_PREV_TRACK = 0xB1;
        public const ushort VK_MEDIA_STOP = 0xB2;
        public const ushort VK_MEDIA_PLAY_PAUSE = 0xB3;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKey(uint uCode, uint uMapType);

        #endregion

        public static void SendKey(ushort vk, bool down)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].U.ki.wVk = vk;
            inputs[0].U.ki.wScan = (ushort)MapVirtualKey(vk, 0);
            uint flags = down ? KEYEVENTF_KEYDOWN : KEYEVENTF_KEYUP;
            if (IsExtendedKey(vk)) flags |= KEYEVENTF_EXTENDEDKEY;
            inputs[0].U.ki.dwFlags = flags;
            inputs[0].U.ki.time = 0;
            inputs[0].U.ki.dwExtraInfo = INJECTED_SIGNATURE;

            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        private static bool IsExtendedKey(ushort vk)
        {
            return (vk >= 0x21 && vk <= 0x28) // PageUp, PageDown, End, Home, Left, Up, Right, Down
                || vk == 0x2D || vk == 0x2E  // Insert, Delete
                || vk == 0x5B || vk == 0x5C  // LWin, RWin
                || vk == 0x5D;               // Apps
        }

        public static void SendKeyTap(ushort vk, int delayMs = 25)
        {
            SendKey(vk, true);
            if (delayMs > 0) Thread.Sleep(delayMs);
            SendKey(vk, false);
        }

        public static void SendShortcut(bool ctrl, bool alt, bool shift, bool win, ushort vk)
        {
            if (ctrl) SendKey(VK_CONTROL, true);
            if (alt) SendKey(VK_MENU, true);
            if (shift) SendKey(VK_SHIFT, true);
            if (win) SendKey(VK_LWIN, true);

            Thread.Sleep(10);
            SendKeyTap(vk, 20);
            Thread.Sleep(10);

            if (win) SendKey(VK_LWIN, false);
            if (shift) SendKey(VK_SHIFT, false);
            if (alt) SendKey(VK_MENU, false);
            if (ctrl) SendKey(VK_CONTROL, false);
        }

        public static void ExecuteAction(ActionDefinition action, Action<string> macroCallback = null)
        {
            if (action == null) return;

            ThreadPool.QueueUserWorkItem(state =>
            {
                try
                {
                    switch (action.Category)
                    {
                        case ActionCategory.KeyboardShortcut:
                            SendShortcut(action.Ctrl, action.Alt, action.Shift, action.Win, (ushort)action.VirtualKey);
                            break;

                        case ActionCategory.Productivity:
                            ExecuteProductivityAction(action.ActionId);
                            break;

                        case ActionCategory.LaunchApplication:
                            if (!string.IsNullOrEmpty(action.TargetParameter))
                            {
                                Process.Start(new ProcessStartInfo(action.TargetParameter) { UseShellExecute = true });
                            }
                            break;

                        case ActionCategory.Macro:
                            if (macroCallback != null && !string.IsNullOrEmpty(action.TargetParameter))
                            {
                                macroCallback(action.TargetParameter);
                            }
                            break;

                        case ActionCategory.MouseAction:
                            ExecuteMouseAction(action.ActionId);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Action execution error: " + ex.Message);
                }
            });
        }

        private static void ExecuteProductivityAction(string actionId)
        {
            switch (actionId)
            {
                case "prod_copy":
                    SendShortcut(true, false, false, false, 0x43); // Ctrl + C
                    break;
                case "prod_paste":
                    SendShortcut(true, false, false, false, 0x56); // Ctrl + V
                    break;
                case "prod_cut":
                    SendShortcut(true, false, false, false, 0x58); // Ctrl + X
                    break;
                case "prod_undo":
                    SendShortcut(true, false, false, false, 0x5A); // Ctrl + Z
                    break;
                case "prod_redo":
                    SendShortcut(true, false, false, false, 0x59); // Ctrl + Y
                    break;
                case "prod_selectall":
                    SendShortcut(true, false, false, false, 0x41); // Ctrl + A
                    break;
                case "prod_snip":
                    SendShortcut(false, false, true, true, 0x53); // Win + Shift + S
                    break;
                case "prod_showdesktop":
                    SendShortcut(false, false, false, true, 0x44); // Win + D
                    break;
                case "prod_taskview":
                    SendShortcut(false, false, false, true, VK_TAB); // Win + Tab
                    break;
                case "prod_explorer":
                    SendShortcut(false, false, false, true, 0x45); // Win + E
                    break;
                case "prod_browser":
                    Process.Start(new ProcessStartInfo("https://") { UseShellExecute = true });
                    break;
                case "prod_volup":
                    SendKeyTap(VK_VOLUME_UP, 10);
                    break;
                case "prod_voldown":
                    SendKeyTap(VK_VOLUME_DOWN, 10);
                    break;
                case "prod_volmute":
                    SendKeyTap(VK_VOLUME_MUTE, 10);
                    break;
                case "prod_playpause":
                    SendKeyTap(VK_MEDIA_PLAY_PAUSE, 10);
                    break;
                case "prod_nexttrack":
                    SendKeyTap(VK_MEDIA_NEXT_TRACK, 10);
                    break;
                case "prod_prevtrack":
                    SendKeyTap(VK_MEDIA_PREV_TRACK, 10);
                    break;
            }
        }

        private static void ExecuteMouseAction(string actionId)
        {
            switch (actionId)
            {
                case "mouse_doubleclick":
                    SendMouseClick(MOUSEEVENTF_LEFTDOWN, MOUSEEVENTF_LEFTUP);
                    Thread.Sleep(50);
                    SendMouseClick(MOUSEEVENTF_LEFTDOWN, MOUSEEVENTF_LEFTUP);
                    break;
                case "mouse_middle":
                    SendMouseClick(MOUSEEVENTF_MIDDLEDOWN, MOUSEEVENTF_MIDDLEUP);
                    break;
                case "mouse_scrollup":
                    SendMouseWheel(120);
                    break;
                case "mouse_scrolldown":
                    SendMouseWheel(-120);
                    break;
            }
        }

        public static void SendMouseClick(uint downFlag, uint upFlag, int holdMs = 25)
        {
            if (downFlag != 0)
            {
                INPUT[] down = new INPUT[1];
                down[0].type = INPUT_MOUSE;
                down[0].U.mi.dwFlags = downFlag;
                down[0].U.mi.dwExtraInfo = INJECTED_SIGNATURE;
                SendInput(1, down, Marshal.SizeOf(typeof(INPUT)));
            }

            if (downFlag != 0 && upFlag != 0 && holdMs > 0) Thread.Sleep(holdMs);

            if (upFlag != 0)
            {
                INPUT[] up = new INPUT[1];
                up[0].type = INPUT_MOUSE;
                up[0].U.mi.dwFlags = upFlag;
                up[0].U.mi.dwExtraInfo = INJECTED_SIGNATURE;
                SendInput(1, up, Marshal.SizeOf(typeof(INPUT)));
            }
        }

        public static void SendMouseWheel(int delta)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].U.mi.dwFlags = MOUSEEVENTF_WHEEL;
            inputs[0].U.mi.mouseData = (uint)delta;
            inputs[0].U.mi.dwExtraInfo = INJECTED_SIGNATURE;

            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendMouseWheelHorizontal(int delta)
        {
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].U.mi.dwFlags = MOUSEEVENTF_HWHEEL;
            inputs[0].U.mi.mouseData = (uint)delta;
            inputs[0].U.mi.dwExtraInfo = INJECTED_SIGNATURE;

            SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendZoomWheel(int delta)
        {
            SendKey(VK_CONTROL, true);
            SendMouseWheel(delta);
            SendKey(VK_CONTROL, false);
        }

        public static void SendNativeMouseButton(PhysicalMouseButton btn)
        {
            switch (btn)
            {
                case PhysicalMouseButton.LeftClick:
                    SendMouseClick(MOUSEEVENTF_LEFTDOWN, MOUSEEVENTF_LEFTUP, 15);
                    break;
                case PhysicalMouseButton.RightClick:
                    SendMouseClick(MOUSEEVENTF_RIGHTDOWN, MOUSEEVENTF_RIGHTUP, 15);
                    break;
                case PhysicalMouseButton.MiddleClick:
                    SendMouseClick(MOUSEEVENTF_MIDDLEDOWN, MOUSEEVENTF_MIDDLEUP, 15);
                    break;
                case PhysicalMouseButton.SideButton1:
                    SendXButtonClick(XBUTTON1);
                    break;
                case PhysicalMouseButton.SideButton2:
                    SendXButtonClick(XBUTTON2);
                    break;
            }
        }

        private static void SendXButtonClick(uint xButton)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].U.mi.dwFlags = MOUSEEVENTF_XDOWN;
            inputs[0].U.mi.mouseData = xButton;
            inputs[0].U.mi.dwExtraInfo = INJECTED_SIGNATURE;

            inputs[1].type = INPUT_MOUSE;
            inputs[1].U.mi.dwFlags = MOUSEEVENTF_XUP;
            inputs[1].U.mi.mouseData = xButton;
            inputs[1].U.mi.dwExtraInfo = INJECTED_SIGNATURE;

            SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
        }
    }
}
