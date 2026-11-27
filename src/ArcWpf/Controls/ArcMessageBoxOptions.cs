namespace ArcWpf.Controls;

/// <summary>The semantic glyph and color used in an ArcWpf message dialog.</summary>
public enum ArcMessageBoxIcon { None, Information, Success, Warning, Error, Question }

/// <summary>The set of actions exposed by a message dialog.</summary>
public enum ArcMessageBoxButtons { Ok, OkCancel, YesNo, YesNoCancel, RetryCancel }

/// <summary>The action selected by the user, or None when an OK-only dialog is dismissed.</summary>
public enum ArcMessageBoxResult { None, Ok, Cancel, Yes, No, Retry }

/// <summary>
/// Host-localizable options for a modal message dialog. Set Destructive for
/// irreversible confirmations to use danger styling on the affirmative action.
/// </summary>
public sealed class ArcMessageBoxOptions
{
    public required string Message { get; init; }
    public string Title { get; init; } = "Message";
    public ArcMessageBoxIcon Icon { get; init; } = ArcMessageBoxIcon.Information;
    public ArcMessageBoxButtons Buttons { get; init; } = ArcMessageBoxButtons.Ok;
    public ArcMessageBoxResult? DefaultResult { get; init; }
    public bool Destructive { get; init; }
    public string? Details { get; init; }

    // Strings are provided by the host's localization service when necessary.
    public string OkText { get; init; } = "OK";
    public string CancelText { get; init; } = "Cancel";
    public string YesText { get; init; } = "Yes";
    public string NoText { get; init; } = "No";
    public string RetryText { get; init; } = "Retry";
    public string ShowDetailsText { get; init; } = "Show details";
    public string HideDetailsText { get; init; } = "Hide details";
}
