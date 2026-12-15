using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class InputPaddingTests
{
    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Native_input_padding_is_applied_once_and_placeholder_matches_text_origin(ThemePreference mode)
    {
        RunSta(() =>
        {
            var host = new ArcWindow { Width = 500, Height = 400 };
            host.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
            });
            host.Style = (Style)host.FindResource("ArcWindowStyle");
            using var themes = new ThemeManager(host.Resources);
            themes.Apply(mode);

            var text = new TextBox { Name = "SingleLine", Height = 40, FontSize = 15, Padding = new Thickness(10, 0, 10, 0) };
            var multiline = new TextBox { Name = "MultiLine", Height = 90, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
            var password = new PasswordBox { Name = "Password", Height = 40, Padding = new Thickness(10, 0, 10, 0) };
            var richText = new RichTextBox { Name = "RichText", Height = 90, Padding = new Thickness(10, 5, 12, 7) };
            foreach (var field in new Control[] { text, multiline, password })
                InputAssist.SetPlaceholder(field, "Enter a value");

            host.Content = new StackPanel { Children = { text, multiline, password, richText } };
            try
            {
                host.Show();
                Flush(host);
                Assert.True(InputAssist.GetTrackPassword(password));
                Assert.True(InputAssist.GetIsEmpty(password));
                foreach (var field in new Control[] { text, multiline, password })
                {
                    AssertPlaceholderAlignment(field);
                    // A caller changing Padding must not reintroduce double inset.
                    field.Padding = new Thickness(18, 4, 7, 6);
                    Flush(host);
                    AssertPlaceholderAlignment(field);
                }

                AssertNativePadding(richText);
                richText.Padding = new Thickness(12, 7, 9, 5);
                Flush(host);
                AssertNativePadding(richText);

                text.Text = "Value";
                multiline.Text = "First line";
                password.Password = "secret";
                Flush(host);
                Assert.False(InputAssist.GetIsEmpty(password));
                foreach (var field in new Control[] { text, multiline, password })
                    Assert.True(GetPlaceholder(field).Visibility == Visibility.Collapsed,
                        $"{field.Name}: non-empty input must hide the placeholder.");

                text.Clear();
                multiline.Clear();
                password.Clear();
                Flush(host);
                Assert.True(InputAssist.GetIsEmpty(password));
                foreach (var field in new Control[] { text, multiline, password })
                    AssertPlaceholderAlignment(field);
            }
            finally { host.Close(); }
        });
    }

    private static ScrollViewer AssertNativePadding(Control field)
    {
        var contentHost = Assert.IsType<ScrollViewer>(field.Template.FindName("PART_ContentHost", field));
        Assert.Equal(new Thickness(0), contentHost.Margin);
        Assert.Equal(field.Padding, contentHost.Padding);
        return contentHost;
    }

    private static TextBlock GetPlaceholder(Control field) =>
        Assert.IsType<TextBlock>(field.Template.FindName("Placeholder", field));

    private static void AssertPlaceholderAlignment(Control field)
    {
        var contentHost = AssertNativePadding(field);
        var placeholder = GetPlaceholder(field);
        Assert.True(placeholder.Visibility == Visibility.Visible,
            $"{field.Name}: empty input must show the placeholder (actual: {placeholder.Visibility}).");
        Assert.Equal(field.Padding, placeholder.Margin);
        Assert.False(placeholder.IsHitTestVisible);

        // Compare actual layout, not just the template attributes. WPF's TextBoxView
        // already includes its native caret inset in its arranged position.
        var editor = Assert.IsAssignableFrom<FrameworkElement>(contentHost.Content);
        var textX = editor.TranslatePoint(new Point(0, 0), field).X;
        var placeholderX = placeholder.TranslatePoint(new Point(placeholder.Padding.Left, 0), field).X;
        Assert.True(Math.Abs(textX - placeholderX) <= 1d,
            $"{field.Name}: editor X={textX:F2}, placeholder X={placeholderX:F2}.");
    }

    private static void Flush(Window host)
    {
        host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        host.UpdateLayout();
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "WPF input padding test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
