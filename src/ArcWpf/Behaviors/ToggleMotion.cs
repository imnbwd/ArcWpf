using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ArcWpf.Behaviors;

/// <summary>Short, interruptible transitions for ArcWpf switch template parts.</summary>
/// <remarks>Only use on template-owned visuals with no external opacity or transform binding.</remarks>
public static class ToggleMotion
{
    // Match the existing MotionEnter / MotionExit design tokens.
    private static readonly Duration Enter = new(TimeSpan.FromMilliseconds(150));
    private static readonly Duration Exit = new(TimeSpan.FromMilliseconds(100));

    public static readonly DependencyProperty OpacityTargetProperty =
        DependencyProperty.RegisterAttached("OpacityTarget", typeof(double), typeof(ToggleMotion),
            new FrameworkPropertyMetadata(0d, OnOpacityChanged),
            value => value is double d && double.IsFinite(d) && d >= 0 && d <= 1);

    public static double GetOpacityTarget(DependencyObject element) =>
        (double)element.GetValue(OpacityTargetProperty);

    public static void SetOpacityTarget(DependencyObject element, double value) =>
        element.SetValue(OpacityTargetProperty, value);

    public static readonly DependencyProperty OffsetXTargetProperty =
        DependencyProperty.RegisterAttached("OffsetXTarget", typeof(double), typeof(ToggleMotion),
            new FrameworkPropertyMetadata(0d, OnOffsetChanged),
            value => value is double d && double.IsFinite(d));

    public static double GetOffsetXTarget(DependencyObject element) =>
        (double)element.GetValue(OffsetXTargetProperty);

    public static void SetOffsetXTarget(DependencyObject element, double value) =>
        element.SetValue(OffsetXTargetProperty, value);

    private static bool CanAnimate(FrameworkElement element) =>
        element.IsLoaded && element.IsVisible && element.IsEnabled &&
        SystemParameters.ClientAreaAnimation;

    private static void OnOpacityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element) return;
        var target = (double)e.NewValue;
        var current = element.Opacity;
        // Remove the previous clock before updating the base value. A new
        // transition starts from the actual visible value, not the old target.
        element.BeginAnimation(UIElement.OpacityProperty, null);
        element.SetValue(UIElement.OpacityProperty, target);
        if (CanAnimate(element) && Math.Abs(current - target) > 0.001)
            element.BeginAnimation(UIElement.OpacityProperty,
                Transition(current, target, target < current ? Exit : Enter),
                HandoffBehavior.SnapshotAndReplace);
    }

    private static void OnOffsetChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element) return;
        // WPF can freeze template Freezables. Each thumb needs its own transform.
        if (element.RenderTransform is not TranslateTransform transform || transform.IsFrozen)
        {
            transform = element.RenderTransform is TranslateTransform existing
                ? existing.CloneCurrentValue() : new TranslateTransform();
            element.SetValue(UIElement.RenderTransformProperty, transform);
        }
        var target = (double)e.NewValue;
        var current = transform.X;
        transform.BeginAnimation(TranslateTransform.XProperty, null);
        transform.SetValue(TranslateTransform.XProperty, target);
        if (CanAnimate(element) && Math.Abs(current - target) > 0.001)
            transform.BeginAnimation(TranslateTransform.XProperty,
                Transition(current, target, Enter), HandoffBehavior.SnapshotAndReplace);
    }

    private static DoubleAnimation Transition(double from, double to, Duration duration) => new()
    {
        From = from,
        To = to,
        Duration = duration,
        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        // Base values already hold the destination; no persistent animation
        // value, timers, event subscriptions or theme-brush mutation.
        FillBehavior = FillBehavior.Stop
    };
}
