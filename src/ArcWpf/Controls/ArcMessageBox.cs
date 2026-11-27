using System.Windows;

namespace ArcWpf.Controls;

/// <summary>
/// Small modal presentation API for messages and confirmations. Hosts can wrap
/// this UI-layer API in an interface for MVVM view models.
/// </summary>
public static class ArcMessageBox
{
    public static ArcMessageBoxResult Show(
        string message,
        string title = "Message",
        ArcMessageBoxIcon icon = ArcMessageBoxIcon.Information,
        ArcMessageBoxButtons buttons = ArcMessageBoxButtons.Ok,
        Window? owner = null) =>
        Show(new ArcMessageBoxOptions { Message = message, Title = title, Icon = icon, Buttons = buttons }, owner);

    public static ArcMessageBoxResult Show(ArcMessageBoxOptions options, Window? owner = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.Message);

        // Validate thread affinity before enumerating WPF's UI-owned Windows.
        if (Application.Current is { } app && !app.Dispatcher.CheckAccess())
            throw new InvalidOperationException("Show ArcMessageBox on the WPF UI dispatcher.");

        owner ??= Application.Current?.Windows.OfType<Window>()
            .FirstOrDefault(window => window.IsVisible && window.IsActive)
            ?? Application.Current?.MainWindow;
        if (owner is not null && !owner.Dispatcher.CheckAccess())
            throw new InvalidOperationException("Show ArcMessageBox on the owning WPF UI dispatcher.");

        var dialog = new ArcMessageBoxWindow(options);
        if (owner is not null)
        {
            // Some apps put ArcWpf resources on the owner Window rather than in
            // App.xaml. Use those shared dictionaries only as a fallback.
            if (dialog.TryFindResource("ArcWindowStyle") is null)
                foreach (var dictionary in owner.Resources.MergedDictionaries)
                    dialog.Resources.MergedDictionaries.Add(dictionary);

            dialog.Owner = owner;
            dialog.ShowInTaskbar = false;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.ShowInTaskbar = true;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        dialog.Style = dialog.TryFindResource("ArcWindowStyle") as Style
            ?? throw new InvalidOperationException(
                "ArcMessageBox requires ArcWpf's Theme.xaml or WindowOnly.xaml in the host's resources.");

        dialog.InitializePresentation();
        dialog.ShowDialog();
        return dialog.Result;
    }
}
