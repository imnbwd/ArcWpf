using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Automation.Peers;
using ArcWpf.Behaviors;

namespace ArcWpf.Controls;

/// <summary>Culture-aware decimal input; invalid drafts never replace the committed value.</summary>
[TemplatePart(Name = "PART_Editor", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Decrease", Type = typeof(RepeatButton))]
[TemplatePart(Name = "PART_Increase", Type = typeof(RepeatButton))]
public class ArcNumberBox : Control
{
    private TextBox? _editor;
    private RepeatButton? _decrease, _increase;
    private bool _updatingText, _dirty, _composing, _showErrors;

    static ArcNumberBox() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcNumberBox),
        new FrameworkPropertyMetadata(typeof(ArcNumberBox)));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value),
        typeof(decimal), typeof(ArcNumberBox), new FrameworkPropertyMetadata(0m,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValueToRange));
    public decimal Value { get => (decimal)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum),
        typeof(decimal), typeof(ArcNumberBox), new PropertyMetadata(decimal.MinValue, OnMinimumChanged));
    public decimal Minimum { get => (decimal)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum),
        typeof(decimal), typeof(ArcNumberBox), new PropertyMetadata(decimal.MaxValue, OnRangeChanged, CoerceMaximum));
    public decimal Maximum { get => (decimal)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(nameof(Step),
        typeof(decimal), typeof(ArcNumberBox), new PropertyMetadata(1m), v => (decimal)v > 0m);
    public decimal Step { get => (decimal)GetValue(StepProperty); set => SetValue(StepProperty, value); }

    public static readonly DependencyProperty DecimalPlacesProperty = DependencyProperty.Register(nameof(DecimalPlaces),
        typeof(int), typeof(ArcNumberBox), new PropertyMetadata(-1, OnFormatChanged), v => (int)v >= -1 && (int)v <= 28);
    /// <summary>-1 uses general decimal formatting; 0–28 sets minimum display decimals without hiding significant digits.</summary>
    public int DecimalPlaces { get => (int)GetValue(DecimalPlacesProperty); set => SetValue(DecimalPlacesProperty, value); }

    public static readonly DependencyProperty CultureProperty = DependencyProperty.Register(nameof(Culture),
        typeof(CultureInfo), typeof(ArcNumberBox), new PropertyMetadata(null, OnCultureChanged));
    /// <summary>Optional parsing/formatting culture; null uses the current UI thread's culture.</summary>
    public CultureInfo? Culture { get => (CultureInfo?)GetValue(CultureProperty); set => SetValue(CultureProperty, value); }
    private CultureInfo EffectiveCulture => Culture ?? CultureInfo.CurrentCulture;

    private static void OnCultureChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ArcNumberBox)d;
        // Discard an uncommitted draft rather than reinterpreting it under a different locale.
        box.ResetDraft();
    }

    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly),
        typeof(bool), typeof(ArcNumberBox), new PropertyMetadata(false, OnReadOnlyChanged));
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

    public static readonly DependencyProperty IncreaseLabelProperty = DependencyProperty.Register(nameof(IncreaseLabel),
        typeof(string), typeof(ArcNumberBox), new PropertyMetadata("Increase value"));
    public string IncreaseLabel { get => (string)GetValue(IncreaseLabelProperty); set => SetValue(IncreaseLabelProperty, value); }
    public static readonly DependencyProperty DecreaseLabelProperty = DependencyProperty.Register(nameof(DecreaseLabel),
        typeof(string), typeof(ArcNumberBox), new PropertyMetadata("Decrease value"));
    public string DecreaseLabel { get => (string)GetValue(DecreaseLabelProperty); set => SetValue(DecreaseLabelProperty, value); }
    public static readonly DependencyProperty InvalidTextMessageProperty = DependencyProperty.Register(nameof(InvalidTextMessage),
        typeof(string), typeof(ArcNumberBox), new PropertyMetadata("Enter a number within the allowed range."));
    public string InvalidTextMessage { get => (string)GetValue(InvalidTextMessageProperty); set => SetValue(InvalidTextMessageProperty, value); }

    private static readonly DependencyPropertyKey HasInvalidTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(HasInvalidText),
        typeof(bool), typeof(ArcNumberBox), new PropertyMetadata(false));
    public static readonly DependencyProperty HasInvalidTextProperty = HasInvalidTextPropertyKey.DependencyProperty;
    public bool HasInvalidText => (bool)GetValue(HasInvalidTextProperty);

    private static readonly DependencyPropertyKey ShowInvalidTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ShowInvalidText), typeof(bool), typeof(ArcNumberBox), new PropertyMetadata(false, OnInvalidChanged));
    public static readonly DependencyProperty ShowInvalidTextProperty = ShowInvalidTextPropertyKey.DependencyProperty;
    /// <summary>Whether the invalid draft should receive visible feedback after a commit attempt.</summary>
    public bool ShowInvalidText => (bool)GetValue(ShowInvalidTextProperty);

    private static readonly DependencyPropertyKey CanIncreasePropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanIncrease),
        typeof(bool), typeof(ArcNumberBox), new PropertyMetadata(true));
    public static readonly DependencyProperty CanIncreaseProperty = CanIncreasePropertyKey.DependencyProperty;
    public bool CanIncrease => (bool)GetValue(CanIncreaseProperty);

    private static readonly DependencyPropertyKey CanDecreasePropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanDecrease),
        typeof(bool), typeof(ArcNumberBox), new PropertyMetadata(true));
    public static readonly DependencyProperty CanDecreaseProperty = CanDecreasePropertyKey.DependencyProperty;
    public bool CanDecrease => (bool)GetValue(CanDecreaseProperty);

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (ReferenceEquals(e.NewFocus, this))
        {
            ApplyTemplate();
            _editor?.Focus();
        }
    }

    public override void OnApplyTemplate()
    {
        if (_editor is not null)
        {
            _editor.TextChanged -= EditorTextChanged;
            _editor.PreviewKeyDown -= EditorKeyDown;
            _editor.LostKeyboardFocus -= EditorLostFocus;
            TextCompositionManager.RemovePreviewTextInputStartHandler(_editor, CompositionStarted);
            TextCompositionManager.RemovePreviewTextInputUpdateHandler(_editor, CompositionStarted);
            TextCompositionManager.RemovePreviewTextInputHandler(_editor, CompositionEnded);
        }
        if (_decrease is not null) _decrease.Click -= DecreaseClick;
        if (_increase is not null) _increase.Click -= IncreaseClick;
        _composing = false;
        base.OnApplyTemplate();
        _editor = GetTemplateChild("PART_Editor") as TextBox;
        _decrease = GetTemplateChild("PART_Decrease") as RepeatButton;
        _increase = GetTemplateChild("PART_Increase") as RepeatButton;
        if (_editor is not null)
        {
            _editor.TextChanged += EditorTextChanged;
            _editor.PreviewKeyDown += EditorKeyDown;
            _editor.LostKeyboardFocus += EditorLostFocus;
            TextCompositionManager.AddPreviewTextInputStartHandler(_editor, CompositionStarted);
            TextCompositionManager.AddPreviewTextInputUpdateHandler(_editor, CompositionStarted);
            TextCompositionManager.AddPreviewTextInputHandler(_editor, CompositionEnded);
        }
        if (_decrease is not null) _decrease.Click += DecreaseClick;
        if (_increase is not null) _increase.Click += IncreaseClick;
        ResetDraft();
        UpdateButtons();
    }

    private static object CoerceValueToRange(DependencyObject d, object value)
    {
        var box = (ArcNumberBox)d;
        return Math.Clamp((decimal)value, box.Minimum, box.Maximum);
    }
    private static object CoerceMaximum(DependencyObject d, object value) => Math.Max((decimal)value, ((ArcNumberBox)d).Minimum);

    private static void OnMinimumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ArcNumberBox)d;
        box.CoerceValue(MaximumProperty);
        box.CoerceValue(ValueProperty);
        box.UpdateButtons();
        box.ValidateDraft();
    }
    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ArcNumberBox)d;
        box.CoerceValue(ValueProperty);
        box.UpdateButtons();
        box.ValidateDraft();
    }
    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ArcNumberBox)d;
        box.ResetDraft();
        box.UpdateButtons();
    }
    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ArcNumberBox)d).ResetDraft();
    private static void OnReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ArcNumberBox)d;
        if (box.IsReadOnly) box.ResetDraft();
        box.UpdateButtons();
    }

    private void UpdateButtons()
    {
        var value = Value;
        var valid = !_dirty || TryRead(out value);
        SetValue(CanIncreasePropertyKey, !IsReadOnly && valid && value < Maximum);
        SetValue(CanDecreasePropertyKey, !IsReadOnly && valid && value > Minimum);
    }

    private bool TryRead(out decimal result) =>
        decimal.TryParse(_editor?.Text, NumberStyles.Number, EffectiveCulture, out result)
            && result >= Minimum && result <= Maximum;

    private static void OnInvalidChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var box = (ArcNumberBox)d;
        if ((bool)e.NewValue && box.GetTemplateChild("InvalidMessage") is FrameworkElement message)
            LiveRegion.Announce(message, () => box.ShowInvalidText);
    }

    // Native TextBox and RepeatButton peers retain editable text and Invoke patterns.
    protected override AutomationPeer OnCreateAutomationPeer() => new NumberBoxPeer(this);
    private sealed class NumberBoxPeer(ArcNumberBox owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(ArcNumberBox);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    }

    private void ValidateDraft()
    {
        var invalid = _dirty && !TryRead(out _);
        SetValue(HasInvalidTextPropertyKey, invalid);
        SetValue(ShowInvalidTextPropertyKey, invalid && _showErrors && !_composing);
        if (!invalid) _showErrors = false;
        UpdateButtons();
    }

    private void EditorTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_updatingText) return;
        _dirty = true;
        ValidateDraft();
    }

    private void ResetDraft()
    {
        _dirty = false;
        _showErrors = false;
        SetValue(HasInvalidTextPropertyKey, false);
        SetValue(ShowInvalidTextPropertyKey, false);
        if (_editor is null) return;
        _updatingText = true;
        try
        {
            _editor.Text = Value.ToString(DisplayFormat(Value), EffectiveCulture);
        }
        finally { _updatingText = false; }
        UpdateButtons();
    }

    private string DisplayFormat(decimal value)
    {
        if (DecimalPlaces < 0) return "0.############################";
        // Retain every significant digit and never silently round a bound value.
        var places = DecimalPlaces;
        while (places < 28 && decimal.Round(value, places) != value) places++;
        return places == 0 ? "0" : "0." + new string('0', places);
    }

    /// <summary>Commit a valid draft. Invalid input remains visible and does not change Value.</summary>
    public bool Commit()
    {
        VerifyAccess();
        if (_composing) return false;
        if (!_dirty) return true;
        if (IsReadOnly || !TryRead(out var value))
        {
            _showErrors = true;
            ValidateDraft();
            return false;
        }
        SetCurrentValue(ValueProperty, value);
        ResetDraft();
        return true;
    }

    private void CompositionStarted(object sender, TextCompositionEventArgs e)
    {
        _composing = true;
        ValidateDraft();
    }

    private void CompositionEnded(object sender, TextCompositionEventArgs e)
    {
        _composing = false;
        ValidateDraft();
    }

    private void EditorLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _composing = false;
        Commit();
    }

    private void EditorKeyDown(object sender, KeyEventArgs e)
    {
        if (_composing || e.Key == Key.ImeProcessed) return;
        if (e.Key == Key.Enter) { Commit(); e.Handled = true; }
        else if (e.Key == Key.Escape && _dirty) { ResetDraft(); e.Handled = true; }
        else if (e.Key == Key.Up && !IsReadOnly) { Adjust(true); e.Handled = true; }
        else if (e.Key == Key.Down && !IsReadOnly) { Adjust(false); e.Handled = true; }
    }

    private void IncreaseClick(object sender, RoutedEventArgs e) => Adjust(true);
    private void DecreaseClick(object sender, RoutedEventArgs e) => Adjust(false);

    private void Adjust(bool increase)
    {
        if (IsReadOnly || !IsEnabled || !Commit()) return;
        decimal next;
        try { next = increase ? Value + Step : Value - Step; }
        catch (OverflowException) { next = increase ? Maximum : Minimum; }
        SetCurrentValue(ValueProperty, Math.Clamp(next, Minimum, Maximum));
        ResetDraft();
    }
}
