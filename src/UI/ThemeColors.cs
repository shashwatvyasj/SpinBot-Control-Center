using System;
using System.Windows;
using System.Windows.Media;

namespace SpinBotControlCenter.UI
{
    public enum GlassTintPreset
    {
        ProfileSync = 0,
        AppleClear = 1,
        GlacierCyan = 2,
        DeepIndigo = 3,
        RoseQuartz = 4,
        EmeraldAurora = 5
    }

    public static class ThemeColors
    {
        // Deep AMOLED Obsidian + Botanical Forest-Sage Tonal Scale (Zero Neon Glare)
        public static readonly Color BackgroundColor = Color.FromArgb(0x78, 0x04, 0x06, 0x04);
        public static readonly Color SidebarColor = Color.FromArgb(0xB4, 0x06, 0x0A, 0x07);
        public static readonly Color CardColor = Color.FromArgb(0x98, 0x0D, 0x15, 0x0F);
        public static readonly Color CardHoverColor = Color.FromArgb(0xB0, 0x16, 0x28, 0x1A);
        public static readonly Color CardActiveColor = Color.FromArgb(0xBA, 0x12, 0x45, 0x23);
        public static readonly Color BorderColor = Color.FromArgb(0x36, 0x89, 0xA1, 0x79);
        public static readonly Color BorderLightColor = Color.FromArgb(0x88, 0x83, 0x9D, 0x73);

        public static readonly Color TextPrimaryColor = Color.FromRgb(0xF0, 0xF4, 0xEE);
        public static readonly Color TextSecondaryColor = Color.FromRgb(0xA4, 0xB3, 0x9F);
        public static readonly Color TextMutedColor = Color.FromRgb(0x63, 0x73, 0x5F);

        // Cohesive Monochromatic Forest-Sage Accents (From Deep Pine to Muted Sage)
        public static readonly Color AccentCyanColor = Color.FromRgb(0x83, 0x9D, 0x73);   // Primary Muted Sage Highlight
        public static readonly Color AccentIndigoColor = Color.FromRgb(0x4D, 0x7A, 0x56); // Mid Botanical Moss
        public static readonly Color AccentGreenColor = Color.FromRgb(0x5A, 0x7E, 0x5D);  // Balanced Forest Status Green
        public static readonly Color AccentAmberColor = Color.FromRgb(0xC9, 0x9B, 0x4B);  // Warm Muted Ochre
        public static readonly Color AccentRedColor = Color.FromRgb(0xC8, 0x5A, 0x5A);    // Muted Terracotta

        // Frozen Brushes
        public static readonly SolidColorBrush BackgroundBrush = new SolidColorBrush(BackgroundColor);
        public static readonly SolidColorBrush SidebarBrush = new SolidColorBrush(SidebarColor);
        public static readonly SolidColorBrush CardBrush = new SolidColorBrush(CardColor);
        public static readonly SolidColorBrush CardHoverBrush = new SolidColorBrush(CardHoverColor);
        public static readonly SolidColorBrush CardActiveBrush = new SolidColorBrush(CardActiveColor);
        public static readonly SolidColorBrush BorderBrush = new SolidColorBrush(BorderColor);
        public static readonly SolidColorBrush BorderLightBrush = new SolidColorBrush(BorderLightColor);

        public static readonly SolidColorBrush TextPrimaryBrush = new SolidColorBrush(TextPrimaryColor);
        public static readonly SolidColorBrush TextSecondaryBrush = new SolidColorBrush(TextSecondaryColor);
        public static readonly SolidColorBrush TextMutedBrush = new SolidColorBrush(TextMutedColor);

        public static readonly SolidColorBrush AccentCyanBrush = new SolidColorBrush(AccentCyanColor);
        public static readonly SolidColorBrush AccentIndigoBrush = new SolidColorBrush(AccentIndigoColor);
        public static readonly SolidColorBrush AccentGreenBrush = new SolidColorBrush(AccentGreenColor);
        public static readonly SolidColorBrush AccentAmberBrush = new SolidColorBrush(AccentAmberColor);
        public static readonly SolidColorBrush AccentRedBrush = new SolidColorBrush(AccentRedColor);
        public static readonly SolidColorBrush PrimaryButtonTextBrush = new SolidColorBrush(Color.FromRgb(0xF3, 0xF7, 0xF1));
        public static readonly SolidColorBrush BadgeInverseTextBrush = new SolidColorBrush(Color.FromRgb(0xF3, 0xF7, 0xF1));

