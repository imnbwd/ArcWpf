using System.Windows;
using System.Windows.Controls;

namespace ArcWpf.Showcase.Pages;

public partial class ListsPage : UserControl
{
    public ListsPage()
    {
        InitializeComponent();
        DemoListView.ItemsSource = DemoData.Rows;
    }
}
