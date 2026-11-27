# Integration, themes and window chrome

[Home](../README.md) · [Controls and usage](CONTROLS.md)

## Theme integration

### Full theme vs. window-only resources

| Resource entry | What it includes | Choose when |
| --- | --- | --- |
| `/ArcWpf;component/Themes/Theme.xaml` | Palette, tokens, icons, typography, window chrome, plus reusable implicit and named control styles | Building an application with the complete ArcWpf visual system |
| `/ArcWpf;component/Themes/WindowOnly.xaml` | Palette, tokens, icons, typography, `ArcWindowStyle` | Bringing ArcWpf window chrome into an app with its **own** Button/Input/DataGrid/Menu styles |

Swap the URI in `App.xaml` to select the second option. **Do not merge both entries**; they intentionally overlap. The lightweight entry still contains typography resources (including its TextBlock presentation), but not ArcWpf's full Button/Input/Grid/Menu style set.

`ThemeManager` and `ArcMessageBox` work with either entry. Other named control styles, such as `PrimaryButton` and `ReadOnlyDataGridStyle`, require the full entry (or the relevant style dictionary explicitly integrated).

### Switch appearance from code

```csharp
using ArcWpf.Theming;

// From a Window, on the application's WPF UI thread:
var themes = ((App)Application.Current).Themes!;
themes.Apply(ThemePreference.Light);
themes.Apply(ThemePreference.Dark);
themes.Apply(ThemePreference.System);
themes.Apply(ThemePreference.HighContrast); // Windows colors, or a dark contrast preview
```

- `ThemePreference.System` follows Windows' **app** appearance preference and switches automatically when Windows contrast themes are enabled.
- `ThemePreference.HighContrast` explicitly selects the system contrast palette (or a black/white/yellow preview when Windows contrast mode is off). Explicit Light/Dark retain their requested palette. `IsHighContrast` reports the effective palette; `IsDark` describes its background luminance.
- Host palette overrides still have precedence. Contrast mode uses system-derived colors, stronger outlines, opaque editor selection, and readable paired text colors; it does not certify arbitrary host content or custom templates.
- `Mode` is the selected preference; `IsDark` is the actual effective palette.
- `PreferenceChanged` fires when the selected mode changes (even if colors do not).
- `ThemeChanged` fires when the effective palette changes (also on the first application).
- `RefreshSystemTheme()` rechecks Windows appearance when in System mode and the system accent when selected; useful after restoring an app from the tray.
- `Dispose()` must be called when the owning application shuts down. Only one active manager may own a resource dictionary. Disposal retains the applied palette; a subsequent manager replaces that slot on its first Apply.

The manager maintains a top-level merged palette so existing `DynamicResource` consumers repaint when the theme changes. Do not replace it by manually editing nested `Theme.xaml` color dictionaries.

### Customize colors

The Dark palette uses neutral, Windows File Explorer-inspired surfaces (`#191919` sidebar,
`#202020` workspace, `#4D4D4D` selected rows). Primary actions and keyboard focus
remain blue, and editor text selection keeps its distinct, readable highlight.
These are reference-inspired defaults, not Windows system color APIs.

Use semantic resource keys in XAML:

```xml
<Border Background="{DynamicResource SurfaceBrush}"
        BorderBrush="{DynamicResource BorderBrush}">
  <TextBlock Text="Hello" Foreground="{DynamicResource PrimaryTextBrush}"/>
</Border>
```

### Accent color

Accent preference is independent from Light/Dark/System appearance. The existing default colors stay unchanged unless the host opts in.

```csharp
using System.Windows.Media;
using ArcWpf.Theming;

// One call changes the whole accent family at runtime.
themes.SetAccentColor(Color.FromRgb(124, 58, 237));
themes.UseSystemAccentColor(); // Uses WPF SystemColors.AccentColor
themes.ResetAccentColor();    // Exact original palette for the effective theme

// Restore saved host preferences atomically.
themes.Apply(ThemePreference.Dark, AccentColorMode.Custom,
    Color.FromRgb(124, 58, 237));
```