        // Cached Frozen 3D AMOLED Depth Gradient Brushes
        public static readonly LinearGradientBrush DefaultGlassCardBrush;
        public static readonly LinearGradientBrush HoverGlassCardBrush;
        public static readonly LinearGradientBrush SubtlePanelGlassBrush;
        public static readonly LinearGradientBrush DefaultGlassBorderBrush;
        public static readonly LinearGradientBrush HoverCyanBorderBrush;
        public static readonly LinearGradientBrush InsetGlassBorderBrush;
        public static readonly LinearGradientBrush PrimaryGlassButtonBrush;

        static ThemeColors()
        {
            BackgroundBrush.Freeze();
            SidebarBrush.Freeze();
            CardBrush.Freeze();
            CardHoverBrush.Freeze();
            CardActiveBrush.Freeze();
            BorderBrush.Freeze();
            BorderLightBrush.Freeze();
            TextPrimaryBrush.Freeze();
            TextSecondaryBrush.Freeze();
            TextMutedBrush.Freeze();
            AccentCyanBrush.Freeze();
            AccentIndigoBrush.Freeze();
            AccentGreenBrush.Freeze();
            AccentAmberBrush.Freeze();
            AccentRedBrush.Freeze();
            PrimaryButtonTextBrush.Freeze();
            BadgeInverseTextBrush.Freeze();

            DefaultGlassCardBrush = BuildGlassCardBrush(null, false);
            HoverGlassCardBrush = BuildGlassCardBrush(null, true);
            SubtlePanelGlassBrush = BuildSunkenPanelBrush();
            DefaultGlassBorderBrush = BuildGlassSpecularBorder(null, false);
            HoverCyanBorderBrush = BuildGlassSpecularBorder(AccentCyanColor, true);
            InsetGlassBorderBrush = BuildInsetBorder();
            PrimaryGlassButtonBrush = BuildPrimaryButtonBrush();
        }

        public static LinearGradientBrush CreateGlassCardBrush(Color? tint = null, bool isHover = false)
        {
            if (!tint.HasValue)
            {
                return isHover ? HoverGlassCardBrush : DefaultGlassCardBrush;
            }
            return BuildGlassCardBrush(tint, isHover);
        }

        private static LinearGradientBrush BuildGlassCardBrush(Color? tint, bool isHover)
        {
            Color baseTint = tint.HasValue ? tint.Value : Color.FromRgb(0x0E, 0x16, 0x10);
            byte topAlpha = isHover ? (byte)0xC4 : (byte)0x9E;
            byte midAlpha = isHover ? (byte)0xB0 : (byte)0x8E;
            byte botAlpha = isHover ? (byte)0xA4 : (byte)0x86;

            // Elevated top surface catchlight -> deep AMOLED shadow underside for crisp depth
            Color topColor = Color.FromArgb(
                topAlpha,
                (byte)Math.Min(255, baseTint.R + (isHover ? 16 : 9)),
                (byte)Math.Min(255, baseTint.G + (isHover ? 24 : 14)),
                (byte)Math.Min(255, baseTint.B + (isHover ? 16 : 10)));
            Color midColor = Color.FromArgb(midAlpha, baseTint.R, baseTint.G, baseTint.B);
            Color botColor = Color.FromArgb(
                botAlpha,
                (byte)Math.Max(0, baseTint.R - 7),
                (byte)Math.Max(0, baseTint.G - 10),
                (byte)Math.Max(0, baseTint.B - 7));

            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(0.15, 1);
            brush.GradientStops.Add(new GradientStop(topColor, 0.0));
            brush.GradientStops.Add(new GradientStop(midColor, 0.48));
            brush.GradientStops.Add(new GradientStop(botColor, 1.0));
            brush.Freeze();
            return brush;
        }

