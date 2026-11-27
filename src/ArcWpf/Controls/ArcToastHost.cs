using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace ArcWpf.Controls;

/// <summary>Window- or view-scoped in-app notifications. Place in an overlay or normal layout.</summary>
public class ArcToastHost : ItemsControl
{
    private sealed class Entry(ArcInfoBar bar, TimeSpan? remaining)
    {
        public ArcInfoBar Bar { get; } = bar;
        public TimeSpan? Remaining { get; set; } = remaining;
        public long LastTick { get; set; } = Stopwatch.GetTimestamp();
        public bool IsDisplayed { get; set; }
    }

    private readonly List<Entry> _entries = new();
    private DispatcherTimer? _timer;
    private bool _reconciling, _clearing;

    static ArcToastHost() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcToastHost),
        new FrameworkPropertyMetadata(typeof(ArcToastHost)));

    public ArcToastHost()
    {
        Loaded += (_, _) => EnsureTimer();
        Unloaded += (_, _) => Clear();
        IsVisibleChanged += (_, _) => { if (IsVisible) EnsureTimer(); else StopTimer(); };
    }

    public static readonly DependencyProperty MaxVisibleProperty = DependencyProperty.Register(nameof(MaxVisible),
        typeof(int), typeof(ArcToastHost), new PropertyMetadata(4, (d, _) => ((ArcToastHost)d).Trim()),
        v => (int)v is >= 1 and <= 20);
    public int MaxVisible { get => (int)GetValue(MaxVisibleProperty); set => SetValue(MaxVisibleProperty, value); }

    public static readonly DependencyProperty MaxPendingProperty = DependencyProperty.Register(nameof(MaxPending),
        typeof(int), typeof(ArcToastHost), new PropertyMetadata(32, (d, _) => ((ArcToastHost)d).Trim()),
        v => (int)v is >= 0 and <= 1000);
    /// <summary>Maximum number of waiting notifications. Zero disables queuing.</summary>
    public int MaxPending { get => (int)GetValue(MaxPendingProperty); set => SetValue(MaxPendingProperty, value); }

    /// <summary>Show a toast. Important or actionable messages persist by default.
    /// At capacity replace a transient toast; otherwise queue until a slot is free.</summary>
    public ArcInfoBar Show(string title, string message, ArcInfoBarSeverity severity = ArcInfoBarSeverity.Information,
        TimeSpan? duration = null, object? actionContent = null, ICommand? actionCommand = null,
        object? actionParameter = null, string? closeButtonLabel = null)
    {
        VerifyAccess();
        var lifetime = duration ?? (severity is ArcInfoBarSeverity.Warning or ArcInfoBarSeverity.Error || actionCommand is not null
            ? TimeSpan.Zero : TimeSpan.FromSeconds(5));
        if (lifetime < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(duration));
        var bar = new ArcInfoBar
        {
            Title = title, Message = message, Severity = severity, ActionContent = actionContent,
            ActionCommand = actionCommand, ActionCommandParameter = actionParameter
        };
        if (closeButtonLabel is not null) bar.CloseButtonLabel = closeButtonLabel;
        bar.SetResourceReference(StyleProperty, "ArcToastStyle");
        bar.Closed += OnClosed;
        _entries.Add(new Entry(bar, lifetime == TimeSpan.Zero ? null : lifetime));
        Trim();
        EnsureTimer();
        return bar;
    }

    public void Clear()
    {
        VerifyAccess();
        _clearing = true;
        try { foreach (var entry in _entries.ToArray()) Dismiss(entry); }
        finally { _clearing = false; StopTimer(); }
    }

    private void Trim()
    {
        if (_reconciling || _clearing) return;
        _reconciling = true;
        try
        {
            while (true)
            {
                var displayed = _entries.Count(x => x.IsDisplayed);
                var waiting = _entries.FirstOrDefault(x => !x.IsDisplayed);
                if (displayed < MaxVisible && waiting is not null)
                {
                    waiting.IsDisplayed = true;
                    waiting.LastTick = Stopwatch.GetTimestamp();
                    Items.Add(waiting.Bar);
                    continue;
                }
                if (displayed > MaxVisible || (displayed == MaxVisible && waiting is not null))
                {
                    var replaceable = _entries.FirstOrDefault(x => x.IsDisplayed && x.Remaining.HasValue &&
                        x.Bar.ActionCommand is null &&
                        x.Bar.Severity is not (ArcInfoBarSeverity.Warning or ArcInfoBarSeverity.Error) &&
                        !x.Bar.IsMouseOver && !x.Bar.IsKeyboardFocusWithin);
                    if (replaceable is not null) { Dismiss(replaceable); continue; }
                }
                break;
            }
            // Prefer dropping the oldest replaceable waiting message. If all
            // waiting messages are protected, reject the newest rather than
            // displacing older important messages. A rejected bar is closed.
            while (_entries.Count(x => !x.IsDisplayed) > MaxPending)
            {
                var overflow = _entries.FirstOrDefault(x => !x.IsDisplayed && x.Remaining.HasValue &&
                    x.Bar.ActionCommand is null && x.Bar.Severity is not (ArcInfoBarSeverity.Warning or ArcInfoBarSeverity.Error))
                    ?? _entries.Last(x => !x.IsDisplayed);
                Dismiss(overflow);
            }
        }
        finally { _reconciling = false; }
        EnsureTimer();
    }

    private void Dismiss(Entry entry)
    {
        entry.Bar.SetCurrentValue(ArcInfoBar.IsOpenProperty, false);
        // IsOpen might already be false (e.g. host set it before a reentrant callback).
        Remove(entry.Bar);
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (sender is ArcInfoBar bar) Remove(bar);
    }

    private void Remove(ArcInfoBar bar)
    {
        var entry = _entries.FirstOrDefault(x => ReferenceEquals(x.Bar, bar));
        if (entry is null) return;
        bar.Closed -= OnClosed;
        _entries.Remove(entry);
        if (entry.IsDisplayed) Items.Remove(bar);
        if (!_clearing) Trim();
        if (!_entries.Any(x => x.IsDisplayed && x.Remaining.HasValue)) StopTimer();
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsLoaded || !IsVisible || !_entries.Any(x => x.IsDisplayed && x.Remaining.HasValue)) return;
        var now = Stopwatch.GetTimestamp();
        foreach (var entry in _entries) entry.LastTick = now;
        _timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromMilliseconds(150) };
        _timer.Tick += Tick;
        _timer.Start();
    }

    private void Tick(object? sender, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp();
        foreach (var entry in _entries.ToArray())
        {
            var elapsed = Stopwatch.GetElapsedTime(entry.LastTick, now);
            entry.LastTick = now;
            if (!entry.IsDisplayed || entry.Remaining is not TimeSpan remaining || entry.Bar.IsMouseOver || entry.Bar.IsKeyboardFocusWithin) continue;
            remaining -= elapsed;
            entry.Remaining = remaining;
            if (remaining <= TimeSpan.Zero) Dismiss(entry);
        }
    }

    private void StopTimer()
    {
        if (_timer is null) return;
        _timer.Stop();
        _timer.Tick -= Tick;
        _timer = null;
    }
}
