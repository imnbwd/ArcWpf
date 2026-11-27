using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media;
using System.Runtime.InteropServices;
using System.Globalization;
using ArcWpf.Controls;
using ArcWpf.Showcase.Pages;
using ArcWpf.Theming;

namespace ArcWpf.Showcase;

public partial class MainWindow : ArcWindow
{
    private sealed record Category(string Group, string Title, string Description, Func<UserControl> CreatePage, string Keywords, string Xaml)
    {
        public override string ToString() => Title;
    }

    // Instantiate each page on first visit and retain its demo state. Only the
    // active page is in the visual tree, so hidden loading examples do not render.
    private sealed record Section(string Name, string Keywords, FrameworkElement? Target)
    {
        public override string ToString() => Name;
    }

    private sealed record GalleryPage(ScrollViewer Scroll, Section[] Sections);
    private readonly Dictionary<Category, GalleryPage> _pages = new();
    private Category? _currentCategory, _beforeSearch;
    private string _lastQuery = string.Empty;
    private bool _syncingSections;
    private readonly Category[] _categories =
    {
        new("Design system", "Foundation", "Live design tokens, semantic colors, typography and interaction states.", () => new FoundationPage(), "design tokens palette colors brushes accent contrast typography fonts spacing radius accessibility sizes metrics interaction states", "<TextBlock Style=\"{StaticResource TextTitle}\" Text=\"Section title\"/>\n<Border Background=\"{DynamicResource SurfaceBrush}\" CornerRadius=\"{DynamicResource RadiusMedium}\"/>"),
        new("Controls", "Buttons & toggles", "Actions, selection states, icon buttons and switch interactions.", () => new ButtonsPage(), "Button PrimaryButton SecondaryButton GhostButton DangerButton IconButton RepeatButton ToggleButton ToggleSwitch SwitchStyle SplitButton SegmentedControl Thumb", "<Button Content=\"Save\" Style=\"{StaticResource PrimaryButton}\"/>\n<ToggleButton Style=\"{StaticResource ArcSwitchStyle}\"/>"),
        new("Controls", "Inputs & forms", "Text input, password entry, choices, validation and keyboard focus.", () => new InputsPage(), "TextBox PasswordBox RichTextBox ComboBox CheckBox RadioButton Label Hyperlink FormField SearchBox NumberBox SettingsCard", "<ui:FormField Label=\"_Name\" IsRequired=\"True\">\n  <TextBox Text=\"{Binding Name}\"/>\n</ui:FormField>\n<ui:ArcSearchBox Placeholder=\"Search…\" AutomationProperties.Name=\"Search files\"/>"),
        new("Controls", "Dates & calendar", "Date input, calendar navigation and date range selection.", () => new DatesPage(), "DatePicker Calendar date month", "<DatePicker SelectedDate=\"{Binding Date}\" AutomationProperties.Name=\"Date\"/>"),
        new("Controls", "Lists & trees", "ListBox, ListView, GridView columns and hierarchical navigation.", () => new ListsPage(), "ListBox ListView GridView TreeView GridSplitter Thumb", "<ListView Style=\"{StaticResource CompactListViewStyle}\" ItemsSource=\"{Binding Items}\"/>"),
        new("Controls", "Data grids", "Compare embedded and full-width workspace tables with the same data.", () => new DataGridsPage(), "DataGrid DataGridCell DataGridRow DataGridColumnHeader ReadOnlyDataGridStyle EditableDataGridStyle WorkspaceDataGridStyle ReadOnlyWorkspaceDataGridStyle CompactDataGridStyle", "<DataGrid Style=\"{StaticResource EditableDataGridStyle}\" ItemsSource=\"{Binding Items}\"/>"),
        new("Controls", "Navigation & layout", "Standard and compact tabs, expanders and grouped content.", () => new NavigationPage(), "TabControl TabItem Expander GroupBox NavigationView NavigationItem BreadcrumbBar BreadcrumbItem", "<ui:ArcBreadcrumbBar>\n  <ui:ArcBreadcrumbItem Content=\"Home\"/>\n  <ui:ArcBreadcrumbItem Content=\"Files\"/>\n</ui:ArcBreadcrumbBar>"),
        new("Controls", "Sliders & progress", "Horizontal and vertical sliders, determinate and indeterminate progress.", () => new ProgressPage(), "Slider ProgressBar ScrollBar", "<Slider Minimum=\"0\" Maximum=\"100\" Value=\"{Binding Volume}\" AutomationProperties.Name=\"Volume\"/>"),
        new("Application patterns", "Desktop shell", "Menus, toolbars, rich text editing and status bars in a working layout.", () => new DesktopPage(), "Menu MenuItem ContextMenu ToolBar ToolBarTray StatusBar Separator RichTextBox ToolTip", "<ContextMenu>\n  <MenuItem Header=\"_Open\" Style=\"{StaticResource ContextMenuItemStyle}\"/>\n</ContextMenu>"),
        new("Application patterns", "Feedback & dialogs", "Modal messages, confirmation flows, loading indicators and busy overlays.", () => new FeedbackPage(), "InfoBar Toast ToastHost MessageBox LoadingOverlay LoadingIndicator Skeleton EmptyState Badge Tag", "<ui:ArcInfoBar Title=\"Saved\" Severity=\"Success\"/>\n<ui:ArcSkeleton Height=\"12\" Width=\"160\"/>"),
        new("Application patterns", "Window & chrome", "Window caption controls and native system behavior.", () => new WindowPage(), "ArcWindow caption DPI window chrome system menu", "<ui:ArcWindow Style=\"{StaticResource ArcWindowStyle}\" Title=\"Workspace\">\n  <Grid/>\n</ui:ArcWindow>"),
    };

