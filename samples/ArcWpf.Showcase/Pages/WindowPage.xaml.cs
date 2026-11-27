using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using ArcWpf.Controls;

namespace ArcWpf.Showcase.Pages;

public partial class WindowPage : UserControl
{
    private ArcWindow? _preview;

    public WindowPage()
    {
        InitializeComponent();
        Unloaded += (_, _) => _preview?.Close();
    }

    private void OpenPreview_Click(object sender, RoutedEventArgs e)
    {
        if (_preview is not null)
        {
            if (_preview.WindowState == WindowState.Minimized) _preview.WindowState = WindowState.Normal;
            _preview.Activate();
            return;
        }

        var preview = new ArcWindow
        {
            Owner = Window.GetWindow(this),
            Title = "Window chrome preview",
            Width = 520, Height = 320, MinWidth = 320, MinHeight = 220,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        preview.SetResourceReference(StyleProperty, "ArcWindowStyle");
        preview.SetBinding(ArcWindow.ShowMinimizeButtonProperty, new Binding(nameof(ToggleButton.IsChecked))
        {
            Source = PreviewMinimize, Mode = BindingMode.OneWay
        });
        preview.SetBinding(ArcWindow.ShowMaximizeButtonProperty, new Binding(nameof(ToggleButton.IsChecked))
        {
            Source = PreviewMaximize, Mode = BindingMode.OneWay
        });
        var panel = new StackPanel { Margin = new Thickness(24), VerticalAlignment = VerticalAlignment.Center };
        var title = new TextBlock { Text = "Native window behavior", TextWrapping = TextWrapping.Wrap };
        title.SetResourceReference(StyleProperty, "TextHeadline");
        var description = new TextBlock
        {
            Text = "Resize, maximize, restore or open the system menu with Alt+Space. Change caption options in the gallery to update this window.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 16)
        };
        description.SetResourceReference(StyleProperty, "ShowcaseDescription");
        var close = new Button { Content = "Close preview", HorizontalAlignment = HorizontalAlignment.Left };
        close.SetResourceReference(StyleProperty, "PrimaryButton");
        close.Click += (_, _) => preview.Close();
        panel.Children.Add(title);
        panel.Children.Add(description);
        panel.Children.Add(close);
        preview.Content = panel;
        preview.Closed += (_, _) => { if (ReferenceEquals(_preview, preview)) _preview = null; };
        _preview = preview;
        preview.Show();
    }
}
