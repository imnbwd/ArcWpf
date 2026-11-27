using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ArcWpf.Controls;

namespace ArcWpf.Showcase.Pages;

public partial class InputsPage : UserControl
{
    private void OnSearchSubmitted(object? sender, EventArgs e)
    {
        if (sender is ArcSearchBox search)
        {
            var status = ReferenceEquals(search, ExplicitSearch) ? SearchResult : FilterResult;
            status.Text = search.Text.Length == 0 ? "Query cleared" : $"Submitted: {search.Text}";
        }
    }

    public ICommand OpenConnectionCommand { get; }

    public InputsPage()
    {
        OpenConnectionCommand = new DemoCommand(() => SettingsResult.Text = "Connection settings action invoked.");
        InitializeComponent();
    }
    private sealed class DemoCommand(Action execute) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => execute();
    }
}
