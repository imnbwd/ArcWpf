using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace ArcWpf.Controls;

/// <summary>Primary action with a separate native context-menu action.</summary>
[TemplatePart(Name = "PART_Primary", Type = typeof(Button))]
[TemplatePart(Name = "PART_DropDown", Type = typeof(Button))]
public class ArcSplitButton : ContentControl
{
    private Button? _primary, _dropDown;

    static ArcSplitButton() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ArcSplitButton),
        new FrameworkPropertyMetadata(typeof(ArcSplitButton)));

    public ArcSplitButton()
    {
        Unloaded += (_, _) => CloseMenu(DropDownMenu);
        IsEnabledChanged += (_, _) => { if (!IsEnabled) CloseMenu(DropDownMenu); };
    }

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(ArcSplitButton));
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(ArcSplitButton));
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    public static readonly DependencyProperty CommandTargetProperty = DependencyProperty.Register(nameof(CommandTarget), typeof(IInputElement), typeof(ArcSplitButton));
    public IInputElement? CommandTarget { get => (IInputElement?)GetValue(CommandTargetProperty); set => SetValue(CommandTargetProperty, value); }
    public static readonly DependencyProperty DropDownMenuProperty = DependencyProperty.Register(nameof(DropDownMenu), typeof(ContextMenu),
        typeof(ArcSplitButton), new PropertyMetadata(null, (d, e) => ((ArcSplitButton)d).CloseMenu(e.OldValue as ContextMenu)));
    public ContextMenu? DropDownMenu { get => (ContextMenu?)GetValue(DropDownMenuProperty); set => SetValue(DropDownMenuProperty, value); }

    public static readonly DependencyProperty DropDownLabelProperty = DependencyProperty.Register(nameof(DropDownLabel),
        typeof(string), typeof(ArcSplitButton), new PropertyMetadata("More options"));
    public string DropDownLabel { get => (string)GetValue(DropDownLabelProperty); set => SetValue(DropDownLabelProperty, value); }

    public event RoutedEventHandler? PrimaryClick;

    public override void OnApplyTemplate()
    {
        CloseMenu(DropDownMenu);
        if (_primary is not null) _primary.Click -= OnPrimaryClick;
        if (_dropDown is not null) _dropDown.Click -= OnDropDownClick;
        base.OnApplyTemplate();
        _primary = GetTemplateChild("PART_Primary") as Button;
        _dropDown = GetTemplateChild("PART_DropDown") as Button;
        if (_primary is not null) _primary.Click += OnPrimaryClick;
        if (_dropDown is not null) _dropDown.Click += OnDropDownClick;
    }

    private void OnPrimaryClick(object sender, RoutedEventArgs e) => PrimaryClick?.Invoke(this, e);
    private void OnDropDownClick(object sender, RoutedEventArgs e) => OpenMenu();

    private bool OpenMenu()
    {
        var menu = DropDownMenu;
        if (!IsEnabled || _dropDown is null || menu is null || !menu.IsEnabled) return false;
        menu.SetCurrentValue(ContextMenu.PlacementTargetProperty, _dropDown);
        menu.SetCurrentValue(ContextMenu.PlacementProperty, PlacementMode.Bottom);
        menu.SetCurrentValue(ContextMenu.IsOpenProperty, true);
        return true;
    }

    private void CloseMenu(ContextMenu? menu)
    {
        if (menu?.PlacementTarget != _dropDown || menu is null) return;
        menu.SetCurrentValue(ContextMenu.IsOpenProperty, false);
        menu.SetCurrentValue(ContextMenu.PlacementTargetProperty, null);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (!e.Handled && (key == Key.F4 ||
            (key == Key.Down && (Keyboard.Modifiers & ModifierKeys.Alt) != 0))
            && OpenMenu()) e.Handled = true;
    }
}
