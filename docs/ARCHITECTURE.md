# Architecture and extraction notes

## Source provenance

The initial implementation was extracted and adapted from an earlier internal WPF application. Only general-purpose controls, styles and theming were carried over. Application-specific code paths were renamed or replaced to remove branding and domain coupling.

Brand images, application localization, cloud-provider glyphs, file-type glyphs, tray context menu, window-position persistence and application-specific shell behaviors were intentionally excluded.

## Responsibilities

- `ArcWpf.Controls`: window chrome and reusable content controls.
- `ArcWpf.Behaviors`: attached properties for focus, input state, menus and button chrome.
- `ArcWpf.Theming`: palette selection and OS mode tracking.
- `ArcWpf.Converters`: small presentation converters.
- `Themes/Theme.xaml`: stable all-in-one resource entry point.
- `Styles/`: reusable templates, default roles, and explicitly named variants.

## Dependency direction

Applications -> ArcWpf. ArcWpf -> WPF and Windows desktop BCL.

The host chooses app branding, localization, preference persistence, navigation and shutdown. `ArcWindow` has no global service lookup or business-specific service dependency.

## Themes and popups

`ThemeManager` finds the ArcWpf color ResourceDictionary by its assembly component URI recursively, rather than assuming a global resource index. It inserts one additional active palette dictionary **directly** into the supplied host ResourceDictionary immediately after the ArcWpf import; replacement of that direct merged dictionary invalidates live `DynamicResource` consumers. It avoids both the nested-dictionary invalidation issue and the freezing of styles' `SolidColorBrush` resources. The manager never clears unrelated host dictionaries. `ThemeChanged` is raised on effective palette changes. Different WPF applications can contain additional dictionaries before or after `Themes/Theme.xaml`.

Detached ContextMenu and Popup visual trees may need their own palette dictionary. Subscribe to `ThemeChanged`, replace only the old popup palette, and unsubscribe on teardown; do not clone every style dictionary.

## Known boundaries and validation

- ArcWpf adopts Apache-2.0 (see [LICENSE](../LICENSE)) for code it has the right to license. Preserve existing notices and verify rights to relicense extracted code before external distribution.
- Gallery is a separate application, not a fixture inside the source application.
- Check Win11, 100%/125%/150%/200% DPI, multiple monitors, taskbar locations, right-click/Alt+Space, minimized/maximized/resize modes.
- Run `dotnet build ArcWpf.slnx -c Release`, `dotnet test ArcWpf.slnx -c Release`, and visually inspect the Showcase on Windows.
- Dialog/Toast/LoadingView and application-specific layout helpers are deferred rather than artificially generalized.

## Optional integration and input state

`Themes/WindowOnly.xaml` imports the palette, tokens, icons, typography and window style only. The original full `Theme.xaml` remains unchanged to avoid deferred XAML resource regressions. Both work with `ThemeManager`.

`PreferenceChanged` reports selected mode, and `ThemeChanged` continues to report effective palette updates. Window chrome gets its caption-height metric from the rendered titlebar's `TitleBarGridLength` token (48 DIP default) instead of a separate hardcoded number. Only actual interactive titlebar children receive client hit-test handling; blank panels stay draggable. `FocusCue` uses per-Dispatcher state and weak focus references.

## Modal message dialogs

`ArcMessageBox` is a UI-layer modal entry point returning `ArcMessageBoxResult`. `ArcMessageBoxOptions` owns the semantic icon, action set, localized labels and optional details. The dialog is a `ArcWindow` that resolves its style from the host; its scoped Buttons/Icon imports allow operation with both full and WindowOnly theme resources. The owner is optional, but explicit ownership is recommended for correct modality and placement. Default and escape actions are conservative; host code must decide what to do after a result. Business code and MVVM view models should depend on an application-owned dialog-service abstraction instead of directly on this UI type.

## Public API naming

ArcWpf exposes `ArcWindow` as its custom native-window/chrome root, styled explicitly with `ArcWindowStyle` (including under `WindowOnly.xaml`). `ArcMessageBox` is the public dialog entry point; `ArcMessageBoxWindow` remains internal. Keep descriptive helper types such as `FormField` and `ThemeManager` within their namespaces rather than indiscriminately prefixing every member. The pre-release rename does not carry a legacy window type/style alias.
