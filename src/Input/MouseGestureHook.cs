using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using SpinBotControlCenter.Hardware;
using SpinBotControlCenter.Models;

namespace SpinBotControlCenter.Input
{
    public class MouseGestureHook : IDisposable
    {
        #region Win32 WH_MOUSE_LL Definitions

        private const int WH_MOUSE_LL = 14;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int WM_XBUTTONDOWN = 0x020B;
        private const int WM_XBUTTONUP = 0x020C;

        private const uint LLMHF_INJECTED = 0x00000001;
        private const uint XBUTTON1 = 0x0001;
        private const uint XBUTTON2 = 0x0002;

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        #endregion

        private readonly LowLevelMouseProc _proc;
        private IntPtr _hookId = IntPtr.Zero;
        private bool _isDisposed = false;

        private readonly DispatcherTimer _longPressTimer;
        private readonly DispatcherTimer _doubleClickTimer;

        private PhysicalMouseButton? _heldButton = null;
        private PhysicalMouseButton? _suppressedSecondBtn = null;
        private PhysicalMouseButton? _pendingSingleTapBtn = null;
        private bool _usedAsChord = false;

        public bool IsEnabled { get; set; }
        public Profile ActiveProfile { get; set; }
        public MacroEngine MacroEngine { get; set; }

        // icon, title, subtitle, optionalPercent (0-100)
        public event Action<string, string, string, int?> OnHudFeedback;

        public MouseGestureHook()
        {
            IsEnabled = true;
            _proc = HookCallback;

            _longPressTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _longPressTimer.Tick += OnLongPressTick;

            _doubleClickTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _doubleClickTimer.Interval = TimeSpan.FromMilliseconds(250);
            _doubleClickTimer.Tick += OnDoubleClickExpireTick;

            InstallHook();
        }

