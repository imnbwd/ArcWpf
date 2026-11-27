using System.Windows;
using System.Windows.Controls;

namespace ArcWpf.Showcase.Pages;

public partial class DataGridsPage : UserControl
{
    public DataGridsPage()
    {
        InitializeComponent();
        DemoGrid.ItemsSource = DemoData.Rows;
        DemoWorkspaceGrid.ItemsSource = DemoData.Rows;
        DemoCompactGrid.ItemsSource = DemoData.Rows;
        DemoEditableGrid.ItemsSource = DemoData.Rows
            .Select(row => new EditableRow { Name = row.Name, Status = row.Status }).ToArray();
    }

    // The editable sample owns its data and never mutates the shared read-only list.
    public sealed class EditableRow
    {
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
