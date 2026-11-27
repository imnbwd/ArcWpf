using System.Windows;
using System.Windows.Media;

namespace ArcWpf.Theming;

/// <summary>Derives semantic roles from a single opaque seed. Does not change
/// neutral surfaces, destructive/status colors, or host resource overrides.</summary>
internal static class AccentPalette
{
    internal static void Apply(ResourceDictionary palette, Color seed, bool dark)
    {
        Color Read(string key) => ((SolidColorBrush)palette[key]).Color;
        void Put(string key, Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            palette[key] = brush;
        }

        var surfaces = new[] { "WindowBackgroundBrush", "SidebarBackgroundBrush", "SurfaceBrush",
            "SurfaceMutedBrush", "InputBackgroundBrush", "HoverBrush" }.Select(Read).ToArray();
        var background = Read("WindowBackgroundBrush");
        var primary = Read("PrimaryTextBrush");
        var muted = Read("MutedTextBrush");
        // Darken light-theme seeds, lighten dark-theme seeds; keep the hue
        // as close as possible while ensuring the accent is visible.
        var direction = dark ? Colors.White : Colors.Black;
        var onAccent = dark ? Colors.Black : Colors.White;
        bool ReadableFill(Color color) => Contrast(color, onAccent) >= 4.5 &&
            surfaces.All(surface => Contrast(color, surface) >= 3);
        var fill = Adjust(seed, direction, ReadableFill);
        var selected = Tint(background, fill, 0.12, c => Contrast(primary, c) >= 4.5 &&
            Contrast(muted, c) >= 4.5 && Contrast(fill, c) >= 3);
        var inactive = Read("InactiveSelectedBrush");
        // Inactive selection stays neutral; its text is unchanged.
        var subtle = Tint(Read("SurfaceBrush"), fill, 0.10, c => Contrast(primary, c) >= 4.5 &&
            Contrast(muted, c) >= 4.5 && Contrast(fill, c) >= 3);
        var textSurfaces = surfaces.Concat(new[] { selected, inactive, subtle }).ToArray();
        var text = Adjust(seed, direction, c => textSurfaces.All(surface => Contrast(c, surface) >= 4.5));
        var focus = Adjust(seed, direction, c => textSurfaces.All(surface => Contrast(c, surface) >= 3));

        // Shift fill away from its foreground on hover/press. A fixed
        // foreground across the entire state family prevents flashing.
        var stateDirection = fill == direction ||
            (Math.Abs(fill.R - direction.R) + Math.Abs(fill.G - direction.G) + Math.Abs(fill.B - direction.B) < 40)
            ? onAccent : direction;
        var hover = StateColor(fill, fill, stateDirection, onAccent, 0.12, ReadableFill);
        var pressed = StateColor(fill, hover, stateDirection, onAccent, 0.24, ReadableFill);
        // Keep an identical foreground for all three action fills; near
        // black/white seeds reverse the state tint to keep feedback visible.
        Put("AccentBrush", fill);
        Put("AccentHoverBrush", hover);
        Put("AccentPressedBrush", pressed);
        Put("AccentTextBrush", text);
        Put("SubtleAccentBrush", subtle);
        Put("OnAccentBrush", onAccent);
        Put("FocusBorderBrush", focus);
        Put("SelectedBrush", selected);

        // WPF editor selection uses a 60% overlay. Tune the brush against
        // the actual composited background, not the opaque color in isolation.
        var editorSurfaces = surfaces.Take(5).ToArray();
        var selection = Adjust(fill, background, c => editorSurfaces.All(surface =>
            Contrast(primary, Blend(surface, c, 0.60)) >= 4.5));
        Put("EditorSelectionBrush", selection);
        Put("EditorSelectionTextBrush", primary);
    }

    private static Color StateColor(Color fill, Color previous, Color preferred, Color opposite,
        double amount, Func<Color, bool> acceptable)
    {
        static int Distance(Color a, Color b) =>
            Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
        foreach (var target in new[] { preferred, opposite, Colors.Black, Colors.White }.Distinct())
        {
            for (var step = 0; step <= 100; step++)
            {
                var candidate = Blend(fill, target, Math.Min(1, amount + step / 100d));
                if (Distance(candidate, fill) >= 12 && Distance(candidate, previous) >= 12 && acceptable(candidate))
                    return candidate;
            }
        }
        return previous;
    }

    private static Color Adjust(Color seed, Color target, Func<Color, bool> acceptable)
    {
        if (acceptable(seed)) return seed;
        for (var i = 1; i <= 100; i++)
        {
            var candidate = Blend(seed, target, i / 100d);
            if (acceptable(candidate)) return candidate;
        }
        return target;
    }

    private static Color Tint(Color background, Color accent, double amount, Func<Color, bool> acceptable)
    {
        for (var i = 0; i < 12; i++, amount *= 0.5)
        {
            var candidate = Blend(background, accent, amount);
            if (acceptable(candidate)) return candidate;
        }
        return background;
    }

    private static Color Blend(Color from, Color to, double amount)
    {
        static byte Channel(byte a, byte b, double t) => (byte)Math.Round(a + (b - a) * t);
        return Color.FromRgb(Channel(from.R, to.R, amount), Channel(from.G, to.G, amount),
            Channel(from.B, to.B, amount));
    }

    private static double Contrast(Color first, Color second) => HighContrastPalette.Contrast(first, second);
}
