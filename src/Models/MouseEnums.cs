using System;

namespace SpinBotControlCenter.Models
{
    public enum PhysicalMouseButton
    {
        LeftClick = 1,
        RightClick = 2,
        MiddleClick = 3,
        SideButton1 = 4, // XButton1 / Back
        SideButton2 = 5, // XButton2 / Forward
        DpiCycle = 6,    // Physical DPI Cycle Button
        ScrollUp = 7,
        ScrollDown = 8
    }

    public enum ActionCategory
    {
        Default = 0,
        MouseAction = 1,
        KeyboardShortcut = 2,
        Productivity = 3,
        Macro = 4,
        LaunchApplication = 5,
        Disable = 6
    }

    public enum MacroActionType
    {
        KeyDown = 1,
        KeyUp = 2,
        KeyPress = 3,
        Delay = 4,
        MouseDown = 5,
        MouseUp = 6,
        MouseClick = 7
    }

    public enum MacroPlaybackMode
    {
        PlayOnce = 1,
        RepeatCount = 2,
        LoopWhileHeld = 3,
        ToggleLoop = 4
    }

    public enum ConnectionMode
    {
        Disconnected = 0,
        BluetoothLE = 1,
        Wireless24G = 2,
        USBWired = 3
    }

    public enum HardwareCapabilityState
    {
        Supported = 1,
        SoftwareEmulated = 2,
        HardwareFixed = 3,
        Unsupported = 4,
        AwaitingVerification = 5
    }

    public enum RgbLightingEffect
    {
        RainbowWave = 0,
        Breathing = 1,
        StaticColor = 2,
        ColorPulse = 3,
        GradientFlow = 4,
        Off = 5
    }

    public enum TriggerMode
    {
        SingleClick = 0,
        DoubleClick = 1,
        LongPress = 2,
        Chord = 3
    }

    public enum ScrollGestureAction
    {
        None = 0,
        Volume = 1,
        Brightness = 2,
        HorizontalScroll = 3,
        Zoom = 4,
        SwitchTabs = 5,
        SwitchDesktops = 6,
        UndoRedo = 7
    }

    public enum ButtonChordType
    {
        BackPlusRight = 0,
        ForwardPlusRight = 1,
        BackPlusForward = 2,
        MiddlePlusRight = 3,
        BackPlusMiddle = 4,
        ForwardPlusMiddle = 5
    }
}
