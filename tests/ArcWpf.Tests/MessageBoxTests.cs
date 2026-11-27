using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class MessageBoxTests
{
    [Fact]
    public void Information_dialog_is_owner_centered_and_returns_ok()
    {
        RunSta(() =>
        {
            var owner = CreateOwner();
            owner.Show();
            try
            {
                var result = ShowAndInspect(owner,
                    new ArcMessageBoxOptions { Message = "Saved!", Title = "Information" },
                    dialog =>
                    {
                        Assert.Same(owner, dialog.Owner);
                        Assert.Equal(WindowStartupLocation.CenterOwner, dialog.WindowStartupLocation);
                        Assert.False(dialog.ShowInTaskbar);
                        var ok = FindButton(dialog, "OK");
                        Assert.True(ok.IsDefault);
                        Click(ok);
                    });
                Assert.Equal(ArcMessageBoxResult.Ok, result);
            }
            finally { owner.Close(); }
        });
    }

    [Theory]
    [InlineData(ArcMessageBoxButtons.OkCancel, ArcMessageBoxResult.Cancel)]
    [InlineData(ArcMessageBoxButtons.YesNo, ArcMessageBoxResult.No)]
    [InlineData(ArcMessageBoxButtons.YesNoCancel, ArcMessageBoxResult.Cancel)]
    [InlineData(ArcMessageBoxButtons.RetryCancel, ArcMessageBoxResult.Cancel)]
    [InlineData(ArcMessageBoxButtons.Ok, ArcMessageBoxResult.None)]
    public void Closing_dialog_returns_safe_choice(ArcMessageBoxButtons buttons, ArcMessageBoxResult expected)
    {
        RunSta(() =>
        {
            var owner = CreateOwner();
            owner.Show();
            try
            {
                var actual = ShowAndInspect(owner,
                    new ArcMessageBoxOptions { Message = "Close test", Buttons = buttons },
                    dialog => dialog.Close());
                Assert.Equal(expected, actual);
            }
            finally { owner.Close(); }
        });
    }

    [Fact]
    public void Destructive_confirmation_defaults_to_no_and_yes_is_explicit()
    {
        RunSta(() =>
        {
            var owner = CreateOwner();
            owner.Show();
            try
            {
                var result = ShowAndInspect(owner, new ArcMessageBoxOptions
                {
                    Message = "Delete all items?",
                    Title = "Delete?",
                    Icon = ArcMessageBoxIcon.Warning,
                    Buttons = ArcMessageBoxButtons.YesNo,
                    Destructive = true
                }, dialog =>
                {
                    Assert.True(FindButton(dialog, "No").IsDefault);
                    Assert.False(FindButton(dialog, "Yes").IsDefault);
                    Click(FindButton(dialog, "Yes"));
                });
                Assert.Equal(ArcMessageBoxResult.Yes, result);
            }
            finally { owner.Close(); }
        });
    }

    [Fact]
    public void Long_error_details_expand_and_dark_palette_is_applied()
    {
        RunSta(() =>
        {
            var owner = CreateOwner();
            using var theme = new ThemeManager(owner.Resources);
            theme.Apply(ThemePreference.Dark);
            owner.Show();
            try
            {
                var result = ShowAndInspect(owner, new ArcMessageBoxOptions
                {
                    Message = string.Concat(Enumerable.Repeat("An example failure occurred. ", 80)),
                    Title = "Operation failed",
                    Icon = ArcMessageBoxIcon.Error,
                    Buttons = ArcMessageBoxButtons.RetryCancel,
                    Details = "An example technical explanation.",
                    ShowDetailsText = "More information",
                    HideDetailsText = "Less information"
                }, dialog =>
                {
                    Assert.Equal(Color.FromRgb(0x29, 0x29, 0x29),
                        Assert.IsType<SolidColorBrush>(dialog.Background).Color);
                    var messageInput = Assert.IsType<TextBox>(dialog.FindName("MessageText"));
                    Assert.Equal(Color.FromRgb(0x5E, 0x9B, 0xEF),
                        Assert.IsType<SolidColorBrush>(messageInput.SelectionBrush).Color);
                    Assert.Equal(0.60d, messageInput.SelectionOpacity, 3);
                    Assert.Equal(Color.FromRgb(0xF3, 0xF3, 0xF3),
                        Assert.IsType<SolidColorBrush>(messageInput.SelectionTextBrush).Color);
                    var disclosure = FindButton(dialog, "More information");
                    Assert.Equal(Visibility.Collapsed,
                        Assert.IsType<Border>(dialog.FindName("DetailsHost")).Visibility);
                    Click(disclosure);
                    Assert.Equal(Visibility.Visible,
                        Assert.IsType<Border>(dialog.FindName("DetailsHost")).Visibility);
                    Assert.Equal("Less information", disclosure.Content);
                    var detailsInput = Assert.IsType<TextBox>(dialog.FindName("DetailsText"));
                    Assert.Equal(Color.FromRgb(0x5E, 0x9B, 0xEF),
                        Assert.IsType<SolidColorBrush>(detailsInput.SelectionBrush).Color);
                    Assert.Equal(0.60d, detailsInput.SelectionOpacity, 3);
                    Assert.Equal(Color.FromRgb(0xF3, 0xF3, 0xF3),
                        Assert.IsType<SolidColorBrush>(detailsInput.SelectionTextBrush).Color);
                    Assert.True(FindButton(dialog, "Cancel").IsDefault);
                    Click(FindButton(dialog, "Retry"));
                });
                Assert.Equal(ArcMessageBoxResult.Retry, result);
            }
            finally { owner.Close(); }
        });
    }

    [Fact]
    public void Window_only_theme_supports_message_dialogs_without_full_control_styles()
    {
        RunSta(() =>
        {
            var owner = new ArcWindow { Width = 540, Height = 320 };
            owner.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/WindowOnly.xaml", UriKind.Relative)
            });
            owner.Style = (Style)owner.FindResource("ArcWindowStyle");
            owner.Show();
            try
            {
                var result = ShowAndInspect(owner, new ArcMessageBoxOptions
                {
                    Message = "Use a lightweight window theme.",
                    Icon = ArcMessageBoxIcon.Question,
                    Buttons = ArcMessageBoxButtons.YesNo
                }, dialog =>
                {
                    Assert.True(FindButton(dialog, "No").IsDefault);
                    Assert.NotNull(dialog.FindName("IconGlyph"));
                    Click(FindButton(dialog, "No"));
                });
                Assert.Equal(ArcMessageBoxResult.No, result);
            }
            finally { owner.Close(); }
        });
    }

    [Fact]
    public void Invalid_default_result_is_rejected_before_showing_a_dialog()
    {
        RunSta(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ArcMessageBox.Show(new ArcMessageBoxOptions
                {
                    Message = "Confirm?",
                    Buttons = ArcMessageBoxButtons.YesNo,
                    DefaultResult = ArcMessageBoxResult.Retry
                }));
        });
    }

    private static ArcMessageBoxResult ShowAndInspect(Window owner, ArcMessageBoxOptions options, Action<Window> inspect)
    {
        Exception? callbackError = null;
        owner.Dispatcher.BeginInvoke(new Action(() =>
        {
            var dialog = owner.OwnedWindows.Cast<Window>().Single(w => w.IsVisible);
            try { inspect(dialog); }
            catch (Exception error)
            {
                callbackError = error;
                dialog.Close();
            }
        }), DispatcherPriority.ApplicationIdle);

        var result = ArcMessageBox.Show(options, owner);
        if (callbackError != null) ExceptionDispatchInfo.Capture(callbackError).Throw();
        return result;
    }

    private static Button FindButton(Window window, string text)
    {
        var button = FindVisual<Button>(window, x => Equals(x.Content, text));
        return Assert.IsType<Button>(button);
    }

    private static T? FindVisual<T>(DependencyObject parent, Func<T, bool> predicate) where T : DependencyObject
    {
        if (parent is T match && predicate(match)) return match;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var result = FindVisual(VisualTreeHelper.GetChild(parent, i), predicate);
            if (result is not null) return result;
        }
        return null;
    }

    private static void Click(Button button) =>
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));

    private static ArcWindow CreateOwner()
    {
        var owner = new ArcWindow
        {
            Title = "MessageBox test owner",
            Width = 600,
            Height = 400
        };
        owner.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
        });
        owner.Style = (Style)owner.FindResource("ArcWindowStyle");
        return owner;
    }

    private static void RunSta(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception error) { exception = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "MessageBox test timed out.");
        if (exception is not null) ExceptionDispatchInfo.Capture(exception).Throw();
    }
}
