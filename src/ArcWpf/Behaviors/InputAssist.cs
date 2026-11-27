using System.Windows;
using System.Windows.Controls;

namespace ArcWpf.Behaviors;

public static class InputAssist
{
    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.RegisterAttached(
            "Placeholder",
            typeof(string),
            typeof(InputAssist),
            new FrameworkPropertyMetadata(string.Empty));

    public static string GetPlaceholder(DependencyObject element) =>
        (string)element.GetValue(PlaceholderProperty);

    public static void SetPlaceholder(DependencyObject element, string value) =>
        element.SetValue(PlaceholderProperty, value);

    public static readonly DependencyProperty IsInvalidProperty =
        DependencyProperty.RegisterAttached(
            "IsInvalid",
            typeof(bool),
            typeof(InputAssist),
            new FrameworkPropertyMetadata(false));

    public static bool GetIsInvalid(DependencyObject element) =>
        (bool)element.GetValue(IsInvalidProperty);

    public static void SetIsInvalid(DependencyObject element, bool value) =>
        element.SetValue(IsInvalidProperty, value);

    public static readonly DependencyProperty IsEmptyProperty =
        DependencyProperty.RegisterAttached(
            "IsEmpty",
            typeof(bool),
            typeof(InputAssist),
            new FrameworkPropertyMetadata(true));

    public static bool GetIsEmpty(DependencyObject element) =>
        (bool)element.GetValue(IsEmptyProperty);

    public static void SetIsEmpty(DependencyObject element, bool value) =>
        element.SetValue(IsEmptyProperty, value);

    // Track only empty/non-empty state for placeholder visibility. Never copy the password into a string DP.
    public static readonly DependencyProperty TrackPasswordProperty =
        DependencyProperty.RegisterAttached(
            "TrackPassword",
            typeof(bool),
            typeof(InputAssist),
            new PropertyMetadata(false, OnTrackPasswordChanged));

    public static bool GetTrackPassword(DependencyObject element) =>
        (bool)element.GetValue(TrackPasswordProperty);

    public static void SetTrackPassword(DependencyObject element, bool value) =>
        element.SetValue(TrackPasswordProperty, value);

    private static void OnTrackPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not PasswordBox box)
            return;

        // Idempotent subscription: false detaches, true attaches once.
        box.PasswordChanged -= OnPasswordChanged;
        if (e.NewValue is true)
        {
            box.PasswordChanged += OnPasswordChanged;
            UpdatePasswordIsEmpty(box);
        }
    }

    private static void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox box)
            UpdatePasswordIsEmpty(box);
    }

    private static void UpdatePasswordIsEmpty(PasswordBox box) =>
        SetIsEmpty(box, box.Password.Length == 0);
}

