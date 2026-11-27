using System.Windows;
using System.Windows.Threading;
using System.Windows.Media;
using System.ComponentModel;
using System.Threading;
using Microsoft.Win32;
using System.Runtime.CompilerServices;
using ArcWpf.Behaviors;

namespace ArcWpf.Theming;

/// <summary>
/// Switches an ArcWpf palette directly within the host resource collection.
/// WPF invalidates existing DynamicResource references when a direct merged
/// dictionary changes; swapping a nested palette does not reliably do so.
/// The host owns preference persistence and this manager's lifetime.
/// </summary>
public sealed class ThemeManager : IDisposable
{
    private sealed class PaletteSlot
    {
        public bool InUse;
        public ResourceDictionary? Palette;
    }

    private static readonly ConditionalWeakTable<ResourceDictionary, PaletteSlot> Slots = new();
    private readonly PaletteSlot _slot;
    private readonly ResourceDictionary _root;
    private readonly Dispatcher _dispatcher;
    private readonly ResourceDictionary _themeEntry;
    private Color? _appliedSeed;
    private ResourceDictionary? _activePalette;
    private volatile bool _disposed;
    private int _refreshQueued;

    public ThemePreference Mode { get; private set; } = ThemePreference.System;
    public bool IsDark { get; private set; }
    public bool IsHighContrast { get; private set; }

    /// <summary>Requested accent preference, retained even when contrast themes take priority.</summary>
    public AccentColorMode AccentMode { get; private set; } = AccentColorMode.Default;
    public Color? CustomAccentColor { get; private set; }

    /// <summary>Effective library-managed action fill (before any host resource overrides).</summary>
    public Color EffectiveAccentColor { get; private set; }

    /// <summary>Raised when the requested accent mode or custom seed changes.</summary>
    public event EventHandler? AccentPreferenceChanged;
    /// <summary>Raised when the selected preference changes, even if the palette does not.</summary>
    public event EventHandler? PreferenceChanged;

    /// <summary>Raised only for effective palette changes and the first palette application.</summary>
    public event EventHandler? ThemeChanged;

    public ThemeManager(ResourceDictionary resources)
    {
        _root = resources ?? throw new ArgumentNullException(nameof(resources));
        _dispatcher = Dispatcher.CurrentDispatcher;

        // Find the direct child containing the library palette, even if the
        // host merged unrelated dictionaries before or after Theme.xaml.
        var themeIndex = -1;
        for (var i = 0; i < _root.MergedDictionaries.Count; i++)
        {
            if (!ContainsArcPalette(_root.MergedDictionaries[i]))
                continue;
            themeIndex = i;
            break;
        }
        if (themeIndex < 0)
            throw new InvalidOperationException("Merge /ArcWpf;component/Themes/Theme.xaml in App.xaml before creating ThemeManager.");

        _themeEntry = _root.MergedDictionaries[themeIndex];
        EffectiveAccentColor = ((SolidColorBrush)_themeEntry["AccentBrush"]).Color;
        _slot = Slots.GetValue(_root, _ => new PaletteSlot());
        lock (_slot)
        {
            if (_slot.InUse)
                throw new InvalidOperationException("Only one active ThemeManager may manage a resource dictionary.");
            _slot.InUse = true;
        }
        SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
    }

    public void Apply(ThemePreference mode) => ApplyCore(mode, AccentMode, CustomAccentColor);

    /// <summary>Apply appearance and accent atomically, for example when restoring host preferences.</summary>
    public void Apply(ThemePreference mode, AccentColorMode accentMode, Color? customColor = null) =>
        ApplyCore(mode, accentMode, customColor);

    public void SetAccentColor(Color color) => ApplyCore(Mode, AccentColorMode.Custom, color);
    public void UseSystemAccentColor() => ApplyCore(Mode, AccentColorMode.System, null);
    public void ResetAccentColor() => ApplyCore(Mode, AccentColorMode.Default, null);

    private void ApplyCore(ThemePreference mode, AccentColorMode accentMode, Color? customColor)
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        if (!Enum.IsDefined(accentMode)) throw new ArgumentOutOfRangeException(nameof(accentMode));
        if (accentMode == AccentColorMode.Custom)
        {
            if (customColor is null || customColor.Value.A != 255)
                throw new ArgumentException("Custom accent must be an opaque color.", nameof(customColor));
        }
        else if (customColor is not null)
            throw new ArgumentException("Supply a custom color only in Custom mode.", nameof(customColor));

        var highContrast = mode == ThemePreference.HighContrast ||
            (mode == ThemePreference.System && SystemParameters.HighContrast);
        var nextContrast = highContrast ? HighContrastPalette.Create() : null;
        var dark = highContrast ? HighContrastPalette.IsDark(((SolidColorBrush)nextContrast!["WindowBackgroundBrush"]).Color) :
            mode switch
            {
                ThemePreference.Light => false,
                ThemePreference.Dark => true,
                _ => SystemUsesDarkMode()
            };
        var preferenceChanged = Mode != mode;
        var accentChanged = AccentMode != accentMode || CustomAccentColor != customColor;
        var seed = highContrast ? null : accentMode switch
        {
            AccentColorMode.Custom => customColor,
            AccentColorMode.System => (Color?)Opaque(SystemColors.AccentColor),
            _ => null
        };
        if (_activePalette is not null && IsDark == dark && IsHighContrast == highContrast &&
            _appliedSeed == seed &&
            (!highContrast || SamePalette(_activePalette, nextContrast!)))
        {
            Mode = mode;
            AccentMode = accentMode;
            CustomAccentColor = customColor;
            if (accentChanged) AccentPreferenceChanged?.Invoke(this, EventArgs.Empty);
            if (preferenceChanged)
                PreferenceChanged?.Invoke(this, EventArgs.Empty);
            return;
        }

