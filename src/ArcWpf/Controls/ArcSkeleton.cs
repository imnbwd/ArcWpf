using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace ArcWpf.Controls;

public enum ArcSkeletonShape { Rectangle, Circle }

/// <summary>Non-interactive loading placeholder, with optional reduced-motion-aware pulse.</summary>
public class ArcSkeleton : Control
{
    private bool _subscribed;

    static ArcSkeleton() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcSkeleton),
        new FrameworkPropertyMetadata(typeof(ArcSkeleton)));

    public ArcSkeleton()
    {
        Loaded += (_, _) =>
        {
            if (!_subscribed) { SystemParameters.StaticPropertyChanged += OnSystemChanged; _subscribed = true; }
            UpdateAnimation();
        };
        Unloaded += (_, _) =>
        {
            if (_subscribed) { SystemParameters.StaticPropertyChanged -= OnSystemChanged; _subscribed = false; }
            SetValue(IsAnimationAllowedPropertyKey, false);
        };
        IsVisibleChanged += (_, _) => UpdateAnimation();
    }

    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(nameof(Shape),
        typeof(ArcSkeletonShape), typeof(ArcSkeleton), new PropertyMetadata(ArcSkeletonShape.Rectangle),
        v => Enum.IsDefined((ArcSkeletonShape)v));
    public ArcSkeletonShape Shape { get => (ArcSkeletonShape)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    public static readonly DependencyProperty IsAnimatedProperty = DependencyProperty.Register(nameof(IsAnimated),
        typeof(bool), typeof(ArcSkeleton), new PropertyMetadata(true, (d, _) => ((ArcSkeleton)d).UpdateAnimation()));
    public bool IsAnimated { get => (bool)GetValue(IsAnimatedProperty); set => SetValue(IsAnimatedProperty, value); }

    private static readonly DependencyPropertyKey IsAnimationAllowedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsAnimationAllowed),
        typeof(bool), typeof(ArcSkeleton), new PropertyMetadata(false));
    public static readonly DependencyProperty IsAnimationAllowedProperty = IsAnimationAllowedPropertyKey.DependencyProperty;
    public bool IsAnimationAllowed => (bool)GetValue(IsAnimationAllowedProperty);

    private void OnSystemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != nameof(SystemParameters.ClientAreaAnimation)) return;
        if (Dispatcher.CheckAccess()) UpdateAnimation();
        else Dispatcher.BeginInvoke(new Action(UpdateAnimation));
    }

    private void UpdateAnimation() => SetValue(IsAnimationAllowedPropertyKey,
        _subscribed && IsLoaded && IsVisible && IsAnimated && SystemParameters.ClientAreaAnimation);
}
