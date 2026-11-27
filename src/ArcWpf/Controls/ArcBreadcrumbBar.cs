using System.Collections.Specialized;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace ArcWpf.Controls;

/// <summary>A path segment. Ancestors are native buttons; the final segment represents the current location.</summary>
public class ArcBreadcrumbItem : Button
{
    static ArcBreadcrumbItem() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcBreadcrumbItem),
        new FrameworkPropertyMetadata(typeof(ArcBreadcrumbItem)));

    private static readonly DependencyPropertyKey IsCurrentPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsCurrent), typeof(bool), typeof(ArcBreadcrumbItem), new PropertyMetadata(false, (d, _) => d.CoerceValue(IsEnabledProperty)));
    public static readonly DependencyProperty IsCurrentProperty = IsCurrentPropertyKey.DependencyProperty;
    public bool IsCurrent => (bool)GetValue(IsCurrentProperty);
    protected override bool IsEnabledCore => !IsCurrent && base.IsEnabledCore;
    internal void SetCurrent(bool value) => SetValue(IsCurrentPropertyKey, value);

    private static readonly DependencyPropertyKey IsOverflowedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsOverflowed), typeof(bool), typeof(ArcBreadcrumbItem), new PropertyMetadata(false));
    public static readonly DependencyProperty IsOverflowedProperty = IsOverflowedPropertyKey.DependencyProperty;
    public bool IsOverflowed => (bool)GetValue(IsOverflowedProperty);
    internal void SetOverflowed(bool value)
    {
        if (IsOverflowed == value) return;
        var hadFocus = value && IsKeyboardFocusWithin;
        SetValue(IsOverflowedPropertyKey, value);
        if (hadFocus && ItemsControl.ItemsControlFromItemContainer(this) is ArcBreadcrumbBar owner)
            owner.FocusOverflowWhenReady();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new BreadcrumbPeer(this);
    private sealed class BreadcrumbPeer(ArcBreadcrumbItem owner) : ButtonAutomationPeer(owner)
    {
        protected override bool IsControlElementCore() => !owner.IsOverflowed && base.IsControlElementCore();
        protected override bool IsContentElementCore() => !owner.IsOverflowed && base.IsContentElementCore();
        protected override bool IsOffscreenCore() => owner.IsOverflowed || base.IsOffscreenCore();
    }
    internal void Invoke() { if (IsEnabled && !IsCurrent) OnClick(); }
}

public sealed class ArcBreadcrumbInvokedEventArgs(object item, int index) : EventArgs
{
    public object Item { get; } = item;
    public int Index { get; } = index;
}

