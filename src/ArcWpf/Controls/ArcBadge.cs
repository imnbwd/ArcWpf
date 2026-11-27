using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ArcWpf.Behaviors;

namespace ArcWpf.Controls;

public enum ArcBadgeTone { Neutral, Accent, Information, Success, Warning, Error }

/// <summary>Compact, non-interactive status or count.</summary>
public class ArcBadge : ContentControl
{
    static ArcBadge() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcBadge),
        new FrameworkPropertyMetadata(typeof(ArcBadge)));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(nameof(Tone),
        typeof(ArcBadgeTone), typeof(ArcBadge), new PropertyMetadata(ArcBadgeTone.Neutral),
        v => Enum.IsDefined((ArcBadgeTone)v));
    public ArcBadgeTone Tone { get => (ArcBadgeTone)GetValue(ToneProperty); set => SetValue(ToneProperty, value); }
}

/// <summary>A badge with an optional remove command. The host owns collection mutation.</summary>
[TemplatePart(Name = "PART_Remove", Type = typeof(Button))]
public class ArcTag : ArcBadge
{
    private Button? _remove;

    static ArcTag() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcTag),
        new FrameworkPropertyMetadata(typeof(ArcTag)));

    public static readonly DependencyProperty IsRemovableProperty = DependencyProperty.Register(nameof(IsRemovable),
        typeof(bool), typeof(ArcTag), new PropertyMetadata(false));
    public bool IsRemovable { get => (bool)GetValue(IsRemovableProperty); set => SetValue(IsRemovableProperty, value); }

    public static readonly DependencyProperty RemoveCommandProperty = DependencyProperty.Register(nameof(RemoveCommand),
        typeof(ICommand), typeof(ArcTag));
    public ICommand? RemoveCommand { get => (ICommand?)GetValue(RemoveCommandProperty); set => SetValue(RemoveCommandProperty, value); }

    public static readonly DependencyProperty RemoveCommandParameterProperty = DependencyProperty.Register(nameof(RemoveCommandParameter),
        typeof(object), typeof(ArcTag));
    public object? RemoveCommandParameter { get => GetValue(RemoveCommandParameterProperty); set => SetValue(RemoveCommandParameterProperty, value); }

    public static readonly DependencyProperty RemoveLabelProperty = DependencyProperty.Register(nameof(RemoveLabel),
        typeof(string), typeof(ArcTag), new PropertyMetadata("Remove tag"));
    public string RemoveLabel { get => (string)GetValue(RemoveLabelProperty); set => SetValue(RemoveLabelProperty, value); }

    public event RoutedEventHandler? RemoveRequested;

    public override void OnApplyTemplate()
    {
        if (_remove is not null) _remove.Click -= OnRemove;
        base.OnApplyTemplate();
        _remove = GetTemplateChild("PART_Remove") as Button;
        if (_remove is not null) _remove.Click += OnRemove;
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        if (!IsRemovable || !IsEnabled) return;
        // Predict a neighboring focus target before the host mutates its collection.
        var recovery = FocusRecovery.Capture(this, _remove);
        RemoveRequested?.Invoke(this, e);
        recovery?.Invoke();
    }
}
