using System.Windows;
using ArcWpf.Theming;

namespace ArcWpf.PackageSmoke;

public partial class App : Application
{
    private ThemeManager? _theme;

    protected override void OnStartup(StartupEventArgs e)
    {
        _theme = new ThemeManager(Resources);
        _theme.Apply(ThemePreference.System);
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _theme?.Dispose();
        base.OnExit(e);
    }
}
