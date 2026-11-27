using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ArcWpf.Controls;

namespace ArcWpf.Showcase.Pages;

public partial class FeedbackPage : UserControl
{
    public ICommand AddFilesCommand { get; }

    public FeedbackPage()
    {
        AddFilesCommand = new DemoCommand(() => { DemoEmpty.Title = "Ready to upload"; DemoEmpty.Description = "The host would open its upload dialog here."; });
        InitializeComponent();
    }

    private void OnShowError(object sender, RoutedEventArgs e) => DemoErrorBar.IsOpen = true;
    private void OnShowToast(object sender, RoutedEventArgs e) =>
        DemoToasts.Show("Upload complete", "Three files uploaded successfully.", ArcInfoBarSeverity.Success);
    private void OnPersistentToast(object sender, RoutedEventArgs e) =>
        DemoToasts.Show("Connection unavailable", "Reconnect when you are ready.", ArcInfoBarSeverity.Warning, TimeSpan.Zero);
    private void OnClearToasts(object sender, RoutedEventArgs e) => DemoToasts.Clear();

    private void OnRemoveTag(object sender, RoutedEventArgs e)
    {
        if (sender is not ArcTag tag) return;
        tag.Visibility = Visibility.Collapsed;
        TagResult.Text = $"Removed: {tag.Content}";
    }

    private sealed class DemoCommand(Action execute) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => execute();
    }

    private void DisplayResult(ArcMessageBoxResult result) =>
        MessageResult.Text = $"Last dialog returned: {result}";

    private void MessageInfo_Click(object sender, RoutedEventArgs e) =>
        DisplayResult(ArcMessageBox.Show("Your settings have been saved.", "Information",
            ArcMessageBoxIcon.Information, owner: Window.GetWindow(this)));

    private void MessageSuccess_Click(object sender, RoutedEventArgs e) =>
        DisplayResult(ArcMessageBox.Show("The task completed successfully.", "Completed",
            ArcMessageBoxIcon.Success, owner: Window.GetWindow(this)));

    private void MessageWarning_Click(object sender, RoutedEventArgs e) =>
        DisplayResult(ArcMessageBox.Show("Some items may not be available.", "Attention",
            ArcMessageBoxIcon.Warning, owner: Window.GetWindow(this)));

    private void MessageError_Click(object sender, RoutedEventArgs e) =>
        DisplayResult(ArcMessageBox.Show(new ArcMessageBoxOptions
        {
            Title = "Operation failed",
            Message = "The request could not be completed. Review the details before retrying.",
            Icon = ArcMessageBoxIcon.Error,
            Details = "Example details: connection was interrupted. No changes were made."
        }, Window.GetWindow(this)));

    private void MessageConfirm_Click(object sender, RoutedEventArgs e) =>
        DisplayResult(ArcMessageBox.Show("Would you like to save these changes?", "Save changes?",
            ArcMessageBoxIcon.Question, ArcMessageBoxButtons.YesNoCancel, Window.GetWindow(this)));

    private void MessageDelete_Click(object sender, RoutedEventArgs e) =>
        DisplayResult(ArcMessageBox.Show(new ArcMessageBoxOptions
        {
            Title = "Delete selected items?",
            Message = "This action cannot be undone.",
            Icon = ArcMessageBoxIcon.Warning,
            Buttons = ArcMessageBoxButtons.YesNo,
            Destructive = true
        }, Window.GetWindow(this)));

    private void MessageRetry_Click(object sender, RoutedEventArgs e) =>
        DisplayResult(ArcMessageBox.Show("The service is temporarily unavailable.", "Connection issue",
            ArcMessageBoxIcon.Warning, ArcMessageBoxButtons.RetryCancel, Window.GetWindow(this)));

    private void ToggleLoading_Click(object sender, RoutedEventArgs e)
    {
        DemoLoadingOverlay.IsLoading = !DemoLoadingOverlay.IsLoading;
        DemoLoadingButton.Content = DemoLoadingOverlay.IsLoading ? "Hide busy overlay" : "Show busy overlay";
    }

}
