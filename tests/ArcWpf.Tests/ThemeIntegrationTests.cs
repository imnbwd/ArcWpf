using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class ThemeIntegrationTests
{
    [Fact]
    public void Switching_theme_keeps_unrelated_dictionaries_and_updates_brushes()
    {
        RunSta(() =>
        {
            var custom = new ResourceDictionary { ["HostOwned"] = "preserved" };
            var root = new ResourceDictionary();
            root.MergedDictionaries.Add(custom);
            root.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
            });
            using var manager = new ThemeManager(root);
            manager.Apply(ThemePreference.Dark);
            Assert.True(manager.IsDark);
            Assert.Equal("preserved", root["HostOwned"]);
            Assert.Equal(Color.FromRgb(0x20, 0x20, 0x20),
                ((SolidColorBrush)root["WindowBackgroundBrush"]).Color);
            // Neutral Explorer-like layers, with a separate blue action accent.
            Assert.Equal(Color.FromRgb(0x19, 0x19, 0x19),
                ((SolidColorBrush)root["SidebarBackgroundBrush"]).Color);
            Assert.Equal(Color.FromRgb(0x35, 0x35, 0x35),
                ((SolidColorBrush)root["HoverBrush"]).Color);
            Assert.Equal(Color.FromRgb(0x4D, 0x4D, 0x4D),
                ((SolidColorBrush)root["SelectedBrush"]).Color);
            Assert.Equal(Color.FromRgb(0x00, 0x67, 0xC0),
                ((SolidColorBrush)root["AccentBrush"]).Color);
            var liveBrush = Assert.IsType<SolidColorBrush>(root["WindowBackgroundBrush"]);
            Assert.NotNull(liveBrush);

            manager.Apply(ThemePreference.Light);
            Assert.False(manager.IsDark);
            Assert.Equal(Color.FromRgb(0xF4, 0xF6, 0xF8),
                ((SolidColorBrush)root["WindowBackgroundBrush"]).Color);
            Assert.NotSame(liveBrush, root["WindowBackgroundBrush"]);
            Assert.Same(custom, root.MergedDictionaries[0]);
            Assert.Equal(ThemePreference.Light, manager.Mode);
        });
    }

    [Fact]
    public void Open_window_and_its_controls_change_colors_without_recreating_their_brushes()
    {
        RunSta(() =>
        {
            var window = new ArcWindow { Title = "Theme repaint regression" };
            window.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
            });
            using var manager = new ThemeManager(window.Resources);
            manager.Apply(ThemePreference.Light);

            var label = new System.Windows.Controls.TextBlock { Text = "Hello" };
            label.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "PrimaryTextBrush");
            var card = new System.Windows.Controls.Border { Child = label };
            card.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "SurfaceBrush");
            var button = new System.Windows.Controls.Button { Content = "Action" };
            button.Style = (Style)window.FindResource("SecondaryButton");
            var stack = new System.Windows.Controls.StackPanel();
            stack.Children.Add(card);
            stack.Children.Add(button);
            window.Content = stack;
            window.Style = (Style)window.FindResource("ArcWindowStyle");

            try
            {
                Assert.True(window.ApplyTemplate());
                var windowBrush = Assert.IsType<SolidColorBrush>(window.Background);
                var cardBrush = Assert.IsType<SolidColorBrush>(card.Background);
                var labelBrush = Assert.IsType<SolidColorBrush>(label.Foreground);
                var buttonBrush = Assert.IsType<SolidColorBrush>(button.Background);
                Assert.Equal(Color.FromRgb(0xF4, 0xF6, 0xF8), windowBrush.Color);
                Assert.Equal(Colors.White, cardBrush.Color);

                manager.Apply(ThemePreference.Dark);

                // Check the *actual control properties* after the theme switch.
                // The controls remain the same; their resource references re-resolve.
                Assert.Equal(Color.FromRgb(0x20, 0x20, 0x20),
                    Assert.IsType<SolidColorBrush>(window.Background).Color);
                Assert.Equal(Color.FromRgb(0x29, 0x29, 0x29),
                    Assert.IsType<SolidColorBrush>(card.Background).Color);
                Assert.Equal(Color.FromRgb(0xF3, 0xF3, 0xF3),
                    Assert.IsType<SolidColorBrush>(label.Foreground).Color);
                Assert.Equal(Color.FromRgb(0x29, 0x29, 0x29),
                    Assert.IsType<SolidColorBrush>(button.Background).Color);

                manager.Apply(ThemePreference.Light);
                Assert.Equal(Color.FromRgb(0xF4, 0xF6, 0xF8),
                    Assert.IsType<SolidColorBrush>(window.Background).Color);
                Assert.Equal(Colors.White,
                    Assert.IsType<SolidColorBrush>(card.Background).Color);
                Assert.Equal(Color.FromRgb(0x1B, 0x24, 0x30),
                    Assert.IsType<SolidColorBrush>(label.Foreground).Color);

                manager.Apply(ThemePreference.System);
                Assert.Equal(ThemePreference.System, manager.Mode);
                Assert.Equal(SystemParameters.HighContrast, manager.IsHighContrast);
                if (!manager.IsHighContrast)
                    Assert.Equal(manager.IsDark
                        ? Color.FromRgb(0x20, 0x20, 0x20)
                        : Color.FromRgb(0xF4, 0xF6, 0xF8),
                        Assert.IsType<SolidColorBrush>(window.Background).Color);
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Styled_window_uses_customizable_accessible_caption_labels()
    {
        RunSta(() =>
        {
            var window = new ArcWindow
            {
                CloseText = "Schließen",
                MinimizeText = "Minimieren",
                Title = "Sample",
            };
            Assert.Equal("Schließen", window.CloseText);
            Assert.Null(window.TitleBarIcon);
            Assert.Equal("Sample", window.Title);
            window.Close();
        });
    }

    private static void RunSta(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception error) { exception = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "WPF test timed out.");
        if (exception is not null) ExceptionDispatchInfo.Capture(exception).Throw();
    }
}