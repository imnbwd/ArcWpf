using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArcWpf.Controls;
using Xunit;

namespace ArcWpf.Tests;

public sealed class LoadingControlTests
{
    [Fact]
    public void Indicator_has_a_templated_size_message_and_idle_state()
    {
        RunSta(() =>
        {
            var host = CreateHost();
            var indicator = new ArcLoadingIndicator { IndicatorSize = 16, Message = "Syncing" };
            host.Content = indicator;
            try
            {
                host.Show();
                Assert.NotNull(indicator.Template);
                indicator.ApplyTemplate();
                Assert.NotNull(indicator.Template.FindName("Spinner", indicator));
                Assert.Equal(16, indicator.IndicatorSize);
                var label = Assert.IsType<TextBlock>(indicator.Template.FindName("MessageText", indicator));
                Assert.Equal("Syncing", label.Text);

                indicator.IsActive = false;
                var root = Assert.IsType<StackPanel>(indicator.Template.FindName("PART_IndicatorRoot", indicator));
                Assert.Equal(Visibility.Collapsed, root.Visibility);

                indicator.IsActive = true;
                Assert.Equal(Visibility.Visible, root.Visibility);
                indicator.Message = "";
                Assert.Equal(Visibility.Collapsed, label.Visibility);
                indicator.IsAnimated = false;
                Assert.False(indicator.IsAnimationAllowed);
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Overlay_shows_immediately_and_blocks_both_pointer_and_keyboard_content()
    {
        RunSta(() =>
        {
            var host = CreateHost();
            var overlay = new ArcLoadingOverlay
            {
                Content = new Button { Content = "Save" },
                LoadingMessage = "Fetching...",
                LoadingDelay = TimeSpan.Zero
            };
            host.Content = overlay;
            try
            {
                host.Show();
                Assert.NotNull(overlay.Template);
                overlay.ApplyTemplate();
                var layer = Assert.IsType<Border>(overlay.Template.FindName("PART_LoadingLayer", overlay));
                var presenter = Assert.IsType<ContentPresenter>(
                    overlay.Template.FindName("PART_ContentPresenter", overlay));

                Assert.False(overlay.IsShowing);
                overlay.IsLoading = true;
                Assert.True(overlay.IsShowing);
                Assert.Equal(Visibility.Visible, layer.Visibility);
                Assert.True(layer.IsHitTestVisible);
                Assert.False(presenter.IsEnabled);

                overlay.BlocksInput = false;
                Assert.False(layer.IsHitTestVisible);
                Assert.True(presenter.IsEnabled);

                overlay.IsLoading = false;
                Assert.False(overlay.IsShowing);
                Assert.Equal(Visibility.Collapsed, layer.Visibility);
                Assert.True(presenter.IsEnabled);
            }
            finally { host.Close(); }
        });
    }

    [Fact]
    public void Overlay_cancels_short_operations_without_showing_or_leaking_a_timer()
    {
        RunSta(() =>
        {
            var host = CreateHost();
            var overlay = new ArcLoadingOverlay { LoadingDelay = TimeSpan.FromSeconds(5) };
            host.Content = overlay;
            try
            {
                host.Show();
                overlay.IsLoading = true;
                Assert.False(overlay.IsShowing);
                overlay.IsLoading = false;
                Assert.False(overlay.IsShowing);
                overlay.IsLoading = true;
                overlay.LoadingDelay = TimeSpan.Zero;
                Assert.True(overlay.IsShowing);
            }
            finally { host.Close(); }
            Assert.False(overlay.IsShowing);
        });
    }

    [Fact]
    public void Loading_resources_and_public_properties_validate_inputs()
    {
        RunSta(() =>
        {
            var host = CreateHost();
            try
            {
                Assert.NotNull(host.FindResource(typeof(ArcLoadingIndicator)));
                Assert.NotNull(host.FindResource(typeof(ArcLoadingOverlay)));
                Assert.NotNull(host.FindResource("LoadingBackdropBrush"));
                var indicator = new ArcLoadingIndicator();
                Assert.Throws<ArgumentException>(() => indicator.IndicatorSize = -2);
                var overlay = new ArcLoadingOverlay();
                Assert.Throws<ArgumentException>(() => overlay.LoadingDelay = TimeSpan.FromSeconds(-1));
            }
            finally { host.Close(); }
        });
    }

    private static Window CreateHost()
    {
        var host = new Window { Width = 320, Height = 200, ShowInTaskbar = false };
        host.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
        });
        return host;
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "WPF loading test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
