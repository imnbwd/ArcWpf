using System.Windows;
using System.Windows.Controls;
using ArcWpf.Controls;

namespace ArcWpf.Showcase.Pages;

public partial class NavigationPage : UserControl
{
    private void OnBreadcrumbInvoked(object? sender, ArcBreadcrumbInvokedEventArgs e)
    {
        BreadcrumbResult.Text = $"Selected ancestor: {(e.Item as ArcBreadcrumbItem)?.Content ?? e.Item}";
    }

    public NavigationPage()
    {
        InitializeComponent();
    }
}