- `AccentMode` is the requested preference (Default/System/Custom); `CustomAccentColor` retains the original opaque RGB seed in Custom mode. Store these together with Mode in the host's preferences if desired.
- `EffectiveAccentColor` reports the generated action fill before host overrides. Light and dark may derive different colors from the same seed to maintain visibility. Transparent custom colors and inconsistent mode/seed combinations are rejected.
- System mode reads the native .NET WPF system accent and refreshes from Windows preference notifications, even when appearance is explicitly Light/Dark. `RefreshSystemTheme()` also refreshes the selected system accent.
- High contrast takes priority while preserving the requested accent preference. Returning to normal appearance restores it. Explicit Light/Dark retain the previous appearance-mode policy.
- Hover, pressed, text, subtle fill, on-accent foreground, focus border, active list selection and editor selection are generated together. Inactive selection and neutral surfaces remain neutral; danger, warning, success and information retain independent semantic roles.
- `AccentPreferenceChanged` reports preference changes; `ThemeChanged` reports effective palette changes and is also the event to use for updating detached popup palettes through `CreatePaletteDictionary()`. Reapplying an unchanged palette does not re-create the resource dictionary.
- Later host dictionaries and local resource overrides still take precedence; hosts are responsible for contrast of any override. ArcWpf does not persist preferences or change Windows' settings.

Showcase includes Default, Windows, eight presets and custom hexadecimal input, effective color readout and a live preview on Foundation. Presets are sample UI choices, not a fixed list imposed by the library.

For a **window-local** accent override, put a brush inside that window's resources; it will take priority over application-level resources:

```xml
<ui:ArcWindow.Resources>
  <SolidColorBrush x:Key="AccentBrush" Color="#3265C7"/>
</ui:ArcWindow.Resources>
```

`StaticResource` is appropriate for structural, stable style keys such as `ArcWindowStyle`; use `DynamicResource` for palette brushes intended to change with the theme. A host override is a host responsibility; if you customize both palettes, verify contrast in Light and Dark mode.

### Detached popups and tray UI

Context menus and detached popup visual trees can have different resource scopes. If they do not inherit the application palette, use `ThemeManager.CreatePaletteDictionary()` and replace **only** that popup's palette when `ThemeChanged` fires. Unsubscribe handlers when those controls are torn down. See [architecture notes](ARCHITECTURE.md).

## ArcWindow and custom title bars

`ArcWindow` extends WPF `Window` with title-bar controls, native system menu behavior, rounded-corner preference, resizing/maximized work-area handling, and mixed-DPI updates. Apply `ArcWindowStyle` explicitly.

### Title-bar slots

```xml
<ui:ArcWindow.TitleBarContent>
  <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
    <Button Content="Settings" Style="{StaticResource GhostButton}"/>
  </StackPanel>
</ui:ArcWindow.TitleBarContent>
```

`TitleBarContent` and `TitleBarCenter` accept host content; blank caption space stays draggable. `ShowTitleText="False"` is available for narrow layouts. Call `RefreshChromeHitTest()` after dynamically replacing deeply nested interactive title-bar content, if needed.

Optional window-related properties:

| Property | Purpose |
| --- | --- |
| `TitleBarIcon` | Optional host-supplied `ImageSource` shown in the title bar; unset hides its button |
| `SystemMenuText`, `MinimizeText`, `MaximizeText`, `RestoreText`, `CloseText` | Localizable caption tooltips/accessibility names |
| `TitleBarContent`, `TitleBarCenter` | Host-supplied title-bar content |
| `ShowTitleText` | Hide the title in compact layouts |
| `ShowMinimizeButton` | Show/hide the minimize caption button (default `True`) |
| `ShowMaximizeButton` | Show/hide the shared maximize/restore caption button (default `True`) |
| `MaximizedPadding` | Computed inset used when maximized; normally managed by the window |

The caption buttons can be configured independently, including at runtime:

```xml
<ui:ArcWindow Title="Settings"
              ShowMinimizeButton="False"
              ShowMaximizeButton="False"
              ResizeMode="CanResize"
              Style="{StaticResource ArcWindowStyle}">
    <!-- Window content -->
</ui:ArcWindow>
```

