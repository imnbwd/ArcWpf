using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ArcWpf.Controls;

/// <summary>A settings row with a native header, optional icon and content slot, and a separate action.</summary>
public class ArcSettingsCard : HeaderedContentControl
{
    static ArcSettingsCard() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcSettingsCard),
        new FrameworkPropertyMetadata(typeof(ArcSettingsCard)));

    public ArcSettingsCard() => SizeChanged += (_, _) => UpdateLayoutMode();

    public static readonly DependencyProperty CompactThresholdProperty = DependencyProperty.Register(nameof(CompactThreshold),
        typeof(double), typeof(ArcSettingsCard), new PropertyMetadata(360d, (d, _) => ((ArcSettingsCard)d).UpdateLayoutMode()),
        v => v is double width && double.IsFinite(width) && width >= 0);
    /// <summary>Use stacked layout below this width in DIP; zero disables automatic stacking.</summary>
    public double CompactThreshold { get => (double)GetValue(CompactThresholdProperty); set => SetValue(CompactThresholdProperty, value); }

    private static readonly DependencyPropertyKey IsCompactPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsCompact),
        typeof(bool), typeof(ArcSettingsCard), new PropertyMetadata(false));
    public static readonly DependencyProperty IsCompactProperty = IsCompactPropertyKey.DependencyProperty;
    public bool IsCompact => (bool)GetValue(IsCompactProperty);

    private void UpdateLayoutMode() => SetValue(IsCompactPropertyKey,
        ActualWidth > 0 && CompactThreshold > 0 && ActualWidth < CompactThreshold);

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description),
        typeof(string), typeof(ArcSettingsCard), new PropertyMetadata(string.Empty));
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon),
        typeof(Geometry), typeof(ArcSettingsCard));
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public static readonly DependencyProperty ActionContentProperty = DependencyProperty.Register(nameof(ActionContent),
        typeof(object), typeof(ArcSettingsCard));
    public object? ActionContent { get => GetValue(ActionContentProperty); set => SetValue(ActionContentProperty, value); }

    public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(nameof(ActionCommand),
        typeof(ICommand), typeof(ArcSettingsCard));
    public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

    public static readonly DependencyProperty ActionCommandParameterProperty = DependencyProperty.Register(nameof(ActionCommandParameter),
        typeof(object), typeof(ArcSettingsCard));
    public object? ActionCommandParameter { get => GetValue(ActionCommandParameterProperty); set => SetValue(ActionCommandParameterProperty, value); }

    public static readonly DependencyProperty ActionLabelProperty = DependencyProperty.Register(nameof(ActionLabel),
        typeof(string), typeof(ArcSettingsCard), new PropertyMetadata("Open settings"));
    public string ActionLabel { get => (string)GetValue(ActionLabelProperty); set => SetValue(ActionLabelProperty, value); }
}
