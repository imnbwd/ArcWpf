using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

/// <summary>Runtime checks for consistent, keyboard-only focus visuals and opt-in style composition.</summary>
public sealed class P3InteractionConsistencyTests
{
    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Button_variants_update_their_inset_focus_rings_as_modality_and_theme_change(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            var variants = new[] { "SecondaryButton", "PrimaryButton", "DangerButton",
                "GhostButton", "IconButton" };
            var stack = new StackPanel();
            var buttons = variants.Select(key =>
                new Button { Content = key, Style = (Style)host.FindResource(key) }).ToArray();
            foreach (var button in buttons) stack.Children.Add(button);
            host.Content = stack;
            try
            {
                host.Show();
                Flush(host);

                foreach (var button in buttons)
                {
                    button.ApplyTemplate();
                    var ring = Assert.IsType<Border>(button.Template.FindName("FocusRing", button));
                    Assert.Equal(0, ring.Opacity);
                    FocusCue.SetVisible(button, true);
                    Flush(host);
                    Assert.Equal(1, ring.Opacity);
                    AssertThemeBrush(host, FocusKey(button.Content!.ToString()!), ring.BorderBrush);
                }

                themes.Apply(Opposite(mode));
                Flush(host);
                foreach (var button in buttons)
                {
                    var ring = Assert.IsType<Border>(button.Template.FindName("FocusRing", button));
                    AssertThemeBrush(host, FocusKey(button.Content!.ToString()!), ring.BorderBrush);
                    FocusCue.SetVisible(button, false);
                    Flush(host);
                    Assert.Equal(0, ring.Opacity);
                }
            }
            finally { host.Close(); }
        });

        static string FocusKey(string variant) => variant switch
        {
            "PrimaryButton" => "OnAccentBrush",
            "DangerButton" => "OnDangerBrush",
            _ => "FocusBorderBrush",
        };
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Checkbox_and_radio_keep_checked_mark_separate_from_keyboard_focus(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            var check = new CheckBox { Content = "Keep enabled", IsChecked = true };
            var radio = new RadioButton { Content = "Choice", IsChecked = true };
            host.Content = new StackPanel { Children = { check, radio } };
            try
            {
                host.Show();
                Flush(host);
                check.ApplyTemplate();
                radio.ApplyTemplate();
                var box = Assert.IsType<Border>(check.Template.FindName("Box", check));
                var mark = Assert.IsType<Path>(check.Template.FindName("Check", check));
                var ring = Assert.IsType<Ellipse>(radio.Template.FindName("Ring", radio));
                var dot = Assert.IsType<Ellipse>(radio.Template.FindName("Dot", radio));

                Assert.Equal(Visibility.Visible, mark.Visibility);
                Assert.Equal(Visibility.Visible, dot.Visibility);
                AssertThemeBrush(host, "AccentBrush", box.BorderBrush);
                AssertThemeBrush(host, "AccentBrush", ring.Stroke);
                Assert.Equal(new Thickness(1), box.BorderThickness);
                Assert.Equal(1, ring.StrokeThickness);

                FocusCue.SetVisible(check, true);
                FocusCue.SetVisible(radio, true);
                Flush(host);
                AssertThemeBrush(host, "FocusBorderBrush", box.BorderBrush);
                AssertThemeBrush(host, "FocusBorderBrush", ring.Stroke);
                Assert.Equal(new Thickness(2), box.BorderThickness);
                Assert.Equal(2, ring.StrokeThickness);
                Assert.Equal(Visibility.Visible, mark.Visibility);
                Assert.Equal(Visibility.Visible, dot.Visibility);

                themes.Apply(Opposite(mode));
                Flush(host);
                AssertThemeBrush(host, "FocusBorderBrush", box.BorderBrush);
                AssertThemeBrush(host, "FocusBorderBrush", ring.Stroke);
                FocusCue.SetVisible(check, false);
                FocusCue.SetVisible(radio, false);
                Flush(host);
                AssertThemeBrush(host, "AccentBrush", box.BorderBrush);
                AssertThemeBrush(host, "AccentBrush", ring.Stroke);
                Assert.Equal(new Thickness(1), box.BorderThickness);
                Assert.Equal(1, ring.StrokeThickness);
                Assert.Equal(Visibility.Visible, mark.Visibility);
                Assert.Equal(Visibility.Visible, dot.Visibility);
            }
            finally { host.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Data_grid_cell_shows_keyboard_cue_without_changing_selection_or_row_editing(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            var grid = new DataGrid
            {
                Style = (Style)host.FindResource("ReadOnlyWorkspaceDataGridStyle"),
                Height = 150,
                ItemsSource = new[] { "One", "Two" },
                SelectionUnit = DataGridSelectionUnit.FullRow,
            };
            grid.Columns.Add(new DataGridTextColumn { Header = "Item", Binding = new Binding(".") });
            host.Content = grid;
            try
            {
                host.Show();
                Flush(host);
                Assert.True(grid.IsReadOnly);
                Assert.False(grid.AutoGenerateColumns);
                Assert.False(grid.CanUserAddRows);
                Assert.False(grid.CanUserResizeRows);
                AssertThemeBrush(host, "WindowBackgroundBrush", grid.Background);

                grid.SelectedIndex = 0;
                Flush(host);
                var row = Assert.IsType<DataGridRow>(grid.ItemContainerGenerator.ContainerFromIndex(0));
                var presenter = Assert.IsType<DataGridCellsPresenter>(FindDescendant<DataGridCellsPresenter>(row));
                var cell = Assert.IsType<DataGridCell>(presenter.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.True(row.IsSelected);
                Assert.True(cell.IsSelected);
                cell.ApplyTemplate();
                var chrome = Assert.IsType<Border>(cell.Template.FindName("CellChrome", cell));
                Assert.Equal(new Thickness(0), chrome.BorderThickness);

                FocusCue.SetVisible(cell, true);
                Flush(host);
                var focus = Assert.IsType<Border>(cell.Template.FindName("CellFocus", cell));
                AssertThemeBrush(host, "FocusBorderBrush", focus.Background);
                Assert.Equal(Visibility.Visible, focus.Visibility);
                Assert.Equal(new Thickness(0), chrome.BorderThickness);
                Assert.True(row.IsSelected);
                Assert.True(cell.IsSelected);

                themes.Apply(Opposite(mode));
                Flush(host);
                AssertThemeBrush(host, "WindowBackgroundBrush", grid.Background);

                // A palette swap may recreate DataGrid's cell template. Inspect the
                // live generated cell, not the detached Border from the old template.
                var updatedRow = Assert.IsType<DataGridRow>(grid.ItemContainerGenerator.ContainerFromIndex(0));
                var updatedPresenter = Assert.IsType<DataGridCellsPresenter>(FindDescendant<DataGridCellsPresenter>(updatedRow));
                var updatedCell = Assert.IsType<DataGridCell>(updatedPresenter.ItemContainerGenerator.ContainerFromIndex(0));
                updatedCell.ApplyTemplate();
                var updatedChrome = Assert.IsType<Border>(updatedCell.Template.FindName("CellChrome", updatedCell));
                Assert.True(updatedCell.IsSelected);
                // A recycled container is new UI state; keyboard focus can be
                // re-established on it rather than copying test-only attached state.
                FocusCue.SetVisible(updatedCell, true);
                Flush(host);
                var updatedFocus = Assert.IsType<Border>(updatedCell.Template.FindName("CellFocus", updatedCell));
                AssertThemeBrush(host, "FocusBorderBrush", updatedFocus.Background);
                Assert.Equal(Visibility.Visible, updatedFocus.Visibility);
                Assert.Equal(new Thickness(0), updatedChrome.BorderThickness);

                FocusCue.SetVisible(updatedCell, false);
                Flush(host);
                Assert.Equal(Visibility.Collapsed, updatedFocus.Visibility);
                Assert.Equal(new Thickness(0), updatedChrome.BorderThickness);
            }
            finally { host.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Themed_list_item_focus_border_updates_independently_of_selection(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = CreateHost();
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);
            var list = new ListBox
            {
                Style = (Style)host.FindResource("ThemedListBox"),
                Height = 120,
            };
            list.Items.Add("First");
            list.Items.Add("Second");
            host.Content = list;
            try
            {
                host.Show();
                Flush(host);
                list.SelectedIndex = 0;
                Flush(host);
                var item = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
                item.ApplyTemplate();
                var row = Assert.IsType<Border>(item.Template.FindName("Row", item));
                Assert.True(item.IsSelected);
                Assert.Equal(Colors.Transparent, BrushColor(row.BorderBrush));

                FocusCue.SetVisible(item, true);
                Flush(host);
                AssertThemeBrush(host, "FocusBorderBrush", row.BorderBrush);
                Assert.True(item.IsSelected);

                themes.Apply(Opposite(mode));
                Flush(host);
                AssertThemeBrush(host, "FocusBorderBrush", row.BorderBrush);
                Assert.True(item.IsSelected);

                FocusCue.SetVisible(item, false);
                Flush(host);
                Assert.Equal(Colors.Transparent, BrushColor(row.BorderBrush));
                Assert.True(item.IsSelected);
            }
            finally { host.Close(); }
        });
    }

    private static ThemePreference Opposite(ThemePreference mode) =>
        mode == ThemePreference.Dark ? ThemePreference.Light : ThemePreference.Dark;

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

    private static void AssertThemeBrush(FrameworkElement host, string key, Brush actual) =>
        Assert.Equal(BrushColor((Brush)host.FindResource(key)), BrushColor(actual));

    private static Color BrushColor(Brush brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static ArcWindow CreateHost()
    {
        var window = new ArcWindow { Width = 540, Height = 380 };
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "P3 WPF state test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