        private static LinearGradientBrush BuildSunkenPanelBrush()
        {
            // Recessed AMOLED well sitting inside elevated cards for multi-level shadow depth
            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(0, 1);
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xB8, 0x04, 0x07, 0x05), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xA4, 0x08, 0x0E, 0x0A), 0.55));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xAE, 0x0B, 0x13, 0x0D), 1.0));
            brush.Freeze();
            return brush;
        }

        public static LinearGradientBrush CreateGlassSpecularBorder(Color? accent = null, bool strong = false)
        {
            if (!accent.HasValue && !strong) return DefaultGlassBorderBrush;
            if (accent.HasValue && accent.Value == AccentCyanColor && strong) return HoverCyanBorderBrush;
            return BuildGlassSpecularBorder(accent, strong);
        }

        private static LinearGradientBrush BuildGlassSpecularBorder(Color? accent, bool strong)
        {
            Color rimAccent = accent.HasValue ? accent.Value : Color.FromRgb(0x6F, 0x8C, 0x66);
            byte hi = strong ? (byte)0x88 : (byte)0x42;
            byte mid = strong ? (byte)0x56 : (byte)0x26;

            // Directional top-left sage catchlight -> bottom-right AMOLED ambient shadow
            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(1, 1);
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(hi, 0xA9, 0xBF, 0x9B), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(mid, rimAccent.R, rimAccent.G, rimAccent.B), 0.45));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xA8, 0x00, 0x00, 0x00), 1.0));
            brush.Freeze();
            return brush;
        }

        private static LinearGradientBrush BuildInsetBorder()
        {
            // Recessed groove: dark shadow at top edge, soft sage rim along bottom lip
            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(0, 1);
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x9A, 0x00, 0x00, 0x00), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x2A, 0x6F, 0x8C, 0x66), 1.0));
            brush.Freeze();
            return brush;
        }

        public static LinearGradientBrush CreatePrimaryButtonBrush()
        {
            return PrimaryGlassButtonBrush;
        }

        private static LinearGradientBrush BuildPrimaryButtonBrush()
        {
            // Muted botanical forest gradient (#547649 -> #20592C) — rich & tactile on AMOLED
            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(1, 1);
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xF5, 0x54, 0x76, 0x49), 0.0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xF5, 0x20, 0x59, 0x2C), 1.0));
            brush.Freeze();
            return brush;
        }

        public static Color GetPresetTintColor(GlassTintPreset preset, Color profileAccent)
        {
            switch (preset)
            {
                case GlassTintPreset.AppleClear:
                    return Color.FromRgb(0x06, 0x08, 0x06); // Pure AMOLED Pitch
                case GlassTintPreset.GlacierCyan:
                    return Color.FromRgb(0x0D, 0x1E, 0x11); // Deep Pine
                case GlassTintPreset.DeepIndigo:
                    return Color.FromRgb(0x13, 0x21, 0x18); // Midnight Moss
                case GlassTintPreset.RoseQuartz:
                    return Color.FromRgb(0x1A, 0x24, 0x19); // Dark Olive Obsidian
                case GlassTintPreset.EmeraldAurora:
                    return Color.FromRgb(0x11, 0x2B, 0x17); // Forest Canopy
                case GlassTintPreset.ProfileSync:
                default:
                    return Color.FromRgb(
                        (byte)(6 + (profileAccent.R / 10)),
                        (byte)(10 + (profileAccent.G / 8)),
                        (byte)(7 + (profileAccent.B / 10)));
            }
        }

        public static string GetPresetDisplayName(GlassTintPreset preset)
        {
            switch (preset)
            {
                case GlassTintPreset.ProfileSync: return "Tone: Forest Sync";
                case GlassTintPreset.AppleClear: return "AMOLED Pure Pitch";
                case GlassTintPreset.GlacierCyan: return "Tone: Deep Pine";
                case GlassTintPreset.DeepIndigo: return "Tone: Midnight Moss";
                case GlassTintPreset.RoseQuartz: return "Tone: Olive Slate";
                case GlassTintPreset.EmeraldAurora: return "Tone: Canopy Sage";
                default: return "Forest Glass";
            }
        }

        public static SolidColorBrush HexToBrush(string hex, SolidColorBrush fallback = null)
        {
            if (string.IsNullOrEmpty(hex)) return fallback ?? AccentCyanBrush;
            try
            {
                hex = hex.Trim().TrimStart('#');
                if (hex.Length == 6)
                {
                    byte r = Convert.ToByte(hex.Substring(0, 2), 16);
                    byte g = Convert.ToByte(hex.Substring(2, 2), 16);
                    byte b = Convert.ToByte(hex.Substring(4, 2), 16);
                    var br = new SolidColorBrush(Color.FromRgb(r, g, b));
                    br.Freeze();
                    return br;
                }
            }
            catch { }
            return fallback ?? AccentCyanBrush;
        }
    }
}
