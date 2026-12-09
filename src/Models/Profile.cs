using System;
using System.Collections.Generic;

namespace SpinBotControlCenter.Models
{
    public class Profile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string AccentColorHex { get; set; }
        public string IconGlyph { get; set; }

        public Dictionary<PhysicalMouseButton, ActionDefinition> ButtonMappings { get; set; }
        public Dictionary<PhysicalMouseButton, ActionDefinition> DoubleClickMappings { get; set; }
        public Dictionary<PhysicalMouseButton, ActionDefinition> LongPressMappings { get; set; }
        public Dictionary<ButtonChordType, ActionDefinition> ChordMappings { get; set; }
        public Dictionary<PhysicalMouseButton, ScrollGestureAction> ScrollGestures { get; set; }

        public bool EnableFloatingHud { get; set; }
        public bool EnableSmartGestures { get; set; }
        public int LongPressDelayMs { get; set; }

        public int WindowsPointerSpeed { get; set; }
        public double SoftwareSensitivityMultiplier { get; set; }
        public bool EnhancePointerPrecision { get; set; }
        public int HardwareDpiPreset { get; set; }
        public int WheelScrollLines { get; set; }
        public int WheelScrollChars { get; set; }
        public bool ScrollOneScreenAtATime { get; set; }

        public string AmbientLightingColorHex { get; set; }
        public string LightingModeName { get; set; }
        public RgbLightingEffect RgbEffect { get; set; }
        public string RgbPrimaryColorHex { get; set; }
        public string RgbSecondaryColorHex { get; set; }
        public int RgbSpeed { get; set; }
        public int RgbBrightness { get; set; }
        public int RgbDirection { get; set; }

        public List<string> AssociatedProcesses { get; set; }
        public bool IsActive { get; set; }
        public bool IsBuiltIn { get; set; }

        public Profile()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "Default Profile";
            Description = "General usage settings";
            AccentColorHex = "#839D73";
            IconGlyph = "M";
            ButtonMappings = new Dictionary<PhysicalMouseButton, ActionDefinition>();
            DoubleClickMappings = new Dictionary<PhysicalMouseButton, ActionDefinition>();
            LongPressMappings = new Dictionary<PhysicalMouseButton, ActionDefinition>();
            ChordMappings = new Dictionary<ButtonChordType, ActionDefinition>();
            ScrollGestures = new Dictionary<PhysicalMouseButton, ScrollGestureAction>();
            EnableFloatingHud = true;
            EnableSmartGestures = true;
            LongPressDelayMs = 420;
            WindowsPointerSpeed = 10;
            SoftwareSensitivityMultiplier = 1.0;
            EnhancePointerPrecision = false;
            HardwareDpiPreset = 1600;
            WheelScrollLines = 3;
            WheelScrollChars = 3;
            ScrollOneScreenAtATime = false;
            AmbientLightingColorHex = "#718F5F";
            LightingModeName = "Rainbow Wave";
            RgbEffect = RgbLightingEffect.RainbowWave;
            RgbPrimaryColorHex = "#718F5F";
            RgbSecondaryColorHex = "#EC4899";
            RgbSpeed = 5;
            RgbBrightness = 85;
            RgbDirection = 0;
            AssociatedProcesses = new List<string>();
            IsActive = false;
            IsBuiltIn = false;

