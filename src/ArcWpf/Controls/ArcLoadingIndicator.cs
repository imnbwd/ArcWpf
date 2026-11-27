using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation.Peers;
using System.Windows.Automation;
using ArcWpf.Behaviors;

namespace ArcWpf.Controls;

/// <summary>
/// An indeterminate, theme-aware loading indicator. Bind IsActive to the
/// operation's busy state; supply a localized Message when text is useful.
/// </summary>
public class ArcLoadingIndicator : Control
{
    private bool _listeningForSystemChanges;

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(ArcLoadingIndicator),
            new PropertyMetadata(true, OnStatusChanged));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(ArcLoadingIndicator),
            new PropertyMetadata(string.Empty, OnStatusChanged));

    public static readonly DependencyProperty IndicatorSizeProperty =
        DependencyProperty.Register(nameof(IndicatorSize), typeof(double), typeof(ArcLoadingIndicator),
            new PropertyMetadata(24d), IsValidSize);

    public static readonly DependencyProperty IsAnimatedProperty =
        DependencyProperty.Register(nameof(IsAnimated), typeof(bool), typeof(ArcLoadingIndicator),
            new PropertyMetadata(true, OnAnimationSettingChanged));

    private static readonly DependencyPropertyKey IsAnimationAllowedPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsAnimationAllowed), typeof(bool), typeof(ArcLoadingIndicator),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsAnimationAllowedProperty =
        IsAnimationAllowedPropertyKey.DependencyProperty;

    static ArcLoadingIndicator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcLoadingIndicator),
            new FrameworkPropertyMetadata(typeof(ArcLoadingIndicator)));
    }

    public ArcLoadingIndicator()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += (_, _) => Announce();
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <summary>Spinner diameter in device-independent pixels (8–128, default 24).</summary>
    public double IndicatorSize
    {
        get => (double)GetValue(IndicatorSizeProperty);
        set => SetValue(IndicatorSizeProperty, value);
    }

    /// <summary>
    /// A host-level animation opt-out. Windows' reduced-animation preference
    /// is respected independently, including changes made while the app is open.
    /// </summary>
    public bool IsAnimated
    {
        get => (bool)GetValue(IsAnimatedProperty);
        set => SetValue(IsAnimatedProperty, value);
    }

    public bool IsAnimationAllowed => (bool)GetValue(IsAnimationAllowedProperty);

    private static bool IsValidSize(object value) =>
        value is double size && double.IsFinite(size) && size >= 8 && size <= 128;

    private static void OnAnimationSettingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ArcLoadingIndicator)d).UpdateAnimationAvailability();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_listeningForSystemChanges)
        {
            SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
            _listeningForSystemChanges = true;
        }
        UpdateAnimationAvailability();
        Announce();
    }

    private static void OnStatusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ArcLoadingIndicator)d).Announce();

    private void Announce() => LiveRegion.Announce(this, () => IsActive && !string.IsNullOrWhiteSpace(AutomationProperties.GetName(this)));

    protected override AutomationPeer OnCreateAutomationPeer() => new LoadingPeer(this);
    private sealed class LoadingPeer(ArcLoadingIndicator owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(ArcLoadingIndicator);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        protected override bool IsControlElementCore() => owner.IsActive && base.IsControlElementCore();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_listeningForSystemChanges)
        {
            SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
            _listeningForSystemChanges = false;
        }
        SetValue(IsAnimationAllowedPropertyKey, false);
    }

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName) ||
            e.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            UpdateAnimationAvailability();
    }

    private void UpdateAnimationAvailability() =>
        SetValue(IsAnimationAllowedPropertyKey,
            IsLoaded && IsAnimated && SystemParameters.ClientAreaAnimation);
}
