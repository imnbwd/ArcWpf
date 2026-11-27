using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ArcWpf.Behaviors;

/// <summary>
/// Keeps the selected header visible in ArcWpf's single-row scrollable tab strip.
/// Uses only the header ScrollViewer; it never scrolls the host page/window.
/// </summary>
public static class TabAssist
{
    private sealed class ScrollState
    {
        public DispatcherOperation? Pending;
    }

    private static readonly ConditionalWeakTable<TabControl, ScrollState> States = new();

    public static readonly DependencyProperty KeepSelectedHeaderVisibleProperty =
        DependencyProperty.RegisterAttached(
            "KeepSelectedHeaderVisible", typeof(bool), typeof(TabAssist),
            new PropertyMetadata(false, OnKeepSelectedHeaderVisibleChanged));

    public static bool GetKeepSelectedHeaderVisible(DependencyObject element) =>
        (bool)element.GetValue(KeepSelectedHeaderVisibleProperty);

    public static void SetKeepSelectedHeaderVisible(DependencyObject element, bool value) =>
        element.SetValue(KeepSelectedHeaderVisibleProperty, value);

    private static void OnKeepSelectedHeaderVisibleChanged(
        DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not TabControl tabs)
            return;

        if ((bool)args.NewValue)
        {
            tabs.SelectionChanged += OnSelectionChanged;
            tabs.Loaded += OnLoaded;
            tabs.Unloaded += OnUnloaded;
            tabs.SizeChanged += OnSizeChanged;
            QueueReveal(tabs);
        }
        else
        {
            tabs.SelectionChanged -= OnSelectionChanged;
            tabs.Loaded -= OnLoaded;
            tabs.Unloaded -= OnUnloaded;
            tabs.SizeChanged -= OnSizeChanged;
            CancelPending(tabs);
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) =>
        QueueReveal((TabControl)sender);

    private static void OnUnloaded(object sender, RoutedEventArgs e) =>
        CancelPending((TabControl)sender);

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) =>
        QueueReveal((TabControl)sender);

    private static void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Nested selectors may bubble their events through the TabControl.
        if (ReferenceEquals(sender, e.OriginalSource))
            QueueReveal((TabControl)sender);
    }

    private static void QueueReveal(TabControl tabs)
    {
        if (!GetKeepSelectedHeaderVisible(tabs) || !tabs.IsLoaded)
            return;

        var state = States.GetOrCreateValue(tabs);
        if (state.Pending is { Status: DispatcherOperationStatus.Pending })
            return;

        state.Pending = tabs.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            state.Pending = null;
            if (GetKeepSelectedHeaderVisible(tabs) && tabs.IsLoaded)
                RevealSelected(tabs);
        }));
    }

    private static void CancelPending(TabControl tabs)
    {
        if (!States.TryGetValue(tabs, out var state))
            return;

        if (state.Pending is { Status: DispatcherOperationStatus.Pending })
            state.Pending.Abort();
        state.Pending = null;
    }

    private static void RevealSelected(TabControl tabs)
    {
        if (tabs.SelectedIndex < 0 ||
            tabs.Template.FindName("PART_HeaderScrollViewer", tabs) is not ScrollViewer viewer)
            return;

        var selected = tabs.ItemContainerGenerator.ContainerFromIndex(tabs.SelectedIndex) as TabItem;
        if (selected is null || !selected.IsVisible || selected.ActualWidth <= 0)
            return;

        Rect bounds;
        try
        {
            bounds = selected.TransformToAncestor(viewer)
                .TransformBounds(new Rect(selected.RenderSize));
        }
        catch (InvalidOperationException)
        {
            // Template replacement or an item removal during the layout pass.
            return;
        }

        if (tabs.TabStripPlacement is Dock.Top or Dock.Bottom)
        {
            if (viewer.ViewportWidth <= 0 || viewer.ExtentWidth <= viewer.ViewportWidth)
                return;

            if (bounds.Left < 0)
                viewer.ScrollToHorizontalOffset(viewer.HorizontalOffset + bounds.Left);
            else if (bounds.Right > viewer.ViewportWidth)
                viewer.ScrollToHorizontalOffset(viewer.HorizontalOffset + bounds.Right - viewer.ViewportWidth);
        }
        else
        {
            if (viewer.ViewportHeight <= 0 || viewer.ExtentHeight <= viewer.ViewportHeight)
                return;

            if (bounds.Top < 0)
                viewer.ScrollToVerticalOffset(viewer.VerticalOffset + bounds.Top);
            else if (bounds.Bottom > viewer.ViewportHeight)
                viewer.ScrollToVerticalOffset(viewer.VerticalOffset + bounds.Bottom - viewer.ViewportHeight);
        }
    }
}
