using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

/// <summary>
/// Checks actual rendered caption controls and layout. Both entry points
/// must respect the host's flags without changing Windows window semantics.
/// </summary>
public sealed class WindowCaptionButtonTests
{
    [Theory]
    [InlineData("Theme.xaml")]
    [InlineData("WindowOnly.xaml")]
    public void Caption_visibility_defaults_to_both_buttons_visible(string entryPoint)
    {
        RunSta(() =>
        {
            using var context = new WindowContext(entryPoint);
            var window = context.Window;

            Assert.True(window.ShowMinimizeButton);
            Assert.True(window.ShowMaximizeButton);
            Assert.True((bool)window.GetValue(ArcWindow.ShowMinimizeButtonProperty));
            Assert.True((bool)window.GetValue(ArcWindow.ShowMaximizeButtonProperty));

            window.Show();
            Flush(window);

            Assert.Equal(Visibility.Visible, Button(window, "MinimizeButton").Visibility);
            Assert.Equal(Visibility.Visible, Button(window, "MaximizeButton").Visibility);
            Assert.Equal(Visibility.Visible, Button(window, "CloseButton").Visibility);
            AssertCaptionWidth(window, 3);
        });
    }

    [Theory]
    [InlineData("Theme.xaml", ThemePreference.Light)]
    [InlineData("Theme.xaml", ThemePreference.Dark)]
    [InlineData("Theme.xaml", ThemePreference.HighContrast)]
    [InlineData("WindowOnly.xaml", ThemePreference.Light)]
    [InlineData("WindowOnly.xaml", ThemePreference.Dark)]
    [InlineData("WindowOnly.xaml", ThemePreference.HighContrast)]
    public void Caption_focus_rings_follow_each_button_not_the_window(string entryPoint, ThemePreference mode)
    {
        RunSta(() =>
        {
            using var context = new WindowContext(entryPoint);
            var window = context.Window;
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);
            window.Show();
            Flush(window);

            var buttons = new[] { Button(window, "MinimizeButton"), Button(window, "MaximizeButton"), Button(window, "CloseButton") };
            var rings = buttons.Select(button =>
            {
                Assert.Same(window, button.TemplatedParent);
                button.ApplyTemplate();
                FocusCue.SetVisible(button, false);
                return Assert.IsType<Border>(button.Template.FindName("FocusRing", button));
            }).ToArray();

            // Drive the real template through the state normally set by FocusCue.
            // An outer window focus cue must not light up all of the caption buttons.
            FocusCue.SetVisible(window, true);
            Flush(window);
            Assert.All(rings, ring => Assert.Equal(0d, ring.Opacity));

            for (var i = 0; i < buttons.Length; i++)
            {
                FocusCue.SetVisible(buttons[i], true);
                Flush(window);
                for (var j = 0; j < rings.Length; j++)
                    Assert.Equal(i == j ? 1d : 0d, rings[j].Opacity);

                Assert.Equal(
                    Assert.IsType<SolidColorBrush>(window.FindResource("FocusBorderBrush")).Color,
                    Assert.IsType<SolidColorBrush>(rings[i].BorderBrush).Color);

                FocusCue.SetVisible(buttons[i], false);
                Flush(window);
                Assert.All(rings, ring => Assert.Equal(0d, ring.Opacity));
            }

            FocusCue.SetVisible(window, false);
            Flush(window);
            Assert.All(rings, ring => Assert.Equal(0d, ring.Opacity));
        });
    }

    [Theory]
    [InlineData(true, true, 3)]
    [InlineData(false, true, 2)]
    [InlineData(true, false, 2)]
    [InlineData(false, false, 1)]
    public void Independent_flags_collapse_the_controls_without_leaving_gaps(
        bool minimize, bool maximize, int expectedVisibleButtons)
    {
        RunSta(() =>
        {
            using var context = new WindowContext("Theme.xaml");
            var window = context.Window;
            window.ShowMinimizeButton = minimize;
            window.ShowMaximizeButton = maximize;
            window.Show();
            Flush(window);

            Assert.Equal(minimize ? Visibility.Visible : Visibility.Collapsed,
                Button(window, "MinimizeButton").Visibility);
            Assert.Equal(maximize ? Visibility.Visible : Visibility.Collapsed,
                Button(window, "MaximizeButton").Visibility);
            Assert.Equal(Visibility.Visible, Button(window, "CloseButton").Visibility);
            AssertCaptionWidth(window, expectedVisibleButtons);
        });
    }

    [Fact]
    public void Changing_flags_on_open_window_reflows_caption_without_changing_resize_mode()
    {
        RunSta(() =>
        {
            using var context = new WindowContext("WindowOnly.xaml");
            var window = context.Window;
            window.ResizeMode = ResizeMode.CanResize;
            window.Show();
            Flush(window);

            var minimize = Button(window, "MinimizeButton");
            var maximize = Button(window, "MaximizeButton");
            var close = Button(window, "CloseButton");
            var originalCloseName = System.Windows.Automation.AutomationProperties.GetName(close);
            var originalResizeMode = window.ResizeMode;

            window.ShowMinimizeButton = false;
            Flush(window);
            Assert.Equal(Visibility.Collapsed, minimize.Visibility);
            AssertCaptionWidth(window, 2);

            window.ShowMaximizeButton = false;
            Flush(window);
            Assert.Equal(Visibility.Collapsed, maximize.Visibility);
            AssertCaptionWidth(window, 1);

            window.ShowMinimizeButton = true;
            Flush(window);
            Assert.Equal(Visibility.Visible, minimize.Visibility);
            AssertCaptionWidth(window, 2);

            window.ShowMaximizeButton = true;
            Flush(window);
            Assert.Equal(Visibility.Visible, maximize.Visibility);
            AssertCaptionWidth(window, 3);
            Assert.Equal(originalResizeMode, window.ResizeMode);
            Assert.Equal(Visibility.Visible, close.Visibility);
            Assert.Equal(originalCloseName, System.Windows.Automation.AutomationProperties.GetName(close));
        });
    }

    [Theory]
    [InlineData(ResizeMode.NoResize, false, false, 1)]
    [InlineData(ResizeMode.NoResize, true, true, 1)]
    [InlineData(ResizeMode.CanMinimize, true, true, 2)]
    [InlineData(ResizeMode.CanMinimize, false, true, 1)]
    [InlineData(ResizeMode.CanResize, true, true, 3)]
    [InlineData(ResizeMode.CanResizeWithGrip, true, true, 3)]
    public void Resize_mode_restrictions_have_priority_over_visibility_flags(
        ResizeMode resize, bool showMinimize, bool showMaximize, int expectedVisibleButtons)
    {
        RunSta(() =>
        {
            using var context = new WindowContext("Theme.xaml");
            var window = context.Window;
            window.ResizeMode = resize;
            window.ShowMinimizeButton = showMinimize;
            window.ShowMaximizeButton = showMaximize;
            window.Show();
            Flush(window);

            var expectedMinimize = resize != ResizeMode.NoResize && showMinimize;
            var expectedMaximize = resize is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip
                                   && showMaximize;
            Assert.Equal(expectedMinimize ? Visibility.Visible : Visibility.Collapsed,
                Button(window, "MinimizeButton").Visibility);
            Assert.Equal(expectedMaximize ? Visibility.Visible : Visibility.Collapsed,
                Button(window, "MaximizeButton").Visibility);
            AssertCaptionWidth(window, expectedVisibleButtons);
        });
    }

    [Fact]
    public void Caption_visibility_and_resize_mode_can_change_independently()
    {
        RunSta(() =>
        {
            using var context = new WindowContext("Theme.xaml");
            var window = context.Window;
            window.Show();
            Flush(window);

            window.ResizeMode = ResizeMode.NoResize;
            Flush(window);
            AssertCaptionWidth(window, 1);

            window.ShowMinimizeButton = false;
            window.ShowMaximizeButton = false;
            window.ResizeMode = ResizeMode.CanResize;
            Flush(window);
            AssertCaptionWidth(window, 1);

            window.ShowMinimizeButton = true;
            window.ShowMaximizeButton = true;
            Flush(window);
            AssertCaptionWidth(window, 3);

            window.ResizeMode = ResizeMode.CanMinimize;
            Flush(window);
            AssertCaptionWidth(window, 2);

            window.ResizeMode = ResizeMode.CanResize;
            Flush(window);
            AssertCaptionWidth(window, 3);
        });
    }

    [Fact]
    public void Hidden_maximize_slot_is_still_collapsed_when_window_is_maximized()
    {
        RunSta(() =>
        {
            using var context = new WindowContext("Theme.xaml");
            var window = context.Window;
            window.ShowMaximizeButton = false;
            window.Show();
            Flush(window);

            window.WindowState = WindowState.Maximized;
            Flush(window);
            Assert.Equal(WindowState.Maximized, window.WindowState);
            Assert.Equal(Visibility.Collapsed, Button(window, "MaximizeButton").Visibility);
            Assert.Equal(Visibility.Visible, Button(window, "MinimizeButton").Visibility);
            AssertCaptionWidth(window, 2);

            window.ShowMaximizeButton = true;
            Flush(window);
            var maximize = Button(window, "MaximizeButton");
            Assert.Equal(Visibility.Visible, maximize.Visibility);
            Assert.Equal(window.RestoreText, maximize.ToolTip);
            AssertCaptionWidth(window, 3);

            window.WindowState = WindowState.Normal;
            Flush(window);
            Assert.Equal(window.MaximizeText, maximize.ToolTip);
        });
    }

    [Fact]
    public void Window_is_marked_as_non_fullscreen_before_first_show()
    {
        RunSta(() =>
        {
            using var context = new WindowContext("Theme.xaml");
            var window = context.Window;
            window.WindowState = WindowState.Maximized;
            var hwnd = new WindowInteropHelper(window).EnsureHandle();

            Assert.False(window.IsVisible);
            Assert.Equal(new IntPtr(1), GetProp(hwnd, "NonRudeHWND"));

            window.Show();
            Flush(window);
            Assert.Equal(WindowState.Maximized, window.WindowState);
            Assert.Equal(new IntPtr(1), GetProp(hwnd, "NonRudeHWND"));
        });
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetProp(IntPtr hwnd, string name);

    private static Button Button(ArcWindow window, string name)
        => Assert.IsType<Button>(window.Template.FindName(name, window));

    private static void AssertCaptionWidth(ArcWindow window, int visibleButtons)
    {
        var caption = Assert.IsType<StackPanel>(
            window.Template.FindName("CaptionHost", window));
        Assert.True(double.IsNaN(caption.Width), "Caption host should size to its visible buttons.");
        var expected = visibleButtons * (double)window.FindResource("CaptionButtonWidth");
        Assert.InRange(caption.ActualWidth, expected - 1, expected + 1);
    }

    private static void Flush(ArcWindow window)
    {
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private sealed class WindowContext : IDisposable
    {
        public ArcWindow Window { get; } = new()
        {
            Width = 740,
            Height = 460,
            ShowInTaskbar = false
        };

        public WindowContext(string entryPoint)
        {
            Window.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri($"/ArcWpf;component/Themes/{entryPoint}", UriKind.Relative)
            });
            Window.Style = (Style)Window.FindResource("ArcWindowStyle");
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Caption visibility WPF test timed out.");
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
