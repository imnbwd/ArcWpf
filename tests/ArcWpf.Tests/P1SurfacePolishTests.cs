using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

/// <summary>Check actual WPF control properties and contrast in both themes.</summary>
public sealed class P1SurfacePolishTests
{
    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Workspace_grid_only_changes_surface_and_tracks_palette_switch(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            var embedded = new DataGrid { Style = (Style)host.FindResource(typeof(DataGrid)) };
            var workspace = new DataGrid { Style = (Style)host.FindResource("WorkspaceDataGridStyle") };
            host.Content = new StackPanel { Children = { embedded, workspace } };
            try
            {
                host.Show();
                Flush(host);
                AssertBrush(host, "SurfaceBrush", embedded.Background);
                AssertBrush(host, "WindowBackgroundBrush", workspace.Background);
                // CanUserAddRows depends on the collection view; the named style must
                // leave operational behavior identical to the ordinary DataGrid.
                Assert.Equal(embedded.IsReadOnly, workspace.IsReadOnly);
                Assert.Equal(embedded.AutoGenerateColumns, workspace.AutoGenerateColumns);
                Assert.Equal(embedded.CanUserAddRows, workspace.CanUserAddRows);

                themes.Apply(mode == ThemePreference.Dark ? ThemePreference.Light : ThemePreference.Dark);
                Flush(host);
                AssertBrush(host, "SurfaceBrush", embedded.Background);
                AssertBrush(host, "WindowBackgroundBrush", workspace.Background);
            }
            finally { host.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Text_password_and_combo_have_clear_resting_and_focus_outlines(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            var text = new TextBox();
            var password = new PasswordBox();
            var combo = new ComboBox();
            combo.Items.Add("Choice");
            var outside = new Button { Content = "Outside" };
            host.Content = new StackPanel { Children = { text, password, combo, outside } };
            try
            {
                host.Show();
                Assert.True(outside.Focus());
                Flush(host);

                AssertBrush(host, "InputBorderBrush", text.BorderBrush);
                AssertBrush(host, "InputBorderBrush", password.BorderBrush);
                AssertBrush(host, "InputBorderBrush", combo.BorderBrush);
                text.ApplyTemplate();
                password.ApplyTemplate();
                var textBorder = Assert.IsType<Border>(text.Template.FindName("Bd", text));
                var passwordBorder = Assert.IsType<Border>(password.Template.FindName("Bd", password));
                AssertBrush(host, "InputBorderBrush", textBorder.BorderBrush);
                AssertBrush(host, "InputBorderBrush", passwordBorder.BorderBrush);

                Assert.True(text.Focus());
                Flush(host);
                AssertBrush(host, "FocusBorderBrush", textBorder.BorderBrush);
                Assert.True(password.Focus());
                Flush(host);
                AssertBrush(host, "FocusBorderBrush", passwordBorder.BorderBrush);
                Assert.True(combo.Focus());
                Flush(host);
                AssertBrush(host, "FocusBorderBrush", combo.BorderBrush);
            }
            finally { host.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Button_variants_keep_correct_borders_and_action_text_contrast(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            var secondary = new Button { Content = "Secondary", Style = (Style)host.FindResource("SecondaryButton") };
            var primary = new Button { Content = "Primary", Style = (Style)host.FindResource("PrimaryButton") };
            var danger = new Button { Content = "Danger", Style = (Style)host.FindResource("DangerButton") };
            var ghost = new Button { Content = "Ghost", Style = (Style)host.FindResource("GhostButton") };
            host.Content = new StackPanel { Children = { secondary, primary, danger, ghost } };
            try
            {
                host.Show();
                Flush(host);
                AssertBrush(host, "BorderStrongBrush", secondary.BorderBrush);
                AssertBrush(host, "AccentBrush", primary.BorderBrush);
                AssertBrush(host, "DangerBrush", danger.BorderBrush);
                Assert.Equal(Colors.Transparent, ColorOf(ghost.BorderBrush));

                var onAccent = ColorOf((Brush)host.FindResource("OnAccentBrush"));
                foreach (var key in new[] { "AccentBrush", "AccentHoverBrush", "AccentPressedBrush" })
                    Assert.True(Contrast(onAccent, ColorOf((Brush)host.FindResource(key))) >= 4.5,
                        $"{key} should preserve legible button labels.");

                var onDanger = ColorOf((Brush)host.FindResource("OnDangerBrush"));
                foreach (var key in new[] { "DangerBrush", "DangerHoverBrush" })
                    Assert.True(Contrast(onDanger, ColorOf((Brush)host.FindResource(key))) >= 4.5,
                        $"{key} should preserve legible destructive button labels.");
            }
            finally { host.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Input_hover_border_and_tab_selection_indicator_are_distinguishable(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            try
            {
                var surface = ColorOf((Brush)host.FindResource("SurfaceBrush"));
                var window = ColorOf((Brush)host.FindResource("WindowBackgroundBrush"));
                var input = ColorOf((Brush)host.FindResource("InputBackgroundBrush"));
                var restingBorder = ColorOf((Brush)host.FindResource("InputBorderBrush"));
                var hoverBorder = ColorOf((Brush)host.FindResource("InputHoverBorderBrush"));
                var tabIndicator = ColorOf((Brush)host.FindResource("AccentTextBrush"));
                // Measure against both the inside and the surfaces outside the input.
                foreach (var surrounding in new[] { surface, window, input })
                {
                    Assert.True(Contrast(restingBorder, surrounding) >= 3,
                        "Input resting outline needs sufficient contrast on every default surface.");
                    Assert.True(Contrast(hoverBorder, surrounding) >= 3,
                        "Input hover outline needs sufficient contrast on every default surface.");
                }
                Assert.True(Contrast(restingBorder, hoverBorder) >= 1.25,
                    "Hover should be distinguishable from the resting outline.");
                Assert.True(Contrast(tabIndicator, surface) >= 3);
            }
            finally { host.Close(); }
        });
    }

    private static void AssertBrush(FrameworkElement host, string key, Brush actual) =>
        Assert.Equal(ColorOf((Brush)host.FindResource(key)), ColorOf(actual));

    private static Color ColorOf(Brush brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static double Contrast(Color first, Color second)
    {
        static double Luminance(Color c)
        {
            static double Part(byte value)
            {
                var n = value / 255d;
                return n <= 0.04045 ? n / 12.92 : Math.Pow((n + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Part(c.R) + 0.7152 * Part(c.G) + 0.0722 * Part(c.B);
        }
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static ArcWindow CreateHost()
    {
        var host = new ArcWindow { Width = 520, Height = 380 };
        host.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
        });
        return host;
    }

    private static void Flush(Window host) =>
        host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { error = exception; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "WPF surface polish test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
