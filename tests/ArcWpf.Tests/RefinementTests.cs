using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class RefinementTests
{
    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Form_input_and_compact_settings_keep_native_contracts(ThemePreference preference)
    {
        RunSta(() =>
        {
            var window = new Window { Width = 540, Height = 540, ShowInTaskbar = false };
            window.Resources.MergedDictionaries.Add(new ResourceDictionary
            { Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative) });
            using var theme = new ThemeManager(window.Resources);
            theme.Apply(preference);
            var input = new TextBox { AcceptsReturn = true, VerticalScrollBarVisibility = ScrollBarVisibility.Visible };
            InputAssist.SetPlaceholder(input, "Type a value");
            var field = new FormField { Label = "Name", Description = "A helpful description", IsRequired = true, Content = input };
            var number = new ArcNumberBox { Value = 1.2345m, DecimalPlaces = 2 };
            var settings = new ArcSettingsCard { Header = "Long setting title", Content = new CheckBox { Content = "Enabled" }, Width = 280 };
            var navigation = new ArcNavigationView { IsPaneOpen = false };
            navigation.Items.Add(new ArcNavigationItem { Content = "Files" });
            var progress = new ProgressBar { IsIndeterminate = true };
            window.Content = new StackPanel { Children = { field, number, settings, navigation, progress } };
            try
            {
                window.Show();
                Flush(window);
                Assert.Equal("A helpful description", AutomationProperties.GetHelpText(input));
                Assert.Equal(Visibility.Visible, Part<TextBlock>(field, "RequiredMark").Visibility);
                Assert.Equal(Visibility.Visible, Part<TextBlock>(input, "Placeholder").Visibility);
                Assert.Equal(ScrollBarVisibility.Visible, Part<ScrollViewer>(input, "PART_ContentHost").VerticalScrollBarVisibility);
                input.IsReadOnly = true;
                Flush(window);
                Assert.Equal(((SolidColorBrush)window.FindResource("SurfaceMutedBrush")).Color,
                    ((SolidColorBrush)input.Background).Color);
                var editor = Part<TextBox>(number, "PART_Editor");
                Assert.Equal(1.2345m, decimal.Parse(editor.Text));
                editor.Text = "invalid";
                Assert.False(number.Commit());
                Flush(window);
                Assert.Equal(Visibility.Visible, Part<TextBlock>(number, "InvalidMessage").Visibility);
                Assert.Equal(1.2345m, number.Value);
                Assert.True(settings.IsCompact);
                Assert.Equal(1, Grid.GetRow(Part<ContentPresenter>(settings, "Editor")));
                settings.Width = 450;
                Flush(window);
                Assert.False(settings.IsCompact);
                Assert.Equal(0, Grid.GetRow(Part<ContentPresenter>(settings, "Editor")));
                var item = Assert.IsType<ArcNavigationItem>(navigation.ItemContainerGenerator.ContainerFromIndex(0));
                Assert.Equal("F", item.CompactLabel);
                Assert.Equal(Visibility.Visible, Part<TextBlock>(item, "CompactLabel").Visibility);
                Assert.Equal(SystemParameters.ClientAreaAnimation, MotionPreference.GetIsAllowed(progress));
                progress.Visibility = Visibility.Collapsed;
                Flush(window);
                Assert.False(MotionPreference.GetIsAllowed(progress));
            }
            finally { window.Close(); }
        });
    }

    private static T Part<T>(Control control, string name) where T : class
    {
        control.ApplyTemplate();
        return Assert.IsType<T>(control.Template.FindName(name, control));
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Refinement test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
