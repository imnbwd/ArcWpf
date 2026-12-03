using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class ExpanderTests
{
    [Fact]
    public void Full_theme_has_implicit_and_named_expander_styles_but_window_only_does_not()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            Assert.IsType<Style>(host.Window.FindResource("ArcExpanderStyle"));
            Assert.IsType<Style>(host.Window.FindResource("ArcExpanderHeaderToggle"));
            Assert.IsType<Style>(host.Window.FindResource(typeof(Expander)));

            var windowOnly = new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/WindowOnly.xaml", UriKind.Relative)
            };
            Assert.Null(windowOnly["ArcExpanderStyle"]);
            Assert.Null(windowOnly[typeof(Expander)]);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Header_toggle_reveals_native_content_and_repaints_on_theme_switch(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var content = new TextBlock { Text = "Expanded content" };
            var expander = new Expander { Header = "Advanced settings", Content = content };
            host.Window.Content = new StackPanel { Children = { expander } };
            host.Window.Show();
            Flush(host.Window);

            expander.ApplyTemplate(); // Layout may already have applied the template.
            var header = Assert.IsType<ToggleButton>(expander.Template.FindName("HeaderButton", expander));
            var region = Assert.IsType<Border>(expander.Template.FindName("ContentRegion", expander));
            var presenter = Assert.IsType<ContentPresenter>(expander.Template.FindName("ExpandSite", expander));
            Assert.Equal("Advanced settings", header.Content);
            Assert.Equal(Visibility.Collapsed, region.Visibility);
            Assert.False(expander.IsExpanded);

            Assert.True(System.Windows.Data.BindingOperations.IsDataBound(header, ToggleButton.IsCheckedProperty));
            header.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
            Flush(host.Window);
            Assert.True(expander.IsExpanded);
            Assert.Equal(Visibility.Visible, region.Visibility);
            Assert.Same(content, presenter.Content);
            Assert.Equal(new Thickness(16, 12, 16, 16), region.Padding);
            AssertThemeBrush(host.Window, "SurfaceBrush", expander.Background);
            AssertThemeBrush(host.Window, "BorderBrush", region.BorderBrush);
            AssertThemeBrush(host.Window, "PrimaryTextBrush", header.Foreground);

            themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
            Flush(host.Window);
            expander.ApplyTemplate();
            header = Assert.IsType<ToggleButton>(expander.Template.FindName("HeaderButton", expander));
            region = Assert.IsType<Border>(expander.Template.FindName("ContentRegion", expander));
            Assert.True(expander.IsExpanded);
            Assert.Equal(true, header.IsChecked);
            Assert.Equal(Visibility.Visible, region.Visibility);
            AssertThemeBrush(host.Window, "SurfaceBrush", expander.Background);
            AssertThemeBrush(host.Window, "BorderBrush", region.BorderBrush);
            AssertThemeBrush(host.Window, "PrimaryTextBrush", header.Foreground);

            expander.IsExpanded = false;
            Flush(host.Window);
            Assert.Equal(false, header.IsChecked);
            Assert.Equal(Visibility.Collapsed, region.Visibility);
        });
    }

    [Fact]
    public void Rich_header_focus_disabled_and_expand_directions_remain_functional()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            var customHeader = new TextBlock { Text = "Connection details" };
            var expander = new Expander
            {
                Header = customHeader,
                Content = new Button { Content = "Nested action" },
                ExpandDirection = ExpandDirection.Up
            };
            host.Window.Content = new StackPanel { Children = { expander } };
            host.Window.Show();
            Flush(host.Window);

            var header = Assert.IsType<ToggleButton>(expander.Template.FindName("HeaderButton", expander));
            Assert.Same(customHeader, header.Content);
            header.ApplyTemplate();
            var focus = Assert.IsType<Border>(header.Template.FindName("FocusRing", header));
            var chevron = Assert.IsType<System.Windows.Shapes.Path>(
                header.Template.FindName("Chevron", header));
            var region = Assert.IsType<Border>(expander.Template.FindName("ContentRegion", expander));

            FocusCue.SetVisible(header, true);
            Flush(host.Window);
            Assert.Equal(Visibility.Visible, focus.Visibility);
            AssertThemeBrush(host.Window, "FocusBorderBrush", focus.BorderBrush);
            FocusCue.SetVisible(header, false);
            Flush(host.Window);
            Assert.Equal(Visibility.Collapsed, focus.Visibility);

            Assert.Equal(Dock.Bottom, DockPanel.GetDock(header));
            Assert.Equal(180, ((RotateTransform)chevron.RenderTransform).Angle);
            expander.IsExpanded = true;
            Flush(host.Window);
            Assert.Equal(0, ((RotateTransform)chevron.RenderTransform).Angle);
            Assert.Equal(new Thickness(0, 0, 0, 1), region.BorderThickness);

            expander.ExpandDirection = ExpandDirection.Left;
            Flush(host.Window);
            Assert.Equal(Dock.Left, DockPanel.GetDock(header));
            Assert.Equal(270, ((RotateTransform)chevron.RenderTransform).Angle);
            expander.ExpandDirection = ExpandDirection.Right;
            Flush(host.Window);
            Assert.Equal(Dock.Right, DockPanel.GetDock(header));
            Assert.Equal(90, ((RotateTransform)chevron.RenderTransform).Angle);

            expander.IsEnabled = false;
            Flush(host.Window);
            var chrome = Assert.IsType<Border>(expander.Template.FindName("Chrome", expander));
            Assert.False(header.IsEnabled);
            header.ApplyTemplate();
            var headerRoot = Assert.IsType<Grid>(header.Template.FindName("HeaderRoot", header));
            Assert.Equal(1.0, chrome.Opacity, 2);
            Assert.Equal((double)host.Window.FindResource("DisabledOpacity"), headerRoot.Opacity, 2);
            AssertThemeBrush(host.Window, "SurfaceMutedBrush", chrome.Background);
        });
    }

    private sealed class WindowScope : IDisposable
    {
        public Window Window { get; } = new() { Width = 560, Height = 360 };
        public WindowScope() => Window.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
        });
        public void Dispose() => Window.Close();
    }

    private static void AssertThemeBrush(FrameworkElement host, string key, Brush actual) =>
        Assert.Equal(Assert.IsType<SolidColorBrush>(host.FindResource(key)).Color,
                     Assert.IsType<SolidColorBrush>(actual).Color);

    private static void Flush(Window window)
    {
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Expander WPF test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
