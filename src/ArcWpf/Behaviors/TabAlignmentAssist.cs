using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace ArcWpf.Behaviors;

/// <summary>
/// Keeps tab headers independent of content alignment while preserving the native
/// TabControl/TabItem selection, templates, and keyboard behavior.
/// </summary>
public static class TabAlignmentAssist
{
    private sealed class AlignmentState
    {
        public DispatcherOperation? Pending;
        public EventHandler? ContainersChanged;
        public ContentPresenter? AppliedHost;
    }

    private static readonly ConditionalWeakTable<TabControl, AlignmentState> States = new();

    // Header-specific settings: TabItem.Horizontal/VerticalContentAlignment belong
    // to selected content and must not also position the header presenter.
    public static readonly DependencyProperty HeaderHorizontalAlignmentProperty =
        DependencyProperty.RegisterAttached(
            "HeaderHorizontalAlignment", typeof(HorizontalAlignment), typeof(TabAlignmentAssist),
            new FrameworkPropertyMetadata(HorizontalAlignment.Center));

    public static HorizontalAlignment GetHeaderHorizontalAlignment(DependencyObject element) =>
        (HorizontalAlignment)element.GetValue(HeaderHorizontalAlignmentProperty);

    public static void SetHeaderHorizontalAlignment(DependencyObject element, HorizontalAlignment value) =>
        element.SetValue(HeaderHorizontalAlignmentProperty, value);

    public static readonly DependencyProperty HeaderVerticalAlignmentProperty =
        DependencyProperty.RegisterAttached(
            "HeaderVerticalAlignment", typeof(VerticalAlignment), typeof(TabAlignmentAssist),
            new FrameworkPropertyMetadata(VerticalAlignment.Center));

    public static VerticalAlignment GetHeaderVerticalAlignment(DependencyObject element) =>
        (VerticalAlignment)element.GetValue(HeaderVerticalAlignmentProperty);

    public static void SetHeaderVerticalAlignment(DependencyObject element, VerticalAlignment value) =>
        element.SetValue(HeaderVerticalAlignmentProperty, value);

    public static readonly DependencyProperty SyncSelectedContentAlignmentProperty =
        DependencyProperty.RegisterAttached(
            "SyncSelectedContentAlignment", typeof(bool), typeof(TabAlignmentAssist),
            new PropertyMetadata(false, OnSyncSelectedContentAlignmentChanged));

    public static bool GetSyncSelectedContentAlignment(DependencyObject element) =>
        (bool)element.GetValue(SyncSelectedContentAlignmentProperty);

    public static void SetSyncSelectedContentAlignment(DependencyObject element, bool value) =>
        element.SetValue(SyncSelectedContentAlignmentProperty, value);

    private static void OnSyncSelectedContentAlignmentChanged(
        DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not TabControl tabs)
            return;

        var state = States.GetOrCreateValue(tabs);
        if ((bool)e.NewValue)
        {
            tabs.Loaded += OnLoaded;
            tabs.Unloaded += OnUnloaded;
            tabs.SelectionChanged += OnSelectionChanged;
            state.ContainersChanged ??= (_, _) => QueueSync(tabs);
            tabs.ItemContainerGenerator.StatusChanged += state.ContainersChanged;
            QueueSync(tabs);
        }
        else
        {
            tabs.Loaded -= OnLoaded;
            tabs.Unloaded -= OnUnloaded;
            tabs.SelectionChanged -= OnSelectionChanged;
            if (state.ContainersChanged is not null)
                tabs.ItemContainerGenerator.StatusChanged -= state.ContainersChanged;
            CancelPending(state);
            RestoreNativeAlignment(tabs, state);
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) =>
        QueueSync((TabControl)sender);

    private static void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (States.TryGetValue((TabControl)sender, out var state))
            CancelPending(state);
    }

    private static void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Ignore events bubbling from selectors nested inside tab content.
        if (ReferenceEquals(sender, e.OriginalSource))
            QueueSync((TabControl)sender);
    }

    private static void QueueSync(TabControl tabs)
    {
        if (!GetSyncSelectedContentAlignment(tabs) || !tabs.IsLoaded)
            return;

        var state = States.GetOrCreateValue(tabs);
        if (state.Pending is { Status: DispatcherOperationStatus.Pending })
            return;

        // WPF sets PART_SelectedContentHost's alignment directly on selection.
        // Restore a live binding after that native update, before rendering.
        state.Pending = tabs.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            state.Pending = null;
            if (GetSyncSelectedContentAlignment(tabs) && tabs.IsLoaded)
                SyncSelectedContent(tabs, state);
        }));
    }

    private static void SyncSelectedContent(TabControl tabs, AlignmentState state)
    {
        if (tabs.SelectedIndex < 0 ||
            tabs.Template.FindName("PART_SelectedContentHost", tabs) is not ContentPresenter presenter)
            return;

        var selected = tabs.SelectedItem as TabItem ??
            tabs.ItemContainerGenerator.ContainerFromIndex(tabs.SelectedIndex) as TabItem;
        if (selected is null)
            return;

        // The TabItem style normally follows the TabControl. An explicitly set
        // TabItem alignment still takes precedence and remains live on this host.
        BindingOperations.SetBinding(presenter, FrameworkElement.HorizontalAlignmentProperty,
            new Binding(nameof(Control.HorizontalContentAlignment))
            {
                Source = selected,
                Mode = BindingMode.OneWay
            });
        BindingOperations.SetBinding(presenter, FrameworkElement.VerticalAlignmentProperty,
            new Binding(nameof(Control.VerticalContentAlignment))
            {
                Source = selected,
                Mode = BindingMode.OneWay
            });
        state.AppliedHost = presenter;
    }

    private static void CancelPending(AlignmentState state)
    {
        if (state.Pending is { Status: DispatcherOperationStatus.Pending })
            state.Pending.Abort();
        state.Pending = null;
    }

    private static void RestoreNativeAlignment(TabControl tabs, AlignmentState state)
    {
        if (state.AppliedHost is not { } presenter)
            return;

        BindingOperations.ClearBinding(presenter, FrameworkElement.HorizontalAlignmentProperty);
        BindingOperations.ClearBinding(presenter, FrameworkElement.VerticalAlignmentProperty);
        var selected = tabs.SelectedItem as TabItem ??
            (tabs.SelectedIndex >= 0
                ? tabs.ItemContainerGenerator.ContainerFromIndex(tabs.SelectedIndex) as TabItem
                : null);
        if (selected is not null)
        {
            presenter.SetCurrentValue(FrameworkElement.HorizontalAlignmentProperty,
                selected.HorizontalContentAlignment);
            presenter.SetCurrentValue(FrameworkElement.VerticalAlignmentProperty,
                selected.VerticalContentAlignment);
        }
        state.AppliedHost = null;
    }
}
