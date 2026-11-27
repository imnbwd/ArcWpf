using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class PrimitiveStyleTests
{
    [Fact]
    public void Full_theme_exports_primitives_without_implicit_internal_handle_overrides()
    {
        RunSta(() =>
        {
            var theme = Load("Theme");
            var windowOnly = Load("WindowOnly");
            foreach (var key in new object[] { typeof(Label), typeof(Hyperlink),
                "ArcLabelStyle", "ArcHyperlinkStyle", "ArcRepeatButtonStyle", "ArcThumbStyle",
                "ArcColumnSplitterStyle", "ArcRowSplitterStyle" })
            {
                Assert.IsType<Style>(theme[key]);
                Assert.Null(windowOnly[key]);
            }
            Assert.Null(theme[typeof(RepeatButton)]);
            Assert.Null(theme[typeof(Thumb)]);
            Assert.Null(theme[typeof(GridSplitter)]);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Shown_controls_keep_native_contracts_and_refresh_theme(ThemePreference mode)
    {
        RunSta(() =>
        {
            var window = new Window { Width = 480, Height = 380, ShowInTaskbar = false };
            window.Resources.MergedDictionaries.Add(Load("Theme"));
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);
            var panel = new StackPanel();
            window.Content = panel;
            Style Find(string key) => (Style)window.FindResource(key);
            var input = new TextBox { Text = "Example" };
            var label = new Label { Content = "_Name", Target = input };
            var link = new Hyperlink(new Run("Select all")) { Command = System.Windows.Input.ApplicationCommands.SelectAll, CommandTarget = input };
            var text = new TextBlock();
            text.Inlines.Add(link);
            var repeat = new RepeatButton { Style = Find("ArcRepeatButtonStyle"), Content = "+", Delay = 250, Interval = 90 };
            var thumb = new Thumb { Style = Find("ArcThumbStyle") };
            var list = new ListBox { Style = Find("ThemedListBox"), Height = 90, ItemsSource = new[] { "One", "Two" } };
            ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Visible);
            ScrollViewer.SetCanContentScroll(list, false);
            var column = new GridSplitter { Style = Find("ArcColumnSplitterStyle"), Height = 20 };
            var row = new GridSplitter { Style = Find("ArcRowSplitterStyle") };
            foreach (var child in new UIElement[] { label, input, text, repeat, thumb, list, column, row })
                panel.Children.Add(child);
            try
            {
                window.Show();
                Flush(window);
                Assert.Same(input, label.Target);
                Assert.Equal(250, repeat.Delay);
                Assert.Equal(90, repeat.Interval);
                Assert.IsType<Border>(repeat.Template.FindName("Chrome", repeat));
                Assert.IsType<Border>(thumb.Template.FindName("HitArea", thumb));
                Assert.Same(Find("ThemedListBoxItem"), Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0)).Style);
                var viewer = Assert.IsType<ScrollViewer>(Assert.IsType<Border>(list.Template.FindName("ListBorder", list)).Child);
                Assert.Equal(ScrollBarVisibility.Disabled, viewer.HorizontalScrollBarVisibility);
                Assert.Equal(ScrollBarVisibility.Visible, viewer.VerticalScrollBarVisibility);
                Assert.False(viewer.CanContentScroll);
                Assert.Equal(GridResizeDirection.Columns, column.ResizeDirection);
                Assert.Equal(GridResizeDirection.Rows, row.ResizeDirection);
                Assert.True(column.Focusable);
                Assert.True(row.Focusable);
                Assert.Equal(1d, Assert.IsType<Border>(column.Template.FindName("Rule", column)).Width);
                Assert.Equal(1d, Assert.IsType<Border>(row.Template.FindName("Rule", row)).Height);
                AssertBrush(window, "PrimaryTextBrush", label.Foreground);
                AssertBrush(window, "AccentTextBrush", link.Foreground);
                themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
                Flush(window);
                AssertBrush(window, "PrimaryTextBrush", label.Foreground);
                AssertBrush(window, "AccentTextBrush", link.Foreground);
                AssertBrush(window, "SurfaceBrush", repeat.Background);
                thumb.IsEnabled = false;
                Flush(window);
                Assert.Equal(0.45, thumb.Opacity, 2);
            }
            finally { window.Close(); }
        });
    }

    private static ResourceDictionary Load(string name) => new()
    {
        Source = new Uri($"/ArcWpf;component/Themes/{name}.xaml", UriKind.Relative)
    };

    private static void AssertBrush(FrameworkElement host, string key, Brush actual) =>
        Assert.Equal(Assert.IsType<SolidColorBrush>(host.FindResource(key)).Color,
            Assert.IsType<SolidColorBrush>(actual).Color);

    private static void Flush(Window window)
    {
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Primitive control test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
