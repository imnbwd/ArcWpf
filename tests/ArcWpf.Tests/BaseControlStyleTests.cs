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

public sealed class BaseControlStyleTests
{
    [Fact]
    public void Full_theme_adds_implicit_and_named_styles_without_changing_window_only()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            foreach (var (type, key) in new[]
            {
                (typeof(Slider), "ArcSliderStyle"),
                (typeof(ProgressBar), "ArcProgressBarStyle"),
                (typeof(GroupBox), "ArcGroupBoxStyle"),
            })
            {
                Assert.IsType<Style>(host.Window.FindResource(type));
                Assert.IsType<Style>(host.Window.FindResource(key));
            }
            Assert.IsType<Style>(host.Window.FindResource("ThemedProgressBar"));

            var windowOnly = new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/WindowOnly.xaml", UriKind.Relative),
            };
            Assert.Null(windowOnly["ArcSliderStyle"]);
            Assert.Null(windowOnly["ArcProgressBarStyle"]);
            Assert.Null(windowOnly["ArcGroupBoxStyle"]);
            Assert.Null(windowOnly[typeof(Slider)]);
            Assert.Null(windowOnly[typeof(ProgressBar)]);
            Assert.Null(windowOnly[typeof(GroupBox)]);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Slider_keeps_native_track_range_ticks_direction_and_keyboard_focus(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var slider = new Slider
            {
                Minimum = 10, Maximum = 110, Value = 60, Width = 220,
                TickPlacement = TickPlacement.Both, TickFrequency = 10,
                IsSnapToTickEnabled = true,
            };
            host.Window.Content = slider;
            host.Window.Show();
            Flush(host.Window);
            slider.ApplyTemplate(); // Already applied by layout; validate the live parts below.

            var track = Assert.IsType<Track>(slider.Template.FindName("PART_Track", slider));
            Assert.Equal(Orientation.Horizontal, track.Orientation);
            Assert.Equal(60d, slider.Value);
            Assert.Equal(slider.Value, track.Value);
            Assert.Equal(Slider.DecreaseLarge, ((RepeatButton)track.DecreaseRepeatButton).Command);
            Assert.Equal(Slider.IncreaseLarge, ((RepeatButton)track.IncreaseRepeatButton).Command);
            Assert.Equal(Visibility.Visible,
                Assert.IsType<TickBar>(slider.Template.FindName("TopTick", slider)).Visibility);
            Assert.Equal(Visibility.Visible,
                Assert.IsType<TickBar>(slider.Template.FindName("BottomTick", slider)).Visibility);
            AssertThemeBrush(host.Window, "AccentBrush",
                ((RepeatButton)track.DecreaseRepeatButton).Background);

            var thumb = Assert.IsType<Thumb>(track.Thumb);
            thumb.ApplyTemplate();
            var ring = Assert.IsType<System.Windows.Shapes.Ellipse>(
                thumb.Template.FindName("FocusRing", thumb));
            Assert.Equal(Visibility.Collapsed, ring.Visibility);
            FocusCue.SetVisible(slider, true);
            Flush(host.Window);
            Assert.Equal(Visibility.Visible, ring.Visibility);
            AssertThemeBrush(host.Window, "FocusBorderBrush", ring.Stroke);

            themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
            Flush(host.Window);
            slider.ApplyTemplate();
            track = Assert.IsType<Track>(slider.Template.FindName("PART_Track", slider));
            thumb = Assert.IsType<Thumb>(track.Thumb);
            thumb.ApplyTemplate();
            ring = Assert.IsType<System.Windows.Shapes.Ellipse>(thumb.Template.FindName("FocusRing", thumb));
            FocusCue.SetVisible(slider, true);
            Flush(host.Window);
            Assert.Equal(Visibility.Visible, ring.Visibility);
            AssertThemeBrush(host.Window, "AccentBrush",
                ((RepeatButton)track.DecreaseRepeatButton).Background);
            AssertThemeBrush(host.Window, "FocusBorderBrush", ring.Stroke);
            FocusCue.SetVisible(slider, false);

            slider.Orientation = Orientation.Vertical;
            slider.IsDirectionReversed = true;
            slider.Height = 160;
            Flush(host.Window);
            track = Assert.IsType<Track>(slider.Template.FindName("PART_Track", slider));
            Assert.Equal(Orientation.Vertical, track.Orientation);
            Assert.True(track.IsDirectionReversed);
            Assert.Equal(Visibility.Visible,
                Assert.IsType<TickBar>(slider.Template.FindName("LeftTick", slider)).Visibility);
            Assert.Equal(Visibility.Visible,
                Assert.IsType<TickBar>(slider.Template.FindName("RightTick", slider)).Visibility);
            Assert.Equal(60d, slider.Value);
            slider.IsEnabled = false;
            Flush(host.Window);
            Assert.Equal(0.45, slider.Opacity, 2);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Progress_bar_retains_native_range_parts_and_indeterminate_motion(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var progress = new ProgressBar
            {
                Width = 220, Minimum = 20, Maximum = 120, Value = 70,
            };
            host.Window.Content = progress;
            host.Window.Show();
            Flush(host.Window);
            progress.ApplyTemplate(); // Already applied by layout; validate the live parts below.

            var track = Assert.IsType<Border>(progress.Template.FindName("PART_Track", progress));
            var indicator = Assert.IsType<Border>(progress.Template.FindName("PART_Indicator", progress));
            var band = Assert.IsType<Border>(progress.Template.FindName("IndeterminateBand", progress));
            Assert.True(track.ActualWidth > 0);
            Assert.InRange(indicator.ActualWidth / track.ActualWidth, 0.48, 0.52);
            Assert.Equal(Visibility.Collapsed, band.Visibility);
            AssertThemeBrush(host.Window, "AccentBrush", indicator.Background);
            AssertThemeBrush(host.Window, "BorderBrush", track.Background);

            progress.IsIndeterminate = true;
            Flush(host.Window);
            Assert.Equal(Visibility.Visible, band.Visibility);
            Assert.Equal(Visibility.Collapsed, indicator.Visibility);
            Assert.IsType<ScaleTransform>(band.RenderTransform);

            themes.Apply(mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light);
            Flush(host.Window);
            progress.ApplyTemplate();
            track = Assert.IsType<Border>(progress.Template.FindName("PART_Track", progress));
            indicator = Assert.IsType<Border>(progress.Template.FindName("PART_Indicator", progress));
            band = Assert.IsType<Border>(progress.Template.FindName("IndeterminateBand", progress));
            Assert.Equal(Visibility.Visible, band.Visibility);
            AssertThemeBrush(host.Window, "AccentBrush", band.Background);
            AssertThemeBrush(host.Window, "BorderBrush", track.Background);
            progress.IsIndeterminate = false;
            Flush(host.Window);
            Assert.Equal(Visibility.Collapsed, band.Visibility);
            Assert.Equal(Visibility.Visible, indicator.Visibility);

            progress.Orientation = Orientation.Vertical;
            progress.Height = 180;
            progress.Width = 8;
            Flush(host.Window);
            track = Assert.IsType<Border>(progress.Template.FindName("PART_Track", progress));
            indicator = Assert.IsType<Border>(progress.Template.FindName("PART_Indicator", progress));
            Assert.True(track.ActualWidth > 0);
            Assert.InRange(indicator.ActualWidth / track.ActualWidth, 0.48, 0.52);
            var trackBounds = track.TransformToAncestor(progress).TransformBounds(new Rect(track.RenderSize));
            var indicatorBounds = indicator.TransformToAncestor(progress).TransformBounds(new Rect(indicator.RenderSize));
            Assert.True(trackBounds.Height > trackBounds.Width);
            Assert.InRange(indicatorBounds.Height / trackBounds.Height, 0.48, 0.52);
            Assert.InRange(Math.Abs(trackBounds.Bottom - indicatorBounds.Bottom), 0, 1);
            progress.Value = 95;
            Flush(host.Window);
            Assert.InRange(indicator.ActualWidth / track.ActualWidth, 0.73, 0.77);
            progress.IsIndeterminate = true;
            Flush(host.Window);
            band = Assert.IsType<Border>(progress.Template.FindName("IndeterminateBand", progress));
            Assert.Equal(Visibility.Visible, band.Visibility);
            progress.IsEnabled = false;
            Flush(host.Window);
            Assert.Equal(0.45, track.Opacity, 2);
        });
    }

    [Fact]
    public void Group_box_preserves_custom_header_content_alignment_and_disabled_state()
    {
        RunSta(() =>
        {
            using var host = new WindowScope();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(ThemePreference.Light);
            var header = new TextBlock { Text = "Connection" };
            var content = new CheckBox { Content = "Keep connected" };
            var group = new GroupBox
            {
                Header = header, Content = content,
                Padding = new Thickness(20),
                HorizontalContentAlignment = HorizontalAlignment.Left,
            };
            host.Window.Content = group;
            host.Window.Show();
            Flush(host.Window);
            group.ApplyTemplate(); // Already applied by layout; validate the live parts below.

            var chrome = Assert.IsType<Border>(group.Template.FindName("Chrome", group));
            var headerRegion = Assert.IsType<Border>(group.Template.FindName("HeaderRegion", group));
            var headerPresenter = Assert.IsType<ContentPresenter>(
                group.Template.FindName("HeaderPresenter", group));
            var contentPresenter = Assert.IsType<ContentPresenter>(
                group.Template.FindName("ContentPresenter", group));
            Assert.Same(header, headerPresenter.Content);
            Assert.Same(content, contentPresenter.Content);
            Assert.Equal(HorizontalAlignment.Left, contentPresenter.HorizontalAlignment);
            Assert.Equal(new Thickness(20), Assert.IsType<Border>(contentPresenter.Parent).Padding);
            Assert.Equal(new Thickness(0, 0, 0, 1), headerRegion.BorderThickness);
            AssertThemeBrush(host.Window, "SurfaceBrush", chrome.Background);
            AssertThemeBrush(host.Window, "BorderBrush", chrome.BorderBrush);

            themes.Apply(ThemePreference.Dark);
            Flush(host.Window);
            group.ApplyTemplate();
            chrome = Assert.IsType<Border>(group.Template.FindName("Chrome", group));
            headerRegion = Assert.IsType<Border>(group.Template.FindName("HeaderRegion", group));
            AssertThemeBrush(host.Window, "SurfaceBrush", chrome.Background);
            AssertThemeBrush(host.Window, "BorderBrush", chrome.BorderBrush);
            AssertThemeBrush(host.Window, "PrimaryTextBrush", group.Foreground);
            Assert.True(content.IsEnabled);

            group.Header = null;
            Flush(host.Window);
            Assert.Equal(Visibility.Collapsed, headerRegion.Visibility);
            group.IsEnabled = false;
            Flush(host.Window);
            Assert.Equal(1.0, chrome.Opacity, 2);
            Assert.Equal(0.45, headerRegion.Opacity, 2);
            AssertThemeBrush(host.Window, "SurfaceMutedBrush", chrome.Background);
            Assert.False(content.IsEnabled);
        });
    }

    private sealed class WindowScope : IDisposable
    {
        public Window Window { get; } = new()
        {
            Width = 620, Height = 340, ShowInTaskbar = false,
        };

        public WindowScope() => Window.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative),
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "WPF native control style test timed out.");
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
