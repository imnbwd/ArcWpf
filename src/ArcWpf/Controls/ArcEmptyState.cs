using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ArcWpf.Controls;

/// <summary>Reusable empty, no-results and recoverable-error presentation; the host owns the state.</summary>
public class ArcEmptyState : ContentControl
{
    static ArcEmptyState() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcEmptyState),
        new FrameworkPropertyMetadata(typeof(ArcEmptyState)));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title),
        typeof(string), typeof(ArcEmptyState), new PropertyMetadata(string.Empty));
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description),
        typeof(string), typeof(ArcEmptyState), new PropertyMetadata(string.Empty));
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon),
        typeof(Geometry), typeof(ArcEmptyState));
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public static readonly DependencyProperty ActionContentProperty = DependencyProperty.Register(nameof(ActionContent),
        typeof(object), typeof(ArcEmptyState));
    public object? ActionContent { get => GetValue(ActionContentProperty); set => SetValue(ActionContentProperty, value); }

    public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(nameof(ActionCommand),
        typeof(ICommand), typeof(ArcEmptyState));
    public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

    public static readonly DependencyProperty ActionCommandParameterProperty = DependencyProperty.Register(nameof(ActionCommandParameter),
        typeof(object), typeof(ArcEmptyState));
    public object? ActionCommandParameter { get => GetValue(ActionCommandParameterProperty); set => SetValue(ActionCommandParameterProperty, value); }
}
