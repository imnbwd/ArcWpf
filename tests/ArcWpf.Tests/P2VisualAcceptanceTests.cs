using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

/// <summary>Live control-template checks for P2's keyboard focus and validation states.</summary>
public sealed class P2VisualAcceptanceTests
{
    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Tree_focus_ring_tracks_focus_cue_not_ordinary_mouse_or_programmatic_focus(ThemePreference mode)
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);

            var item = new TreeViewItem { Header = "Documents" };
            var tree = new TreeView { Height = 120 };
            tree.Items.Add(item);
            var outside = new Button { Content = "Outside" };
            window.Content = new StackPanel { Children = { tree, outside } };
            try
            {
                window.Show();
                Flush(window);
                item.IsSelected = true;
                Assert.True(item.Focus());
                Flush(window);
                Assert.True(item.IsKeyboardFocused);
                Assert.True(item.IsSelected);

                item.ApplyTemplate();
                var border = Assert.IsType<Border>(item.Template.FindName("HeaderBd", item));

                // KeyboardFocus by itself must not draw the keyboard-only cue.
                FocusCue.SetVisible(item, false);
                Flush(window);
                Assert.Equal(Colors.Transparent, ColorOf(border.BorderBrush));
                AssertColor(window, "SelectedBrush", border.Background);

                // The same focused item gets a separate ring when keyboard modality is active.
                FocusCue.SetVisible(item, true);
                Flush(window);
                AssertColor(window, "FocusBorderBrush", border.BorderBrush);
                AssertColor(window, "SelectedBrush", border.Background);

                // Existing DynamicResource consumers repaint while the window is open.
                themes.Apply(mode == ThemePreference.Dark
                    ? ThemePreference.Light : ThemePreference.Dark);
                Flush(window);
                AssertColor(window, "FocusBorderBrush", border.BorderBrush);
                AssertColor(window, "SelectedBrush", border.Background);

                FocusCue.SetVisible(item, false);
                Flush(window);
                Assert.Equal(Colors.Transparent, ColorOf(border.BorderBrush));
                Assert.True(outside.Focus());
                Flush(window);
                Assert.True(item.IsSelected);
                AssertColor(window, "InactiveSelectedBrush", border.Background);
            }
            finally { window.Close(); }
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Invalid_input_border_overrides_idle_and_remains_correct_across_theme_switch(ThemePreference mode)
    {
        RunSta(() =>
        {
            var window = CreateHost();
            using var themes = new ThemeManager(window.Resources);
            themes.Apply(mode);

            var text = new TextBox();
            var password = new PasswordBox();
            var combo = new ComboBox();
            combo.Items.Add("First");
            var outside = new Button { Content = "Outside" };
            window.Content = new StackPanel { Children = { text, password, combo, outside } };
            try
            {
                window.Show();
                Assert.True(outside.Focus());
                Flush(window);
                text.ApplyTemplate();
                password.ApplyTemplate();
                var textBorder = Assert.IsType<Border>(text.Template.FindName("Bd", text));
                var passwordBorder = Assert.IsType<Border>(password.Template.FindName("Bd", password));
                AssertColor(window, "InputBorderBrush", textBorder.BorderBrush);
                AssertColor(window, "InputBorderBrush", passwordBorder.BorderBrush);
                AssertColor(window, "InputBorderBrush", combo.BorderBrush);

                InputAssist.SetIsInvalid(text, true);
                InputAssist.SetIsInvalid(password, true);
                InputAssist.SetIsInvalid(combo, true);
                Flush(window);
                AssertColor(window, "DangerTextBrush", textBorder.BorderBrush);
                AssertColor(window, "DangerTextBrush", passwordBorder.BorderBrush);
                AssertColor(window, "DangerTextBrush", combo.BorderBrush);

                themes.Apply(mode == ThemePreference.Dark
                    ? ThemePreference.Light : ThemePreference.Dark);
                Flush(window);
                AssertColor(window, "DangerTextBrush", textBorder.BorderBrush);
                AssertColor(window, "DangerTextBrush", passwordBorder.BorderBrush);
                AssertColor(window, "DangerTextBrush", combo.BorderBrush);

                InputAssist.SetIsInvalid(text, false);
                InputAssist.SetIsInvalid(password, false);
                InputAssist.SetIsInvalid(combo, false);
                Flush(window);
                AssertColor(window, "InputBorderBrush", textBorder.BorderBrush);
                AssertColor(window, "InputBorderBrush", passwordBorder.BorderBrush);
                AssertColor(window, "InputBorderBrush", combo.BorderBrush);
            }
            finally { window.Close(); }
        });
    }

    private static void AssertColor(FrameworkElement owner, string key, Brush actual) =>
        Assert.Equal(ColorOf((Brush)owner.FindResource(key)), ColorOf(actual));

    private static Color ColorOf(Brush brush) => Assert.IsType<SolidColorBrush>(brush).Color;

    private static ArcWindow CreateHost()
    {
        var window = new ArcWindow { Width = 520, Height = 360 };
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "WPF P2 acceptance test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
