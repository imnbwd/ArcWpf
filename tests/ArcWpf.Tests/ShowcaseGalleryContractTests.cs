using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace ArcWpf.Tests;

public sealed class ShowcaseGalleryContractTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static string Gallery => Path.Combine(AppContext.BaseDirectory, "Showcase");

    [Fact]
    public void Shell_has_navigation_theme_selector_and_all_registered_category_views()
    {
        var shell = XDocument.Load(Path.Combine(Gallery, "MainWindow.xaml"));
        var names = shell.Descendants().Select(e => (string?)e.Attribute(Xaml + "Name")).ToHashSet();
        Assert.Contains("CategoryList", names);
        Assert.Contains("ThemeSelector", names);
        Assert.Contains("AccentSelector", names);
        Assert.Contains("CustomAccentText", names);
        Assert.Contains("EffectiveAccentText", names);
        Assert.Contains("PageHost", names);
        Assert.Contains("ControlSearch", names);
        Assert.Contains("ExampleCode", names);
        Assert.Contains("CopyExampleButton", names);
        Assert.Contains("EffectiveThemeText", names);
        Assert.Contains("DpiText", names);
        Assert.Contains("SectionSelector", names);
        Assert.Contains("ExampleToggle", names);
        Assert.Contains("ResetDemoButton", names);
        Assert.Contains("AppearanceScroll", names);
        Assert.Contains(shell.Descendants(), e => e.Name == Wpf + "GroupStyle");
        Assert.Contains(shell.Descendants(), e => (string?)e.Attribute("Content") == "High contrast");
        Assert.DoesNotContain(shell.Descendants(), e => e.Name == Wpf + "DataGrid" || e.Name == Wpf + "RichTextBox");
        var code = File.ReadAllText(Path.Combine(Gallery, "MainWindow.xaml.cs"));
        var registrations = Regex.Matches(code, @"\(\) => new (\w+Page)\(")
            .Select(m => m.Groups[1].Value).OrderBy(x => x).ToArray();
        var pages = Directory.GetFiles(Path.Combine(Gallery, "Pages"), "*Page.xaml")
            .Select(Path.GetFileNameWithoutExtension).OrderBy(x => x).ToArray();
        Assert.Equal(11, registrations.Length);
        Assert.Equal(registrations, pages);
    }

    [Fact]
    public void Demo_views_keep_local_bindings_and_event_handlers()
    {
        foreach (var path in Directory.GetFiles(Path.Combine(Gallery, "Pages"), "*Page.xaml"))
        {
            var root = XDocument.Load(path).Root!;
            Assert.Equal(Wpf + "UserControl", root.Name);
            var names = root.Descendants().Select(e => (string?)e.Attribute(Xaml + "Name")).ToHashSet();
            var code = File.ReadAllText(path + ".cs");
            foreach (var attr in root.Descendants().Attributes())
            {
                foreach (Match match in Regex.Matches(attr.Value, @"ElementName=([A-Za-z_]\w*)"))
                    Assert.Contains(match.Groups[1].Value, names);
                if (attr.Name.LocalName == "Click")
                    Assert.Contains("void " + attr.Value + "(", code);
            }
        }
    }

    [Fact]
    public void Demo_sections_are_explicit_unique_and_discoverable()
    {
        foreach (var path in Directory.GetFiles(Path.Combine(Gallery, "Pages"), "*Page.xaml"))
        {
            var root = XDocument.Load(path).Root!;
            var panel = Assert.Single(root.Elements(), e => e.Name == Wpf + "StackPanel");
            var sections = panel.Elements()
                .Where(e => e.Attribute("Tag") is not null)
                .Select(e => ((string)e.Attribute("Tag")!).Split('|', 2)[0]).ToArray();
            Assert.NotEmpty(sections);
            Assert.Equal(sections.Length, sections.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(panel.Elements().Where(e => (string?)e.Attribute("Style") == "{StaticResource ShowcaseCard}"),
                e => Assert.NotNull(e.Attribute("Tag")));
        }
    }

    [Fact]
    public void Foundation_has_exactly_one_live_swatch_for_each_semantic_brush()
    {
        var expected = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Colors.Light.xaml")).Descendants()
            .Where(e => e.Name == Wpf + "SolidColorBrush")
            .Select(e => (string)e.Attribute(Xaml + "Key")!).OrderBy(x => x).ToArray();
        var foundation = XDocument.Load(Path.Combine(Gallery, "Pages", "FoundationPage.xaml"));
        var actual = foundation.Descendants(Wpf + "ContentControl")
            .Where(e => (string?)e.Attribute("Style") == "{StaticResource ShowcaseSwatch}")
            .ToArray();
        Assert.Equal(expected, actual.Select(e => (string)e.Attribute("Tag")!).OrderBy(x => x).ToArray());
        Assert.All(actual, e => Assert.Equal("{DynamicResource " + (string)e.Attribute("Tag")! + "}",
            (string?)e.Attribute("Background")));
    }

    [Fact]
    public void Data_grid_gallery_includes_editable_and_compact_examples()
    {
        var view = XDocument.Load(Path.Combine(Gallery, "Pages", "DataGridsPage.xaml"));
        Assert.Contains(view.Descendants(Wpf + "DataGrid"),
            e => (string?)e.Attribute("Style") == "{StaticResource EditableDataGridStyle}");
        Assert.Contains(view.Descendants(Wpf + "DataGrid"),
            e => (string?)e.Attribute("Style") == "{StaticResource CompactDataGridStyle}");
    }

    [Theory]
    [InlineData("Foundation", "Button")]
    [InlineData("Buttons", "ToggleButton")]
    [InlineData("Inputs", "PasswordBox")]
    [InlineData("Dates", "Calendar")]
    [InlineData("Lists", "ListView")]
    [InlineData("DataGrids", "DataGrid")]
    [InlineData("Navigation", "TabControl")]
    [InlineData("Progress", "Slider")]
    [InlineData("Desktop", "ToolBar")]
    [InlineData("Desktop", "RichTextBox")]
    [InlineData("Feedback", "Button")]
    [InlineData("Window", "CheckBox")]
    public void Related_controls_are_present_in_their_category(string page, string control)
    {
        var view = XDocument.Load(Path.Combine(Gallery, "Pages", page + "Page.xaml"));
        Assert.Contains(view.Descendants(), e => e.Name == Wpf + control);
    }
}