    private sealed record AccentOption(string Name, AccentColorMode Mode, Color? Seed = null)
    {
        public override string ToString() => Name;
    }

    private static readonly AccentOption[] AccentOptions =
    {
        new("Default", AccentColorMode.Default),
        new("Windows", AccentColorMode.System),
        new("Blue", AccentColorMode.Custom, Color.FromRgb(47, 95, 191)),
        new("Indigo", AccentColorMode.Custom, Color.FromRgb(79, 70, 229)),
        new("Purple", AccentColorMode.Custom, Color.FromRgb(124, 58, 237)),
        new("Teal", AccentColorMode.Custom, Color.FromRgb(15, 118, 110)),
        new("Green", AccentColorMode.Custom, Color.FromRgb(21, 128, 61)),
        new("Orange", AccentColorMode.Custom, Color.FromRgb(194, 65, 12)),
        new("Rose", AccentColorMode.Custom, Color.FromRgb(190, 24, 93)),
        new("Slate", AccentColorMode.Custom, Color.FromRgb(71, 85, 105)),
        new("Custom…", AccentColorMode.Custom)
    };

    private bool _ready;
    private bool _syncingAccent;
    private Color _lastCustom = Color.FromRgb(124, 58, 237);
    private ThemeManager Themes => ((App)Application.Current).Themes;

    public MainWindow()
    {
        InitializeComponent();
        ThemeSelector.SelectedIndex = Themes.Mode switch
        {
            ThemePreference.Light => 0,
            ThemePreference.Dark => 1,
            ThemePreference.HighContrast => 3,
            _ => 2
        };
        AccentSelector.ItemsSource = AccentOptions;
        _ready = true;
        SyncAccentSelection();
        SetCategories(_categories);
        var captureCategory = ((App)Application.Current).CaptureCategory;
        CategoryList.SelectedItem = _categories.FirstOrDefault(category => category.Title == captureCategory) ?? _categories[0];
        Themes.ThemeChanged += Themes_ThemeChanged;
        Themes.AccentPreferenceChanged += Themes_AccentPreferenceChanged;
        Loaded += (_, _) => { UpdateDpi(); UpdateAppearanceHeight(); };
        SizeChanged += (_, _) => UpdateAppearanceHeight();
        DpiChanged += (_, _) => UpdateDpi();
        Closed += (_, _) =>
        {
            Themes.ThemeChanged -= Themes_ThemeChanged;
            Themes.AccentPreferenceChanged -= Themes_AccentPreferenceChanged;
        };
        UpdateThemeStatus();
    }