/// <summary>Native button containers, a scrollable path and an overflow menu for ancestors.</summary>
[TemplatePart(Name = "PART_Scroll", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_Overflow", Type = typeof(Button))]
public class ArcBreadcrumbBar : ItemsControl
{
    private ScrollViewer? _scroll;
    private Button? _overflow;
    private ContextMenu? _menu;
    private bool _updateQueued;
    private bool _scrollToEnd;
    private double? _pathWidth;

    static ArcBreadcrumbBar() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcBreadcrumbBar),
        new FrameworkPropertyMetadata(typeof(ArcBreadcrumbBar)));

    public ArcBreadcrumbBar()
    {
        ItemContainerGenerator.StatusChanged += (_, _) =>
        {
            if (ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated) UpdateCurrent();
        };
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnItemClick));
        Loaded += (_, _) => { UpdateCurrent(); QueueUpdate(true); };
        SizeChanged += (_, _) => QueueUpdate(false);
        Unloaded += (_, _) => CloseMenu();
    }

    public static readonly DependencyProperty OverflowLabelProperty = DependencyProperty.Register(nameof(OverflowLabel),
        typeof(string), typeof(ArcBreadcrumbBar), new PropertyMetadata("Show ancestor locations"));
    public string OverflowLabel { get => (string)GetValue(OverflowLabelProperty); set => SetValue(OverflowLabelProperty, value); }

    public event EventHandler<ArcBreadcrumbInvokedEventArgs>? ItemInvoked;

    protected override bool IsItemItsOwnContainerOverride(object item) => item is ArcBreadcrumbItem;
    protected override DependencyObject GetContainerForItemOverride() => new ArcBreadcrumbItem();

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ArcBreadcrumbItem crumb)
        {
            crumb.SetCurrent(false);
            crumb.SetOverflowed(false);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        CloseMenu();
        UpdateCurrent();
        QueueUpdate(true);
    }

    public override void OnApplyTemplate()
    {
        CloseMenu();
        if (_scroll is not null) _scroll.ScrollChanged -= OnScrollChanged;
        if (_overflow is not null) _overflow.Click -= OpenOverflow;
        _pathWidth = null;
        base.OnApplyTemplate();
        _scroll = GetTemplateChild("PART_Scroll") as ScrollViewer;
        _overflow = GetTemplateChild("PART_Overflow") as Button;
        if (_scroll is not null) _scroll.ScrollChanged += OnScrollChanged;
        if (_overflow is not null) _overflow.Click += OpenOverflow;
        UpdateCurrent();
        QueueUpdate(true);
    }

    private void UpdateCurrent()
    {
        for (var i = 0; i < Items.Count; i++)
            if (ItemContainerGenerator.ContainerFromIndex(i) is ArcBreadcrumbItem item)
                item.SetCurrent(i == Items.Count - 1);
    }

    private void OnItemClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not ArcBreadcrumbItem item || item.IsCurrent || !item.IsEnabled) return;
        var index = ItemContainerGenerator.IndexFromContainer(item);
        if (index >= 0) ItemInvoked?.Invoke(this, new ArcBreadcrumbInvokedEventArgs(Items[index], index));
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, _scroll) && (e.ExtentWidthChange != 0 || e.ViewportWidthChange != 0)) QueueUpdate(true);
    }

    internal void FocusOverflowWhenReady()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (_overflow is { IsVisible: true, IsEnabled: true } &&
                (Keyboard.FocusedElement is not FrameworkElement focused ||
                 focused is ArcBreadcrumbItem { IsOverflowed: true } || !focused.IsEnabled || !focused.IsVisible))
                _overflow.Focus();
        }));
    }

    internal void ReportPathWidth(double width)
    {
        if (_pathWidth is double previous && Math.Abs(previous - width) < 0.5) return;
        _pathWidth = width;
        QueueUpdate(false);
    }

    private void QueueUpdate(bool scrollToEnd)
    {
        _scrollToEnd |= scrollToEnd;
        if (_updateQueued) return;
        _updateQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            _updateQueued = false;
            if (!IsLoaded || _scroll is null || _overflow is null) { _scrollToEnd = false; return; }
            var fullWidth = _scroll.ViewportWidth + (_overflow.Visibility == Visibility.Visible ? _overflow.ActualWidth : 0);
            var showOverflow = Items.Count > 1 && (_pathWidth ?? _scroll.ExtentWidth) > fullWidth + 0.5;
            var visibility = showOverflow ? Visibility.Visible : Visibility.Collapsed;
            if (_overflow.Visibility != visibility) _overflow.SetCurrentValue(VisibilityProperty, visibility);
            if (_scrollToEnd && _pathWidth is null) _scroll.ScrollToRightEnd();
            _scrollToEnd = false;
        }));
    }

    private void OpenOverflow(object sender, RoutedEventArgs e)
    {
        if (_overflow is null || !IsEnabled) return;
        CloseMenu();
        var menu = new ContextMenu { PlacementTarget = _overflow, Placement = PlacementMode.Bottom };
        for (var i = 0; i < Items.Count - 1; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is not ArcBreadcrumbItem { IsOverflowed: true } item) continue;
            var entry = new MenuItem { IsEnabled = item.IsEnabled };
            if (item.Content is UIElement)
            {
                var name = AutomationProperties.GetName(item);
                entry.Header = string.IsNullOrEmpty(name) ? item.Content.ToString() : name;
            }
            else
            {
                entry.Header = item.Content;
                entry.HeaderTemplate = item.ContentTemplate;
                entry.HeaderTemplateSelector = item.ContentTemplateSelector;
                entry.HeaderStringFormat = item.ContentStringFormat;
            }
            entry.SetResourceReference(StyleProperty, "ContextMenuItemStyle");
            entry.Click += (_, _) => item.Invoke();
            menu.Items.Add(entry);
        }
        if (menu.Items.Count == 0) return;
        _menu = menu;
        _overflow.SetCurrentValue(ContextMenuProperty, menu);
        menu.Closed += OnMenuClosed;
        menu.IsOpen = true;
    }

    private void OnMenuClosed(object? sender, RoutedEventArgs e)
    {
        if (sender is ContextMenu menu)
        {
            menu.Closed -= OnMenuClosed;
            menu.PlacementTarget = null;
            if (_overflow?.ContextMenu == menu) _overflow.SetCurrentValue(ContextMenuProperty, null);
            if (ReferenceEquals(_menu, menu)) _menu = null;
        }
    }

    private void CloseMenu()
    {
        var menu = _menu;
        if (menu is null) return;
        _menu = null;
        menu.Closed -= OnMenuClosed;
        menu.IsOpen = false;
        menu.PlacementTarget = null;
        if (_overflow?.ContextMenu == menu) _overflow.SetCurrentValue(ContextMenuProperty, null);
    }
}
