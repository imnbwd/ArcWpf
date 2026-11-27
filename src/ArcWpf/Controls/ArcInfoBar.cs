using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using ArcWpf.Behaviors;

namespace ArcWpf.Controls;

public enum ArcInfoBarSeverity { Information, Success, Warning, Error }

/// <summary>Non-modal, inline feedback with an optional host action and dismissal.</summary>
[TemplatePart(Name = "PART_Close", Type = typeof(Button))]
public class ArcInfoBar : Control
{
    private Button? _close;

    static ArcInfoBar() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcInfoBar),
        new FrameworkPropertyMetadata(typeof(ArcInfoBar)));

    public ArcInfoBar()
    {
        Loaded += (_, _) => Announce();
        IsVisibleChanged += (_, _) => { if (IsVisible) Announce(); };
    }

    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(nameof(IsOpen),
        typeof(bool), typeof(ArcInfoBar), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnOpenChanged));
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }

    public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(nameof(Severity),
        typeof(ArcInfoBarSeverity), typeof(ArcInfoBar), new PropertyMetadata(ArcInfoBarSeverity.Information, OnContentChanged),
        v => Enum.IsDefined((ArcInfoBarSeverity)v));
    public ArcInfoBarSeverity Severity { get => (ArcInfoBarSeverity)GetValue(SeverityProperty); set => SetValue(SeverityProperty, value); }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title),
        typeof(string), typeof(ArcInfoBar), new PropertyMetadata(string.Empty, OnContentChanged));
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(nameof(Message),
        typeof(string), typeof(ArcInfoBar), new PropertyMetadata(string.Empty, OnContentChanged));
    public string Message { get => (string)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }

    public static readonly DependencyProperty IsClosableProperty = DependencyProperty.Register(nameof(IsClosable),
        typeof(bool), typeof(ArcInfoBar), new PropertyMetadata(true));
    public bool IsClosable { get => (bool)GetValue(IsClosableProperty); set => SetValue(IsClosableProperty, value); }

    public static readonly DependencyProperty CloseButtonLabelProperty = DependencyProperty.Register(nameof(CloseButtonLabel),
        typeof(string), typeof(ArcInfoBar), new PropertyMetadata("Dismiss notification"));
    public string CloseButtonLabel { get => (string)GetValue(CloseButtonLabelProperty); set => SetValue(CloseButtonLabelProperty, value); }

    public static readonly DependencyProperty ActionContentProperty = DependencyProperty.Register(nameof(ActionContent),
        typeof(object), typeof(ArcInfoBar));
    public object? ActionContent { get => GetValue(ActionContentProperty); set => SetValue(ActionContentProperty, value); }

    public static readonly DependencyProperty ActionCommandProperty = DependencyProperty.Register(nameof(ActionCommand),
        typeof(ICommand), typeof(ArcInfoBar));
    public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }

    public static readonly DependencyProperty ActionCommandParameterProperty = DependencyProperty.Register(nameof(ActionCommandParameter),
        typeof(object), typeof(ArcInfoBar));
    public object? ActionCommandParameter { get => GetValue(ActionCommandParameterProperty); set => SetValue(ActionCommandParameterProperty, value); }

    public event EventHandler? Closed;

    public override void OnApplyTemplate()
    {
        if (_close is not null) _close.Click -= CloseClick;
        base.OnApplyTemplate();
        _close = GetTemplateChild("PART_Close") as Button;
        if (_close is not null) _close.Click += CloseClick;
    }

    private void CloseClick(object sender, RoutedEventArgs e)
    {
        if (!IsClosable) return;
        var recovery = FocusRecovery.Capture(this, _close);
        SetCurrentValue(IsOpenProperty, false);
        recovery?.Invoke();
    }

    private static void OnOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var bar = (ArcInfoBar)d;
        if ((bool)e.NewValue) bar.Announce();
        else bar.Closed?.Invoke(bar, EventArgs.Empty);
    }
    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ArcInfoBar)d).Announce();

    private void Announce()
    {
        LiveRegion.Announce(this, () => IsOpen);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new InfoBarPeer(this);

    private sealed class InfoBarPeer(ArcInfoBar owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(ArcInfoBar);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrWhiteSpace(name) ? $"{owner.Title} {owner.Message}".Trim() : name;
        }
    }
}
