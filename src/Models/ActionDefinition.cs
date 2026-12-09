using System;

namespace SpinBotControlCenter.Models
{
    public class ActionDefinition
    {
        public ActionCategory Category { get; set; }
        public string ActionId { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }

        // Keyboard Shortcut specifics
        public bool Ctrl { get; set; }
        public bool Alt { get; set; }
        public bool Shift { get; set; }
        public bool Win { get; set; }
        public int VirtualKey { get; set; }

        // Mouse action specifics
        public int MouseActionCode { get; set; }

        // Parameter for Application Launch or Macro reference
        public string TargetParameter { get; set; }

        public ActionDefinition()
        {
            Category = ActionCategory.Default;
            ActionId = "default";
            DisplayName = "Default Action";
            Description = "Standard mouse hardware function";
        }

        public static ActionDefinition CreateDefault(PhysicalMouseButton button)
        {
            switch (button)
            {
                case PhysicalMouseButton.LeftClick:
                    return new ActionDefinition { Category = ActionCategory.Default, ActionId = "default_left", DisplayName = "Left Click", Description = "Primary click" };
                case PhysicalMouseButton.RightClick:
                    return new ActionDefinition { Category = ActionCategory.Default, ActionId = "default_right", DisplayName = "Right Click", Description = "Secondary click / Context menu" };
                case PhysicalMouseButton.MiddleClick:
                    return new ActionDefinition { Category = ActionCategory.Default, ActionId = "default_middle", DisplayName = "Middle Click", Description = "Wheel click / Auto-scroll" };
                case PhysicalMouseButton.SideButton1:
                    return new ActionDefinition { Category = ActionCategory.Default, ActionId = "default_back", DisplayName = "Back (Side 1)", Description = "Navigate backward in browser / explorer" };
                case PhysicalMouseButton.SideButton2:
                    return new ActionDefinition { Category = ActionCategory.Default, ActionId = "default_forward", DisplayName = "Forward (Side 2)", Description = "Navigate forward in browser / explorer" };
                case PhysicalMouseButton.DpiCycle:
                    return new ActionDefinition { Category = ActionCategory.Default, ActionId = "default_dpi", DisplayName = "DPI Cycle", Description = "Hardware DPI sensor preset switch" };
                default:
                    return new ActionDefinition { Category = ActionCategory.Default, ActionId = "default", DisplayName = "Default", Description = "Default action" };
            }
        }

        public static ActionDefinition CreateShortcut(string id, string name, bool ctrl, bool alt, bool shift, bool win, int vk, string desc)
        {
            return new ActionDefinition
            {
                Category = ActionCategory.KeyboardShortcut,
                ActionId = id,
                DisplayName = name,
                Ctrl = ctrl,
                Alt = alt,
                Shift = shift,
                Win = win,
                VirtualKey = vk,
                Description = desc
            };
        }

        public static ActionDefinition CreateProductivity(string id, string name, string desc)
        {
            return new ActionDefinition
            {
                Category = ActionCategory.Productivity,
                ActionId = id,
                DisplayName = name,
                Description = desc
            };
        }

        public static ActionDefinition CreateMacroRef(string macroId, string macroName)
        {
            return new ActionDefinition
            {
                Category = ActionCategory.Macro,
                ActionId = "macro_" + macroId,
                DisplayName = "Macro: " + macroName,
                TargetParameter = macroId,
                Description = "Executes custom recorded macro sequence"
            };
        }

        public static ActionDefinition CreateAppLaunch(string appPath, string appName)
        {
            return new ActionDefinition
            {
                Category = ActionCategory.LaunchApplication,
                ActionId = "launch_" + appName.ToLowerInvariant(),
                DisplayName = "Launch: " + appName,
                TargetParameter = appPath,
                Description = "Launches " + appPath
            };
        }

        public static ActionDefinition CreateDisabled()
        {
            return new ActionDefinition
            {
                Category = ActionCategory.Disable,
                ActionId = "disabled",
                DisplayName = "Disabled",
                Description = "Button input is suppressed"
            };
        }
    }
}
