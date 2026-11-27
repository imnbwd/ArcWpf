using System.Globalization;
using System.Windows.Data;

namespace ArcWpf.Converters;

/// <summary>Only plain text headers receive an automatic tooltip; never reparent a custom visual.</summary>
public sealed class StringHeaderConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string text && !string.IsNullOrWhiteSpace(text) ? text : null;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
