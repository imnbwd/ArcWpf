using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Threading;
using System.Runtime.CompilerServices;

namespace ArcWpf.Behaviors;

/// <summary>Coalesces live-region changes after binding and visibility have settled.</summary>
internal static class LiveRegion
{
    private sealed class State { public bool Pending; }
    private static readonly ConditionalWeakTable<FrameworkElement, State> States = new();

    internal static void Announce(FrameworkElement element, Func<bool>? shouldAnnounce = null)
    {
        if (!element.IsLoaded || element.Dispatcher.HasShutdownStarted ||
            !AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged)) return;
        var state = States.GetValue(element, _ => new State());
        if (state.Pending) return;
        state.Pending = true;
        element.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            state.Pending = false;
            if (element.IsLoaded && element.IsVisible && (shouldAnnounce?.Invoke() ?? true))
                UIElementAutomationPeer.CreatePeerForElement(element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }));
    }
}
