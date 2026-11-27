using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace ArcWpf.Behaviors;

// Keyboard focus draws an inset ring. Mouse input already has hover feedback.
// Per-Dispatcher weak state avoids cross-UI-thread interference and retained visuals.
public static class FocusCue
{
    private sealed class FocusState
    {
        public WeakReference<DependencyObject>? Current;
        public bool FromKeyboard;
    }

    private static readonly ConditionalWeakTable<Dispatcher, FocusState> States = new();
    private static int _installed;

    public static readonly DependencyProperty VisibleProperty =
        DependencyProperty.RegisterAttached(
            "Visible", typeof(bool), typeof(FocusCue),
            new FrameworkPropertyMetadata(false));

    public static bool GetVisible(DependencyObject element) => (bool)element.GetValue(VisibleProperty);

    public static void SetVisible(DependencyObject element, bool value) => element.SetValue(VisibleProperty, value);

    public static void Install()
    {
        if (Interlocked.Exchange(ref _installed, 1) != 0) return;

        // Class handlers register once per process, while event state is
        // isolated by Dispatcher rather than being a process-global last focus.
        EventManager.RegisterClassHandler(typeof(UIElement), UIElement.PreviewKeyDownEvent,
            new KeyEventHandler(OnPreviewKeyDown), handledEventsToo: true);
        EventManager.RegisterClassHandler(typeof(UIElement), UIElement.PreviewMouseDownEvent,
            new MouseButtonEventHandler(OnPreviewMouseDown), handledEventsToo: true);
        EventManager.RegisterClassHandler(typeof(UIElement), UIElement.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnGotKeyboardFocus), handledEventsToo: true);
        EventManager.RegisterClassHandler(typeof(UIElement), UIElement.LostKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnLostKeyboardFocus), handledEventsToo: true);
    }

    private static bool AlwaysShow(DependencyObject element) =>
        SystemParameters.HighContrast ||
        (element is FrameworkElement framework && framework.TryFindResource("ArcHighContrast") is true);

    private static FocusState StateFor(DependencyObject sender) =>
        States.GetValue(((DispatcherObject)sender).Dispatcher, _ => new FocusState());

    private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (sender is DependencyObject element &&
            (IsNavigationKey(key) || Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)))
        {
            var state = StateFor(element);
            state.FromKeyboard = true;
            if (Keyboard.FocusedElement is DependencyObject focused &&
                ReferenceEquals(sender, focused))
            {
                HideCurrent(state);
                SetVisible(focused, true);
                state.Current = new WeakReference<DependencyObject>(focused);
            }
        }
    }

    private static void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DependencyObject element) return;
        var state = StateFor(element);
        state.FromKeyboard = false;
        if (Keyboard.FocusedElement is not DependencyObject focused || !AlwaysShow(focused))
            HideCurrent(state);
    }

    private static void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, e.NewFocus) || sender is not DependencyObject focused)
            return;
        var state = StateFor(focused);
        HideCurrent(state);
        if (!state.FromKeyboard && !AlwaysShow(focused)) return;
        SetVisible(focused, true);
        state.Current = new WeakReference<DependencyObject>(focused);
    }

    private static void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, e.OldFocus) || sender is not DependencyObject focused)
            return;
        SetVisible(focused, false);
        var state = StateFor(focused);
        if (state.Current?.TryGetTarget(out var current) == true &&
            ReferenceEquals(current, focused))
            state.Current = null;
    }

    internal static void RefreshCurrent()
    {
        if (Keyboard.FocusedElement is not DependencyObject focused) return;
        var state = StateFor(focused);
        HideCurrent(state);
        if (!state.FromKeyboard && !AlwaysShow(focused)) return;
        SetVisible(focused, true);
        state.Current = new WeakReference<DependencyObject>(focused);
    }

    private static void HideCurrent(FocusState state)
    {
        if (state.Current?.TryGetTarget(out var element) == true)
            SetVisible(element, false);
        state.Current = null;
    }

    private static bool IsNavigationKey(Key key) => key is
        Key.Tab or Key.Up or Key.Down or Key.Left or Key.Right
        or Key.Enter or Key.Space or Key.Escape
        or Key.PageUp or Key.PageDown or Key.Home or Key.End;
}
