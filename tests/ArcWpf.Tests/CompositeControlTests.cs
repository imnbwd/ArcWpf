using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class CompositeControlTests
{
    [Fact]
    public void Full_theme_registers_composites_and_keeps_window_only_lightweight()
    {
        RunSta(() =>
        {
            var full = Load("Theme");
            var minimal = Load("WindowOnly");
            foreach (var type in new[] { typeof(ArcBreadcrumbBar), typeof(ArcBreadcrumbItem), typeof(ArcEmptyState),
                typeof(ArcBadge), typeof(ArcTag), typeof(ArcNavigationView), typeof(ArcNavigationItem),
                typeof(ArcSkeleton), typeof(ArcSettingsCard) })
            {
                Assert.IsType<Style>(full[type]);
                Assert.Null(minimal[type]);
            }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Breadcrumb_keeps_current_location_and_invokes_overflow_ancestors(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host(mode);
            var path = new ObservableCollection<string> { "Workspace", "Long document collection", "Quarterly reports", "November" };
            var crumb = new ArcBreadcrumbBar { ItemsSource = path, Width = 150 };
            host.Panel.Children.Add(crumb);
            ArcBreadcrumbInvokedEventArgs? invoked = null;
            crumb.ItemInvoked += (_, e) => invoked = e;
            host.Show();
            host.Flush();
            var current = Assert.IsType<ArcBreadcrumbItem>(crumb.ItemContainerGenerator.ContainerFromIndex(3));
            Assert.True(current.IsCurrent);
            Assert.False(current.IsEnabled);
            var first = Assert.IsType<ArcBreadcrumbItem>(crumb.ItemContainerGenerator.ContainerFromIndex(0));
            Assert.False(first.IsCurrent);
            Click(first);
            Assert.Equal("Workspace", invoked?.Item);
            Assert.Equal(0, invoked?.Index);
            var overflow = Part<Button>(crumb, "PART_Overflow");
            Assert.Equal(Visibility.Visible, overflow.Visibility);
            Assert.True(first.IsOverflowed);
            Assert.False(current.IsOverflowed);
            Assert.False(first.IsHitTestVisible);
            Click(overflow);
            host.Flush();
            // Open the real ContextMenu, not just a static menu template.
            var menu = Assert.IsType<ContextMenu>(overflow.ContextMenu);
            Assert.True(menu.IsOpen);
            var hidden = Enumerable.Range(0, path.Count - 1)
                .Where(i => Assert.IsType<ArcBreadcrumbItem>(crumb.ItemContainerGenerator.ContainerFromIndex(i)).IsOverflowed)
                .ToArray();
            Assert.Equal(hidden.Length, menu.Items.Count);
            var entry = Assert.IsType<MenuItem>(menu.Items[0]);
            entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, entry));
            Assert.Equal(path[hidden[0]], invoked?.Item);
            menu.IsOpen = false;
            path.RemoveAt(3);
            host.Flush();
            Assert.True(Assert.IsType<ArcBreadcrumbItem>(crumb.ItemContainerGenerator.ContainerFromIndex(2)).IsCurrent);
            crumb.Width = 1000;
            host.Window.Width = 1100;
            host.Flush();
            Assert.Equal(Visibility.Collapsed, overflow.Visibility);
            Assert.False(first.IsOverflowed);
            Assert.True(first.IsHitTestVisible);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Feedback_tags_settings_and_skeletons_use_native_actions_and_live_theme(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host(mode);
            var cmd = new CaptureCommand();
            var extra = new TextBlock { Text = "Extra" };
            var empty = new ArcEmptyState { Title = "Empty", Description = "Try again", ActionContent = "Retry",
                ActionCommand = cmd, ActionCommandParameter = "retry", Content = extra };
            var badge = new ArcBadge { Content = "Ready", Tone = ArcBadgeTone.Success };
            var tag = new ArcTag { Content = "Filter", Tone = ArcBadgeTone.Warning, IsRemovable = true,
                RemoveCommand = cmd, RemoveCommandParameter = "filter" };
            var skeleton = new ArcSkeleton { Shape = ArcSkeletonShape.Circle, Height = 40, IsAnimated = false };
            var editor = new CheckBox { Content = "Enabled", IsChecked = true };
            var settings = new ArcSettingsCard { Header = "Options", Description = "Configure",
                Content = editor, ActionCommand = cmd, ActionCommandParameter = "settings" };
            foreach (var child in new UIElement[] { empty, badge, tag, skeleton, settings }) host.Panel.Children.Add(child);
            host.Show();
            Assert.Same(extra, Part<ContentPresenter>(empty, "Extra").Content);
            Assert.Same(cmd, Part<Button>(empty, "Action").Command);
            empty.ActionContent = null;
            host.Flush();
            Assert.Equal(Visibility.Collapsed, Part<Button>(empty, "Action").Visibility);
            AssertBrush(host.Window, "SuccessSubtleBrush", badge.Background);
            AssertBrush(host.Window, "WarningTextBrush", tag.Foreground);
            var requested = 0;
            tag.RemoveRequested += (_, _) => requested++;
            var remove = Part<Button>(tag, "PART_Remove");
            Assert.Same(cmd, remove.Command);
            Assert.Equal("filter", remove.CommandParameter);
            Click(remove);
            Assert.Equal(1, requested);
            Assert.Equal(Visibility.Visible, tag.Visibility); // host owns removal
            tag.IsRemovable = false;
            host.Flush();
            Assert.Equal(Visibility.Collapsed, remove.Visibility);
            Assert.Same(editor, Part<ContentPresenter>(settings, "Editor").Content);
            Assert.Same(cmd, Part<Button>(settings, "Action").Command);
            Assert.True(editor.IsChecked == true);
            Assert.False(skeleton.IsHitTestVisible);
            Assert.False(skeleton.IsAnimationAllowed);
            Assert.Equal(Visibility.Visible, Part<System.Windows.Shapes.Ellipse>(skeleton, "Circle").Visibility);
            Assert.Equal(40d, skeleton.Width);
            host.Themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
            host.Flush();
            AssertBrush(host.Window, "SuccessSubtleBrush", badge.Background);
            AssertBrush(host.Window, "WarningTextBrush", tag.Foreground);
            AssertBrush(host.Window, "BorderBrush", skeleton.Background);
            AssertBrush(host.Window, "SurfaceBrush", settings.Background);
            skeleton.IsAnimated = true;
            host.Flush();
            Assert.Equal(SystemParameters.ClientAreaAnimation, skeleton.IsAnimationAllowed);
            host.Panel.Children.Remove(skeleton);
            host.Flush();
            Assert.False(skeleton.IsAnimationAllowed);
        });
    }

    [Fact]
    public void Navigation_pane_keeps_selection_and_supports_native_grouped_items()
    {
        RunSta(() =>
        {
            using var host = new Host(ThemePreference.Light);
            var items = new[] { new NavEntry("Files", "Workspace"), new NavEntry("Settings", "General") };
            var view = CollectionViewSource.GetDefaultView(items);
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(NavEntry.Group)));
            var nav = new ArcNavigationView { ItemsSource = view, DisplayMemberPath = nameof(NavEntry.Name), OpenPaneWidth = 180,
                CompactPaneWidth = 52, SelectedIndex = 0 };
            nav.GroupStyle.Add(new GroupStyle { ContainerStyle = (Style)host.Window.FindResource("ArcNavigationGroupStyle") });
            var itemStyle = new Style(typeof(ArcNavigationItem), (Style)host.Window.FindResource(typeof(ArcNavigationItem)));
            itemStyle.Setters.Add(new Setter(ArcNavigationItem.IconProperty, Geometry.Parse("M0,0 L10,10")));
            nav.ItemContainerStyle = itemStyle;
            host.Panel.Children.Add(nav);
            host.Show();
            Assert.Equal(items[0], nav.SelectedItem);
            Assert.Equal(180d, nav.Width);
            var toggle = Part<ToggleButton>(nav, "PaneToggle");
            toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
            host.Flush();
            Assert.False(nav.IsPaneOpen);
            Assert.Equal(52d, nav.Width);
            Assert.Equal(items[0], nav.SelectedItem);
            var container = Assert.IsType<ArcNavigationItem>(nav.ItemContainerGenerator.ContainerFromIndex(0));
            Assert.Equal(Visibility.Collapsed, Part<ContentPresenter>(container, "Label").Visibility);
            nav.SelectedIndex = 1;
            nav.IsPaneOpen = true;
            host.Flush();
            Assert.Equal(items[1], nav.SelectedItem);
            Assert.Equal(180d, nav.Width);
        });
    }

    public sealed record NavEntry(string Name, string Group);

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

    private sealed class CaptureCommand : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { }
    }

    private sealed class Host : IDisposable
    {
        public Window Window { get; } = new() { Width = 620, Height = 620, ShowInTaskbar = false };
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
            Window.UpdateLayout();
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Composite control test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