    private void Themes_ThemeChanged(object? sender, EventArgs e) => UpdateThemeStatus();

    private void UpdateThemeStatus()
    {
        EffectiveThemeText.Text = Themes.IsHighContrast ? "High contrast" : Themes.IsDark ? "Dark" : "Light";
        EffectiveAccentText.Text = Themes.IsHighContrast
            ? "Contrast theme controls accent"
            : $"Accent: {Hex(Themes.EffectiveAccentColor)}";
        AccentSelector.IsEnabled = !Themes.IsHighContrast;
        CustomAccentPanel.IsEnabled = !Themes.IsHighContrast;
    }

    private static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private void Themes_AccentPreferenceChanged(object? sender, EventArgs e)
    {
        SyncAccentSelection();
        UpdateThemeStatus();
    }

    private void SyncAccentSelection()
    {
        _syncingAccent = true;
        try
        {
            var option = AccentOptions.FirstOrDefault(x => x.Mode == Themes.AccentMode &&
                x.Seed == Themes.CustomAccentColor) ?? AccentOptions[^1];
            AccentSelector.SelectedItem = option;
            var custom = option == AccentOptions[^1];
            CustomAccentPanel.Visibility = custom ? Visibility.Visible : Visibility.Collapsed;
            if (custom && Themes.CustomAccentColor is { } seed) _lastCustom = seed;
            CustomAccentText.Text = Hex(_lastCustom);
            AccentError.Text = string.Empty;
        }
        finally { _syncingAccent = false; }
    }

