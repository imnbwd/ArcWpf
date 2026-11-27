using System.Windows;
using ArcWpf.Behaviors;
using ArcWpf.Theming;

namespace ArcWpf.Showcase;

public partial class App : Application
{
    public ThemeManager Themes { get; private set; } = null!;

    internal string? CaptureCategory { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        Themes = new ThemeManager(Resources);
        // Optional, deterministic screenshot presets. Ordinary startup is unchanged.
        var preset = e.Args.FirstOrDefault(arg => arg.StartsWith("--capture-preview=", StringComparison.Ordinal));
        switch (preset)
        {
            case "--capture-preview=light":
                Themes.Apply(ThemePreference.Light);
                CaptureCategory = "Inputs & forms";
                break;
            case "--capture-preview=dark":
                Themes.Apply(ThemePreference.Dark);
                CaptureCategory = "Inputs & forms";
                break;
            case "--capture-preview=accent":
                Themes.Apply(ThemePreference.Light, AccentColorMode.Custom, System.Windows.Media.Color.FromRgb(124, 58, 237));
                CaptureCategory = "Foundation";
                break;
            default:
                Themes.Apply(ThemePreference.System);
                break;
        }
        FocusCue.Install();
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Themes?.Dispose();
        base.OnExit(e);
    }
}