using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class ModernControlTests
{
    [Fact]
    public void Full_theme_registers_six_controls_without_extending_window_only()
    {
        RunSta(() =>
        {
            var full = Load("Theme");
            var windowOnly = Load("WindowOnly");
            foreach (var type in new[] { typeof(ArcSearchBox), typeof(ArcNumberBox), typeof(ArcInfoBar),
                typeof(ArcToastHost), typeof(ArcSplitButton), typeof(ArcSegmentedControl) })
            {
                Assert.IsType<Style>(full[type]);
                Assert.Null(windowOnly[type]);
            }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Composite_editors_preserve_query_binding_decimal_range_and_live_palette(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host(mode);
            var search = new ArcSearchBox { Text = "initial" };
            var command = new CaptureCommand();
            search.SearchCommand = command;
            var number = new ArcNumberBox { Minimum = 0m, Maximum = 10m, Value = 2m, Step = 0.5m };
            host.Panel.Children.Add(search);
            host.Panel.Children.Add(number);
            host.Show();
            var editor = Part<TextBox>(search, "PART_Editor");
            Assert.Equal("initial", editor.Text);
            editor.SetCurrentValue(TextBox.TextProperty, "files");
            host.Flush();
            Assert.Equal("files", search.Text);
            Assert.Empty(command.Arguments);
            search.Submit();
            Assert.Equal("files", Assert.Single(command.Arguments));
            Click(Part<Button>(search, "PART_Clear"));
            Assert.Equal(string.Empty, search.Text);
            Assert.Equal(string.Empty, command.Arguments.Last());

            var numericEditor = Part<TextBox>(number, "PART_Editor");
            numericEditor.Text = "not a number";
            Assert.True(number.HasInvalidText);
            Assert.False(number.ShowInvalidText);
            Assert.False(number.Commit());
            Assert.True(number.ShowInvalidText);
            Assert.Equal(2m, number.Value);
            numericEditor.Text = "4";
            Assert.False(number.ShowInvalidText);
            Assert.True(number.Commit());
            Assert.Equal(4m, number.Value);
            Click(Part<RepeatButton>(number, "PART_Increase"));
            Assert.Equal(4.5m, number.Value);
            number.Value = 99m;
            Assert.Equal(10m, number.Value);
            Assert.False(number.CanIncrease);
            number.Minimum = 12m;
            Assert.Equal(12m, number.Maximum);
            Assert.Equal(12m, number.Value);
            number.IsReadOnly = true;
            host.Flush();
            Assert.True(numericEditor.IsReadOnly);
            Assert.False(number.CanIncrease);
            Assert.False(number.CanDecrease);

            AssertBrush(host.Window, "InputBackgroundBrush", search.Background);
            host.Themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
            host.Flush();
            AssertBrush(host.Window, "InputBackgroundBrush", search.Background);
            AssertBrush(host.Window, "InputBackgroundBrush", number.Background);
            AssertBrush(host.Window, "EditorSelectionBrush", editor.SelectionBrush);
        });
    }

    [Fact]
    public void Debounce_deduplicates_edits_and_cancels_on_unload()
    {
        RunSta(() =>
        {
            using var host = new Host(ThemePreference.Light);
            var command = new CaptureCommand();
            var search = new ArcSearchBox { AutoSearch = true, SearchDelay = TimeSpan.FromMilliseconds(30), SearchCommand = command };
            host.Panel.Children.Add(search);
            host.Show();
            search.Text = "a";
            search.Text = "ab";
            search.Text = "abc";
            search.SearchDelay = TimeSpan.FromMilliseconds(60);
            PumpUntil(() => command.Arguments.Count > 0);
            Assert.Equal("abc", Assert.Single(command.Arguments));
            search.Text = "discard";
            host.Panel.Children.Remove(search);
            host.Flush();
            PumpFor(TimeSpan.FromMilliseconds(150));
            Assert.Single(command.Arguments);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Feedback_split_menu_and_selection_have_native_parts_and_dynamic_brushes(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host(mode);
            var bar = new ArcInfoBar { Title = "Saved", Severity = ArcInfoBarSeverity.Success };
            var toasts = new ArcToastHost { MaxVisible = 2 };
            var menu = new ContextMenu();
            menu.Items.Add(new MenuItem { Header = "Other" });
            var primaryCommand = new CaptureCommand();
            var split = new ArcSplitButton { Content = "Export", Command = primaryCommand, DropDownMenu = menu };
            var segments = new ArcSegmentedControl { ItemsSource = new[] { "List", "Grid", "Details" }, SelectedIndex = 0 };
            foreach (var child in new UIElement[] { bar, toasts, split, segments }) host.Panel.Children.Add(child);
            host.Show();

            AssertBrush(host.Window, "SuccessSubtleBrush", bar.Background);
            host.Themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
            host.Flush();
            AssertBrush(host.Window, "SuccessSubtleBrush", bar.Background);
            var closed = 0;
            bar.Closed += (_, _) => closed++;
            Click(Part<Button>(bar, "PART_Close"));
            host.Flush();
            Assert.False(bar.IsOpen);
            Assert.Equal(Visibility.Collapsed, bar.Visibility);
            Assert.Equal(1, closed);

            var first = toasts.Show("First", "Persistent", duration: TimeSpan.Zero);
            var second = toasts.Show("Second", "Persistent", duration: TimeSpan.Zero);
            var third = toasts.Show("Third", "Persistent", duration: TimeSpan.Zero);
            Assert.True(first.IsOpen);
            Assert.True(third.IsOpen);
            Assert.Equal(2, toasts.Items.Count);
            Assert.DoesNotContain(third, toasts.Items.Cast<object>());
            second.IsOpen = false;
            Assert.Equal(2, toasts.Items.Count);
            Assert.Contains(third, toasts.Items.Cast<object>());
            Assert.True(third.IsOpen);
            toasts.Clear();
            Assert.Empty(toasts.Items);
            toasts.MaxPending = 1;
            var pinned1 = toasts.Show("Pinned 1", "", duration: TimeSpan.Zero);
            var pinned2 = toasts.Show("Pinned 2", "", duration: TimeSpan.Zero);
            var queued = toasts.Show("Queued", "", duration: TimeSpan.Zero);
            var rejected = toasts.Show("Overflow", "", duration: TimeSpan.Zero);
            Assert.False(rejected.IsOpen);
            Assert.True(queued.IsOpen);
            Assert.True(pinned2.IsOpen);
            pinned1.IsOpen = false;
            Assert.Contains(queued, toasts.Items.Cast<object>());
            toasts.Clear();
            var transient = toasts.Show("Short", "Expires", duration: TimeSpan.FromMilliseconds(50));
            transient.IsHitTestVisible = false;
            PumpUntil(() => toasts.Items.Count == 0);
            Assert.False(transient.IsOpen);

            var primary = Part<Button>(split, "PART_Primary");
            var dropDown = Part<Button>(split, "PART_DropDown");
            Assert.Same(primaryCommand, primary.Command);
            Assert.Null(dropDown.Command);
            Click(dropDown);
            host.Flush();
            Assert.True(menu.IsOpen);
            Assert.Same(dropDown, menu.PlacementTarget);
            AssertBrush(host.Window, "SelectedBrush", dropDown.Background);
            Assert.Empty(primaryCommand.Arguments);
            menu.IsOpen = false;
            host.Flush();
            Assert.Equal(Colors.Transparent, Assert.IsType<SolidColorBrush>(dropDown.Background).Color);

            Assert.Equal(SelectionMode.Single, segments.SelectionMode);
            Assert.Equal("List", segments.SelectedItem);
            segments.SelectedIndex = 2;
            host.Flush();
            Assert.Equal("Details", segments.SelectedItem);
            var item = Assert.IsType<ListBoxItem>(segments.ItemContainerGenerator.ContainerFromIndex(2));
            Assert.Equal(Visibility.Visible, Part<Border>(item, "SelectionMark").Visibility);
        });
    }

    private static ResourceDictionary Load(string name) => new()
    {
        Source = new Uri($"/ArcWpf;component/Themes/{name}.xaml", UriKind.Relative)
    };

    private static T Part<T>(Control control, string name) where T : class
    {
        control.ApplyTemplate();
        return Assert.IsType<T>(control.Template.FindName(name, control));
    }

    private static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));

    private static void AssertBrush(FrameworkElement host, string key, Brush actual) =>
        Assert.Equal(Assert.IsType<SolidColorBrush>(host.FindResource(key)).Color, Assert.IsType<SolidColorBrush>(actual).Color);

    private static void PumpUntil(Func<bool> predicate)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (!predicate() && DateTime.UtcNow < deadline) PumpFor(TimeSpan.FromMilliseconds(20));
        Assert.True(predicate(), "Expected dispatcher state was not reached.");
    }

    private static void PumpFor(TimeSpan interval)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = interval };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    private sealed class CaptureCommand : ICommand
    {
        public List<object?> Arguments { get; } = new();
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => Arguments.Add(parameter);
    }

    private sealed class Host : IDisposable
    {
        public Window Window { get; } = new() { Width = 520, Height = 460, ShowInTaskbar = false };
        public StackPanel Panel { get; } = new();
        public ThemeManager Themes { get; }
        public Host(ThemePreference mode)
        {
            Window.Resources.MergedDictionaries.Add(Load("Theme"));
            Themes = new ThemeManager(Window.Resources);
            Themes.Apply(mode);
            Window.Content = Panel;
        }
        public void Show() { Window.Show(); Flush(); }
        public void Flush()
        {
            Window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Window.UpdateLayout();
            Window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        }
        public void Dispose() { Window.Close(); Themes.Dispose(); }
    }

    private static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Modern control test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
