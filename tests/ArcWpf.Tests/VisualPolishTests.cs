using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

/// <summary>Visual control-template checks on a real WPF STA thread.</summary>
public sealed class VisualPolishTests
{
    [Fact]
    public void Buttons_use_one_shared_corner_surface_and_inset_state_layers()
    {
        RunSta(() =>
        {
            var window = CreateHost();
            var stack = new StackPanel();
            window.Content = stack;
            try
            {
                foreach (var key in new[] { "PrimaryButton", "SecondaryButton", "GhostButton", "DangerButton" })
                {
                    var button = new Button { Content = key, Style = (Style)window.FindResource(key) };
                    stack.Children.Add(button);
                    Assert.True(button.ApplyTemplate());

                    var chrome = Assert.IsType<Border>(button.Template.FindName("Chrome", button));
                    Assert.Same(button.Background, chrome.Background);
                    Assert.Equal(new CornerRadius(6), chrome.CornerRadius);
                    var layers = Assert.IsType<Grid>(chrome.Child);
                    Assert.Equal(4, layers.Children.Count);
                    // Bordered variants sit inside the 1-DIP outline (6 - 1 = 5);
                    // Ghost has no outline and keeps the full 6-DIP curve.
                    var expected = key == "GhostButton" ? 6 : 5;
                    Assert.All(layers.Children.OfType<Border>().Where(border =>
                        border.Name is "HoverLayer" or "PressLayer"),
                        border => Assert.Equal(new CornerRadius(expected), border.CornerRadius));
                }
            }
            finally { window.Close(); }
        });
    }

    [Fact]
    public void Tree_expander_chevron_uses_contrasting_theme_brush_in_light_and_dark()
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var manager = new ThemeManager(window.Resources);
            manager.Apply(ThemePreference.Light);
            var toggle = new ToggleButton
            {
                Style = (Style)window.FindResource("TreeExpander")
            };
            window.Content = toggle;
            try
            {
                Assert.True(toggle.ApplyTemplate());
                var arrow = Assert.IsType<Path>(toggle.Template.FindName("Chevron", toggle));
                Assert.Equal(Color.FromRgb(0x5C, 0x6B, 0x7A),
                    Assert.IsType<SolidColorBrush>(arrow.Stroke).Color);

                manager.Apply(ThemePreference.Dark);
                Assert.Equal(Color.FromRgb(0xB5, 0xB5, 0xB5),
                    Assert.IsType<SolidColorBrush>(arrow.Stroke).Color);
                Assert.NotEqual(Colors.Black,
                    Assert.IsType<SolidColorBrush>(arrow.Stroke).Color);
            }
            finally { window.Close(); }
        });
    }

    [Fact]
    public void Context_menu_scopes_separator_alignment_without_global_separator_style()
    {
        RunSta(() =>
        {
            var window = CreateHost();
            try
            {
                var menu = new ContextMenu
                {
                    Style = (Style)window.FindResource(typeof(ContextMenu))
                };
                Assert.True(menu.ApplyTemplate());
                var root = Assert.IsType<Border>(menu.Template.FindName("MenuSurface", menu));
                // The template must not attempt a deferred StaticResource lookup
                // from a Border.Resources implicit style (the startup crash).
                Assert.False(root.Resources.Contains(typeof(Separator)));
                var namedStyle = Assert.IsType<Style>(window.FindResource("ContextMenuSeparatorStyle"));
                var margin = Assert.Single(namedStyle.Setters.Cast<Setter>(),
                    setter => setter.Property == FrameworkElement.MarginProperty);
                Assert.Equal(new Thickness(12, 5, 8, 5), margin.Value);
                Assert.IsType<ControlTemplate>(
                    Assert.Single(namedStyle.Setters.Cast<Setter>(),
                        setter => setter.Property == Control.TemplateProperty).Value);
            }
            finally { window.Close(); }
        });
    }

    [Fact]
    public void Opening_context_menu_and_submenu_with_separators_does_not_throw()
    {
        RunSta(() =>
        {
            var window = CreateHost();
            var anchor = new Button { Content = "Open menu" };
            window.Content = anchor;

            var menu = new ContextMenu
            {
                Style = (Style)window.FindResource(typeof(ContextMenu)),
                PlacementTarget = anchor,
                Placement = PlacementMode.Bottom,
            };
            var separatorStyle = (Style)window.FindResource("ContextMenuSeparatorStyle");
            var itemStyle = (Style)window.FindResource("ContextMenuItemStyle");
            menu.Items.Add(new MenuItem { Header = "Open", Style = itemStyle });
            var separator = new Separator { Style = separatorStyle };
            menu.Items.Add(separator);
            menu.Items.Add(new MenuItem { Header = "Rename", Style = itemStyle });

            var parent = new MenuItem { Header = "More", Style = itemStyle };
            parent.Items.Add(new MenuItem { Header = "One", Style = itemStyle });
            var subSeparator = new Separator { Style = separatorStyle };
            parent.Items.Add(subSeparator);
            parent.Items.Add(new MenuItem { Header = "Two", Style = itemStyle });
            menu.Items.Add(parent);
            anchor.ContextMenu = menu;

            try
            {
                // ApplyTemplate() alone missed the original crash. Actually open
                // the Popup so its deferred Border.Resources gets instantiated.
                window.Show();
                menu.IsOpen = true;
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                menu.UpdateLayout();

                Assert.Equal(new Thickness(12, 5, 8, 5), separator.Margin);
                Assert.IsType<ControlTemplate>(separator.Template);

                parent.IsSubmenuOpen = true;
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                parent.UpdateLayout();
                Assert.Equal(new Thickness(12, 5, 8, 5), subSeparator.Margin);
                Assert.IsType<ControlTemplate>(subSeparator.Template);
            }
            finally
            {
                parent.IsSubmenuOpen = false;
                menu.IsOpen = false;
                window.Close();
            }
        });
    }

    private static ArcWindow CreateHost()
    {
        // Window initialization registers WPF's pack URI scheme in an xUnit STA.
        var window = new ArcWindow();
        window.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
        });
        return window;
    }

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
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "WPF visual template test timed out.");
        if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
