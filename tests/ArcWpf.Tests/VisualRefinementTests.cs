using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class VisualRefinementTests
{
    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Shared_metrics_and_opt_in_density_preserve_native_controls(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = new Window { Width = 700, Height = 650, ShowInTaskbar = false };
            host.Resources.MergedDictionaries.Add(new ResourceDictionary
            { Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative) });
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);

            var normal = new ListView { Height = 96 };
            normal.Items.Add("Default row");
            var compact = new ListView { Height = 96, Style = (Style)host.FindResource("CompactListViewStyle") };
            compact.Items.Add("Compact row");
            var data = new DataGrid { Height = 100, Style = (Style)host.FindResource("CompactDataGridStyle"),
                AutoGenerateColumns = false, ItemsSource = new[] { "One", "Two" } };
            data.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding(".") });

            var segments = new ArcSegmentedControl { Width = 330, Style = (Style)host.FindResource("EqualWidthSegmentedControlStyle"),
                ItemsSource = new[] { "List", "Detailed grid", "Preview" }, SelectedIndex = 0 };
            var group = new GroupBox { Header = "", Content = new CheckBox { Content = "Enabled" } };
            var header = new TabItem { Header = new string('L', 120), Content = "Tab content" };
            var tabs = new TabControl { Height = 80 };
            tabs.Items.Add(header);
            var slider = new Slider { Minimum = 0, Maximum = 100, Value = 50 };
            host.Content = new StackPanel { Children = { normal, compact, data, segments, group, tabs, slider } };

            try
            {
                host.Show();
                Flush(host);
                var normalItem = Assert.IsType<ListViewItem>(normal.ItemContainerGenerator.ContainerFromIndex(0));
                var compactItem = Assert.IsType<ListViewItem>(compact.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.Equal((double)host.FindResource("ListRowHeight"), normalItem.MinHeight);
                Assert.Equal((double)host.FindResource("ControlHeightCompact"), compactItem.MinHeight);
                var row = Assert.IsType<DataGridRow>(data.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.Equal((double)host.FindResource("ControlHeightCompact"), row.MinHeight);
                Assert.True(data.EnableRowVirtualization);
                Assert.True(data.EnableColumnVirtualization);
                var first = Assert.IsType<ListBoxItem>(segments.ItemContainerGenerator.ContainerFromIndex(0));
                var second = Assert.IsType<ListBoxItem>(segments.ItemContainerGenerator.ContainerFromIndex(1));
                Assert.True(first.ActualWidth > 0);
                Assert.Equal(first.ActualWidth, second.ActualWidth, 1);
                Assert.Equal(SelectionMode.Single, segments.SelectionMode);
                Assert.Equal(Visibility.Collapsed, Part<Border>(group, "HeaderRegion").Visibility);
                Assert.Equal(header.Header, header.ToolTip);
                Assert.True(header.ActualWidth <= 280.5);
                Assert.Equal((double)host.FindResource("ControlHeightSmall"), Part<Track>(slider, "PART_Track").Thumb.Width);

                // Existing theme changes update palette values without replacing density choices.
                themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
                Flush(host);
                Assert.Equal((double)host.FindResource("ControlHeightCompact"), compactItem.MinHeight);
                Assert.Equal(0, segments.SelectedIndex);
            }
            finally { host.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Editable_grid_style_loads_from_compiled_resources_and_uses_automatic_row_height(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = new Window { Width = 480, Height = 320, ShowInTaskbar = false };
            host.Resources.MergedDictionaries.Add(new ResourceDictionary
            { Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative) });
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);

            // Named styles can be loaded lazily from BAML. Explicitly resolve
            // and apply the editable style, rather than testing only the implicit style.
            var editable = new DataGrid
            {
                Style = Assert.IsType<Style>(host.FindResource("EditableDataGridStyle")),
                AutoGenerateColumns = false, CanUserAddRows = false,
                ItemsSource = new[] { "One", "Two" }
            };
            editable.Columns.Add(new DataGridTextColumn
            {
                Header = "Name", Binding = new System.Windows.Data.Binding(".") { Mode = System.Windows.Data.BindingMode.OneWay }
            });
            host.Content = editable;

            try
            {
                host.Show();
                Flush(host);
                Assert.True(double.IsNaN(editable.RowHeight));
                Assert.False(editable.IsReadOnly);
                Assert.Equal(DataGridHeadersVisibility.All, editable.HeadersVisibility);
                var row = Assert.IsType<DataGridRow>(editable.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.True(row.ActualHeight > 0);
                themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
                Flush(host);
                Assert.True(double.IsNaN(editable.RowHeight));
            }
            finally { host.Close(); }
        });
    }

    private static T Part<T>(Control control, string name) where T : class
    {
        control.ApplyTemplate();
        return Assert.IsType<T>(control.Template.FindName(name, control));
    }

    private static void Flush(Window host)
    {
        host.UpdateLayout();
        host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        host.UpdateLayout();
    }

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { action(); } catch (Exception ex) { error = ex; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Visual refinement test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
