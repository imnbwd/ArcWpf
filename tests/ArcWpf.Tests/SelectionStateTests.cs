using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Behaviors;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

/// <summary>Selection is persistent; hover and keyboard focus are transient.</summary>
public sealed class SelectionStateTests
{
    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Tree_selection_stays_visible_after_focus_leaves(ThemePreference mode)
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);
            var item = new TreeViewItem { Header = "Folder" };
            var tree = new TreeView { Height = 110 };
            tree.Items.Add(item);
            var outside = new Button { Content = "Outside" };
            window.Content = new StackPanel { Children = { tree, outside } };

            try
            {
                window.Show();
                Flush(window);
                item.IsSelected = true;
                Assert.True(item.Focus());
                Flush(window);
                Assert.True(item.IsSelectionActive);

                item.ApplyTemplate();
                var header = Assert.IsType<Border>(item.Template.FindName("HeaderBd", item));
                AssertBrushEquals(window, "SelectedBrush", header.Background);
                AssertBrushEquals(window, "AccentTextBrush", item.Foreground);

                Assert.True(outside.Focus());
                Flush(window);
                Assert.False(item.IsSelectionActive);
                Assert.True(item.IsSelected);
                AssertBrushEquals(window, "InactiveSelectedBrush", header.Background);
                AssertBrushEquals(window, "PrimaryTextBrush", item.Foreground);

                // Selected state must recover when keyboard focus returns.
                Assert.True(item.Focus());
                Flush(window);
                Assert.True(item.IsSelectionActive);
                AssertBrushEquals(window, "SelectedBrush", header.Background);
            }
            finally { window.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Grid_full_row_selection_is_layout_neutral_and_painted_once(ThemePreference mode)
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);
            var grid = new DataGrid
            {
                Height = 150,
                RowHeight = 32,
                AutoGenerateColumns = false,
                CanUserAddRows = false,
                SelectionMode = DataGridSelectionMode.Single,
                SelectionUnit = DataGridSelectionUnit.FullRow,
                ItemsSource = new[] { "First", "Second" },
            };
            grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("."), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            var outside = new Button { Content = "Outside" };
            window.Content = new StackPanel { Children = { grid, outside } };

            try
            {
                window.Show();
                Flush(window);
                grid.SelectedIndex = 0;
                Flush(window);
                var row = Assert.IsType<DataGridRow>(grid.ItemContainerGenerator.ContainerFromIndex(0));
                var presenter = Assert.IsType<DataGridCellsPresenter>(FindDescendant<DataGridCellsPresenter>(row));
                var cell = Assert.IsType<DataGridCell>(presenter.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.True(cell.Focus());
                Flush(window);
                Assert.True(row.IsSelected);
                Assert.True(cell.IsSelected);
                Assert.True(Selector.GetIsSelectionActive(row));
                AssertBrushEquals(window, "SelectedBrush", row.Background);
                Assert.Equal(new Thickness(0), row.BorderThickness);
                Assert.Equal(Colors.Transparent, BrushColor(cell.Background));
                Assert.True(row.MinHeight <= grid.RowHeight);
                var position = cell.TranslatePoint(new Point(), row);
                var size = row.RenderSize;
                Assert.Equal(0, position.X, 1);
                Assert.True(grid.GridLinesVisibility == DataGridGridLinesVisibility.Horizontal);

                Assert.True(outside.Focus());
                Flush(window);
                Assert.False(Selector.GetIsSelectionActive(row));
                Assert.True(row.IsSelected);
                AssertBrushEquals(window, "InactiveSelectedBrush", row.Background);
                Assert.Equal(Colors.Transparent, BrushColor(row.BorderBrush));
                Assert.Equal(Colors.Transparent, BrushColor(cell.Background));
                Assert.Equal(new Thickness(0), row.BorderThickness);
                Assert.Equal(position, cell.TranslatePoint(new Point(), row));
                Assert.Equal(size, row.RenderSize);

                Assert.True(cell.Focus());
                Flush(window);
                AssertBrushEquals(window, "SelectedBrush", row.Background);
                Assert.Equal(new Thickness(0), row.BorderThickness);
                Assert.Equal(Colors.Transparent, BrushColor(cell.Background));
                Assert.Equal(position, cell.TranslatePoint(new Point(), row));
                Assert.Equal(size, row.RenderSize);
            }
            finally { window.Close(); }
        });
    }

    [Theory]
    [InlineData(DataGridSelectionUnit.Cell)]
    [InlineData(DataGridSelectionUnit.CellOrRowHeader)]
    public void Grid_cell_only_selection_retains_its_background(DataGridSelectionUnit unit)
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(ThemePreference.Dark);
            var grid = new DataGrid
            {
                Height = 150, AutoGenerateColumns = false, CanUserAddRows = false,
                SelectionUnit = unit, ItemsSource = new[] { "First", "Second" }
            };
            var column = new DataGridTextColumn { Header = "Name", Binding = new Binding(".") };
            grid.Columns.Add(column);
            var outside = new Button { Content = "Outside" };
            window.Content = new StackPanel { Children = { grid, outside } };
            try
            {
                window.Show();
                Flush(window);
                var row = Assert.IsType<DataGridRow>(grid.ItemContainerGenerator.ContainerFromIndex(0));
                var presenter = Assert.IsType<DataGridCellsPresenter>(FindDescendant<DataGridCellsPresenter>(row));
                var cell = Assert.IsType<DataGridCell>(presenter.ItemContainerGenerator.ContainerFromIndex(0));
                grid.SelectedCells.Add(new DataGridCellInfo(grid.Items[0], column));
                Assert.True(cell.Focus());
                Flush(window);
                Assert.True(cell.IsSelected);
                Assert.False(row.IsSelected);
                AssertBrushEquals(window, "SelectedBrush", cell.Background);
                Assert.True(outside.Focus());
                Flush(window);
                AssertBrushEquals(window, "InactiveSelectedBrush", cell.Background);
            }
            finally { window.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Named_listbox_style_preserves_selected_item_when_inactive(ThemePreference mode)
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);
            var list = new ListBox
            {
                Height = 100,
                ItemContainerStyle = (Style)window.FindResource("ThemedListBoxItem"),
            };
            list.Items.Add("One");
            list.Items.Add("Two");
            var outside = new Button { Content = "Outside" };
            window.Content = new StackPanel { Children = { list, outside } };

            try
            {
                window.Show();
                Flush(window);
                list.SelectedIndex = 0;
                Flush(window);
                var item = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.True(item.Focus());
                Flush(window);
                Assert.True(Selector.GetIsSelectionActive(item));
                item.ApplyTemplate();
                var row = Assert.IsType<Border>(item.Template.FindName("Row", item));
                AssertBrushEquals(window, "SelectedBrush", row.Background);

                Assert.True(outside.Focus());
                Flush(window);
                Assert.False(Selector.GetIsSelectionActive(item));
                Assert.True(item.IsSelected);
                AssertBrushEquals(window, "InactiveSelectedBrush", row.Background);
            }
            finally { window.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    [InlineData(ThemePreference.HighContrast)]
    public void Combo_popup_selection_and_focus_are_independent_and_layout_neutral(ThemePreference mode)
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);
            if (mode != ThemePreference.HighContrast)
                themes.SetAccentColor(Color.FromRgb(124, 58, 237));

            var first = new ComboBoxItem { Content = "Light" };
            var disabled = new ComboBoxItem { Content = "Unavailable", IsEnabled = false };
            var combo = new ComboBox { Width = 220, HorizontalAlignment = HorizontalAlignment.Left };
            combo.Items.Add(first);
            combo.Items.Add("Dark");
            combo.Items.Add(disabled);
            combo.SelectedIndex = 0;
            window.Content = new StackPanel { Children = { combo, new Button { Content = "Outside" } } };

            try
            {
                window.Show();
                window.UpdateLayout();
                combo.IsDropDownOpen = true;
                Flush(window);
                window.UpdateLayout();
                Assert.True(combo.IsDropDownOpen);

                var second = Assert.IsType<ComboBoxItem>(combo.ItemContainerGenerator.ContainerFromIndex(1));
                var row = Part<Border>(first, "Bd");
                var mark = Part<Border>(first, "CurrentMark");
                var ring = Part<Border>(first, "HighlightRing");
                var content = Part<ContentPresenter>(first, "ItemContent");
                var otherRing = Part<Border>(second, "HighlightRing");
                var disabledRing = Part<Border>(disabled, "HighlightRing");

                // Test the presentation signal explicitly without depending on
                // the physical pointer location or focus modality of the CI desktop.
                FocusCue.SetVisible(first, false);
                FocusCue.SetVisible(second, false);
                Flush(window);
                Assert.True(first.IsSelected);
                Assert.Equal(Visibility.Visible, mark.Visibility);
                AssertBrushEquals(first, "SelectedBrush", row.Background);
                AssertBrushEquals(first, "AccentTextBrush", mark.Background);
                Assert.Equal(Visibility.Collapsed, ring.Visibility);
                Assert.Equal(Visibility.Collapsed, otherRing.Visibility);
                Assert.Equal(new Thickness(0), row.Padding);
                Assert.Equal(first.Padding, content.Margin);
                Assert.True(row.ActualWidth > 0);
                var contentPosition = content.TranslatePoint(new Point(), row);
                var rowSize = row.RenderSize;

                FocusCue.SetVisible(first, true);
                Flush(window);
                window.UpdateLayout();
                Assert.Equal(Visibility.Visible, ring.Visibility);
                AssertBrushEquals(first, "FocusBorderBrush", ring.BorderBrush);
                Assert.Equal(row.RenderSize, ring.RenderSize);
                Assert.Equal(new Point(0, 0), ring.TranslatePoint(new Point(), row));
                Assert.Equal(rowSize, row.RenderSize);
                Assert.Equal(contentPosition, content.TranslatePoint(new Point(), row));
                Assert.True(first.IsSelected);

                FocusCue.SetVisible(first, false);
                FocusCue.SetVisible(second, true);
                FocusCue.SetVisible(disabled, true);
                Flush(window);
                Assert.Equal(Visibility.Collapsed, ring.Visibility);
                Assert.Equal(Visibility.Visible, otherRing.Visibility);
                Assert.Equal(Visibility.Collapsed, disabledRing.Visibility);
                Assert.False(second.IsSelected);
                Assert.Equal(0, combo.SelectedIndex);
                Assert.Equal(Visibility.Visible, mark.Visibility);

                FocusCue.SetVisible(second, false);
                FocusCue.SetVisible(disabled, false);
                combo.IsDropDownOpen = false;
                combo.SelectedIndex = 1;
                combo.IsDropDownOpen = true;
                Flush(window);
                Assert.Equal(Visibility.Collapsed, mark.Visibility);
                var selected = Assert.IsType<ComboBoxItem>(combo.ItemContainerGenerator.ContainerFromIndex(1));
                Assert.Equal(Visibility.Visible, Part<Border>(selected, "CurrentMark").Visibility);
                Assert.Equal("Dark", combo.SelectedItem);
            }
            finally
            {
                combo.IsDropDownOpen = false;
                window.Close();
            }
        });
    }

    private static T Part<T>(Control control, string name) where T : class
    {
        control.ApplyTemplate();
        return Assert.IsType<T>(control.Template.FindName(name, control));
    }

    private static T? FindDescendant<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) return match;
            if (FindDescendant<T>(child) is { } nested) return nested;
        }
        return null;
    }

    private static void AssertBrushEquals(FrameworkElement owner, string key, Brush actual) =>
        Assert.Equal(BrushColor((Brush)owner.FindResource(key)), BrushColor(actual));

    private static Color BrushColor(Brush brush) =>
        Assert.IsType<SolidColorBrush>(brush).Color;

    private static ArcWindow CreateHost()
    {
        var window = new ArcWindow { Width = 520, Height = 360 };
        window.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
        });
        return window;
    }

    private static void Flush(Window window) =>
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "WPF selection state test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
