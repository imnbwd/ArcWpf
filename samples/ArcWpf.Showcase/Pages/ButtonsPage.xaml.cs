using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ArcWpf.Showcase.Pages;

public partial class ButtonsPage : UserControl
{
    private int _value;
    private double _dragX, _dragY;

    private void DecreaseValue(object sender, RoutedEventArgs e) =>
        RepeatValue.Text = (--_value).ToString();

    private void IncreaseValue(object sender, RoutedEventArgs e) =>
        RepeatValue.Text = (++_value).ToString();

    private void OnDragDelta(object sender, DragDeltaEventArgs e)
    {
        _dragX += e.HorizontalChange;
        _dragY += e.VerticalChange;
        DragValue.Text = $"Drag offset: {_dragX:0}, {_dragY:0}";
    }

    private void OnExport(object sender, RoutedEventArgs e) => ExportResult.Text = "Default export";
    private void OnExportOption(object sender, RoutedEventArgs e) =>
        ExportResult.Text = (sender as MenuItem)?.Header?.ToString() ?? "Export";

    public ButtonsPage()
    {
        InitializeComponent();
    }
}
