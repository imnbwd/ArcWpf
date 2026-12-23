using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using ArcWpf.Behaviors;
using ArcWpf.Theming;
using Xunit;

namespace ArcWpf.Tests;

public sealed class DesktopControlStyleTests
{
    [Fact]
    public void Full_theme_exports_P1_styles_without_changing_WindowOnly_or_global_MenuItem()
    {
        RunSta(() =>
        {
            using var host = new Host();
            var windowOnly = new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/WindowOnly.xaml", UriKind.Relative)
            };
            foreach (var (type, key) in new[]
            {
                (typeof(RichTextBox), "ArcRichTextBoxStyle"),
                (typeof(Menu), "ArcMenuStyle"),
                (typeof(ToolBar), "ArcToolBarStyle"),
                (typeof(ToolBarTray), "ArcToolBarTrayStyle"),
                (typeof(StatusBar), "ArcStatusBarStyle"),
                (typeof(StatusBarItem), "ArcStatusBarItemStyle")
            })
            {
                Assert.IsType<Style>(host.Window.FindResource(type));
                Assert.IsType<Style>(host.Window.FindResource(key));
                Assert.Null(windowOnly[type]);
                Assert.Null(windowOnly[key]);
            }
            var full = host.Window.Resources.MergedDictionaries[0];
            Assert.Null(full[typeof(MenuItem)]);
            Assert.IsType<Style>(full["ContextMenuItemStyle"]);
            foreach (var key in new[]
            {
                ToolBar.ButtonStyleKey, ToolBar.ToggleButtonStyleKey,
                ToolBar.SeparatorStyleKey, ToolBar.TextBoxStyleKey,
                ToolBar.ComboBoxStyleKey, ToolBar.CheckBoxStyleKey,
                ToolBar.RadioButtonStyleKey, ToolBar.MenuStyleKey
            })
                Assert.IsType<Style>(full[key]);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void RichTextBox_retains_document_native_editing_and_theme_aware_selection(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var run = new Run("Sample document");
            var document = new FlowDocument(new Paragraph(run));
            var editor = new RichTextBox(document) { Height = 140 };
            host.Panel.Children.Add(editor);
            host.Show();
            var chrome = Part<Border>(editor, "Chrome");
            Assert.IsType<ScrollViewer>(editor.Template.FindName("PART_ContentHost", editor));
            Assert.Same(document, editor.Document);
            AssertBrush(host.Window, "InputBackgroundBrush", chrome.Background);
            editor.Selection.Select(run.ContentStart, run.ContentEnd);
            Assert.Equal("Sample document", editor.Selection.Text);
            editor.Selection.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);
            Assert.Equal(FontWeights.Bold, editor.Selection.GetPropertyValue(TextElement.FontWeightProperty));
            editor.IsReadOnly = true;
            Assert.True(editor.IsReadOnly);
            Assert.Equal("Sample document", editor.Selection.Text);
            AssertBrush(host.Window, "EditorSelectionBrush", editor.SelectionBrush);
            AssertBrush(host.Window, "PrimaryTextBrush", editor.SelectionTextBrush);
            InputAssist.SetIsInvalid(editor, true);
            host.Flush();
            AssertBrush(host.Window, "DangerTextBrush", chrome.BorderBrush);
            themes.Apply(Other(mode));
            host.Flush();
            AssertBrush(host.Window, "EditorSelectionBrush", editor.SelectionBrush);
            AssertBrush(host.Window, "PrimaryTextBrush", editor.CaretBrush);
            AssertBrush(host.Window, "DangerTextBrush", chrome.BorderBrush);
            editor.IsEnabled = false;
            host.Flush();
            Assert.Equal(0.45, editor.Opacity, 2);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void Menu_uses_role_specific_templates_in_real_popups_without_global_MenuItem_style(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var check = new MenuItem { Header = "_Show", IsCheckable = true, IsChecked = true };
            var nested = new MenuItem { Header = "_Recent", Items = { new MenuItem { Header = "Notes" } } };
            var separator = new Separator();
            var root = new MenuItem { Header = "_File", Items = { check, separator, nested } };
            var menu = new Menu { Items = { root, new MenuItem { Header = "_Help" } } };
            host.Panel.Children.Add(menu);
            var standalone = new Button { Content = "Other", ContextMenu = new ContextMenu() };
            var standaloneItem = new MenuItem
            {
                Header = "Context", Style = (Style)host.Window.FindResource("ContextMenuItemStyle")
            };
            standalone.ContextMenu.Items.Add(standaloneItem);
            host.Panel.Children.Add(standalone);
            host.Show();
            Assert.Equal(MenuItemRole.TopLevelHeader, root.Role);
            var rootPopup = Part<Popup>(root, "PART_Popup");
            Assert.Equal(PlacementMode.Bottom, rootPopup.Placement);
            root.IsSubmenuOpen = true;
            host.Flush();
            Assert.True(rootPopup.IsOpen);
            AssertBrush(host.Window, "SurfaceBrush", Part<Border>(root, "DropDownSurface").Background);
            Assert.Equal(MenuItemRole.SubmenuHeader, nested.Role);
            Assert.Equal(Visibility.Visible, Part<System.Windows.Shapes.Path>(check, "Check").Visibility);
            Assert.NotNull(separator.Style);
            var subPopup = Part<Popup>(nested, "PART_Popup");
            Assert.Equal(PlacementMode.Right, subPopup.Placement);
            nested.IsSubmenuOpen = true;
            host.Flush();
            Assert.True(subPopup.IsOpen);
            themes.Apply(Other(mode));
            host.Flush();
            AssertBrush(host.Window, "SurfaceBrush", Part<Border>(root, "DropDownSurface").Background);
            AssertBrush(host.Window, "PrimaryTextBrush", check.Foreground);
            nested.IsSubmenuOpen = false;
            root.IsSubmenuOpen = false;
            host.Flush();
            Assert.False(rootPopup.IsOpen);
            standalone.ContextMenu.PlacementTarget = standalone;
            standalone.ContextMenu.IsOpen = true;
            host.Flush();
            Assert.NotNull(Part<Border>(standaloneItem, "Row"));
            Assert.Null(standaloneItem.Template.FindName("HeaderChrome", standaloneItem));
            standalone.ContextMenu.IsOpen = false;
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    [InlineData(ThemePreference.HighContrast)]
    public void Context_menu_danger_state_belongs_to_the_item_not_its_template_parent(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var owner = new ContentControl
            {
                Template = (ControlTemplate)XamlReader.Parse("""
                    <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                     TargetType="ContentControl">
                      <StackPanel>
                        <MenuItem x:Name="DeleteItem" Header="Delete"/>
                        <MenuItem x:Name="OpenItem" Header="Open"/>
                      </StackPanel>
                    </ControlTemplate>
                    """)
            };
            host.Panel.Children.Add(owner);
            owner.ApplyTemplate();
            var danger = Assert.IsType<MenuItem>(owner.Template.FindName("DeleteItem", owner));
            var normal = Assert.IsType<MenuItem>(owner.Template.FindName("OpenItem", owner));
            Assert.Same(owner, danger.TemplatedParent);
            Assert.Same(owner, normal.TemplatedParent);
            danger.Style = normal.Style = (Style)host.Window.FindResource("ContextMenuItemStyle");
            host.Show();

            MenuAssist.SetIsDanger(owner, true);
            host.Flush();
            AssertBrush(host.Window, "PrimaryTextBrush", danger.Foreground);
            AssertBrush(host.Window, "PrimaryTextBrush", normal.Foreground);

            MenuAssist.SetIsDanger(owner, false);
            MenuAssist.SetIsDanger(danger, true);
            host.Flush();
            AssertBrush(host.Window, "DangerTextBrush", danger.Foreground);
            AssertBrush(host.Window, "PrimaryTextBrush", normal.Foreground);

            danger.IsEnabled = false;
            host.Flush();
            Assert.Equal((double)host.Window.FindResource("DisabledOpacity"), danger.Opacity);
            AssertBrush(host.Window, "PrimaryTextBrush", normal.Foreground);

            danger.IsEnabled = true;
            MenuAssist.SetIsDanger(danger, false);
            host.Flush();
            AssertBrush(host.Window, "PrimaryTextBrush", danger.Foreground);
            AssertBrush(host.Window, "PrimaryTextBrush", normal.Foreground);
            Assert.Equal(1d, danger.Opacity);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void ToolBar_retains_native_overflow_and_locked_band_layout(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var action = new Button { Content = "Action" };
            var custom = new Button { Content = "Custom", Style = (Style)host.Window.FindResource("PrimaryButton") };
            var overflow = new Button { Content = "Always in overflow" };
            ToolBar.SetOverflowMode(overflow, OverflowMode.Always);
            var bar = new ToolBar { Items = { action, new Separator(), custom, overflow } };
            var tray = new ToolBarTray { ToolBars = { bar } };
            host.Panel.Children.Add(tray);
            host.Show();
            var panel = Part<ToolBarPanel>(bar, "PART_ToolBarPanel");
            var overflowPanel = Part<ToolBarOverflowPanel>(bar, "PART_ToolBarOverflowPanel");
            Assert.True(panel.IsItemsHost);
            Assert.True(bar.HasOverflowItems);
            Assert.True(ToolBar.GetIsOverflowItem(overflow));
            Assert.Same(host.Window.FindResource(ToolBar.ButtonStyleKey), action.Style);
            Assert.Same(host.Window.FindResource("PrimaryButton"), custom.Style);
            var grip = Part<Thumb>(bar, "ToolBarThumb");
            Assert.Equal(Visibility.Visible, grip.Visibility);
            tray.IsLocked = true;
            host.Flush();
            Assert.Equal(Visibility.Collapsed, grip.Visibility);

            bar.IsOverflowOpen = true;
            host.Flush();
            var popup = Part<Popup>(bar, "OverflowPopup");
            Assert.True(popup.IsOpen);
            Assert.Contains(overflow, overflowPanel.Children.Cast<UIElement>());
            themes.Apply(Other(mode));
            host.Flush();
            AssertBrush(host.Window, "SurfaceBrush", Part<Border>(bar, "OverflowSurface").Background);
            AssertBrush(host.Window, "SurfaceBrush", tray.Background);
            bar.IsOverflowOpen = false;
            host.Flush();
            Assert.False(popup.IsOpen);
            tray.IsLocked = false;
            tray.Orientation = Orientation.Vertical;
            host.Flush();
            Assert.Equal(Orientation.Vertical, bar.Orientation);
            Assert.Equal(Dock.Top, DockPanel.GetDock(grip));
            Assert.Equal(PlacementMode.Right, popup.Placement);
        });
    }

    [Theory]
    [InlineData(ThemePreference.Light)]
    [InlineData(ThemePreference.Dark)]
    public void StatusBar_preserves_native_docking_and_host_content(ThemePreference mode)
    {
        RunSta(() =>
        {
            using var host = new Host();
            using var themes = new ThemeManager(host.Window.Resources);
            themes.Apply(mode);
            var content = new TextBlock { Text = "Ready" };
            var left = new StatusBarItem { Content = content };
            var right = new StatusBarItem { Content = "100%" };
            DockPanel.SetDock(right, Dock.Right);
            var separator = new Separator();
            var bar = new StatusBar { Items = { right, separator, left } };
            host.Panel.Children.Add(bar);
            host.Show();
            Assert.Same(content, left.Content);
            Assert.Equal(Dock.Right, DockPanel.GetDock(right));
            Assert.Contains(Descendants(bar), d => d is DockPanel p && p.IsItemsHost);
            Assert.True(right.TranslatePoint(new Point(0, 0), bar).X > left.TranslatePoint(new Point(0, 0), bar).X);
            AssertBrush(host.Window, "SurfaceMutedBrush", bar.Background);
            AssertBrush(host.Window, "MutedTextBrush", left.Foreground);
            Assert.Same(host.Window.FindResource(StatusBar.SeparatorStyleKey), separator.Style);
            themes.Apply(Other(mode));
            host.Flush();
            AssertBrush(host.Window, "SurfaceMutedBrush", bar.Background);
            AssertBrush(host.Window, "MutedTextBrush", left.Foreground);
        });
    }

    private static ThemePreference Other(ThemePreference mode) =>
        mode == ThemePreference.Light ? ThemePreference.Dark : ThemePreference.Light;

    private static T Part<T>(Control control, string name) where T : class
    {
        control.ApplyTemplate();
        return Assert.IsType<T>(control.Template.FindName(name, control));
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    private static void AssertBrush(Window host, string key, Brush actual) =>
        Assert.Equal(Assert.IsType<SolidColorBrush>(host.FindResource(key)).Color,
            Assert.IsType<SolidColorBrush>(actual).Color);

    private sealed class Host : IDisposable
    {
        public Window Window { get; } = new() { Width = 640, Height = 600, ShowInTaskbar = false };
        public StackPanel Panel { get; } = new();
        public Host()
        {
            Window.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/ArcWpf;component/Themes/Theme.xaml", UriKind.Relative)
            });
            Window.Content = Panel;
        }
        public void Show() { Window.Show(); Flush(); }
        public void Flush()
        {
            Window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Window.UpdateLayout();
            Window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        }
        public void Dispose() => Window.Close();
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
        Assert.True(thread.Join(TimeSpan.FromSeconds(25)), "Desktop control test timed out.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
