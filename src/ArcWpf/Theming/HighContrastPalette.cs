using System.Windows;
using System.Windows.Media;

namespace ArcWpf.Theming;

/// <summary>Builds a complete contrast palette from Windows colors; when contrast is
/// not enabled in Windows, explicit HighContrast uses a deterministic dark preview.</summary>
internal static class HighContrastPalette
{
    internal static ResourceDictionary Create()
    {
        var system = SystemParameters.HighContrast;
        var background = system ? SystemColors.WindowColor : Colors.Black;
        var text = system ? SystemColors.WindowTextColor : Colors.White;
        if (Contrast(text, background) < 4.5) text = BestText(background);
        var accent = system ? SystemColors.HighlightColor : Colors.Yellow;
        var onAccent = system ? SystemColors.HighlightTextColor : Colors.Black;
        if (Contrast(onAccent, accent) < 4.5) onAccent = BestText(accent);
        var accentText = system ? SystemColors.HotTrackColor : Colors.Yellow;
        if (Contrast(accentText, background) < 4.5) accentText = text;
        var focus = Contrast(accent, background) >= 3 ? accent : text;
        var disabled = system ? SystemColors.GrayTextColor : Color.FromRgb(190, 190, 190);
        if (Contrast(disabled, background) < 4.5) disabled = text;

        // Existing row templates retain their normal foreground. Use contrast-safe
        // tinted surfaces instead of placing WindowText over raw HighlightColor.
        var hover = SafeTint(background, text, 0.10);
        var selected = SafeTint(background, text, 0.22);
        var inactive = SafeTint(background, text, 0.15);
        var palette = new ResourceDictionary();
        void Brush(string key, Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            palette[key] = brush;
        }
        foreach (var key in new[] { "WindowBackgroundBrush", "SidebarBackgroundBrush", "SurfaceBrush",
            "SurfaceMutedBrush", "InputBackgroundBrush", "LoadingBackdropBrush", "OverlayBrush",
            "SubtleAccentBrush", "DangerSubtleBrush", "SuccessSubtleBrush", "WarningSubtleBrush", "InfoSubtleBrush" })
            Brush(key, background);
        foreach (var key in new[] { "PrimaryTextBrush", "BorderBrush", "BorderStrongBrush", "InputBorderBrush",
            "DangerTextBrush", "SuccessTextBrush", "WarningTextBrush", "InfoTextBrush", "ScrollThumbBrush" })
            Brush(key, text);
        if (Contrast(disabled, selected) < 4.5 || Contrast(disabled, inactive) < 4.5 ||
            Contrast(disabled, hover) < 4.5) disabled = text;
        Brush("MutedTextBrush", disabled);
        var disabledText = system ? SystemColors.GrayTextColor : Color.FromRgb(170, 170, 170);
        if (Contrast(disabledText, background) < 3 || disabledText == text)
            disabledText = SafeTint(text, background, 0.30, 3, background);
        Brush("DisabledTextBrush", disabledText);
        Brush("AccentBrush", accent);
        Brush("AccentHoverBrush", SafeTint(accent, onAccent, 0.08));
        Brush("AccentPressedBrush", SafeTint(accent, onAccent, 0.16));
        Brush("DangerBrush", accent);
        Brush("DangerHoverBrush", SafeTint(accent, onAccent, 0.08));
        Brush("OnAccentBrush", onAccent);
        Brush("OnDangerBrush", onAccent);
        Brush("AccentTextBrush", accentText);
        Brush("FocusBorderBrush", focus);
        Brush("InputHoverBorderBrush", focus);
        Brush("ScrollThumbHoverBrush", focus);
        Brush("HoverBrush", hover);
        Brush("SelectedBrush", selected);
        Brush("InactiveSelectedBrush", inactive);
        Brush("PressedOverlayBrush", Color.FromArgb(0, 0, 0, 0));
        Brush("EditorSelectionBrush", accent);
        Brush("EditorSelectionTextBrush", onAccent);
        palette["EditorSelectionOpacity"] = 1d;
        palette["DisabledOpacity"] = 1d;
        palette["ArcHighContrast"] = true;
        return palette;
    }

    internal static bool IsDark(Color color) => Luminance(color) < 0.179;

    private static Color BestText(Color background) =>
        Contrast(Colors.Black, background) >= Contrast(Colors.White, background) ? Colors.Black : Colors.White;

    private static Color SafeTint(Color background, Color text, double amount, double minimum = 4.5, Color? against = null)
    {
        while (amount > 0.001)
        {
            byte Mix(byte a, byte b) => (byte)Math.Round(a + (b - a) * amount);
            var result = Color.FromRgb(Mix(background.R, text.R), Mix(background.G, text.G), Mix(background.B, text.B));
            if (Contrast(against ?? text, result) >= minimum) return result;
            amount /= 2;
        }
        return background;
    }

    private static double Luminance(Color color)
    {
        static double Linear(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }

    internal static double Contrast(Color a, Color b)
    {
        var first = Luminance(a);
        var second = Luminance(b);
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }
}
