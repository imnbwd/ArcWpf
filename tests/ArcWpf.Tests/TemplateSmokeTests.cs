using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using ArcWpf.Controls;
using Xunit;

namespace ArcWpf.Tests;

/// <summary>
/// Resolves deferred StaticResource lookups at runtime; source/XML tests cannot catch
/// resource scope failures in an instantiated ControlTemplate.
/// </summary>
public sealed class TemplateSmokeTests
{
    [Fact]
    public void Styled_window_template_resolves_title_bar_and_icons()
    {
        RunSta(() =>
        {
            var window = new ArcWindow { Title = "Template smoke test" };
            window.Resources.MergedDictionaries.Add(CreateTheme());
            window.Style = (Style)window.FindResource("ArcWindowStyle");
            try
            {
                Assert.True(window.ApplyTemplate());
                Assert.IsType<Grid>(window.Template.FindName("TitleBar", window));
                Assert.IsType<Button>(window.Template.FindName("CloseButton", window));
            }
            finally
            {
                window.Close();
            }
        });
    }

    [Fact]
    public void Control_templates_resolve_shared_style_resources()
    {
        RunSta(() =>
        {
            // Construct a WPF Window before accessing application pack URIs: this
            // initializes WPF's pack URI handling in an isolated xUnit STA thread.
            var host = new ArcWindow();
            var resources = CreateTheme();
            host.Resources.MergedDictionaries.Add(resources);
            var controlTypes = new[]
            {
                typeof(TextBox), typeof(PasswordBox), typeof(ComboBox),
                typeof(TreeViewItem), typeof(Button),
                typeof(CheckBox), typeof(RadioButton),
                typeof(System.Windows.Controls.Primitives.ToggleButton), typeof(DatePicker),
                typeof(Calendar), typeof(ListView), typeof(ListViewItem), typeof(GridViewColumnHeader),
                typeof(RichTextBox), typeof(Menu), typeof(ToolBar), typeof(ToolBarTray),
                typeof(System.Windows.Controls.Primitives.StatusBar), typeof(System.Windows.Controls.Primitives.StatusBarItem),
            };
            foreach (var type in controlTypes)
            {
                // Force dictionaries to load and styles to seal as real WPF styles.
                var style = resources[type] as Style;
                Assert.NotNull(style);
                style.Seal();
            }

            foreach (var key in new[] { "TreeExpander", "ContextMenuIconStyle", "ContextMenuItemStyle", "FieldLabelStyle",
                                        "CaptionButton", "ThemedProgressBar", "ArcIconToggleButtonStyle", "ArcSwitchStyle" })
                Assert.NotNull(resources[key]);
            host.Close();
        });
    }

    private static ResourceDictionary CreateTheme() => new()
    {
        Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
    };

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
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "WPF smoke test timed out.");
        if (failure is not null)
            ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