        private void InstallHook()
        {
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    IntPtr hMod = GetModuleHandle(curModule != null ? curModule.ModuleName : null);
                    _hookId = SetWindowsHookEx(WH_MOUSE_LL, _proc, hMod, 0);
                }
            }
            catch
            {
                _hookId = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0 || !IsEnabled || ActiveProfile == null)
            {
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            int msg = wParam.ToInt32();
            if (msg == WM_MOUSEMOVE || msg == WM_LBUTTONDOWN || msg == WM_LBUTTONUP ||
                (msg == WM_MOUSEWHEEL && !_heldButton.HasValue))
            {
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            try
            {
                MSLLHOOKSTRUCT info = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));

                // Never intercept synthetic/injected events from our own SendInput calls
                if ((info.flags & LLMHF_INJECTED) != 0 ||
                    (ulong)info.dwExtraInfo.ToInt64() == InputSimulator.INJECTED_SIGNATURE.ToUInt64())
                {
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                // 1. Handle Mouse Wheel while a modifier button is held down
                if (msg == WM_MOUSEWHEEL && _heldButton.HasValue && ActiveProfile.EnableSmartGestures)
                {
                    ScrollGestureAction gesture;
                    if (ActiveProfile.ScrollGestures != null &&
                        ActiveProfile.ScrollGestures.TryGetValue(_heldButton.Value, out gesture) &&
                        gesture != ScrollGestureAction.None)
                    {
                        _longPressTimer.Stop();
                        _usedAsChord = true;
                        short delta = (short)((info.mouseData >> 16) & 0xFFFF);
                        DispatchScrollGesture(gesture, delta);
                        return (IntPtr)1; // Suppress scroll from reaching app underneath
                    }
                }

                // 2. Map message to physical button + down/up state
                PhysicalMouseButton btn;
                bool isDown;
                if (!TryMapButtonMessage(msg, info.mouseData, out btn, out isDown))
                {
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                // 3. Handle RightClick only when a modifier button is already held for a Chord
                if (btn == PhysicalMouseButton.RightClick)
                {
                    if (isDown && _heldButton.HasValue && ActiveProfile.EnableSmartGestures)
                    {
                        ButtonChordType chord;
                        ActionDefinition chordAction;
                        if (TryGetChordAction(_heldButton.Value, PhysicalMouseButton.RightClick, out chord, out chordAction))
                        {
                            _longPressTimer.Stop();
                            _usedAsChord = true;
                            _suppressedSecondBtn = PhysicalMouseButton.RightClick;
                            ExecuteWithHud(chordAction, "Chord Triggered");
                            return (IntPtr)1;
                        }
                    }
                    else if (!isDown && _suppressedSecondBtn == PhysicalMouseButton.RightClick)
                    {
                        _suppressedSecondBtn = null;
                        return (IntPtr)1;
                    }

                    return CallNextHookEx(_hookId, nCode, wParam, lParam);
                }

                // 4. SideButton1, SideButton2, MiddleClick handling
                if (isDown)
                {
                    // Check if a second button is pressed while first is held (e.g. Back + Forward)
                    if (_heldButton.HasValue && _heldButton.Value != btn && ActiveProfile.EnableSmartGestures)
                    {
                        ButtonChordType chord;
                        ActionDefinition chordAction;
                        if (TryGetChordAction(_heldButton.Value, btn, out chord, out chordAction))
                        {
                            _longPressTimer.Stop();
                            _usedAsChord = true;
                            _suppressedSecondBtn = btn;
                            ExecuteWithHud(chordAction, "Chord Triggered");
                            return (IntPtr)1;
                        }
                    }

                    if (!NeedsInterception(btn))
                    {
                        return CallNextHookEx(_hookId, nCode, wParam, lParam);
                    }

                    _heldButton = btn;
                    _usedAsChord = false;

                    // Start Long-Press timer if LongPress mapping exists
                    ActionDefinition lpAction;
                    if (ActiveProfile.EnableSmartGestures &&
                        ActiveProfile.LongPressMappings != null &&
                        ActiveProfile.LongPressMappings.TryGetValue(btn, out lpAction) &&
                        lpAction != null && lpAction.Category != ActionCategory.Default)
                    {
                        _longPressTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(200, ActiveProfile.LongPressDelayMs));
                        _longPressTimer.Start();
                    }

                    return (IntPtr)1; // Defer until tap/chord/long-press resolves
                }
                else
                {
                    if (_suppressedSecondBtn == btn)
                    {
                        _suppressedSecondBtn = null;
                        return (IntPtr)1;
                    }

                    if (_heldButton == btn)
                    {
                        _longPressTimer.Stop();
                        _heldButton = null;

                        if (_usedAsChord)
                        {
                            _usedAsChord = false;
                            return (IntPtr)1;
                        }

                        // Resolve Tap vs Double-Click
                        ActionDefinition dblAction = null;
                        bool hasDoubleClick = ActiveProfile.EnableSmartGestures &&
                            ActiveProfile.DoubleClickMappings != null &&
                            ActiveProfile.DoubleClickMappings.TryGetValue(btn, out dblAction) &&
                            dblAction != null && dblAction.Category != ActionCategory.Default;

                        if (hasDoubleClick)
                        {
                            if (_pendingSingleTapBtn == btn)
                            {
                                _doubleClickTimer.Stop();
                                _pendingSingleTapBtn = null;
                                ExecuteWithHud(dblAction, "Double-Click");
                            }
                            else
                            {
                                _pendingSingleTapBtn = btn;
                                _doubleClickTimer.Stop();
                                _doubleClickTimer.Start();
                            }
                        }
                        else
                        {
                            DispatchSingleClick(btn);
                        }

                        return (IntPtr)1;
                    }
                }
            }
            catch { }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private void OnLongPressTick(object sender, EventArgs e)
        {
            _longPressTimer.Stop();
            if (!_heldButton.HasValue || _usedAsChord || ActiveProfile == null) return;

            PhysicalMouseButton btn = _heldButton.Value;
            ActionDefinition lpAction;
            if (ActiveProfile.LongPressMappings != null &&
                ActiveProfile.LongPressMappings.TryGetValue(btn, out lpAction) &&
                lpAction != null && lpAction.Category != ActionCategory.Default)
            {
                _usedAsChord = true;
                ExecuteWithHud(lpAction, "Long Press");
            }
        }

        private void OnDoubleClickExpireTick(object sender, EventArgs e)
        {
            _doubleClickTimer.Stop();
            if (_pendingSingleTapBtn.HasValue)
            {
                PhysicalMouseButton btn = _pendingSingleTapBtn.Value;
                _pendingSingleTapBtn = null;
                DispatchSingleClick(btn);
            }
        }

        private void DispatchSingleClick(PhysicalMouseButton btn)
        {
            if (ActiveProfile == null) return;

            ActionDefinition action = null;
            if (ActiveProfile.ButtonMappings != null)
            {
                ActiveProfile.ButtonMappings.TryGetValue(btn, out action);
            }

            if (action == null || action.Category == ActionCategory.Default)
            {
                ThreadPool.QueueUserWorkItem(s => InputSimulator.SendNativeMouseButton(btn));
            }
            else if (action.Category == ActionCategory.Disable)
            {
                // Intentionally suppressed
            }
            else
            {
                ExecuteWithHud(action, null);
            }
        }

        private void ExecuteWithHud(ActionDefinition action, string triggerLabel)
        {
            if (action == null || action.Category == ActionCategory.Disable) return;

            InputSimulator.ExecuteAction(action, macroId =>
            {
                if (MacroEngine != null) MacroEngine.ExecuteMacro(macroId);
            });

            if (!string.IsNullOrEmpty(triggerLabel))
            {
                RaiseHud("⚡", action.DisplayName, triggerLabel, null);
            }
        }

        private void DispatchScrollGesture(ScrollGestureAction gesture, short delta)
        {
            bool up = delta > 0;
            ThreadPool.QueueUserWorkItem(s =>
            {
                try
                {
                    switch (gesture)
                    {
                        case ScrollGestureAction.Volume:
                            InputSimulator.SendKeyTap(up ? InputSimulator.VK_VOLUME_UP : InputSimulator.VK_VOLUME_DOWN, 5);
                            int? vol = SystemControlManager.GetMasterVolumePercent();
                            RaiseHud(vol.HasValue && vol.Value == 0 ? "🔇" : "🔊", "System Volume", up ? "Volume Up" : "Volume Down", vol);
                            break;

                        case ScrollGestureAction.Brightness:
                            int newBri = SystemControlManager.AdjustBrightness(up ? 6 : -6);
                            RaiseHud("☀", "Screen Brightness", up ? "Brightness Up" : "Brightness Down", newBri >= 0 ? (int?)newBri : null);
                            break;

                        case ScrollGestureAction.HorizontalScroll:
                            InputSimulator.SendMouseWheelHorizontal(delta);
                            break;

                        case ScrollGestureAction.Zoom:
                            InputSimulator.SendZoomWheel(delta);
                            RaiseHud("🔍", up ? "Zoom In" : "Zoom Out", "Ctrl + Scroll", null);
                            break;

                        case ScrollGestureAction.SwitchTabs:
                            if (up) InputSimulator.SendShortcut(true, false, true, false, InputSimulator.VK_TAB);
                            else InputSimulator.SendShortcut(true, false, false, false, InputSimulator.VK_TAB);
                            RaiseHud("📑", up ? "Previous Tab" : "Next Tab", "Browser / Editor Tabs", null);
                            break;

                        case ScrollGestureAction.SwitchDesktops:
                            InputSimulator.SendShortcut(true, false, false, true, up ? InputSimulator.VK_LEFT : InputSimulator.VK_RIGHT);
                            RaiseHud("🖥", up ? "Previous Desktop" : "Next Desktop", "Virtual Desktops", null);
                            break;

                        case ScrollGestureAction.UndoRedo:
                            InputSimulator.SendShortcut(true, false, false, false, up ? (ushort)0x59 : (ushort)0x5A);
                            RaiseHud("↺", up ? "Redo (Ctrl+Y)" : "Undo (Ctrl+Z)", "Timeline Step", null);
                            break;
                    }
                }
                catch { }
            });
        }

        private void RaiseHud(string icon, string title, string subtitle, int? percent)
        {
            if (ActiveProfile != null && !ActiveProfile.EnableFloatingHud) return;
            if (OnHudFeedback != null)
            {
                OnHudFeedback(icon, title, subtitle, percent);
            }
        }

        private bool NeedsInterception(PhysicalMouseButton btn)
        {
            if (ActiveProfile == null) return false;

            ActionDefinition single;
            if (ActiveProfile.ButtonMappings != null &&
                ActiveProfile.ButtonMappings.TryGetValue(btn, out single) &&
                single != null && single.Category != ActionCategory.Default)
            {
                return true;
            }

            if (!ActiveProfile.EnableSmartGestures) return false;

            ScrollGestureAction gest;
            if (ActiveProfile.ScrollGestures != null &&
                ActiveProfile.ScrollGestures.TryGetValue(btn, out gest) &&
                gest != ScrollGestureAction.None)
            {
                return true;
            }

            ActionDefinition dbl;
            if (ActiveProfile.DoubleClickMappings != null &&
                ActiveProfile.DoubleClickMappings.TryGetValue(btn, out dbl) &&
                dbl != null && dbl.Category != ActionCategory.Default)
            {
                return true;
            }

            ActionDefinition lp;
            if (ActiveProfile.LongPressMappings != null &&
                ActiveProfile.LongPressMappings.TryGetValue(btn, out lp) &&
                lp != null && lp.Category != ActionCategory.Default)
            {
                return true;
            }

            if (ActiveProfile.ChordMappings != null)
            {
                foreach (var kvp in ActiveProfile.ChordMappings)
                {
                    if (kvp.Value != null && kvp.Value.Category != ActionCategory.Default && ChordInvolvesButton(kvp.Key, btn))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool ChordInvolvesButton(ButtonChordType chord, PhysicalMouseButton btn)
        {
            switch (chord)
            {
                case ButtonChordType.BackPlusRight:
                    return btn == PhysicalMouseButton.SideButton1 || btn == PhysicalMouseButton.RightClick;
                case ButtonChordType.ForwardPlusRight:
                    return btn == PhysicalMouseButton.SideButton2 || btn == PhysicalMouseButton.RightClick;
                case ButtonChordType.BackPlusForward:
                    return btn == PhysicalMouseButton.SideButton1 || btn == PhysicalMouseButton.SideButton2;
                case ButtonChordType.MiddlePlusRight:
                    return btn == PhysicalMouseButton.MiddleClick || btn == PhysicalMouseButton.RightClick;
                case ButtonChordType.BackPlusMiddle:
                    return btn == PhysicalMouseButton.SideButton1 || btn == PhysicalMouseButton.MiddleClick;
                case ButtonChordType.ForwardPlusMiddle:
                    return btn == PhysicalMouseButton.SideButton2 || btn == PhysicalMouseButton.MiddleClick;
                default:
                    return false;
            }
        }

        private bool TryGetChordAction(PhysicalMouseButton b1, PhysicalMouseButton b2, out ButtonChordType chord, out ActionDefinition action)
        {
            chord = ButtonChordType.BackPlusRight;
            action = null;
            if (ActiveProfile == null || ActiveProfile.ChordMappings == null) return false;

            if ((b1 == PhysicalMouseButton.SideButton1 && b2 == PhysicalMouseButton.RightClick) ||
                (b1 == PhysicalMouseButton.RightClick && b2 == PhysicalMouseButton.SideButton1))
                chord = ButtonChordType.BackPlusRight;
            else if ((b1 == PhysicalMouseButton.SideButton2 && b2 == PhysicalMouseButton.RightClick) ||
                     (b1 == PhysicalMouseButton.RightClick && b2 == PhysicalMouseButton.SideButton2))
                chord = ButtonChordType.ForwardPlusRight;
            else if ((b1 == PhysicalMouseButton.SideButton1 && b2 == PhysicalMouseButton.SideButton2) ||
                     (b1 == PhysicalMouseButton.SideButton2 && b2 == PhysicalMouseButton.SideButton1))
                chord = ButtonChordType.BackPlusForward;
            else if ((b1 == PhysicalMouseButton.MiddleClick && b2 == PhysicalMouseButton.RightClick) ||
                     (b1 == PhysicalMouseButton.RightClick && b2 == PhysicalMouseButton.MiddleClick))
                chord = ButtonChordType.MiddlePlusRight;
            else if ((b1 == PhysicalMouseButton.SideButton1 && b2 == PhysicalMouseButton.MiddleClick) ||
                     (b1 == PhysicalMouseButton.MiddleClick && b2 == PhysicalMouseButton.SideButton1))
                chord = ButtonChordType.BackPlusMiddle;
            else if ((b1 == PhysicalMouseButton.SideButton2 && b2 == PhysicalMouseButton.MiddleClick) ||
                     (b1 == PhysicalMouseButton.MiddleClick && b2 == PhysicalMouseButton.SideButton2))
                chord = ButtonChordType.ForwardPlusMiddle;
            else
                return false;

            return ActiveProfile.ChordMappings.TryGetValue(chord, out action) &&
                   action != null &&
                   action.Category != ActionCategory.Default;
        }

        private bool TryMapButtonMessage(int msg, uint mouseData, out PhysicalMouseButton btn, out bool isDown)
        {
            btn = PhysicalMouseButton.LeftClick;
            isDown = false;

            switch (msg)
            {
                case WM_RBUTTONDOWN:
                    btn = PhysicalMouseButton.RightClick; isDown = true; return true;
                case WM_RBUTTONUP:
                    btn = PhysicalMouseButton.RightClick; isDown = false; return true;
                case WM_MBUTTONDOWN:
                    btn = PhysicalMouseButton.MiddleClick; isDown = true; return true;
                case WM_MBUTTONUP:
                    btn = PhysicalMouseButton.MiddleClick; isDown = false; return true;
                case WM_XBUTTONDOWN:
                    isDown = true;
                    uint xDown = (mouseData >> 16) & 0xFFFF;
                    btn = (xDown == XBUTTON1) ? PhysicalMouseButton.SideButton1 : PhysicalMouseButton.SideButton2;
                    return true;
                case WM_XBUTTONUP:
                    isDown = false;
                    uint xUp = (mouseData >> 16) & 0xFFFF;
                    btn = (xUp == XBUTTON1) ? PhysicalMouseButton.SideButton1 : PhysicalMouseButton.SideButton2;
                    return true;
            }
            return false;
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _isDisposed = true;
                _longPressTimer.Stop();
                _doubleClickTimer.Stop();
                if (_hookId != IntPtr.Zero)
                {
                    UnhookWindowsHookEx(_hookId);
                    _hookId = IntPtr.Zero;
                }
            }
        }
    }
}
