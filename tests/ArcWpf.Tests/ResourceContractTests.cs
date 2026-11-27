using System.IO;
using System.Xml.Linq;
using Xunit;

namespace ArcWpf.Tests;

public sealed class ResourceContractTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static XDocument Load(string file) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, file));

    [Theory]
    [InlineData("Colors.Light.xaml")]
    [InlineData("Colors.Dark.xaml")]
    public void All_required_semantic_brushes_are_defined(string file)
    {
        var keys = Load(file).Descendants()
            .Where(e => e.Name.LocalName == "SolidColorBrush")
            .Select(e => (string?)e.Attribute(Xaml + "Key"))
            .ToHashSet();

        foreach (var key in new[]
        {
            "WindowBackgroundBrush", "PrimaryTextBrush", "MutedTextBrush", "DisabledTextBrush",
            "SurfaceBrush", "BorderBrush", "InputBorderBrush",
            "InputHoverBorderBrush", "FocusBorderBrush", "AccentBrush",
            "HoverBrush", "SelectedBrush", "InactiveSelectedBrush",
            "ScrollThumbBrush", "OnAccentBrush"
        })
            Assert.Contains(key, keys);
    }

    [Theory]
    [InlineData("Colors.Light.xaml")]
    [InlineData("Colors.Dark.xaml")]
    public void Inactive_selection_is_distinct_from_hover_and_active_selection(string file)
    {
        var brushes = Load(file).Descendants()
            .Where(e => e.Name.LocalName == "SolidColorBrush")
            .ToDictionary(e => (string)e.Attribute(Xaml + "Key")!,
                e => (string)e.Attribute("Color")!);

        Assert.NotEqual(brushes["HoverBrush"], brushes["InactiveSelectedBrush"]);
        Assert.NotEqual(brushes["SelectedBrush"], brushes["InactiveSelectedBrush"]);
    }

    [Fact]
    public void Window_template_does_not_reference_legacy_branding()
    {
        var window = Load("Window.xaml");
        var serialized = window.ToString();
        Assert.DoesNotContain("LegacyApp", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TitleBarIcon", serialized);
        Assert.Contains("ArcWindow", serialized);
    }

    [Fact]
    public void Window_style_and_public_type_use_the_ArcWindow_contract()
    {
        var styles = Load("Window.xaml").Descendants()
            .Where(element => element.Name.LocalName == "Style")
            .ToArray();
        var windowStyle = Assert.Single(styles,
            element => (string?)element.Attribute(Xaml + "Key") == "ArcWindowStyle");
        Assert.Equal("ui:ArcWindow", (string?)windowStyle.Attribute("TargetType"));
        Assert.DoesNotContain(styles,
            element => (string?)element.Attribute(Xaml + "Key") == "StyledWindowStyle");

        Assert.Equal("ArcWindow", typeof(ArcWpf.Controls.ArcWindow).Name);
        Assert.Null(typeof(ArcWpf.Controls.ArcWindow).Assembly.GetType("ArcWpf.Controls.StyledWindow"));
    }

    [Fact]
    public void Theme_entry_point_imports_all_styles_after_palette_and_tokens()
    {
        var paths = Load("Theme.xaml").Descendants()
            .Where(e => e.Name.LocalName == "ResourceDictionary" && e.Attribute("Source") is not null)
            .Select(e => (string)e.Attribute("Source")!)
            .ToArray();

        Assert.EndsWith("Colors.Light.xaml", paths[0]);
        Assert.EndsWith("Tokens.xaml", paths[1]);
        Assert.Contains(paths, p => p.EndsWith("/Styles/Window.xaml", StringComparison.Ordinal));
        Assert.Contains(paths, p => p.EndsWith("/Styles/Inputs.xaml", StringComparison.Ordinal));
        Assert.Contains(paths, p => p.EndsWith("/Styles/Menus.xaml", StringComparison.Ordinal));
    }

    [Fact]
    public void Combo_item_highlight_does_not_request_keyboard_outline()
    {
        var style = Assert.Single(Load("Inputs.xaml").Descendants(),
            e => e.Name.LocalName == "Style" && (string?)e.Attribute("TargetType") == "ComboBoxItem");
        var template = Assert.Single(style.Descendants(), e => e.Name.LocalName == "ControlTemplate");
        var ringSetters = template.Descendants().Where(e => e.Name.LocalName == "Setter" &&
            (string?)e.Attribute("TargetName") == "HighlightRing" &&
            (string?)e.Attribute("Value") == "Visible").ToArray();
        var setter = Assert.Single(ringSetters);
        Assert.Equal("controls:FocusCue.Visible", (string?)setter.Parent!.Attribute("Property"));
        var row = Assert.Single(template.Descendants(), e => (string?)e.Attribute(Xaml + "Name") == "Bd");
        Assert.Null(row.Attribute("Padding"));
        var content = Assert.Single(template.Descendants(), e => (string?)e.Attribute(Xaml + "Name") == "ItemContent");
        Assert.Equal("{TemplateBinding Padding}", (string?)content.Attribute("Margin"));
    }

    [Fact]
    public void Text_inputs_preserve_theme_aware_selection_and_validation()
    {
        var content = Load("Inputs.xaml").ToString();
        Assert.Contains("SelectionTextBrush", content);
        Assert.Contains("InputAssist.IsInvalid", content);
        Assert.Contains("ThemedListBox", content);
    }
}