Both properties are **presentation-only**: they hide the corresponding button, and its width is reclaimed (the Close button always remains). `ShowMaximizeButton` covers **both** the maximize icon and the restore icon in the same slot. Set the properties individually or bind them to host settings; changing them while the window is open updates the title bar immediately.

`ResizeMode` retains **native authority**:
- `CanResize` / `CanResizeWithGrip`: both buttons may be shown, independently controlled by the new flags.
- `CanMinimize`: maximize/restore stays hidden even with `ShowMaximizeButton="True"`.
- `NoResize`: both buttons stay hidden regardless of the flags.

Hiding a caption button does **not** disable its Windows action: native system menu commands, window shortcuts, taskbar interactions, title-bar double-click, and snapping continue to obey `ResizeMode`. If you want a non-resizable dialog that cannot be maximized, use `ResizeMode="NoResize"` rather than relying on `ShowMaximizeButton="False"`. Close remains available and works normally.

The host is responsible for its application icon (`Window.Icon`), branding, and localized strings. Test title-bar interaction at different DPIs and with maximize/restore and Alt+Space.

## Using ArcWpf with MVVM

ArcWpf is **presentation-only**. It does not include a DI container, MVVM toolkit, navigation service, dialog service, or settings persistence. Bind its controls to your own ViewModels as you would bind standard WPF controls.

For dialogs, avoid calling the static UI facade directly from business ViewModels. Define an **application-owned** interface (for example `IConfirmationService`), implement that interface in the application's UI layer using `ArcMessageBox`, and inject it into the ViewModel. This keeps business tests independent of WPF and gives you full control over localization and ownership.

If you use `CommunityToolkit.Mvvm`, no ArcWpf-specific integration package is required; ordinary `Binding` and command patterns work.

## Resource conventions and customization

- Use **`ArcWindow` + `ArcWindowStyle`**. The former names `StyledWindow` / `StyledWindowStyle` were removed during the pre-release rename; they are not compatibility aliases.
- Use `DynamicResource` for light/dark palette brush references and `StaticResource` for stable named templates.
- Keep the full `Theme.xaml` dictionary order; deferred `StaticResource` lookups in a WPF template depend on where prerequisites are imported.
- Theme keys include `WindowBackgroundBrush`, `SurfaceBrush`, `PrimaryTextBrush`, `MutedTextBrush`, `AccentBrush`, `BorderBrush`, `FocusBorderBrush`, `EditorSelectionBrush`, and danger/success/warning brushes.
- The library does **not** override storage models, app-specific localization, host preferences, shell integration, or host shortcuts.

See [docs/ARCHITECTURE.md](ARCHITECTURE.md) for resource ordering, palette invalidation, extraction provenance, and architecture notes.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| `ArcWindow` or `ArcMessageBox` type not found | Ensure the WPF app references the ArcWpf assembly and uses `xmlns:ui="clr-namespace:ArcWpf.Controls;assembly=ArcWpf"`. Use the **new** `ArcWindow` name, including in the C# partial class. |
| `ArcWindowStyle` or a control style cannot be found | Merge `Theme.xaml` in `App.xaml` before windows are created. The lighter `WindowOnly.xaml` does not import general button/input/grid/menu styles. |
| `ThemeManager` throws at startup | Merge one theme entry before creating the manager. Initialize on the UI dispatcher, not in a worker or before the application resources exist. |
| `XamlParseException` mentioning `StaticResource` or a missing separator style | Do not reshuffle deferred control-template resource imports. Apply `ContextMenuSeparatorStyle` directly to separators inside ContextMenu/submenus. |
| MessageBox has incorrect ownership/centering | Pass `owner: this` from your window and invoke it on the WPF UI dispatcher. |
| Theme colors do not refresh in a detached popup | Review its resource scope and use `CreatePaletteDictionary()` with `ThemeChanged` to replace that popup palette. |
| Themed DataGrid unexpectedly allows editing | Use `ReadOnlyDataGridStyle` explicitly, or set the needed DataGrid behavior properties in your view. |
| Old sample uses `StyledWindow` | Replace the CLR type and `StyledWindowStyle` key with `ArcWindow` and `ArcWindowStyle` in **both** XAML and C#. |
