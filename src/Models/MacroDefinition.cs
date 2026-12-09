using System;
using System.Collections.Generic;

namespace SpinBotControlCenter.Models
{
    public class MacroItem
    {
        public MacroActionType ActionType { get; set; }
        public int KeyCode { get; set; }
        public string KeyName { get; set; }
        public int MouseButton { get; set; }
        public int DelayMilliseconds { get; set; }

        public MacroItem()
        {
            ActionType = MacroActionType.Delay;
            DelayMilliseconds = 50;
        }

        public static MacroItem CreateDelay(int ms)
        {
            return new MacroItem { ActionType = MacroActionType.Delay, DelayMilliseconds = ms };
        }

        public static MacroItem CreateKeyPress(int vk, string keyName, int holdDurationMs)
        {
            return new MacroItem { ActionType = MacroActionType.KeyPress, KeyCode = vk, KeyName = keyName, DelayMilliseconds = holdDurationMs };
        }

        public static MacroItem CreateKeyDown(int vk, string keyName)
        {
            return new MacroItem { ActionType = MacroActionType.KeyDown, KeyCode = vk, KeyName = keyName };
        }

        public static MacroItem CreateKeyUp(int vk, string keyName)
        {
            return new MacroItem { ActionType = MacroActionType.KeyUp, KeyCode = vk, KeyName = keyName };
        }

        public static MacroItem CreateMouseClick(int button, int holdDurationMs)
        {
            return new MacroItem { ActionType = MacroActionType.MouseClick, MouseButton = button, DelayMilliseconds = holdDurationMs };
        }

        public override string ToString()
        {
            switch (ActionType)
            {
                case MacroActionType.Delay:
                    return string.Format("Wait {0} ms", DelayMilliseconds);
                case MacroActionType.KeyPress:
                    return string.Format("Press Key [{0}] ({1}ms)", KeyName, DelayMilliseconds);
                case MacroActionType.KeyDown:
                    return string.Format("Key Down [{0}]", KeyName);
                case MacroActionType.KeyUp:
                    return string.Format("Key Up [{0}]", KeyName);
                case MacroActionType.MouseClick:
                    return string.Format("Mouse Click Button {0}", MouseButton);
                case MacroActionType.MouseDown:
                    return string.Format("Mouse Down Button {0}", MouseButton);
                case MacroActionType.MouseUp:
                    return string.Format("Mouse Up Button {0}", MouseButton);
                default:
                    return "Action";
            }
        }
    }

    public class MacroDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public List<MacroItem> Steps { get; set; }
        public MacroPlaybackMode PlaybackMode { get; set; }
        public int RepeatCount { get; set; }
        public DateTime CreatedAt { get; set; }

        public MacroDefinition()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "New Macro";
            Description = "Custom macro sequence";
            Steps = new List<MacroItem>();
            PlaybackMode = MacroPlaybackMode.PlayOnce;
            RepeatCount = 1;
            CreatedAt = DateTime.Now;
        }

        public static MacroDefinition CreateCopyPaste()
        {
            var m = new MacroDefinition
            {
                Id = "macro_copypaste",
                Name = "Copy & Quick Paste",
                Description = "Copies selection, pauses 100ms, and pastes",
                PlaybackMode = MacroPlaybackMode.PlayOnce,
                RepeatCount = 1
            };
            // Ctrl Down, C Down, C Up, Ctrl Up, Wait 100ms, Ctrl Down, V Down, V Up, Ctrl Up
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyDown, KeyCode = 0x11, KeyName = "Ctrl" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyPress, KeyCode = 0x43, KeyName = "C", DelayMilliseconds = 25 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyUp, KeyCode = 0x11, KeyName = "Ctrl" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.Delay, DelayMilliseconds = 100 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyDown, KeyCode = 0x11, KeyName = "Ctrl" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyPress, KeyCode = 0x56, KeyName = "V", DelayMilliseconds = 25 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyUp, KeyCode = 0x11, KeyName = "Ctrl" });
            return m;
        }

        public static MacroDefinition CreateScreenshotSnip()
        {
            var m = new MacroDefinition
            {
                Id = "macro_snipping",
                Name = "Windows Screen Snip",
                Description = "Triggers Windows Snipping Tool (Win + Shift + S)",
                PlaybackMode = MacroPlaybackMode.PlayOnce,
                RepeatCount = 1
            };
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyDown, KeyCode = 0x5B, KeyName = "Win" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyDown, KeyCode = 0x10, KeyName = "Shift" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyPress, KeyCode = 0x53, KeyName = "S", DelayMilliseconds = 40 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyUp, KeyCode = 0x10, KeyName = "Shift" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyUp, KeyCode = 0x5B, KeyName = "Win" });
            return m;
        }

        public static MacroDefinition CreateRapidFire()
        {
            var m = new MacroDefinition
            {
                Id = "macro_rapidfire",
                Name = "Rapid Fire (Triple Click)",
                Description = "Sends 3 rapid mouse clicks with 35ms interval",
                PlaybackMode = MacroPlaybackMode.RepeatCount,
                RepeatCount = 3
            };
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.MouseClick, MouseButton = 1, DelayMilliseconds = 25 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.Delay, DelayMilliseconds = 35 });
            return m;
        }

        public static MacroDefinition CreateAutoClicker()
        {
            var m = new MacroDefinition
            {
                Id = "macro_autoclick",
                Name = "Fast Auto Clicker (10x Burst)",
                Description = "High-speed 10x mouse click burst for gaming & farming",
                PlaybackMode = MacroPlaybackMode.RepeatCount,
                RepeatCount = 10
            };
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.MouseClick, MouseButton = 1, DelayMilliseconds = 20 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.Delay, DelayMilliseconds = 25 });
            return m;
        }

        public static MacroDefinition CreateSelectAllCopy()
        {
            var m = new MacroDefinition
            {
                Id = "macro_selectallcopy",
                Name = "Select All & Copy",
                Description = "Selects entire text (Ctrl+A) then copies (Ctrl+C)",
                PlaybackMode = MacroPlaybackMode.PlayOnce,
                RepeatCount = 1
            };
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyDown, KeyCode = 0x11, KeyName = "Ctrl" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyPress, KeyCode = 0x41, KeyName = "A", DelayMilliseconds = 25 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.Delay, DelayMilliseconds = 50 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyPress, KeyCode = 0x43, KeyName = "C", DelayMilliseconds = 25 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyUp, KeyCode = 0x11, KeyName = "Ctrl" });
            return m;
        }

        public static MacroDefinition CreateShowDesktop()
        {
            var m = new MacroDefinition
            {
                Id = "macro_showdesktop",
                Name = "Quick Show Desktop",
                Description = "Minimizes/restores all windows instantly (Win+D)",
                PlaybackMode = MacroPlaybackMode.PlayOnce,
                RepeatCount = 1
            };
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyDown, KeyCode = 0x5B, KeyName = "Win" });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyPress, KeyCode = 0x44, KeyName = "D", DelayMilliseconds = 25 });
            m.Steps.Add(new MacroItem { ActionType = MacroActionType.KeyUp, KeyCode = 0x5B, KeyName = "Win" });
            return m;
        }
    }
}
