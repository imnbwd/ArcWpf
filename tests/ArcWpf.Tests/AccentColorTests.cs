using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class AccentColorTests
{
    private static readonly Color Purple = Color.FromRgb(124, 58, 237);

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Generated_roles_preserve_contrast_and_status_colors(ThemePreference mode)
    {
        Sta(() =>
        {
            var root = Root("Theme");
            using var themes = new ThemeManager(root);
            themes.Apply(mode);
            var baseline = themes.CreatePaletteDictionary();
            var seeds = new[] { Colors.Black, Colors.White, Colors.Yellow, Colors.Lime,
                Colors.Blue, Colors.Red, Colors.Cyan, Colors.Magenta, Colors.Gray,
                Color.FromRgb(1, 2, 3), Color.FromRgb(254, 253, 252), Purple };
            foreach (var seed in seeds)
            {
                themes.SetAccentColor(seed);
                var palette = themes.CreatePaletteDictionary();
                Assert.Equal(seed, themes.CustomAccentColor);
                Assert.Equal(AccentColorMode.Custom, themes.AccentMode);
                Assert.Equal(Brush(palette, "AccentBrush"), themes.EffectiveAccentColor);
                Assert.Equal(baseline.Count, palette.Count);
                Assert.NotEqual(Brush(palette, "AccentBrush"), Brush(palette, "AccentHoverBrush"));
                Assert.NotEqual(Brush(palette, "AccentHoverBrush"), Brush(palette, "AccentPressedBrush"));
                foreach (var key in baseline.Keys)
                    Assert.IsType<SolidColorBrush>(palette[key]);

                var surfaceKeys = new[] { "WindowBackgroundBrush", "SidebarBackgroundBrush",
                    "SurfaceBrush", "SurfaceMutedBrush", "InputBackgroundBrush", "HoverBrush" };
                foreach (var state in new[] { "AccentBrush", "AccentHoverBrush", "AccentPressedBrush" })
                {
                    var fill = Brush(palette, state);
                    Check(Brush(palette, "OnAccentBrush"), fill, 4.5, seed, state);
                    foreach (var key in surfaceKeys)
                        Check(fill, Brush(palette, key), 3, seed, state + "/" + key);
                }
                foreach (var key in surfaceKeys.Concat(new[] { "SelectedBrush", "InactiveSelectedBrush", "SubtleAccentBrush" }))
                {
                    Check(Brush(palette, "AccentTextBrush"), Brush(palette, key), 4.5, seed, key);
                    Check(Brush(palette, "FocusBorderBrush"), Brush(palette, key), 3, seed, key);
                }
                foreach (var key in surfaceKeys.Take(5))
                {
                    var composite = Blend(Brush(palette, key), Brush(palette, "EditorSelectionBrush"), 0.60);
                    Check(Brush(palette, "EditorSelectionTextBrush"), composite, 4.5, seed, key);
                }
                foreach (var key in new[] { "DangerBrush", "DangerHoverBrush", "DangerTextBrush",
                    "SuccessTextBrush", "WarningTextBrush", "InfoTextBrush", "WindowBackgroundBrush",
                    "HoverBrush", "InactiveSelectedBrush" })
                    Assert.Equal(Brush(baseline, key), Brush(palette, key));
            }

            themes.ResetAccentColor();
            Assert.Equal(AccentColorMode.Default, themes.AccentMode);
            Assert.Null(themes.CustomAccentColor);
            var reset = themes.CreatePaletteDictionary();
            foreach (var key in baseline.Keys)
                Assert.Equal(((SolidColorBrush)baseline[key]).Color, ((SolidColorBrush)reset[key]).Color);
        });
    }

    [Fact]
    public void Preference_events_and_high_contrast_are_independent_of_effective_palette()
    {
        Sta(() =>
        {
            var root = Root("WindowOnly");
            var overrides = new ResourceDictionary { ["HostMarker"] = "retained",
                ["AccentBrush"] = new SolidColorBrush(Colors.Salmon) };
            root.MergedDictionaries.Add(overrides);
            using var themes = new ThemeManager(root);
            Assert.Throws<InvalidOperationException>(() => new ThemeManager(root));
            var paletteEvents = 0;
            var appearanceEvents = 0;
            var accentEvents = 0;
            themes.ThemeChanged += (_, _) => paletteEvents++;
            themes.PreferenceChanged += (_, _) => appearanceEvents++;
            themes.AccentPreferenceChanged += (_, _) => accentEvents++;

            // Inserting before first Apply must not make the active palette use a stale index.
            var earlier = new ResourceDictionary { ["Earlier"] = true };
            root.MergedDictionaries.Insert(0, earlier);
            themes.Apply(ThemePreference.Light, AccentColorMode.Custom, Purple);
            var count = root.MergedDictionaries.Count;
            Assert.Equal(1, paletteEvents);
            Assert.Equal(1, appearanceEvents);
            Assert.Equal(1, accentEvents);
            Assert.Same(overrides, root.MergedDictionaries.Last());
            Assert.Equal(Colors.Salmon, Brush(root, "AccentBrush"));
            Assert.Equal(themes.EffectiveAccentColor, Brush(themes.CreatePaletteDictionary(), "AccentBrush"));
            themes.SetAccentColor(Purple);
            Assert.Equal(1, paletteEvents);
            Assert.Equal(1, accentEvents);

            themes.Apply(ThemePreference.Dark);
            Assert.Equal(Purple, themes.CustomAccentColor);
            Assert.Equal(2, paletteEvents);
            var darkAccent = themes.EffectiveAccentColor;
            themes.Apply(ThemePreference.HighContrast);
            Assert.True(themes.IsHighContrast);
            Assert.Equal(Purple, themes.CustomAccentColor);
            var contrast = themes.EffectiveAccentColor;
            var before = paletteEvents;
            themes.SetAccentColor(Colors.Teal);
            Assert.Equal(before, paletteEvents);
            Assert.Equal(contrast, themes.EffectiveAccentColor);
            Assert.Equal(Colors.Teal, themes.CustomAccentColor);

            themes.Apply(ThemePreference.Dark);
            Assert.False(themes.IsHighContrast);
            Assert.Equal(Colors.Teal, themes.CustomAccentColor);
            Assert.NotEqual(darkAccent, themes.EffectiveAccentColor);
            themes.UseSystemAccentColor();
            Assert.Equal(AccentColorMode.System, themes.AccentMode);
            Assert.Null(themes.CustomAccentColor);
            var snapshot = themes.EffectiveAccentColor;
            themes.RefreshSystemTheme();
            Assert.Equal(snapshot, themes.EffectiveAccentColor);
            // The system preference and the same explicit RGB seed derive identical roles.
            var system = SystemColors.AccentColor;
            var beforeEquivalent = paletteEvents;
            themes.SetAccentColor(Color.FromRgb(system.R, system.G, system.B));
            Assert.Equal(snapshot, themes.EffectiveAccentColor);
            Assert.Equal(beforeEquivalent, paletteEvents);
            themes.UseSystemAccentColor();
            Assert.Equal(beforeEquivalent, paletteEvents);
            Assert.Equal(count, root.MergedDictionaries.Count);
            Assert.Equal(Colors.Salmon, Brush(root, "AccentBrush"));
            Assert.Equal("retained", root["HostMarker"]);

            Assert.Throws<ArgumentException>(() => themes.SetAccentColor(Colors.Transparent));
            Assert.Throws<ArgumentException>(() => themes.Apply(ThemePreference.Light, AccentColorMode.Custom));
            Assert.Throws<ArgumentException>(() => themes.Apply(ThemePreference.Light, AccentColorMode.System, Purple));
            Assert.Equal(AccentColorMode.System, themes.AccentMode);
        });
    }

    [Fact]
    public void Existing_controls_and_detached_palette_refresh_without_recreating_views()
    {
        Sta(() =>
        {
            var window = new Window { Width = 440, Height = 320, ShowInTaskbar = false };
            window.Resources.MergedDictionaries.Add(Load("Theme"));
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(ThemePreference.Light);
            var button = new Button { Content = "Primary", Style = (Style)window.FindResource("PrimaryButton") };
            var editor = new TextBox { Text = "Selection" };
            var popup = new ContextMenu();
            var popupPalette = themes.CreatePaletteDictionary();
            popup.Resources.MergedDictionaries.Add(popupPalette);
            themes.ThemeChanged += (_, _) =>
            {
                var index = popup.Resources.MergedDictionaries.IndexOf(popupPalette);
                popupPalette = themes.CreatePaletteDictionary();
                popup.Resources.MergedDictionaries[index] = popupPalette;
            };
            window.Content = new StackPanel { Children = { button, editor } };
            try
            {
                window.Show();
                Flush(window);
                var original = ((SolidColorBrush)button.Background).Color;
                themes.SetAccentColor(Purple);
                Flush(window);
                Assert.NotEqual(original, ((SolidColorBrush)button.Background).Color);
                Assert.Equal(themes.EffectiveAccentColor, ((SolidColorBrush)button.Background).Color);
                Assert.Equal(Brush(window.Resources, "AccentPressedBrush"),
                    ((SolidColorBrush)ChromeAssist.GetPressedBackground(button)!).Color);
                Assert.Equal(Brush(window.Resources, "EditorSelectionBrush"), ((SolidColorBrush)editor.SelectionBrush).Color);
                Assert.Equal(themes.EffectiveAccentColor, Brush(popup.Resources, "AccentBrush"));
                themes.Apply(ThemePreference.Dark);
                Flush(window);
                Assert.Equal(themes.EffectiveAccentColor, ((SolidColorBrush)button.Background).Color);
                themes.ResetAccentColor();
                Flush(window);
                Assert.Equal(Color.FromRgb(0x00, 0x67, 0xC0), ((SolidColorBrush)button.Background).Color);
            }
            finally { window.Close(); }
        });
    }

    private static ResourceDictionary Root(string entry)
    {
        var root = new ResourceDictionary();
        root.MergedDictionaries.Add(Load(entry));
        return root;
    }

    private static ResourceDictionary Load(string entry) => new()
    {
        Source = new Uri($"/ArcWpf;component/Themes/{entry}.xaml", UriKind.Relative)
    };

    private static Color Brush(ResourceDictionary palette, string key) =>
        Assert.IsType<SolidColorBrush>(palette[key]).Color;

    private static Color Blend(Color from, Color to, double amount)
    {
        static byte Mix(byte a, byte b, double t) => (byte)Math.Round(a + (b - a) * t);
        return Color.FromRgb(Mix(from.R, to.R, amount), Mix(from.G, to.G, amount), Mix(from.B, to.B, amount));
    }

    private static void Check(Color foreground, Color background, double minimum, Color seed, string role)
    {
        static double Luminance(Color color)
        {
            static double F(byte c)
            {
                var x = c / 255d;
                return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * F(color.R) + 0.7152 * F(color.G) + 0.0722 * F(color.B);
        }
        var a = Luminance(foreground);
        var b = Luminance(background);
        Assert.True((Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05) >= minimum,
            $"{seed}: {role} below {minimum}:1");
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
    }

    private static void Sta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception e) { failure = e; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "Accent color test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
