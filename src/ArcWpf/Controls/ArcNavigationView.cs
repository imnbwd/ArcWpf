using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Data;
using System.Globalization;
using System.Windows.Threading;

namespace ArcWpf.Controls;

/// <summary>Optional icon for a native navigation selection item.</summary>
public class ArcNavigationItem : ListBoxItem
{
    static ArcNavigationItem() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcNavigationItem),
        new FrameworkPropertyMetadata(typeof(ArcNavigationItem)));

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon),
        typeof(Geometry), typeof(ArcNavigationItem));
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label),
        typeof(string), typeof(ArcNavigationItem), new PropertyMetadata(null));
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    private static readonly DependencyPropertyKey AccessibleLabelPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AccessibleLabel),
        typeof(string), typeof(ArcNavigationItem), new PropertyMetadata(string.Empty));
    public static readonly DependencyProperty AccessibleLabelProperty = AccessibleLabelPropertyKey.DependencyProperty;
    public string AccessibleLabel => (string)GetValue(AccessibleLabelProperty);

    private static readonly DependencyPropertyKey CompactLabelPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CompactLabel),
        typeof(string), typeof(ArcNavigationItem), new PropertyMetadata(string.Empty));
    public static readonly DependencyProperty CompactLabelProperty = CompactLabelPropertyKey.DependencyProperty;
    public string CompactLabel => (string)GetValue(CompactLabelProperty);

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        RefreshLabel();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LabelProperty) RefreshLabel();
    }

    private void RefreshLabel()
    {
        var name = Label;
        if (string.IsNullOrWhiteSpace(name) && ItemsControl.ItemsControlFromItemContainer(this) is ArcNavigationView owner &&
            !string.IsNullOrWhiteSpace(owner.DisplayMemberPath) && Content is not null)
        {
            // Read the same display path used by the native item template.
            var property = System.ComponentModel.TypeDescriptor.GetProperties(Content).Find(owner.DisplayMemberPath, false);
            name = property?.GetValue(Content)?.ToString();
        }
        if (string.IsNullOrWhiteSpace(name)) name = Content?.ToString() ?? string.Empty;
        SetValue(AccessibleLabelPropertyKey, name);
        var chars = StringInfo.GetTextElementEnumerator(name.Trim());
        SetValue(CompactLabelPropertyKey, chars.MoveNext() ? chars.GetTextElement() : "…");
    }

    internal void RefreshDisplayLabel() => RefreshLabel();
}

/// <summary>Vertical, single-selection navigation. The host maps selected items to views.</summary>
public class ArcNavigationView : ListBox
{
    static ArcNavigationView()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcNavigationView), new FrameworkPropertyMetadata(typeof(ArcNavigationView)));
        SelectionModeProperty.OverrideMetadata(typeof(ArcNavigationView),
            new FrameworkPropertyMetadata(SelectionMode.Single, null, (_, _) => SelectionMode.Single));
    }

    public static readonly DependencyProperty IsPaneOpenProperty = DependencyProperty.Register(nameof(IsPaneOpen),
        typeof(bool), typeof(ArcNavigationView), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public bool IsPaneOpen { get => (bool)GetValue(IsPaneOpenProperty); set => SetValue(IsPaneOpenProperty, value); }

    public static readonly DependencyProperty OpenPaneWidthProperty = DependencyProperty.Register(nameof(OpenPaneWidth),
        typeof(double), typeof(ArcNavigationView), new PropertyMetadata(220d), ValidWidth);
    public double OpenPaneWidth { get => (double)GetValue(OpenPaneWidthProperty); set => SetValue(OpenPaneWidthProperty, value); }

    public static readonly DependencyProperty CompactPaneWidthProperty = DependencyProperty.Register(nameof(CompactPaneWidth),
        typeof(double), typeof(ArcNavigationView), new PropertyMetadata(52d), ValidWidth);
    public double CompactPaneWidth { get => (double)GetValue(CompactPaneWidthProperty); set => SetValue(CompactPaneWidthProperty, value); }

    public static readonly DependencyProperty PaneToggleLabelProperty = DependencyProperty.Register(nameof(PaneToggleLabel),
        typeof(string), typeof(ArcNavigationView), new PropertyMetadata("Toggle navigation pane"));
    public string PaneToggleLabel { get => (string)GetValue(PaneToggleLabelProperty); set => SetValue(PaneToggleLabelProperty, value); }

    public static readonly DependencyProperty IsPaneToggleVisibleProperty = DependencyProperty.Register(nameof(IsPaneToggleVisible),
        typeof(bool), typeof(ArcNavigationView), new PropertyMetadata(true));
    public bool IsPaneToggleVisible { get => (bool)GetValue(IsPaneToggleVisibleProperty); set => SetValue(IsPaneToggleVisibleProperty, value); }

    private static bool ValidWidth(object value) => value is double width && double.IsFinite(width) && width >= 40;
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ArcNavigationItem nav) nav.RefreshDisplayLabel();
    }

    public ArcNavigationView() => Loaded += (_, _) =>
    {
        if (SelectedItem is { } selected) ScrollIntoView(selected);
    };

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        if (SelectedItem is null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (IsLoaded && SelectedItem is { } selected) ScrollIntoView(selected);
        }));
    }

    protected override bool IsItemItsOwnContainerOverride(object item) => item is ArcNavigationItem;
    protected override DependencyObject GetContainerForItemOverride() => new ArcNavigationItem();
}
