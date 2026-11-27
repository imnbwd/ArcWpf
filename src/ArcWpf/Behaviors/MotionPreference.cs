using System.ComponentModel;
using System.Windows;

namespace ArcWpf.Behaviors;

/// <summary>Opt-in observation for template animations that run continuously.</summary>
public static class MotionPreference
{
    public static readonly DependencyProperty ObserveProperty = DependencyProperty.RegisterAttached(
        "Observe", typeof(bool), typeof(MotionPreference), new PropertyMetadata(false, OnObserveChanged));
    public static bool GetObserve(DependencyObject d) => (bool)d.GetValue(ObserveProperty);
    public static void SetObserve(DependencyObject d, bool value) => d.SetValue(ObserveProperty, value);

    private static readonly DependencyPropertyKey IsAllowedPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsAllowed", typeof(bool), typeof(MotionPreference), new PropertyMetadata(false));
    public static readonly DependencyProperty IsAllowedProperty = IsAllowedPropertyKey.DependencyProperty;
    public static bool GetIsAllowed(DependencyObject d) => (bool)d.GetValue(IsAllowedProperty);

    private static readonly DependencyProperty ObserverProperty = DependencyProperty.RegisterAttached(
        "Observer", typeof(Observer), typeof(MotionPreference));

    private static void OnObserveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        if ((bool)e.NewValue)
            element.SetValue(ObserverProperty, new Observer(element));
        else if (element.GetValue(ObserverProperty) is Observer observer)
        {
            observer.Dispose();
            element.ClearValue(ObserverProperty);
        }
    }

    private sealed class Observer
    {
        private readonly FrameworkElement _element;
        private bool _subscribed;
        public Observer(FrameworkElement element)
        {
            _element = element;
            element.Loaded += Loaded;
            element.Unloaded += Unloaded;
            element.IsVisibleChanged += Changed;
            element.IsEnabledChanged += Changed;
            if (element.IsLoaded) Loaded(element, new RoutedEventArgs());
        }
        private void Loaded(object sender, RoutedEventArgs e)
        {
            if (!_subscribed) { SystemParameters.StaticPropertyChanged += SystemChanged; _subscribed = true; }
            Update();
        }
        private void Unloaded(object sender, RoutedEventArgs e) { Unsubscribe(); Update(); }
        private void Changed(object sender, DependencyPropertyChangedEventArgs e) => Update();
        private void SystemChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != nameof(SystemParameters.ClientAreaAnimation)) return;
            if (_element.Dispatcher.CheckAccess()) Update();
            else _element.Dispatcher.BeginInvoke(new Action(Update));
        }
        private void Update() => _element.SetValue(IsAllowedPropertyKey, _subscribed && _element.IsLoaded &&
            _element.IsVisible && _element.IsEnabled && SystemParameters.ClientAreaAnimation);
        private void Unsubscribe()
        {
            if (!_subscribed) return;
            SystemParameters.StaticPropertyChanged -= SystemChanged;
            _subscribed = false;
        }
        public void Dispose()
        {
            Unsubscribe();
            _element.Loaded -= Loaded; _element.Unloaded -= Unloaded;
            _element.IsVisibleChanged -= Changed; _element.IsEnabledChanged -= Changed;
            Update();
        }
    }
}
