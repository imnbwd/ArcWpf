using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class TextSelectionTests
{
    [Fact]
    public void Text_password_and_editable_combo_selection_is_readable_across_theme_changes()
    {
        RunSta(() =>
        {
            var host = new ArcWindow { Width = 580, Height = 300 };
            host.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
            });
            host.Style = (Style)host.FindResource("ArcWindowStyle");

            using var theme = new ThemeManager(host.Resources);
            var text = new TextBox { Text = "Select this sample text" };
            var password = new PasswordBox();
            password.Password = "sample";
            var combo = new ComboBox { IsEditable = true, Text = "Editable sample" };
            combo.Items.Add(new ComboBoxItem { Content = "Editable sample" });
            host.Content = new StackPanel
            {
                Children = { text, password, combo }
            };
            try
            {
                host.Show();
                host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                combo.ApplyTemplate(); // May already be applied when the host window is shown.
                var editable = Assert.IsType<TextBox>(
                    combo.Template.FindName("PART_EditableTextBox", combo));

                foreach (var (mode, selection, foreground, background) in new[]
                {
                    (ThemePreference.Light, Color.FromRgb(0x2F, 0x5F, 0xBF),
                        Color.FromRgb(0x1B, 0x24, 0x30), Colors.White),
                    (ThemePreference.Dark, Color.FromRgb(0x5E, 0x9B, 0xEF),
                        Color.FromRgb(0xF3, 0xF3, 0xF3), Color.FromRgb(0x19, 0x19, 0x19))
                })
                {
                    theme.Apply(mode);

                    foreach (var field in new[] { text, editable })
                    {
                        Assert.Equal(selection, Assert.IsType<SolidColorBrush>(field.SelectionBrush).Color);
                        Assert.Equal(foreground, Assert.IsType<SolidColorBrush>(field.SelectionTextBrush).Color);
                        Assert.Equal(0.60d, field.SelectionOpacity, 3);
                        var tintedBackground = Blend(background, selection, field.SelectionOpacity);
                        Assert.True(Contrast(foreground, tintedBackground) >= 4.5,
                            "Selected text must remain readable in both palettes.");
                        Assert.True(Contrast(background, tintedBackground) >= 2.5,
                            "Selected text background must be easy to distinguish from the editor.");
                    }

                    Assert.Equal(selection, Assert.IsType<SolidColorBrush>(password.SelectionBrush).Color);
                    Assert.Equal(0.60d, password.SelectionOpacity, 3);
                }

                text.Select(0, 6);
                Assert.Equal("Select", text.SelectedText);
                Assert.Equal(Color.FromRgb(0x5E, 0x9B, 0xEF),
                    Assert.IsType<SolidColorBrush>(text.SelectionBrush).Color);
            }
            finally { host.Close(); }
        });
    }

    private static Color Blend(Color background, Color selection, double opacity)
    {
        byte Part(byte from, byte to) => (byte)Math.Round(from * (1 - opacity) + to * opacity);
        return Color.FromRgb(Part(background.R, selection.R), Part(background.G, selection.G),
            Part(background.B, selection.B));
    }

    private static double Contrast(Color a, Color b)
    {
        static double Brightness(Color c)
        {
            static double Convert(byte component)
            {
                var v = component / 255d;
                return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Convert(c.R) + 0.7152 * Convert(c.G) + 0.0722 * Convert(c.B);
        }

        var left = Brightness(a);
        var right = Brightness(b);
        return (Math.Max(left, right) + 0.05) / (Math.Min(left, right) + 0.05);
    }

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
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "WPF text selection test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
