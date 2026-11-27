using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class P0NativeControlsTests
{
    [Fact]
    public void Full_theme_exports_new_styles_but_window_only_does_not()
    {
        RunSta(() =>
        {
            using var host = new Host();
            var windowOnly = new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/WindowOnly.xaml", UriKind.Relative)
            };
            foreach (var (type, key) in new[]
            {
                (typeof(ToggleButton), "ArcToggleButtonStyle"),
                (typeof(DatePicker), "ArcDatePickerStyle"),
                (typeof(Calendar), "ArcCalendarStyle"),
                (typeof(ListView), "ArcListViewStyle"),
                (typeof(ListViewItem), "ArcListViewItemStyle"),
                (typeof(GridViewColumnHeader), "ArcGridViewColumnHeaderStyle")
            })
            {
                Assert.IsType<Style>(host.Window.FindResource(type));
                Assert.IsType<Style>(host.Window.FindResource(key));
                Assert.Null(windowOnly[type]);
                Assert.Null(windowOnly[key]);
            }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Toggle_variants_keep_native_three_state_and_keyboard_focus(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var toggle = new ToggleButton { Content = "Filter", IsThreeState = true };
            var switchButton = new ToggleButton
            {
                Content = "Notifications", IsThreeState = true,
                Style = (Style)host.Window.FindResource("ArcSwitchStyle")
            };
            var icon = new ToggleButton
            {
                Content = "Icon", Style = (Style)host.Window.FindResource("ArcIconToggleButtonStyle")
            };
            host.Panel.Children.Add(toggle);
            host.Panel.Children.Add(switchButton);
            host.Panel.Children.Add(icon);
            host.Show();
            var chrome = Part<Border>(toggle, "Chrome");
            var track = Part<Border>(switchButton, "Track");
            var thumb = Part<Grid>(switchButton, "ThumbVisual");
            Assert.Equal(0d, thumb.RenderTransform.Value.OffsetX);
            toggle.IsChecked = true;
            switchButton.IsChecked = true;
            host.Flush();
            AssertBrush(host.Window, "SubtleAccentBrush", chrome.Background);
            Assert.Null(toggle.Template.FindName("SelectionLayer", toggle));
            Assert.Null(toggle.Template.FindName("HoverLayer", toggle));
            icon.IsChecked = true;
            AssertBrush(host.Window, "SubtleAccentBrush", Part<Border>(icon, "Chrome").Background);
            AssertBrush(host.Window, "AccentBrush", chrome.BorderBrush);
            AssertBrush(host.Window, "AccentBrush", track.Background);
            Assert.Equal(18d, ToggleMotion.GetOffsetXTarget(thumb));
            Assert.Equal(18d, (double)((TranslateTransform)thumb.RenderTransform).GetAnimationBaseValue(TranslateTransform.XProperty));
            toggle.IsChecked = null;
            switchButton.IsChecked = null;
            FocusCue.SetVisible(toggle, true);
            host.Flush();
            Assert.Equal(Visibility.Visible, Part<Border>(toggle, "MixedMark").Visibility);
            Assert.Equal(Visibility.Visible, Part<Border>(toggle, "FocusRing").Visibility);
            Assert.Equal(9d, ToggleMotion.GetOffsetXTarget(thumb));
            Assert.Equal(9d, (double)((TranslateTransform)thumb.RenderTransform).GetAnimationBaseValue(TranslateTransform.XProperty));
            themes.Apply(Other(mode));
            host.Flush();
            AssertBrush(host.Window, "AccentBrush", track.Background);
            AssertBrush(host.Window, "FocusBorderBrush", Part<Border>(toggle, "FocusRing").BorderBrush);
            // Rapid reversal must settle at the latest target, including with animations disabled.
            switchButton.IsChecked = false;
            switchButton.IsChecked = true;
            switchButton.IsChecked = false;
            toggle.IsChecked = false;
            host.Flush();
            PumpMotion();
            Assert.Equal(0d, ((TranslateTransform)thumb.RenderTransform).X, 2);
            AssertBrush(host.Window, "SurfaceBrush", chrome.Background);
            Assert.Equal(Visibility.Collapsed, Part<Border>(toggle, "Pressed").Visibility);
            switchButton.IsEnabled = false;
            host.Flush();
            Assert.Equal(0.45, switchButton.Opacity, 2);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Calendar_and_date_picker_keep_native_parts_selection_and_open_popup(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var selected = new DateTime(2026, 11, 20);
            var calendar = new Calendar
            {
                DisplayDate = selected, SelectionMode = CalendarSelectionMode.SingleRange,
                SelectedDate = selected
            };
            calendar.BlackoutDates.Add(new CalendarDateRange(selected.AddDays(2)));
            var picker = new DatePicker { SelectedDate = selected, Width = 220 };
            host.Panel.Children.Add(picker);
            host.Panel.Children.Add(calendar);
            host.Show();

            var item = Part<CalendarItem>(calendar, "PART_CalendarItem");
            var month = Part<Grid>(item, "PART_MonthView");
            var year = Part<Grid>(item, "PART_YearView");
            Assert.Equal(49, month.Children.Count);
            Assert.Equal(12, year.Children.Count);
            Assert.Contains(month.Children.OfType<CalendarDayButton>(), b => b.IsSelected);
            Assert.Contains(month.Children.OfType<CalendarDayButton>(), b => b.IsBlackedOut);
            calendar.DisplayMode = CalendarMode.Year;
            host.Flush();
            Assert.Equal(Visibility.Visible, year.Visibility);
            Assert.Equal(Visibility.Collapsed, month.Visibility);
            calendar.DisplayMode = CalendarMode.Decade;
            host.Flush();
            Assert.Equal(Visibility.Visible, year.Visibility);
            calendar.DisplayMode = CalendarMode.Month;
            host.Flush();
            Assert.Equal(Visibility.Visible, month.Visibility);

            var text = Part<DatePickerTextBox>(picker, "PART_TextBox");
            Assert.NotEmpty(text.Text);
            picker.IsDropDownOpen = true;
            host.Flush();
            var popup = Part<Popup>(picker, "PART_Popup");
            Assert.True(popup.IsOpen);
            var popupCalendar = Assert.IsType<Calendar>(popup.Child);
            Assert.Equal(selected, popupCalendar.SelectedDate);
            themes.Apply(Other(mode));
            host.Flush();
            AssertBrush(host.Window, "SurfaceBrush", popupCalendar.Background);
            AssertBrush(host.Window, "EditorSelectionBrush", text.SelectionBrush);
            picker.IsDropDownOpen = false;
            host.Flush();
            Assert.False(popup.IsOpen);
            picker.SelectedDate = null;
            host.Flush();
            Assert.Empty(text.Text);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void ListView_retains_grid_and_plain_presenters_and_native_header_parts(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var view = new GridView();
            view.Columns.Add(new GridViewColumn
            {
                Header = "Name", Width = 180, DisplayMemberBinding = new Binding(".")
            });
            var list = new ListView { View = view, Height = 140, SelectionMode = SelectionMode.Extended };
            list.Items.Add("First");
            list.Items.Add("Second");
            var plain = new ListView { Height = 100 };
            plain.Items.Add("Plain");
            host.Panel.Children.Add(list);
            host.Panel.Children.Add(plain);
            host.Show();
            var row = Assert.IsType<ListViewItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
            var presenter = Part<GridViewRowPresenter>(row, "Columns");
            Assert.Same(view.Columns, presenter.Columns);
            Assert.Equal(Visibility.Visible, presenter.Visibility);
            Assert.Equal(Visibility.Collapsed, Part<ContentPresenter>(row, "PlainContent").Visibility);
            var plainRow = Assert.IsType<ListViewItem>(plain.ItemContainerGenerator.ContainerFromIndex(0));
            Assert.Equal(Visibility.Visible, Part<ContentPresenter>(plainRow, "PlainContent").Visibility);
            Assert.Equal(Visibility.Collapsed, Part<GridViewRowPresenter>(plainRow, "Columns").Visibility);

            var header = Descendants(list).OfType<GridViewColumnHeader>()
                .First(h => h.Role == GridViewColumnHeaderRole.Normal);
            Assert.NotNull(Part<Thumb>(header, "PART_HeaderGripper"));
            Assert.Equal(SelectionMode.Extended, list.SelectionMode);
            list.SelectedItems.Add("First");
            list.SelectedItems.Add("Second");
            host.Flush();
            Assert.Equal(2, list.SelectedItems.Count);
            FocusCue.SetVisible(row, true);
            themes.Apply(Other(mode));
            host.Flush();
            AssertBrush(host.Window, "FocusBorderBrush", Part<Border>(row, "RowOutline").BorderBrush);
            AssertBrush(host.Window, "SurfaceMutedBrush", header.Background);
            Assert.True(VirtualizingPanel.GetIsVirtualizing(list));
            view.Columns[0].Width = 220;
            host.Flush();
            Assert.Equal(220d, view.Columns[0].ActualWidth, 1);
        });
    }

    [Fact]
    public void Switch_initial_states_and_recreated_template_keep_the_correct_thumb_position()
    {
        RunSta(() =>
        {
            using var host = new Host();
            var style = (Style)host.Window.FindResource("ArcSwitchStyle");
            var off = new ToggleButton { Style = style, IsChecked = false };
            var on = new ToggleButton { Style = style, IsChecked = true };
            var mixed = new ToggleButton { Style = style, IsThreeState = true, IsChecked = null };
            host.Panel.Children.Add(off);
            host.Panel.Children.Add(on);
            host.Panel.Children.Add(mixed);
            host.Show();

            var offThumb = Part<Grid>(off, "ThumbVisual");
            var onThumb = Part<Grid>(on, "ThumbVisual");
            var mixedThumb = Part<Grid>(mixed, "ThumbVisual");
            Assert.Equal(0d, offThumb.RenderTransform.Value.OffsetX, 2);
            Assert.Equal(18d, onThumb.RenderTransform.Value.OffsetX, 2);
            Assert.Equal(9d, mixedThumb.RenderTransform.Value.OffsetX, 2);
            Assert.Equal(Visibility.Visible, Part<Border>(mixed, "Mixed").Visibility);
            Assert.NotSame(onThumb.RenderTransform, mixedThumb.RenderTransform);

            // Reapplying the template with an existing true value must not
            // reset the thumb to its unchecked position.
            on.Style = (Style)host.Window.FindResource("ArcToggleButtonStyle");
            host.Flush();
            on.Style = style;
            host.Flush();
            PumpMotion();
            Assert.Equal(18d, Part<Grid>(on, "ThumbVisual").RenderTransform.Value.OffsetX, 2);
        });
    }

    [Fact]
    public void Motion_targets_snap_before_load_and_while_disabled()
    {
        RunSta(() =>
        {
            var visual = new Border { Opacity = 0 };
            ToggleMotion.SetOpacityTarget(visual, 1);
            Assert.Equal(1d, visual.Opacity);
            ToggleMotion.SetOffsetXTarget(visual, 18);
            Assert.Equal(18d, ((TranslateTransform)visual.RenderTransform).X);

            using var host = new Host();
            host.Panel.Children.Add(visual);
            host.Show();
            visual.IsEnabled = false;
            ToggleMotion.SetOpacityTarget(visual, 0);
            ToggleMotion.SetOffsetXTarget(visual, 9);
            Assert.Equal(0d, visual.Opacity);
            Assert.Equal(9d, ((TranslateTransform)visual.RenderTransform).X);
        });
    }

    private static void PumpMotion()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private static ThemePreference Other(ThemePreference mode) =>
        mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light;

    private static T Part<T>(Control control, string name) where T : class
    {
        control.ApplyTemplate();
        return Assert.IsType<T>(control.Template.FindName(name, control));
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    private static void AssertBrush(Window host, string key, Brush actual) =>
        Assert.Equal(Assert.IsType<SolidColorBrush>(host.FindResource(key)).Color,
            Assert.IsType<SolidColorBrush>(actual).Color);

    private sealed class Host : IDisposable
    {
        public Window Window { get; } = new() { Width = 640, Height = 600, ShowInTaskbar = false };
        public StackPanel Panel { get; } = new();
        public Host()
        {
            Window.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
            });
            Window.Content = Panel;
        }
        public void Show() { Window.Show(); Flush(); }
        public void Flush()
        {
            Window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Window.UpdateLayout();
            Window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Native control test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