            ResetToDefaultMappings();
        }

        public void ResetToDefaultMappings()
        {
            ButtonMappings[PhysicalMouseButton.LeftClick] = ActionDefinition.CreateDefault(PhysicalMouseButton.LeftClick);
            ButtonMappings[PhysicalMouseButton.RightClick] = ActionDefinition.CreateDefault(PhysicalMouseButton.RightClick);
            ButtonMappings[PhysicalMouseButton.MiddleClick] = ActionDefinition.CreateDefault(PhysicalMouseButton.MiddleClick);
            ButtonMappings[PhysicalMouseButton.SideButton1] = ActionDefinition.CreateDefault(PhysicalMouseButton.SideButton1);
            ButtonMappings[PhysicalMouseButton.SideButton2] = ActionDefinition.CreateDefault(PhysicalMouseButton.SideButton2);
            ButtonMappings[PhysicalMouseButton.DpiCycle] = ActionDefinition.CreateDefault(PhysicalMouseButton.DpiCycle);

            // Default Smart Hold + Scroll Gestures
            ScrollGestures.Clear();
            ScrollGestures[PhysicalMouseButton.SideButton1] = ScrollGestureAction.Volume;     // Back + Scroll = Volume
            ScrollGestures[PhysicalMouseButton.SideButton2] = ScrollGestureAction.Brightness; // Forward + Scroll = Brightness
            ScrollGestures[PhysicalMouseButton.MiddleClick] = ScrollGestureAction.HorizontalScroll;

            // Default Long-Press & Double-Click helpers
            LongPressMappings.Clear();
            LongPressMappings[PhysicalMouseButton.MiddleClick] = ActionDefinition.CreateProductivity("prod_playpause", "Play / Pause Media", "Toggle music/video playback");

            DoubleClickMappings.Clear();

            // Default 2-Button Chords
            ChordMappings.Clear();
            ChordMappings[ButtonChordType.BackPlusForward] = ActionDefinition.CreateProductivity("prod_volmute", "Mute Volume", "Toggle master audio mute");
            ChordMappings[ButtonChordType.BackPlusRight] = ActionDefinition.CreateShortcut("key_snip", "Screen Snip (Win + Shift + S)", false, false, true, true, 0x53, "Windows Snipping Tool");
        }

        public static Profile CreateDailyProductivity()
        {
            var p = new Profile
            {
                Id = "profile_productivity",
                Name = "Daily Productivity",
                Description = "Optimized for multitasking, web browsing, and office work",
                AccentColorHex = "#839D73", // Refined Botanical Sage
                IconGlyph = "briefcase",
                WindowsPointerSpeed = 10,
                HardwareDpiPreset = 1200,
                AmbientLightingColorHex = "#718F5F",
                IsBuiltIn = true,
                IsActive = true
            };
            p.AssociatedProcesses.Add("explorer.exe");
            p.AssociatedProcesses.Add("excel.exe");
            p.AssociatedProcesses.Add("winword.exe");

            // Custom mappings: Side 1 = Copy, Side 2 = Paste
            p.ButtonMappings[PhysicalMouseButton.SideButton1] = ActionDefinition.CreateProductivity("prod_copy", "Copy (Ctrl+C)", "Copy current selection to clipboard");
            p.ButtonMappings[PhysicalMouseButton.SideButton2] = ActionDefinition.CreateProductivity("prod_paste", "Paste (Ctrl+V)", "Paste clipboard contents");
            return p;
        }

        public static Profile CreateCoding()
        {
            var p = new Profile
            {
                Id = "profile_coding",
                Name = "Software Development",
                Description = "Fast code navigation, undo/redo, and terminal workflows",
                AccentColorHex = "#5A7E5D", // Forest Moss Green
                IconGlyph = "code",
                WindowsPointerSpeed = 10,
                HardwareDpiPreset = 1600,
                AmbientLightingColorHex = "#5A7E5D",
                IsBuiltIn = true,
                IsActive = false
            };
            p.AssociatedProcesses.Add("code.exe");
            p.AssociatedProcesses.Add("devenv.exe");
            p.AssociatedProcesses.Add("windowsterminal.exe");
            p.AssociatedProcesses.Add("idea64.exe");

            // Side 1 = Undo (Ctrl+Z), Side 2 = Redo (Ctrl+Y)
            p.ButtonMappings[PhysicalMouseButton.SideButton1] = ActionDefinition.CreateProductivity("prod_undo", "Undo (Ctrl+Z)", "Revert last change in editor");
            p.ButtonMappings[PhysicalMouseButton.SideButton2] = ActionDefinition.CreateProductivity("prod_redo", "Redo (Ctrl+Y)", "Redo reverted change");
            return p;
        }

        public static Profile CreateGaming()
        {
            var p = new Profile
            {
                Id = "profile_gaming",
                Name = "Gaming (FPS / Action)",
                Description = "High precision, low latency, macro weapon switching",
                AccentColorHex = "#B85A7E", // Muted Rose Berry
                IconGlyph = "gamepad",
                WindowsPointerSpeed = 10,
                HardwareDpiPreset = 2400,
                EnhancePointerPrecision = false, // Gamers prefer raw 1:1 input without pointer acceleration!
                AmbientLightingColorHex = "#B85A7E",
                IsBuiltIn = true,
                IsActive = false
            };
            p.AssociatedProcesses.Add("valorant.exe");
            p.AssociatedProcesses.Add("cs2.exe");
            p.AssociatedProcesses.Add("overwatch.exe");

            // Side 1 = Rapid Fire Macro, Side 2 = Melee (Key V)
            p.ButtonMappings[PhysicalMouseButton.SideButton1] = ActionDefinition.CreateMacroRef("macro_rapidfire", "Rapid Fire Click");
            p.ButtonMappings[PhysicalMouseButton.SideButton2] = ActionDefinition.CreateShortcut("key_v", "Melee Attack (V)", false, false, false, false, 0x56, "Press V key");
            return p;
        }

        public static Profile CreateVideoEditing()
        {
            var p = new Profile
            {
                Id = "profile_video_editing",
                Name = "Video Editing & Media",
                Description = "Timeline scrubbing, cut clips, and screen capture",
                AccentColorHex = "#7869A8", // Muted Twilight Indigo
                IconGlyph = "film",
                WindowsPointerSpeed = 9,
                HardwareDpiPreset = 1200,
                AmbientLightingColorHex = "#7869A8",
                IsBuiltIn = true,
                IsActive = false
            };
            p.AssociatedProcesses.Add("premiere.exe");
            p.AssociatedProcesses.Add("afterfx.exe");
            p.AssociatedProcesses.Add("resolve.exe");

            // Side 1 = Cut / Split (Ctrl+K), Side 2 = Snipping Tool
            p.ButtonMappings[PhysicalMouseButton.SideButton1] = ActionDefinition.CreateShortcut("key_ctrl_k", "Razor Cut (Ctrl+K)", true, false, false, false, 0x4B, "Split clip at playhead");
            p.ButtonMappings[PhysicalMouseButton.SideButton2] = ActionDefinition.CreateMacroRef("macro_snipping", "Windows Screen Snip");
            return p;
        }

        public static Profile CreateWebBrowsing()
        {
            var p = new Profile
            {
                Id = "profile_web",
                Name = "Web Browsing",
                Description = "Smooth web navigation, tab switching, and zooming",
                AccentColorHex = "#B58942", // Warm Muted Ochre
                IconGlyph = "globe",
                WindowsPointerSpeed = 10,
                HardwareDpiPreset = 1600,
                AmbientLightingColorHex = "#B58942",
                IsBuiltIn = true,
                IsActive = false
            };
            p.AssociatedProcesses.Add("chrome.exe");
            p.AssociatedProcesses.Add("msedge.exe");
            p.AssociatedProcesses.Add("firefox.exe");
            p.AssociatedProcesses.Add("brave.exe");

            // Side 1 = Back, Side 2 = Forward
            p.ButtonMappings[PhysicalMouseButton.SideButton1] = ActionDefinition.CreateDefault(PhysicalMouseButton.SideButton1);
            p.ButtonMappings[PhysicalMouseButton.SideButton2] = ActionDefinition.CreateDefault(PhysicalMouseButton.SideButton2);
            return p;
        }

        public Profile Clone(string newName)
        {
            var p = new Profile
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = newName,
                Description = this.Description + " (Copy)",
                AccentColorHex = this.AccentColorHex,
                IconGlyph = this.IconGlyph,
                WindowsPointerSpeed = this.WindowsPointerSpeed,
                SoftwareSensitivityMultiplier = this.SoftwareSensitivityMultiplier,
                EnhancePointerPrecision = this.EnhancePointerPrecision,
                HardwareDpiPreset = this.HardwareDpiPreset,
                WheelScrollLines = this.WheelScrollLines,
                WheelScrollChars = this.WheelScrollChars,
                ScrollOneScreenAtATime = this.ScrollOneScreenAtATime,
                AmbientLightingColorHex = this.AmbientLightingColorHex,
                LightingModeName = this.LightingModeName,
                RgbEffect = this.RgbEffect,
                RgbPrimaryColorHex = this.RgbPrimaryColorHex,
                RgbSecondaryColorHex = this.RgbSecondaryColorHex,
                RgbSpeed = this.RgbSpeed,
                RgbBrightness = this.RgbBrightness,
                RgbDirection = this.RgbDirection,
                IsBuiltIn = false,
                IsActive = false,
                EnableFloatingHud = this.EnableFloatingHud,
                EnableSmartGestures = this.EnableSmartGestures,
                LongPressDelayMs = this.LongPressDelayMs
            };

            foreach (var kvp in this.ButtonMappings)
            {
                p.ButtonMappings[kvp.Key] = kvp.Value;
            }
            foreach (var kvp in this.DoubleClickMappings)
            {
                p.DoubleClickMappings[kvp.Key] = kvp.Value;
            }
            foreach (var kvp in this.LongPressMappings)
            {
                p.LongPressMappings[kvp.Key] = kvp.Value;
            }
            foreach (var kvp in this.ChordMappings)
            {
                p.ChordMappings[kvp.Key] = kvp.Value;
            }
            foreach (var kvp in this.ScrollGestures)
            {
                p.ScrollGestures[kvp.Key] = kvp.Value;
            }

            p.AssociatedProcesses.AddRange(this.AssociatedProcesses);
            return p;
        }
    }
}
