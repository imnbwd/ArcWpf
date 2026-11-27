using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ArcWpf.Controls;

internal partial class ArcMessageBoxWindow : ArcWindow
{
    private readonly ArcMessageBoxOptions _options;
    private readonly ArcMessageBoxResult _dismissResult;
    private readonly ArcMessageBoxResult _defaultResult;
    private Button? _defaultButton;
    private bool _detailsExpanded;

    internal ArcMessageBoxResult Result { get; private set; } = ArcMessageBoxResult.None;

    internal ArcMessageBoxWindow(ArcMessageBoxOptions options)
    {
        _options = options;
        _dismissResult = options.Buttons switch
        {
            ArcMessageBoxButtons.YesNo => ArcMessageBoxResult.No,
            ArcMessageBoxButtons.Ok => ArcMessageBoxResult.None,
            _ => ArcMessageBoxResult.Cancel
        };
        _defaultResult = options.DefaultResult ?? (options.Buttons switch
        {
            ArcMessageBoxButtons.Ok => ArcMessageBoxResult.Ok,
            ArcMessageBoxButtons.OkCancel when !options.Destructive => ArcMessageBoxResult.Ok,
            _ => _dismissResult
        });
        if (!GetActions(options.Buttons).Contains(_defaultResult))
            throw new ArgumentOutOfRangeException(nameof(options),
                "DefaultResult must be one of the buttons shown by the dialog.");

        InitializeComponent();
    }

    internal void InitializePresentation()
    {
        Title = _options.Title;
        MessageText.Text = _options.Message;
        DetailsText.Text = _options.Details ?? string.Empty;
        ConfigureIcon();

        if (!string.IsNullOrWhiteSpace(_options.Details))
        {
            DetailsToggle.Content = _options.ShowDetailsText;
            DetailsToggle.MaxWidth = 320;
            DetailsToggle.Visibility = Visibility.Visible;
        }

        foreach (var result in GetActions(_options.Buttons))
        {
            var isDefault = result == _defaultResult;
            var affirmative = result is ArcMessageBoxResult.Ok or ArcMessageBoxResult.Yes or ArcMessageBoxResult.Retry;
            var style = affirmative && _options.Destructive
                ? "DangerButton" : isDefault ? "PrimaryButton" : "SecondaryButton";
            var button = new Button
            {
                Content = Label(result),
                ContentTemplate = (DataTemplate)FindResource("ArcDialogActionTextTemplate"),
                Tag = result,
                Style = (Style)FindResource(style),
                MinWidth = 88,
                MaxWidth = 320,
                Margin = new Thickness(8, 4, 0, 0),
                IsDefault = isDefault,
                IsCancel = result == _dismissResult && result != _defaultResult
            };
            System.Windows.Automation.AutomationProperties.SetName(button, Label(result));
            button.Click += (_, _) => Complete((ArcMessageBoxResult)button.Tag);
            ActionsHost.Children.Add(button);
            if (isDefault) _defaultButton = button;
        }
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        _defaultButton?.Focus();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Complete(_dismissResult);
            e.Handled = true;
            return;
        }

        base.OnPreviewKeyDown(e);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // X, Alt+F4 and owner-driven close have a deterministic safe result.
        if (Result == ArcMessageBoxResult.None)
            Result = _dismissResult;
        base.OnClosing(e);
    }

    private void Complete(ArcMessageBoxResult selected)
    {
        Result = selected;
        Close();
    }

    private void DetailsToggle_Click(object sender, RoutedEventArgs e)
    {
        _detailsExpanded = !_detailsExpanded;
        DetailsHost.Visibility = _detailsExpanded ? Visibility.Visible : Visibility.Collapsed;
        DetailsToggle.Content = _detailsExpanded ? _options.HideDetailsText : _options.ShowDetailsText;
        System.Windows.Automation.AutomationProperties.SetName(DetailsToggle, DetailsToggle.Content.ToString() ?? string.Empty);
    }

    private void ConfigureIcon()
    {
        if (_options.Icon == ArcMessageBoxIcon.None)
        {
            IconSurface.Visibility = Visibility.Collapsed;
            return;
        }

        var (glyph, background, foreground) = _options.Icon switch
        {
            ArcMessageBoxIcon.Success => ("IconCheck", "SuccessSubtleBrush", "SuccessTextBrush"),
            ArcMessageBoxIcon.Warning => ("IconWarning", "WarningSubtleBrush", "WarningTextBrush"),
            ArcMessageBoxIcon.Error => ("IconClose", "DangerSubtleBrush", "DangerTextBrush"),
            ArcMessageBoxIcon.Question => ("IconQuestion", "InfoSubtleBrush", "InfoTextBrush"),
            _ => ("IconInfo", "InfoSubtleBrush", "InfoTextBrush")
        };
        IconGlyph.Data = (Geometry)FindResource(glyph);
        IconSurface.SetResourceReference(Border.BackgroundProperty, background);
        IconGlyph.SetResourceReference(Shape.StrokeProperty, foreground);
    }

    private string Label(ArcMessageBoxResult result) => result switch
    {
        ArcMessageBoxResult.Ok => _options.OkText,
        ArcMessageBoxResult.Cancel => _options.CancelText,
        ArcMessageBoxResult.Yes => _options.YesText,
        ArcMessageBoxResult.No => _options.NoText,
        ArcMessageBoxResult.Retry => _options.RetryText,
        _ => throw new ArgumentOutOfRangeException(nameof(result))
    };

    private static ArcMessageBoxResult[] GetActions(ArcMessageBoxButtons buttons) => buttons switch
    {
        ArcMessageBoxButtons.Ok => [ArcMessageBoxResult.Ok],
        ArcMessageBoxButtons.OkCancel => [ArcMessageBoxResult.Cancel, ArcMessageBoxResult.Ok],
        ArcMessageBoxButtons.YesNo => [ArcMessageBoxResult.No, ArcMessageBoxResult.Yes],
        ArcMessageBoxButtons.YesNoCancel => [ArcMessageBoxResult.Cancel, ArcMessageBoxResult.No, ArcMessageBoxResult.Yes],
        ArcMessageBoxButtons.RetryCancel => [ArcMessageBoxResult.Cancel, ArcMessageBoxResult.Retry],
        _ => throw new ArgumentOutOfRangeException(nameof(buttons))
    };
}