        var nextPalette = nextContrast ?? CreatePalette(dark, seed);
        if (_activePalette is not null && IsDark == dark && IsHighContrast == highContrast &&
            SamePalette(_activePalette, nextPalette))
        {
            Mode = mode;
            AccentMode = accentMode;
            CustomAccentColor = customColor;
            _appliedSeed = seed;
            if (accentChanged) AccentPreferenceChanged?.Invoke(this, EventArgs.Empty);
            if (preferenceChanged) PreferenceChanged?.Invoke(this, EventArgs.Empty);
            return;
        }
        var merged = _root.MergedDictionaries;
        if (_activePalette is null)
        {
            // Place directly after the ArcWpf styles, preserving all host
            // dictionaries. Host-defined later overrides retain precedence.
            var themeIndex = merged.IndexOf(_themeEntry);
            if (themeIndex < 0)
                throw new InvalidOperationException("ArcWpf's theme entry was removed from the resource collection.");
            var previousIndex = _slot.Palette is null ? -1 : merged.IndexOf(_slot.Palette);
            if (previousIndex >= 0) merged[previousIndex] = nextPalette;
            else merged.Insert(themeIndex + 1, nextPalette);
        }
        else
        {
            var index = merged.IndexOf(_activePalette);
            if (index < 0)
                throw new InvalidOperationException("ArcWpf's active palette was removed from the resource collection.");
            merged[index] = nextPalette;
        }
        _activePalette = nextPalette;
        _slot.Palette = nextPalette;
        IsDark = dark;
        IsHighContrast = highContrast;
        Mode = mode;
        AccentMode = accentMode;
        CustomAccentColor = customColor;
        _appliedSeed = seed;
        EffectiveAccentColor = ((SolidColorBrush)nextPalette["AccentBrush"]).Color;
        if (accentChanged) AccentPreferenceChanged?.Invoke(this, EventArgs.Empty);
        if (preferenceChanged)
            PreferenceChanged?.Invoke(this, EventArgs.Empty);
        FocusCue.RefreshCurrent();
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Create a separate palette for detached popups or tray menus.</summary>
    public ResourceDictionary CreatePaletteDictionary()
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        // Use the same effective palette as the manager, including a suspended
        // custom preference during high contrast. Do not share dictionary ownership.
        var effective = _activePalette ?? _slot.Palette;
        if (effective is null || !_root.MergedDictionaries.Contains(effective)) return LoadPalette(IsDark);
        var snapshot = new ResourceDictionary();
        foreach (var key in effective.Keys)
        {
            var value = effective[key];
            if (value is Freezable { IsFrozen: false } freezable)
            {
                var copy = freezable.CloneCurrentValue();
                if (copy.CanFreeze) copy.Freeze();
                value = copy;
            }
            snapshot[key] = value;
        }
        return snapshot;
    }

    public void RefreshSystemTheme()
    {
        VerifyAccess();
        if (!_disposed && (Mode is ThemePreference.System or ThemePreference.HighContrast || AccentMode == AccentColorMode.System))
            Apply(Mode);
    }

    private static bool SamePalette(ResourceDictionary first, ResourceDictionary second)
    {
        if (first.Count != second.Count) return false;
        foreach (var key in second.Keys)
        {
            if (!first.Contains(key)) return false;
            if (second[key] is SolidColorBrush brush)
            {
                if (first[key] is not SolidColorBrush oldBrush || oldBrush.Color != brush.Color) return false;
            }
            else if (!Equals(first[key], second[key])) return false;
        }
        return true;
    }

    private static Color Opaque(Color color) => Color.FromRgb(color.R, color.G, color.B);

    private static ResourceDictionary CreatePalette(bool dark, Color? seed)
    {
        var palette = LoadPalette(dark);
        if (seed is { } color) AccentPalette.Apply(palette, color, dark);
        return palette;
    }

    private static ResourceDictionary LoadPalette(bool dark) => new()
    {
        Source = new Uri($"/ArcWpf;component/Themes/Colors.{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative)
    };

    private void OnSystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs args)
    {
        if (_disposed || _dispatcher.HasShutdownStarted)
            return;
        QueueSystemRefresh();
    }

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_disposed || _dispatcher.HasShutdownStarted ||
            (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != nameof(SystemParameters.HighContrast) &&
             AccentMode != AccentColorMode.System)) return;
        QueueSystemRefresh();
    }

    private void QueueSystemRefresh()
    {
        if (Interlocked.Exchange(ref _refreshQueued, 1) != 0) return;
        // Run after WPF has processed native system-resource invalidation.
        _dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            Interlocked.Exchange(ref _refreshQueued, 0);
            if (!_disposed) RefreshSystemTheme();
        }));
    }

    private static bool SystemUsesDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch (System.Security.SecurityException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private static bool ContainsArcPalette(ResourceDictionary dictionary)
    {
        var source = dictionary.Source?.OriginalString;
        if (source is not null &&
            source.Contains("/ArcWpf;component/Themes/Colors.", StringComparison.OrdinalIgnoreCase) &&
            (source.EndsWith("Light.xaml", StringComparison.OrdinalIgnoreCase) ||
             source.EndsWith("Dark.xaml", StringComparison.OrdinalIgnoreCase)))
            return true;
        foreach (var nested in dictionary.MergedDictionaries)
            if (ContainsArcPalette(nested)) return true;
        return false;
    }

    private void VerifyAccess()
    {
        if (!_dispatcher.CheckAccess())
            throw new InvalidOperationException("ThemeManager must be used on its owning WPF UI dispatcher.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
        SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
        lock (_slot) _slot.InUse = false;
    }
}
