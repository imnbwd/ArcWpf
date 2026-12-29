using System.Windows;
using System.Windows.Media;

namespace ArcWpf.Behaviors;

// Per-variant brushes for the shared button chrome, so one template serves every tone.
public static class ChromeAssist
{
    // Reflects the effective palette, not a separate user preference.
    public static readonly DependencyProperty IsHighContrastProperty = DependencyProperty.RegisterAttached(
        "IsHighContrast", typeof(bool), typeof(ChromeAssist), new FrameworkPropertyMetadata(false));
    public static bool GetIsHighContrast(DependencyObject element) => (bool)element.GetValue(IsHighContrastProperty);
    public static void SetIsHighContrast(DependencyObject element, bool value) => element.SetValue(IsHighContrastProperty, value);

    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.RegisterAttached(
            "HoverBackground",
            typeof(Brush),
            typeof(ChromeAssist),
            new FrameworkPropertyMetadata(null));

    public static Brush? GetHoverBackground(DependencyObject element) =>
        (Brush?)element.GetValue(HoverBackgroundProperty);

    public static void SetHoverBackground(DependencyObject element, Brush? value) =>
        element.SetValue(HoverBackgroundProperty, value);

    public static readonly DependencyProperty PressedBackgroundProperty =
        DependencyProperty.RegisterAttached("PressedBackground", typeof(Brush), typeof(ChromeAssist),
            new FrameworkPropertyMetadata(null));

    public static Brush? GetPressedBackground(DependencyObject element) =>
        (Brush?)element.GetValue(PressedBackgroundProperty);

    public static void SetPressedBackground(DependencyObject element, Brush? value) =>
        element.SetValue(PressedBackgroundProperty, value);

    // State overlays must match the inner curve of the chrome outline.
    // Ghost buttons use a zero border and keep the full RadiusSmall curve.
    public static readonly DependencyProperty StateCornerRadiusProperty =
        DependencyProperty.RegisterAttached(
            "StateCornerRadius",
            typeof(CornerRadius),
            typeof(ChromeAssist),
            new FrameworkPropertyMetadata(new CornerRadius()));

    public static CornerRadius GetStateCornerRadius(DependencyObject element) =>
        (CornerRadius)element.GetValue(StateCornerRadiusProperty);

    public static void SetStateCornerRadius(DependencyObject element, CornerRadius value) =>
        element.SetValue(StateCornerRadiusProperty, value);

    public static readonly DependencyProperty FocusBrushProperty =
        DependencyProperty.RegisterAttached(
            "FocusBrush",
            typeof(Brush),
            typeof(ChromeAssist),
            new FrameworkPropertyMetadata(null));

    public static Brush? GetFocusBrush(DependencyObject element) =>
        (Brush?)element.GetValue(FocusBrushProperty);

    public static void SetFocusBrush(DependencyObject element, Brush? value) =>
        element.SetValue(FocusBrushProperty, value);

    public static readonly DependencyProperty HoverForegroundProperty =
        DependencyProperty.RegisterAttached(
            "HoverForeground",
            typeof(Brush),
            typeof(ChromeAssist),
            new FrameworkPropertyMetadata(null));

    public static Brush? GetHoverForeground(DependencyObject element) =>
        (Brush?)element.GetValue(HoverForegroundProperty);

    public static void SetHoverForeground(DependencyObject element, Brush? value) =>
        element.SetValue(HoverForegroundProperty, value);
}
