using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class P1IntegrationTests
{
    [Fact]
    public void Preference_changes_are_distinct_from_effective_palette_changes()
    {
        RunSta(() =>
        {
            var host = CreateHost("Theme.xaml");
            using var manager = new ThemeManager(host.Resources);
            var preferences = 0;
            var palettes = 0;
            manager.PreferenceChanged += (_, _) => preferences++;
            manager.ThemeChanged += (_, _) => palettes++;
            try
            {
                manager.Apply(ThemePreference.System);
                Assert.Equal(0, preferences);
                Assert.Equal(1, palettes);

                var matching = manager.IsDark ? ThemePreference.Dark : ThemePreference.Light;
                manager.Apply(matching);
                Assert.Equal(1, preferences);
                Assert.Equal(1, palettes); // Only the selected preference changed.

                manager.Apply(matching);
                Assert.Equal(1, preferences);
                Assert.Equal(1, palettes);

                manager.Apply(manager.IsDark ? ThemePreference.Light : ThemePreference.Dark);
                Assert.Equal(2, preferences);
                Assert.Equal(2, palettes);
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Window_only_resources_load_chrome_without_global_control_replacements()
    {
        RunSta(() =>
        {
            var host = CreateHost("WindowOnly.xaml");
            try
            {
                Assert.IsType<Style>(host.FindResource("ArcWindowStyle"));
                Assert.Null(host.TryFindResource("PrimaryButton"));
                Assert.Null(host.TryFindResource("ReadOnlyDataGridStyle"));
                Assert.Null(host.TryFindResource("ContextMenuItemStyle"));
                using var manager = new ThemeManager(host.Resources);
                manager.Apply(ThemePreference.Dark);
                Assert.Equal(Color.FromRgb(0x20, 0x20, 0x20),
                    Assert.IsType<SolidColorBrush>(host.FindResource("WindowBackgroundBrush")).Color);
                host.Style = (Style)host.FindResource("ArcWindowStyle");
                Assert.True(host.ApplyTemplate());
                Assert.IsType<Grid>(host.Template.FindName("TitleBar", host));
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Custom_titlebar_hosts_remain_draggable_around_real_controls()
    {
        RunSta(() =>
        {
            var host = CreateHost("Theme.xaml");
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            var action = new Button { Content = "Action" };
            var description = new TextBlock { Text = "Drag here" };
            panel.Children.Add(action);
            panel.Children.Add(description);
            host.TitleBarContent = panel;
            host.Style = (Style)host.FindResource("ArcWindowStyle");
            try
            {
                host.Show();
                host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                host.RefreshChromeHitTest();
                host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

                Assert.True(WindowChrome.GetIsHitTestVisibleInChrome(action));
                Assert.False(WindowChrome.GetIsHitTestVisibleInChrome(panel));
                Assert.False(WindowChrome.GetIsHitTestVisibleInChrome(description));
                Assert.Equal(49d, Assert.IsType<WindowChrome>(WindowChrome.GetWindowChrome(host)).CaptionHeight);
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Focus_cue_installation_is_idempotent_and_visible_is_attached()
    {
        RunSta(() =>
        {
            var host = CreateHost("WindowOnly.xaml");
            try
            {
                FocusCue.Install();
                FocusCue.Install();
                var input = new TextBox();
                Assert.False(FocusCue.GetVisible(input));
                FocusCue.SetVisible(input, true);
                Assert.True(FocusCue.GetVisible(input));
                FocusCue.SetVisible(input, false);
                Assert.False(FocusCue.GetVisible(input));
            }
            finally { host.Close(); }
        });
    }

    private static ArcWindow CreateHost(string theme)
    {
        // Initialize WPF pack URI infrastructure before reading BAML resources.
        var host = new ArcWindow();
        host.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"/ArcWpf;component/Themes/{theme}", UriKind.Relative)
        });
        return host;
    }

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception failure) { error = failure; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "WPF STA test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