    private void AccentSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || _syncingAccent || !ReferenceEquals(e.Source, AccentSelector) ||
            AccentSelector.SelectedItem is not AccentOption option) return;
        CustomAccentPanel.Visibility = option == AccentOptions[^1] ? Visibility.Visible : Visibility.Collapsed;
        AccentError.Text = string.Empty;
        switch (option.Mode)
        {
            case AccentColorMode.Default: Themes.ResetAccentColor(); break;
            case AccentColorMode.System: Themes.UseSystemAccentColor(); break;
            case AccentColorMode.Custom when option.Seed is { } seed: Themes.SetAccentColor(seed); break;
            default:
                // Selecting the custom entry exposes an editor. Apply is explicit.
                CustomAccentText.Text = Hex(_lastCustom);
                CustomAccentText.Focus();
                CustomAccentText.SelectAll();
                break;
        }
    }

    private void CustomAccentText_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (AccentError is not null) AccentError.Text = string.Empty;
    }

    private void ApplyCustomAccent_Click(object sender, RoutedEventArgs e) => ApplyCustomAccent();
    private void CustomAccentText_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { ApplyCustomAccent(); e.Handled = true; }
    }

    private void ApplyCustomAccent()
    {
        var value = CustomAccentText.Text.Trim();
        if (value.StartsWith("#", StringComparison.Ordinal)) value = value[1..];
        if (value.Length != 6 || !uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            AccentError.Text = "Use six hexadecimal digits (#RRGGBB).";
            return;
        }
        _lastCustom = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        Themes.SetAccentColor(_lastCustom);
        AccentError.Text = string.Empty;
        UpdateThemeStatus();
    }

    private void UpdateDpi()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var text = $"DPI: {dpi.DpiScaleX:P0}";
        if (DpiText.Text != text) DpiText.Text = text;
    }

    private void UpdateAppearanceHeight()
    {
        // Keep a usable category viewport even at the minimum window height.
        AppearanceScroll.MaxHeight = Math.Clamp(ActualHeight - 400, 80, 180);
    }

    private void FocusSearch()
    {
        ControlSearch.Focus();
        ControlSearch.ApplyTemplate();
        if (ControlSearch.Template.FindName("PART_Editor", ControlSearch) is TextBox editor)
        {
            editor.Focus();
            editor.SelectAll();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            FocusSearch();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Down && Keyboard.Modifiers == ModifierKeys.None && ControlSearch.IsKeyboardFocusWithin)
        {
            if (!string.Equals(ControlSearch.Text.Trim(), _lastQuery, StringComparison.OrdinalIgnoreCase))
                ControlSearch.Submit();
            if (CategoryList.SelectedItem is not { } selected) { base.OnPreviewKeyDown(e); return; }
            CategoryList.ScrollIntoView(selected);
            CategoryList.UpdateLayout();
            // Grouped containers may be generated by nested item generators.
            if ((CategoryList.ItemContainerGenerator.ContainerFromItem(selected) is ListBoxItem item && item.Focus()) ||
                CategoryList.Focus())
            {
                e.Handled = true;
                return;
            }
        }
        base.OnPreviewKeyDown(e);
    }

    private static string Normalize(string value) =>
        value.Length > 3 && value.StartsWith("Arc", StringComparison.OrdinalIgnoreCase) ? value[3..] : value;

    private static string[] Words(string query) =>
        query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Normalize).ToArray();

    private static bool Matches(string text, string[] words) =>
        words.All(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));

    private void SetCategories(Category[] categories)
    {
        var view = new ListCollectionView(categories);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Category.Group)));
        CategoryList.ItemsSource = view;
    }

    private void ControlSearch_SearchSubmitted(object? sender, EventArgs e)
    {
        var query = ControlSearch.Text.Trim();
        if (string.Equals(query, _lastQuery, StringComparison.OrdinalIgnoreCase)) return;
        var previous = CategoryList.SelectedItem as Category;
        if (_lastQuery.Length == 0 && query.Length != 0) _beforeSearch = previous;
        _lastQuery = query;
        var words = Words(query);
        var matches = _categories.Where(category =>
            Matches(category.Title + " " + category.Description + " " + category.Keywords, words)).ToArray();
        SetCategories(matches);
        SearchStatus.Visibility = words.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        SearchStatus.Text = matches.Length == 1 ? "1 matching category" : $"{matches.Length} matching categories";
        if (matches.Length == 0)
        {
            _currentCategory = null;
            CategoryTitle.Text = "No matching controls";
            CategoryDescription.Text = "Try a control name, such as TextBox or Breadcrumb.";
            PageActions.Visibility = Visibility.Collapsed;
            ExampleToggle.IsChecked = false;
            var empty = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(20) };
            empty.Children.Add(new ArcEmptyState { Title = "No results", Description = "Change or clear the search to browse the gallery." });
            var clear = new Button { Content = "Clear search", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
            clear.SetResourceReference(StyleProperty, "SecondaryButton");
            clear.Click += (_, _) => { ControlSearch.Text = string.Empty; ControlSearch.Submit(); FocusSearch(); };
            empty.Children.Add(clear);
            PageHost.Content = empty;
            return;
        }
        var preferred = query.Length == 0 ? _beforeSearch : previous;
        var category = preferred is not null && matches.Contains(preferred) ? preferred : matches[0];
        if (words.Length != 0 && !Matches(category.Keywords, words))
            category = matches.FirstOrDefault(x => Matches(x.Keywords, words)) ?? category;
        var samePage = ReferenceEquals(_currentCategory, category);
        CategoryList.SelectedItem = category;
        CategoryList.ScrollIntoView(category);
        if (query.Length == 0) _beforeSearch = null;
        else if (samePage && _pages.TryGetValue(category, out var page))
            JumpToMatchingSection(page, words);
    }

    private void CopyExample_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(ExampleCode.Text);
            CopyStatus.Text = "Copied to clipboard.";
        }
        catch (ExternalException)
        {
            CopyStatus.Text = "Clipboard unavailable. Select the example and press Ctrl+C.";
        }
    }

    private void CategoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, CategoryList) || CategoryList.SelectedItem is not Category category) return;
        ShowCategory(category);
    }

    private void ShowCategory(Category category, bool reset = false)
    {
        if (!reset && ReferenceEquals(_currentCategory, category) && PageHost.Content is ScrollViewer) return;
        _currentCategory = category;
        CategoryTitle.Text = category.Title;
        CategoryDescription.Text = category.Description;
        PageActions.Visibility = Visibility.Visible;
        ExampleToggle.IsChecked = false;
        ExampleCode.Text = "<!-- xmlns:ui=\"clr-namespace:ArcWpf.Controls;assembly=ArcWpf\" -->\n" + category.Xaml;
        CopyStatus.Text = "Illustrative usage; supply your own bindings.";
        if (reset) _pages.Remove(category);
        if (!_pages.TryGetValue(category, out var page))
        {
            var view = category.CreatePage();
            var sections = new List<Section> { new("Jump to section…", string.Empty, null) };
            // Explicit section metadata stays next to each demo, not in a second navigation catalog.
            if (view.Content is Panel panel)
                foreach (var child in panel.Children.OfType<FrameworkElement>())
                    if (child.Tag is string tag && tag.Length > 0)
                    {
                        var parts = tag.Split('|', 2);
                        sections.Add(new Section(parts[0], parts.Length == 2 ? parts[1] : string.Empty, child));
                    }
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                Content = new Border { Padding = new Thickness(20, 16, 20, 8), MaxWidth = 1080, Child = view }
            };
            page = new GalleryPage(scroll, sections.ToArray());
            _pages.Add(category, page);
        }
        PageHost.Content = page.Scroll;
        _syncingSections = true;
        try
        {
            SectionSelector.ItemsSource = page.Sections;
            SectionSelector.SelectedIndex = 0;
            SectionSelector.Visibility = page.Sections.Length > 2 ? Visibility.Visible : Visibility.Collapsed;
        }
        finally { _syncingSections = false; }
        if (!reset && _lastQuery.Length > 0) JumpToMatchingSection(page, Words(_lastQuery));
    }

    private void JumpToMatchingSection(GalleryPage page, string[] words)
    {
        var section = page.Sections.FirstOrDefault(x => x.Target is not null && Matches(x.Name + " " + x.Keywords, words));
        if (section is not null) JumpToSection(page, section);
    }

    private void SectionSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncingSections || !ReferenceEquals(e.Source, SectionSelector) ||
            SectionSelector.SelectedItem is not Section { Target: not null } section ||
            _currentCategory is null || !_pages.TryGetValue(_currentCategory, out var page)) return;
        JumpToSection(page, section);
    }

    private void JumpToSection(GalleryPage page, Section section)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (!ReferenceEquals(PageHost.Content, page.Scroll) || section.Target is not { IsLoaded: true } target ||
                page.Scroll.Content is not UIElement content) return;
            page.Scroll.UpdateLayout();
            page.Scroll.ScrollToVerticalOffset(target.TranslatePoint(new Point(0, 0), content).Y);
        }));
    }

    private void ResetDemo_Click(object sender, RoutedEventArgs e)
    {
        if (_currentCategory is { } category) ShowCategory(category, reset: true);
    }

    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || !ReferenceEquals(e.Source, ThemeSelector)) return;
        Themes.Apply(ThemeSelector.SelectedIndex switch
        {
            0 => ThemePreference.Light,
            1 => ThemePreference.Dark,
            3 => ThemePreference.HighContrast,
            _ => ThemePreference.System
        });
        UpdateThemeStatus();
    }
}
