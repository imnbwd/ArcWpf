using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ArcWpf.Controls;

/// <summary>
/// Displays a delayed, theme-aware busy layer over arbitrary content without
/// taking over the host's ViewModel or asynchronous operation lifecycle.
/// </summary>
public class ArcLoadingOverlay : ContentControl
{
    private DispatcherTimer? _delayTimer;

    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(ArcLoadingOverlay),
            new PropertyMetadata(false, OnLoadingStateChanged));

    public static readonly DependencyProperty LoadingMessageProperty =
        DependencyProperty.Register(nameof(LoadingMessage), typeof(string), typeof(ArcLoadingOverlay),
            new PropertyMetadata("Loading..."));

    public static readonly DependencyProperty IndicatorSizeProperty =
        ArcLoadingIndicator.IndicatorSizeProperty.AddOwner(typeof(ArcLoadingOverlay),
            new PropertyMetadata(32d));

    public static readonly DependencyProperty BlocksInputProperty =
        DependencyProperty.Register(nameof(BlocksInput), typeof(bool), typeof(ArcLoadingOverlay),
            new PropertyMetadata(true));

    public static readonly DependencyProperty LoadingDelayProperty =
        DependencyProperty.Register(nameof(LoadingDelay), typeof(TimeSpan), typeof(ArcLoadingOverlay),
            new PropertyMetadata(TimeSpan.FromMilliseconds(150), OnLoadingStateChanged), IsValidDelay);

    private static readonly DependencyPropertyKey IsShowingPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsShowing), typeof(bool), typeof(ArcLoadingOverlay),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsShowingProperty = IsShowingPropertyKey.DependencyProperty;

    static ArcLoadingOverlay()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcLoadingOverlay),
            new FrameworkPropertyMetadata(typeof(ArcLoadingOverlay)));
    }

    public ArcLoadingOverlay()
    {
        Loaded += (_, _) => SynchronizeLoadingState();
        Unloaded += (_, _) => HideAndCancel();
        IsVisibleChanged += (_, _) => SynchronizeLoadingState();
    }

    /// <summary>The source busy state; blocks interaction immediately when BlocksInput is true.</summary>
    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>Host-localizable status text shown alongside the spinner.</summary>
    public string LoadingMessage
    {
        get => (string)GetValue(LoadingMessageProperty);
        set => SetValue(LoadingMessageProperty, value);
    }

    public double IndicatorSize
    {
        get => (double)GetValue(IndicatorSizeProperty);
        set => SetValue(IndicatorSizeProperty, value);
    }

    /// <summary>Disable hosted content and intercept pointer input while loading.</summary>
    public bool BlocksInput
    {
        get => (bool)GetValue(BlocksInputProperty);
        set => SetValue(BlocksInputProperty, value);
    }

    /// <summary>Delay the visual busy layer to prevent flashing on fast operations.</summary>
    public TimeSpan LoadingDelay
    {
        get => (TimeSpan)GetValue(LoadingDelayProperty);
        set => SetValue(LoadingDelayProperty, value);
    }

    /// <summary>Actual busy-layer visibility, after the optional delay (read-only).</summary>
    public bool IsShowing => (bool)GetValue(IsShowingProperty);

    private static bool IsValidDelay(object value) =>
        value is TimeSpan delay && delay >= TimeSpan.Zero && delay <= TimeSpan.FromSeconds(10);

    private static void OnLoadingStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ArcLoadingOverlay)d).SynchronizeLoadingState();

    private void SynchronizeLoadingState()
    {
        CancelDelay();
        if (!IsLoading || !IsLoaded || !IsVisible)
        {
            SetValue(IsShowingPropertyKey, false);
            return;
        }

        // Changing the delay while already shown must not make the layer flicker.
        if (IsShowing)
            return;

        if (LoadingDelay == TimeSpan.Zero)
        {
            SetValue(IsShowingPropertyKey, true);
            return;
        }

        _delayTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = LoadingDelay
        };
        _delayTimer.Tick += OnDelayElapsed;
        _delayTimer.Start();
    }

    private void OnDelayElapsed(object? sender, EventArgs e)
    {
        CancelDelay();
        if (IsLoading && IsLoaded && IsVisible)
            SetValue(IsShowingPropertyKey, true);
    }

    private void HideAndCancel()
    {
        CancelDelay();
        SetValue(IsShowingPropertyKey, false);
    }

    private void CancelDelay()
    {
        if (_delayTimer is null)
            return;
        _delayTimer.Stop();
        _delayTimer.Tick -= OnDelayElapsed;
        _delayTimer = null;
    }
}
