using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using ArcWpf.Behaviors;

namespace ArcWpf.Controls;

/// <summary>
/// Provides field label/error presentation while respecting accessibility
/// metadata explicitly supplied by the hosted control.
/// </summary>
public class FormField : ContentControl
{
    private DependencyObject? _decorated;
    private bool _ownsName;
    private bool _ownsHelpText;
    private bool _ownsInvalidState;
    private bool _ownsRequired;
    private object _originalRequired = DependencyProperty.UnsetValue;
    private object _originalName = DependencyProperty.UnsetValue;
    private object _originalHelpText = DependencyProperty.UnsetValue;
    private object _originalInvalidState = DependencyProperty.UnsetValue;
    private string _appliedName = string.Empty;
    private string _appliedHelpText = string.Empty;

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(
            nameof(Label), typeof(string), typeof(FormField),
            new PropertyMetadata(string.Empty, OnChromeChanged));

    public static readonly DependencyProperty ErrorProperty =
        DependencyProperty.Register(
            nameof(Error), typeof(string), typeof(FormField),
            new PropertyMetadata(string.Empty, OnChromeChanged));

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description), typeof(string), typeof(FormField), new PropertyMetadata(string.Empty, OnChromeChanged));
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    // Presentation only: the host remains responsible for required-field validation.
    public static readonly DependencyProperty IsRequiredProperty = DependencyProperty.Register(
        nameof(IsRequired), typeof(bool), typeof(FormField), new PropertyMetadata(false, OnChromeChanged));
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string Error
    {
        get => (string)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ApplyChrome();
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        // Release only metadata that FormField actually assigned, restoring
        // the original local values when a hosted input is replaced.
        ReleaseChild();
        base.OnContentChanged(oldContent, newContent);
        ApplyChrome();
    }

    private static void OnChromeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FormField field)
        {
            field.ApplyChrome();
            if (e.Property == ErrorProperty && !string.IsNullOrWhiteSpace(field.Error))
                field.AnnounceError();
        }
    }

    private void ApplyChrome()
    {
        if (Content is not DependencyObject child)
            return;

        if (!ReferenceEquals(_decorated, child))
        {
            ReleaseChild();
            _decorated = child;
        }

        UpdateName(child);
        UpdateHelpText(child);
        UpdateInvalidState(child);
        UpdateRequired(child);
    }

    private void UpdateName(DependencyObject child)
    {
        var desired = PlainLabel(Label ?? string.Empty);
        if (_ownsName)
        {
            if (BindingOperations.IsDataBound(child, AutomationProperties.NameProperty))
            {
                _ownsName = false;
                return;
            }
            // Another owner might change the name while FormField is attached.
            // Never overwrite or reset a new application-provided value.
            if (AutomationProperties.GetName(child) != _appliedName)
            {
                _ownsName = false;
                return;
            }

            if (string.IsNullOrWhiteSpace(desired))
            {
                RestoreLocalValue(child, AutomationProperties.NameProperty, _originalName);
                _ownsName = false;
            }
            else if (desired != _appliedName)
            {
                AutomationProperties.SetName(child, desired);
                _appliedName = desired;
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(desired) ||
            !string.IsNullOrWhiteSpace(AutomationProperties.GetName(child)) ||
            BindingOperations.IsDataBound(child, AutomationProperties.NameProperty))
            return;

        var original = child.ReadLocalValue(AutomationProperties.NameProperty);
        if (original != DependencyProperty.UnsetValue && original is not string)
            return;

        _originalName = original;
        AutomationProperties.SetName(child, desired);
        _appliedName = desired;
        _ownsName = true;
    }

    private void UpdateHelpText(DependencyObject child)
    {
        var desired = string.Join(" ", new[] { Description, Error }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (_ownsHelpText)
        {
            if (BindingOperations.IsDataBound(child, AutomationProperties.HelpTextProperty))
            {
                _ownsHelpText = false;
                return;
            }
            if (AutomationProperties.GetHelpText(child) != _appliedHelpText)
            {
                _ownsHelpText = false;
                return;
            }

            if (string.IsNullOrEmpty(desired))
            {
                RestoreLocalValue(child, AutomationProperties.HelpTextProperty, _originalHelpText);
                _ownsHelpText = false;
            }
            else if (desired != _appliedHelpText)
            {
                AutomationProperties.SetHelpText(child, desired);
                _appliedHelpText = desired;
            }
            return;
        }

        // Explicit screen-reader descriptions and bindings belong to the host.
        if (string.IsNullOrEmpty(desired) ||
            !string.IsNullOrEmpty(AutomationProperties.GetHelpText(child)) ||
            BindingOperations.IsDataBound(child, AutomationProperties.HelpTextProperty))
            return;

        var original = child.ReadLocalValue(AutomationProperties.HelpTextProperty);
        if (original != DependencyProperty.UnsetValue && original is not string)
            return;

        _originalHelpText = original;
        AutomationProperties.SetHelpText(child, desired);
        _appliedHelpText = desired;
        _ownsHelpText = true;
    }

    private void UpdateInvalidState(DependencyObject child)
    {
        if (!string.IsNullOrEmpty(Error))
        {
            if (!_ownsInvalidState && !InputAssist.GetIsInvalid(child) &&
                !BindingOperations.IsDataBound(child, InputAssist.IsInvalidProperty) &&
                (child.ReadLocalValue(InputAssist.IsInvalidProperty) == DependencyProperty.UnsetValue ||
                 child.ReadLocalValue(InputAssist.IsInvalidProperty) is bool))
            {
                _originalInvalidState = child.ReadLocalValue(InputAssist.IsInvalidProperty);
                InputAssist.SetIsInvalid(child, true);
                _ownsInvalidState = true;
            }
        }
        else if (_ownsInvalidState)
        {
            if (!BindingOperations.IsDataBound(child, InputAssist.IsInvalidProperty) && InputAssist.GetIsInvalid(child))
                RestoreLocalValue(child, InputAssist.IsInvalidProperty, _originalInvalidState);
            _ownsInvalidState = false;
        }
    }

    // A single underscore introduces an access key; two represent a literal underscore.
    internal static string PlainLabel(string label)
    {
        var result = new System.Text.StringBuilder(label.Length);
        for (var i = 0; i < label.Length; i++)
        {
            if (label[i] == '_' && i + 1 < label.Length)
            {
                if (label[i + 1] == '_') { result.Append('_'); i++; }
                continue;
            }
            result.Append(label[i]);
        }
        return result.ToString();
    }

    private void UpdateRequired(DependencyObject child)
    {
        var property = AutomationProperties.IsRequiredForFormProperty;
        if (BindingOperations.IsDataBound(child, property)) { _ownsRequired = false; return; }
        if (_ownsRequired && !AutomationProperties.GetIsRequiredForForm(child)) _ownsRequired = false;
        if (!IsRequired && _ownsRequired)
        {
            RestoreLocalValue(child, property, _originalRequired);
            _ownsRequired = false;
        }
        else if (IsRequired && !_ownsRequired && !AutomationProperties.GetIsRequiredForForm(child) &&
            child.ReadLocalValue(property) == DependencyProperty.UnsetValue)
        {
            _originalRequired = child.ReadLocalValue(property);
            AutomationProperties.SetIsRequiredForForm(child, true);
            _ownsRequired = true;
        }
    }

    private void AnnounceError()
    {
        if (GetTemplateChild("ErrorText") is FrameworkElement message)
            LiveRegion.Announce(message, () => !string.IsNullOrWhiteSpace(Error));
    }

    private void ReleaseChild()
    {
        if (_decorated is not { } child)
            return;

        if (_ownsName && !BindingOperations.IsDataBound(child, AutomationProperties.NameProperty) &&
            AutomationProperties.GetName(child) == _appliedName)
            RestoreLocalValue(child, AutomationProperties.NameProperty, _originalName);
        if (_ownsHelpText && !BindingOperations.IsDataBound(child, AutomationProperties.HelpTextProperty) &&
            AutomationProperties.GetHelpText(child) == _appliedHelpText)
            RestoreLocalValue(child, AutomationProperties.HelpTextProperty, _originalHelpText);
        if (_ownsInvalidState && !BindingOperations.IsDataBound(child, InputAssist.IsInvalidProperty) && InputAssist.GetIsInvalid(child))
            RestoreLocalValue(child, InputAssist.IsInvalidProperty, _originalInvalidState);

        if (_ownsRequired && !BindingOperations.IsDataBound(child, AutomationProperties.IsRequiredForFormProperty) &&
            AutomationProperties.GetIsRequiredForForm(child))
            RestoreLocalValue(child, AutomationProperties.IsRequiredForFormProperty, _originalRequired);
        _ownsRequired = false;
        _originalRequired = DependencyProperty.UnsetValue;
        _decorated = null;
        _ownsName = _ownsHelpText = _ownsInvalidState = false;
        _originalName = _originalHelpText = _originalInvalidState = DependencyProperty.UnsetValue;
        _appliedName = _appliedHelpText = string.Empty;
    }

    private static void RestoreLocalValue(DependencyObject child, DependencyProperty property, object original)
    {
        if (original == DependencyProperty.UnsetValue)
            child.ClearValue(property);
        else
            child.SetValue(property, original);
    }
}
