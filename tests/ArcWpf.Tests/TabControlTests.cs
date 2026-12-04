using System.Linq;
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

public sealed class TabControlTests
{
    [Fact]
    public void Tab_styles_resolve_from_full_theme_and_do_not_leak_into_window_only()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            Assert.IsType<Style>(host.Window.FindResource("ArcTabControlStyle"));
            Assert.IsType<Style>(host.Window.FindResource("ArcTabItemStyle"));
            Assert.IsType<Style>(host.Window.FindResource("CompactTabControlStyle"));
            Assert.IsType<Style>(host.Window.FindResource("CompactTabItemStyle"));
            Assert.IsType<Style>(host.Window.FindResource(typeof(TabControl)));
            Assert.IsType<Style>(host.Window.FindResource(typeof(TabItem)));

            var windowOnly = new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/WindowOnly.xaml", UriKind.Relative)
            };
            Assert.Null(windowOnly["ArcTabControlStyle"]);
        });
    }

    [Fact]
    public void Selected_content_and_accent_follow_selection_and_theme()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(ThemePreference.Light);
            var tabs = MakeTabs(3);
            host.Window.Content = tabs;
            host.Window.Show();
            Flush(host.Window);

            Assert.NotNull(tabs.Template);
            Assert.True(tabs.IsLoaded);
            var content = Assert.IsType<ContentPresenter>(tabs.Template.FindName("PART_SelectedContentHost", tabs));
            Assert.Equal("Content 1", content.Content);
            var first = (TabItem)tabs.Items[0];
            first.ApplyTemplate();
            var line = Assert.IsType<Border>(first.Template.FindName("SelectionAccent", first));
            Assert.Equal(Visibility.Visible, line.Visibility);
            Assert.Equal(Color.FromRgb(0x24, 0x59, 0xB6),
                Assert.IsType<SolidColorBrush>(line.Background).Color);

            tabs.SelectedIndex = 1;
            Flush(host.Window);
            Assert.Equal("Content 2", content.Content);
            Assert.Equal(Visibility.Collapsed, line.Visibility);
            var second = (TabItem)tabs.Items[1];
            Assert.True(second.IsSelected, "WPF selection must reach the TabItem container.");
            Assert.True(second.IsLoaded, "Newly selected header must be in the loaded strip.");
            second.ApplyTemplate();
            var secondLine = Assert.IsType<Border>(second.Template.FindName("SelectionAccent", second));
            Assert.Equal(Visibility.Visible, secondLine.Visibility);

            themes.Apply(ThemePreference.Dark);
            Assert.Equal(Color.FromRgb(0x86, 0xC7, 0xFF),
                Assert.IsType<SolidColorBrush>(secondLine.Background).Color);
            Assert.Equal(Color.FromRgb(0x86, 0xC7, 0xFF),
                Assert.IsType<SolidColorBrush>(second.Foreground).Color);

            first.IsEnabled = false;
            Assert.Equal(0.45, first.Opacity, 2);
            FocusCue.SetVisible(second, true);
            Flush(host.Window); // WPF data-trigger bindings update on the dispatcher.
            var focus = Assert.IsType<Border>(second.Template.FindName("FocusRing", second));
            Assert.Equal(Visibility.Visible, focus.Visibility);
            FocusCue.SetVisible(second, false);
        });
    }

    [Theory]
    [InlineData("ArcTabControlStyle", ThemePreference.Light)]
    [InlineData("ArcTabControlStyle", ThemePreference.Dark)]
    [InlineData("CompactTabControlStyle", ThemePreference.Light)]
    [InlineData("CompactTabControlStyle", ThemePreference.Dark)]
    public void Header_hover_is_scoped_to_header_and_excludes_selected_and_disabled_tabs(
        string styleKey, ThemePreference theme)
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(theme);
            var tabs = MakeTabs(2);
            tabs.Style = (Style)host.Window.FindResource(styleKey);
            var contentButton = new Button { Content = "Content action" };
            var first = (TabItem)tabs.Items[0];
            var second = (TabItem)tabs.Items[1];
            first.Content = contentButton;
            host.Window.Content = tabs;
            host.Window.Show();
            Flush(host.Window);

            // Inspect the actual applied template instead of moving the global
            // mouse cursor, which is unreliable on headless Windows CI.
            foreach (var item in new[] { first, second })
            {
                item.ApplyTemplate();
                var root = Assert.IsType<Grid>(item.Template.FindName("Root", item));
                Assert.Equal(Colors.Transparent,
                    Assert.IsType<SolidColorBrush>(root.Background).Color);
                var hover = Assert.Single(item.Template.Triggers.OfType<MultiTrigger>()
                    .Where(trigger => trigger.Setters.OfType<Setter>().Any(setter =>
                        setter.TargetName == "HoverSurface" &&
                        setter.Property == Border.BackgroundProperty)));
                Assert.Equal(3, hover.Conditions.Count);
                Assert.Contains(hover.Conditions.Cast<Condition>(), condition =>
                    condition.SourceName == "Root" &&
                    condition.Property == UIElement.IsMouseOverProperty &&
                    Equals(condition.Value, true));
                Assert.Contains(hover.Conditions.Cast<Condition>(), condition =>
                    string.IsNullOrEmpty(condition.SourceName) &&
                    condition.Property == TabItem.IsSelectedProperty &&
                    Equals(condition.Value, false));
                Assert.Contains(hover.Conditions.Cast<Condition>(), condition =>
                    string.IsNullOrEmpty(condition.SourceName) &&
                    condition.Property == UIElement.IsEnabledProperty &&
                    Equals(condition.Value, true));
                Assert.DoesNotContain(item.Template.Triggers.OfType<Trigger>(), trigger =>
                    trigger.Property == UIElement.IsMouseOverProperty);
            }

            AssertSelectedHeader(first);
            contentButton.Focus();
            Flush(host.Window);
            AssertSelectedHeader(first);

            tabs.SelectedIndex = 1;
            Flush(host.Window);
            AssertSelectedHeader(second);
            Assert.Equal(Visibility.Collapsed,
                Assert.IsType<Border>(first.Template.FindName("SelectionAccent", first)).Visibility);

            first.IsEnabled = false;
            Flush(host.Window);
            Assert.Equal(Colors.Transparent, Assert.IsType<SolidColorBrush>(
                Assert.IsType<Border>(first.Template.FindName("HoverSurface", first)).Background).Color);
            AssertSelectedHeader(second);
        });
    }

    private static void AssertSelectedHeader(TabItem item)
    {
        Assert.True(item.IsSelected);
        Assert.Equal(Colors.Transparent, Assert.IsType<SolidColorBrush>(
            Assert.IsType<Border>(item.Template.FindName("HoverSurface", item)).Background).Color);
        Assert.Equal(Visibility.Visible,
            Assert.IsType<Border>(item.Template.FindName("SelectionAccent", item)).Visibility);
    }

    [Theory]
    [InlineData(Dock.Top, "SelectionAccent", 0, 1)]
    [InlineData(Dock.Bottom, "SelectionAccent", 2, 1)]
    [InlineData(Dock.Left, "SelectionAccent", 1, 0)]
    [InlineData(Dock.Right, "SelectionAccent", 1, 2)]
    public void All_tab_strip_placements_keep_the_header_and_selected_content(Dock dock,
        string accentName, int row, int column)
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            var tabs = MakeTabs(3);
            tabs.TabStripPlacement = dock;
            host.Window.Content = tabs;
            host.Window.Show();
            Flush(host.Window);

            var header = Assert.IsType<Grid>(tabs.Template.FindName("HeaderHost", tabs));
            Assert.Equal(row, Grid.GetRow(header));
            Assert.Equal(column, Grid.GetColumn(header));
            var scroller = Assert.IsType<ScrollViewer>(
                tabs.Template.FindName("PART_HeaderScrollViewer", tabs));
            Assert.Equal(dock is Dock.Left or Dock.Right
                    ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
                ScrollViewer.GetVerticalScrollBarVisibility(scroller));
            Assert.Equal("Content 1",
                ((ContentPresenter)tabs.Template.FindName("PART_SelectedContentHost", tabs)).Content);

            var first = (TabItem)tabs.Items[0];
            first.ApplyTemplate();
            var accent = Assert.IsType<Border>(first.Template.FindName(accentName, first));
            Assert.Equal(Visibility.Visible, accent.Visibility);
            if (dock is Dock.Left or Dock.Right)
            {
                Assert.Equal(2, accent.Width);
                Assert.True(double.IsNaN(accent.Height));
                Assert.Equal(dock == Dock.Left ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                    accent.HorizontalAlignment);
            }
            else
            {
                Assert.Equal(2, accent.Height);
                Assert.Equal(dock == Dock.Top ? VerticalAlignment.Bottom : VerticalAlignment.Top,
                    accent.VerticalAlignment);
            }
        });
    }

    [Fact]
    public void Overflow_is_single_row_and_programmatic_selection_reveals_the_active_header()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            host.Window.Width = 340;
            var tabs = MakeTabs(16);
            tabs.Width = 265;
            host.Window.Content = tabs;
            host.Window.Show();
            Flush(host.Window);

            var viewer = Assert.IsType<ScrollViewer>(
                tabs.Template.FindName("PART_HeaderScrollViewer", tabs));
            Assert.True(viewer.ExtentWidth > viewer.ViewportWidth,
                "Many tab headers should overflow horizontally, not wrap into another row.");
            tabs.SelectedIndex = 15;
            Flush(host.Window);
            Assert.True(viewer.HorizontalOffset > 0,
                "Programmatically selected last tab should be scrolled into view.");
            tabs.SelectedIndex = 0;
            Flush(host.Window);
            Assert.InRange(viewer.HorizontalOffset, 0, 1);
        });
    }

    [Fact]
    public void Named_compact_style_is_scoped_and_preserves_host_tab_header_content()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            var tabs = MakeTabs(2);
            tabs.Style = (Style)host.Window.FindResource("CompactTabControlStyle");
            ((TabItem)tabs.Items[0]).Style =
                (Style)host.Window.FindResource("CompactTabItemStyle");
            ((TabItem)tabs.Items[0]).Header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { new TextBlock { Text = "Icon" }, new TextBlock { Text = " Overview" } }
            };
            host.Window.Content = tabs;
            host.Window.Show();
            Flush(host.Window);
            var first = (TabItem)tabs.Items[0];
            Assert.Equal(32, first.MinHeight);
            Assert.IsType<StackPanel>(first.Header);
            Assert.IsType<ContentPresenter>(first.Template.FindName("HeaderPresenter", first));
        });
    }

    [Fact]
    public void Header_alignment_is_independent_from_selected_content_and_live_overrides()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            var tabs = MakeTabs(2);
            tabs.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            tabs.VerticalContentAlignment = VerticalAlignment.Stretch;
            host.Window.Content = tabs;
            host.Window.Show();
            Flush(host.Window);

            var content = Assert.IsType<ContentPresenter>(
                tabs.Template.FindName("PART_SelectedContentHost", tabs));
            var first = (TabItem)tabs.Items[0];
            first.ApplyTemplate();
            var firstHeader = Assert.IsType<ContentPresenter>(
                first.Template.FindName("HeaderPresenter", first));

            Assert.Equal(HorizontalAlignment.Stretch, first.HorizontalContentAlignment);
            Assert.Equal(VerticalAlignment.Stretch, first.VerticalContentAlignment);
            Assert.Equal(HorizontalAlignment.Stretch, content.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Stretch, content.VerticalAlignment);
            Assert.Equal(HorizontalAlignment.Center, firstHeader.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Center, firstHeader.VerticalAlignment);

            // Parent changes must update the selected content without moving its header.
            tabs.HorizontalContentAlignment = HorizontalAlignment.Left;
            tabs.VerticalContentAlignment = VerticalAlignment.Bottom;
            Flush(host.Window);
            Assert.Equal(HorizontalAlignment.Left, content.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, content.VerticalAlignment);
            Assert.Equal(HorizontalAlignment.Center, firstHeader.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Center, firstHeader.VerticalAlignment);

            // A single TabItem may override content alignment independently.
            first.HorizontalContentAlignment = HorizontalAlignment.Right;
            first.VerticalContentAlignment = VerticalAlignment.Top;
            Flush(host.Window);
            Assert.Equal(HorizontalAlignment.Right, content.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Top, content.VerticalAlignment);
            Assert.Equal(HorizontalAlignment.Center, firstHeader.HorizontalAlignment);

            // Custom header alignment is a separate, explicit API.
            TabAlignmentAssist.SetHeaderHorizontalAlignment(first, HorizontalAlignment.Right);
            TabAlignmentAssist.SetHeaderVerticalAlignment(first, VerticalAlignment.Bottom);
            Flush(host.Window);
            Assert.Equal(HorizontalAlignment.Right, firstHeader.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, firstHeader.VerticalAlignment);
            Assert.Equal(HorizontalAlignment.Right, content.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Top, content.VerticalAlignment);

            // Selection changes must not restore the old/default alignment.
            tabs.SelectedIndex = 1;
            Flush(host.Window);
            var second = (TabItem)tabs.Items[1];
            second.ApplyTemplate();
            var secondHeader = Assert.IsType<ContentPresenter>(
                second.Template.FindName("HeaderPresenter", second));
            Assert.Equal(HorizontalAlignment.Left, content.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, content.VerticalAlignment);
            Assert.Equal(HorizontalAlignment.Center, secondHeader.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Center, secondHeader.VerticalAlignment);

            tabs.SelectedIndex = 0;
            Flush(host.Window);
            Assert.Equal(HorizontalAlignment.Right, content.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Top, content.VerticalAlignment);
        });
    }

    [Fact]
    public void Data_bound_tab_containers_inherit_parent_content_alignment()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            var tabs = new TabControl
            {
                ItemsSource = new[] { "Overview", "Settings" },
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch
            };
            host.Window.Content = tabs;
            host.Window.Show();
            Flush(host.Window);

            tabs.SelectedIndex = 1;
            Flush(host.Window);
            var second = Assert.IsType<TabItem>(
                tabs.ItemContainerGenerator.ContainerFromIndex(1));
            second.ApplyTemplate();
            var header = Assert.IsType<ContentPresenter>(
                second.Template.FindName("HeaderPresenter", second));
            var content = Assert.IsType<ContentPresenter>(
                tabs.Template.FindName("PART_SelectedContentHost", tabs));
            Assert.Equal(HorizontalAlignment.Stretch, second.HorizontalContentAlignment);
            Assert.Equal(HorizontalAlignment.Stretch, content.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Stretch, content.VerticalAlignment);
            Assert.Equal(HorizontalAlignment.Center, header.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Center, header.VerticalAlignment);
        });
    }

    private static TabControl MakeTabs(int count)
    {
        var control = new TabControl();
        for (var i = 1; i <= count; i++)
            control.Items.Add(new TabItem { Header = $"Section {i}", Content = $"Content {i}" });
        control.SelectedIndex = 0;
        return control;
    }

    private static void Flush(Window window)
    {
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private sealed class WindowScope : IDisposable
    {
        public Window Window { get; } = new() { Width = 600, Height = 300, ShowInTaskbar = false };
        public WindowScope()
        {
            Window.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
            });
        }
        public void Dispose() => Window.Close();
    }

    private static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "WPF tab control test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
