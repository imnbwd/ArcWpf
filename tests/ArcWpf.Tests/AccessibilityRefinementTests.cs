using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Controls;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class AccessibilityRefinementTests
{
    [Fact]
    public void Contrast_palette_preserves_brush_contract_and_host_precedence()
    {
        Sta(() =>
        {
            var root = new ResourceDictionary();
            var entry = Load("Theme");
            root.MergedDictionaries.Add(entry);
            var host = new ResourceDictionary { ["HostOnly"] = "unchanged" };
            root.MergedDictionaries.Add(host);
            using var manager = new ThemeManager(root);
            manager.Apply(ThemePreference.Light);
            var baseline = manager.CreatePaletteDictionary();
            manager.Apply(ThemePreference.HighContrast);
            Assert.True(manager.IsHighContrast);
            var contrast = manager.CreatePaletteDictionary();
            foreach (var key in baseline.Keys)
                Assert.IsType<SolidColorBrush>(contrast[key]);
            Assert.Equal(1d, root["EditorSelectionOpacity"]);
            Assert.Equal(1d, root["DisabledOpacity"]);
            Assert.True((bool)root["ArcHighContrast"]);
            foreach (var (fg, bg) in new[]
            {
                ("PrimaryTextBrush", "WindowBackgroundBrush"),
                ("PrimaryTextBrush", "SelectedBrush"),
                ("PrimaryTextBrush", "InactiveSelectedBrush"),
                ("MutedTextBrush", "HoverBrush"),
                ("AccentTextBrush", "WindowBackgroundBrush"),
                ("EditorSelectionTextBrush", "EditorSelectionBrush"),
                ("OnAccentBrush", "AccentBrush"),
                ("OnAccentBrush", "AccentHoverBrush"),
                ("OnAccentBrush", "AccentPressedBrush")
            })
            {
                var first = ((SolidColorBrush)contrast[fg]).Color;
                var second = ((SolidColorBrush)contrast[bg]).Color;
                Assert.True(Ratio(first, second) >= 4.49, $"{fg}/{bg} contrast");
            }
            Assert.Equal("unchanged", root["HostOnly"]);
            Assert.Same(host, root.MergedDictionaries.Last());
            manager.Apply(ThemePreference.Dark);
            Assert.False(manager.IsHighContrast);
            Assert.False((bool)root["ArcHighContrast"]);
            Assert.Equal(0.60, root["EditorSelectionOpacity"]);
            manager.Apply(ThemePreference.System);
            Assert.Equal(SystemParameters.HighContrast, manager.IsHighContrast);
        });
    }

    [Fact]
    public void Form_metadata_respects_bindings_and_restores_owned_values()
    {
        Sta(() =>
        {
            var child = new TextBox();
            var field = new FormField { Label = "_Account__ID", Description = "Unique ID", IsRequired = true, Content = child };
            Assert.Equal("Account_ID", AutomationProperties.GetName(child));
            Assert.True(AutomationProperties.GetIsRequiredForForm(child));
            Assert.Equal("Unique ID", AutomationProperties.GetHelpText(child));
            field.Error = "Invalid";
            Assert.Equal("Unique ID Invalid", AutomationProperties.GetHelpText(child));
            BindingOperations.SetBinding(child, AutomationProperties.NameProperty, new Binding { Source = "Host label" });
            BindingOperations.SetBinding(child, AutomationProperties.IsRequiredForFormProperty, new Binding { Source = true });
            field.Label = "_Changed";
            field.IsRequired = false;
            field.Content = null;
            Assert.Equal("Host label", AutomationProperties.GetName(child));
            Assert.True(AutomationProperties.GetIsRequiredForForm(child));
            Assert.True(BindingOperations.IsDataBound(child, AutomationProperties.NameProperty));
            Assert.True(BindingOperations.IsDataBound(child, AutomationProperties.IsRequiredForFormProperty));
            Assert.Equal(string.Empty, AutomationProperties.GetHelpText(child));
        });
    }

    [Fact]
    public void Composite_controls_forward_metadata_and_parse_localized_decimals()
    {
        Sta(() =>
        {
            var host = new Window { Width = 520, Height = 400, ShowInTaskbar = false };
            host.Resources.MergedDictionaries.Add(Load("Theme"));
            using var manager = new ThemeManager(host.Resources);
            manager.Apply(ThemePreference.HighContrast);
            var number = new ArcNumberBox { Culture = CultureInfo.GetCultureInfo("de-DE"), Value = 12.5m };
            var search = new ArcSearchBox { Placeholder = "Suchen" };
            var field = new FormField { Label = "_Suche", Description = "Dateien finden", IsRequired = true, Content = search };
            var info = new ArcInfoBar { Title = "Saved", Message = "Complete" };
            var loading = new ArcLoadingIndicator { Message = "Loading" };
            host.Content = new StackPanel { Children = { field, number, info, loading } };
            try
            {
                host.Show();
                host.UpdateLayout();
                host.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                var editor = Part<TextBox>(number, "PART_Editor");
                Assert.Equal("12,5", editor.Text);
                editor.Text = "13,75";
                Assert.True(number.Commit());
                Assert.Equal(13.75m, number.Value);
                number.Culture = CultureInfo.GetCultureInfo("en-US");
                Assert.Equal("13.75", editor.Text);
                var searchEditor = Part<TextBox>(search, "PART_Editor");
                Assert.Equal("Suche", AutomationProperties.GetName(searchEditor));
                Assert.Equal("Dateien finden", AutomationProperties.GetHelpText(searchEditor));
                Assert.True(AutomationProperties.GetIsRequiredForForm(searchEditor));
                Assert.Equal(AutomationControlType.Group, UIElementAutomationPeer.CreatePeerForElement(number)!.GetAutomationControlType());
                Assert.Equal(AutomationControlType.Group, UIElementAutomationPeer.CreatePeerForElement(search)!.GetAutomationControlType());
                Assert.Equal("Saved Complete", UIElementAutomationPeer.CreatePeerForElement(info)!.GetName());
                Assert.Equal("Loading", UIElementAutomationPeer.CreatePeerForElement(loading)!.GetName());
                Assert.Equal(1d, editor.SelectionOpacity);
            }
            finally { host.Close(); }
        });
    }

    private static ResourceDictionary Load(string name) => new()
    {
        Source = new Uri($"/ArcWpf;component/Themes/{name}.xaml", UriKind.Relative)
    };

    private static T Part<T>(Control owner, string name) where T : class
    {
        owner.ApplyTemplate();
        return Assert.IsType<T>(owner.Template.FindName(name, owner));
    }

    private static double Ratio(Color a, Color b)
    {
        static double L(Color c)
        {
            static double F(byte channel)
            {
                var v = channel / 255d;
                return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * F(c.R) + 0.7152 * F(c.G) + 0.0722 * F(c.B);
        }
        return (Math.Max(L(a), L(b)) + .05) / (Math.Min(L(a), L(b)) + .05);
    }

    private static void Sta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { action(); } catch (Exception ex) { error = ex; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Accessibility test timed out.");
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
