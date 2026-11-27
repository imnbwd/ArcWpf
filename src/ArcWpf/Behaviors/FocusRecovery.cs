using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace ArcWpf.Behaviors;

/// <summary>Restore focus only when a focused, dismissed composite actually loses its focus.</summary>
internal static class FocusRecovery
{
    internal static Action? Capture(FrameworkElement owner, FrameworkElement? source)
    {
        if (!owner.IsKeyboardFocusWithin || source is null) return null;
        var candidates = new[] { FocusNavigationDirection.Right, FocusNavigationDirection.Left,
            FocusNavigationDirection.Down, FocusNavigationDirection.Up }
            .Select(direction => source.PredictFocus(direction) as FrameworkElement)
            .Where(element => element is not null && !owner.IsAncestorOf(element))
            .Select(element => new WeakReference<FrameworkElement>(element!)).ToArray();
        var window = Window.GetWindow(owner);
        return () => owner.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (owner.IsVisible && owner.IsLoaded) return;
            if (window is null || !window.IsActive) return;
            if (Keyboard.FocusedElement is FrameworkElement current && current.IsVisible && current.IsEnabled && current.IsLoaded)
                return;
            foreach (var reference in candidates)
                if (reference.TryGetTarget(out var target) && target.IsVisible && target.IsEnabled && target.IsLoaded && target.Focus()) return;
            window.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }));
    }
}
