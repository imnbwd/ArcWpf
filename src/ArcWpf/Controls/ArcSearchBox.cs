using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Threading;

namespace ArcWpf.Controls;

/// <summary>A native text editor with explicit search and optional debounced submission.</summary>
[TemplatePart(Name = "PART_Editor", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Clear", Type = typeof(Button))]
public class ArcSearchBox : Control
{
    private TextBox? _editor;
    private Button? _clear;
    private DispatcherTimer? _timer;
    private bool _composing;
    private string? _lastSubmitted;

    static ArcSearchBox() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcSearchBox),
        new FrameworkPropertyMetadata(typeof(ArcSearchBox)));

    public ArcSearchBox()
    {
        Unloaded += (_, _) => { _composing = false; CancelPending(); };
        IsEnabledChanged += (_, _) => { if (!IsEnabled) CancelPending(); };
        IsVisibleChanged += (_, _) => { if (!IsVisible) CancelPending(); };
    }

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text),
        typeof(string), typeof(ArcSearchBox), new FrameworkPropertyMetadata(string.Empty,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnQueryChanged, (_, v) => v ?? string.Empty));
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(nameof(Placeholder),
        typeof(string), typeof(ArcSearchBox), new PropertyMetadata("Search…"));
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

    public static readonly DependencyProperty ClearButtonLabelProperty = DependencyProperty.Register(nameof(ClearButtonLabel),
        typeof(string), typeof(ArcSearchBox), new PropertyMetadata("Clear search"));
    public string ClearButtonLabel { get => (string)GetValue(ClearButtonLabelProperty); set => SetValue(ClearButtonLabelProperty, value); }

    public static readonly DependencyProperty SearchCommandProperty = DependencyProperty.Register(nameof(SearchCommand),
        typeof(ICommand), typeof(ArcSearchBox));
    public ICommand? SearchCommand { get => (ICommand?)GetValue(SearchCommandProperty); set => SetValue(SearchCommandProperty, value); }

    public static readonly DependencyProperty AutoSearchProperty = DependencyProperty.Register(nameof(AutoSearch),
        typeof(bool), typeof(ArcSearchBox), new PropertyMetadata(false, OnTimingChanged));
    public bool AutoSearch { get => (bool)GetValue(AutoSearchProperty); set => SetValue(AutoSearchProperty, value); }

    public static readonly DependencyProperty SearchDelayProperty = DependencyProperty.Register(nameof(SearchDelay),
        typeof(TimeSpan), typeof(ArcSearchBox), new PropertyMetadata(TimeSpan.FromMilliseconds(300), OnTimingChanged),
        v => v is TimeSpan t && t >= TimeSpan.Zero && t <= TimeSpan.FromSeconds(10));
    public TimeSpan SearchDelay { get => (TimeSpan)GetValue(SearchDelayProperty); set => SetValue(SearchDelayProperty, value); }

    public event EventHandler? SearchSubmitted;

    // The nested editor and clear button retain native Text/Value and Invoke patterns.
    protected override AutomationPeer OnCreateAutomationPeer() => new SearchBoxPeer(this);
    private sealed class SearchBoxPeer(ArcSearchBox owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(ArcSearchBox);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
    }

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
            _editor.PreviewKeyDown -= EditorKeyDown;
            _editor.LostKeyboardFocus -= OnEditorLostFocus;
            TextCompositionManager.RemovePreviewTextInputStartHandler(_editor, OnCompositionStart);
            TextCompositionManager.RemovePreviewTextInputUpdateHandler(_editor, OnCompositionStart);
            TextCompositionManager.RemovePreviewTextInputHandler(_editor, OnCompositionEnd);
        }
        _composing = false;
        CancelPending();
        if (_clear is not null) _clear.Click -= ClearClick;
        base.OnApplyTemplate();
        _editor = GetTemplateChild("PART_Editor") as TextBox;
        _clear = GetTemplateChild("PART_Clear") as Button;
        if (_editor is not null)
        {
            _editor.PreviewKeyDown += EditorKeyDown;
            _editor.LostKeyboardFocus += OnEditorLostFocus;
            TextCompositionManager.AddPreviewTextInputStartHandler(_editor, OnCompositionStart);
            TextCompositionManager.AddPreviewTextInputUpdateHandler(_editor, OnCompositionStart);
            TextCompositionManager.AddPreviewTextInputHandler(_editor, OnCompositionEnd);
        }
        if (_clear is not null) _clear.Click += ClearClick;
    }

    /// <summary>Submit the current query; pending debounced work is canceled.</summary>
    public void Submit()
    {
        VerifyAccess();
        CancelPending();
        if (!IsEnabled || _composing) return;
        var query = Text;
        var command = SearchCommand;
        if (command is RoutedCommand routed)
        {
            IInputElement target = _editor is null ? this : _editor;
            if (!routed.CanExecute(query, target)) return;
            routed.Execute(query, target);
        }
        else if (command is not null)
        {
            if (!command.CanExecute(query)) return;
            command.Execute(query);
        }
        _lastSubmitted = query;
        SearchSubmitted?.Invoke(this, EventArgs.Empty);
    }

    private static void OnQueryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ArcSearchBox)d).ScheduleSearch();

    private static void OnTimingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ArcSearchBox)d).ScheduleSearch();

    private void ScheduleSearch()
    {
        CancelPending();
        if (!AutoSearch || _composing || !IsLoaded || !IsVisible || !IsEnabled || Text == _lastSubmitted) return;
        // Even a zero delay is dispatched after the current binding update.
        _timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        { Interval = SearchDelay == TimeSpan.Zero ? TimeSpan.FromMilliseconds(1) : SearchDelay };
        _timer.Tick += TimerTick;
        _timer.Start();
    }

    private void TimerTick(object? sender, EventArgs e)
    {
        if (Text == _lastSubmitted) CancelPending();
        else Submit();
    }

    private void OnCompositionStart(object sender, TextCompositionEventArgs e)
    {
        _composing = true;
        CancelPending();
    }

    private void OnCompositionEnd(object sender, TextCompositionEventArgs e)
    {
        if (!_composing) return;
        _composing = false;
        // PreviewTextInput precedes TextBox's committed-text update.
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ScheduleSearch));
    }

    private void OnEditorLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_composing) return;
        _composing = false;
        ScheduleSearch();
    }

    private void CancelPending()
    {
        if (_timer is null) return;
        _timer.Stop();
        _timer.Tick -= TimerTick;
        _timer = null;
    }

    private void ClearClick(object sender, RoutedEventArgs e) => ClearQuery();

    private void ClearQuery()
    {
        if (Text.Length == 0) return;
        SetCurrentValue(TextProperty, string.Empty);
        _editor?.Focus();
        Submit();
    }

    private void EditorKeyDown(object sender, KeyEventArgs e)
    {
        if (_composing || e.Key == Key.ImeProcessed) return;
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            Submit();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && Text.Length != 0)
        {
            ClearQuery();
            e.Handled = true;
        }
    }
}
