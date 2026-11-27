# P2 — Windows visual acceptance checklist

This checklist separates **automated evidence** from **hands-on visual acceptance**.
A green Windows CI build validates resources, WPF templates, theme transitions,
and NuGet consumption; it does **not** establish that every monitor/DPI and
Windows contrast-theme combination has been visually approved.

## Run the sample

On Windows with the .NET 10 SDK:

```powershell
dotnet run --project samples/ArcWpf.Showcase/ArcWpf.Showcase.csproj -c Release
```

Open **Data grids** in the sidebar to find a raised DataGrid inside a card and a full-width
`WorkspaceDataGridStyle` list using the same data. This makes the distinction
between elevated content and the workspace surface directly comparable.

## Theme and component matrix

Repeat in **Light**, **Dark**, and **System** modes (the Showcase sidebar selector controls
them). Use both mouse and keyboard.

| Area | Manual acceptance criterion |
| --- | --- |
| Window, cards, sidebar-like surface, workspace list | Dark surfaces retain a readable hierarchy without high-contrast seams; full-width DataGrid shares the window background while the embedded DataGrid remains elevated |
| TextBox, PasswordBox, ComboBox | Resting outline is discoverable, hover is stronger, focus is clearly blue, and invalid input stays visibly marked during a theme change |
| TreeView | Clicking an item selects it without a *keyboard-only* focus ring; navigating with keyboard shows the ring; selection survives when focus leaves |
| DataGrid | Selected row and cell agree; inactive selection stays visible without the active stripe; clicking/hovering does not hide selection |
| Tabs | Selected indicator is visible in both themes; keyboard cue is separate; compact strip remains usable at narrow widths |
| Buttons | Primary, secondary, ghost, danger and disabled variants remain distinct; hover, pressed, keyboard-focus and disabled states are coherent |
| Context menus and editable combo popups | Popups remain readable after Light/Dark switches; scrolling, highlight, and separator lines remain unobtrusive |
| Text selection | Selection and selected text stay legible in both themes, including dialog details |
| Slider | Thumb and filled track remain visible in both themes; Tab/arrow keys, horizontal/vertical orientation, reversed direction, ticks and disabled state work |
| ProgressBar | Determinate progress follows Value/Minimum/Maximum; indeterminate band moves smoothly and resizes without clipping; vertical and disabled states remain readable |
| ToggleButton / Switch | Off, checked, mixed, hover, pressed and disabled remain distinct; click and Space retain native state/command behavior; icon-only samples have an automation name; standard and icon toggles update immediately without animation; switch thumb slides gently without shifting layout, initial off/on/mixed positions are correct, rapid reversals settle correctly, and Windows animation-off preference makes subsequent changes immediate |
| DatePicker / Calendar | Open a real dropdown, type a localized date, clear it, navigate month/year/decade, select a range, inspect today/blackout/disabled dates, and switch themes with the calendar open |
| ListView / GridView | Plain items and columns both display; resize/reorder headers, scroll a large list, select multiple rows and move focus away; keyboard focus must not shift column alignment |
| RichTextBox | Edit and select formatted text, use undo/copy/paste, resize and scroll, verify read-only selection, invalid/focus outlines and theme changes |
| Menu | Alt/access keys, arrows, Enter/Esc, checked items, disabled items and real top-level/nested popups work; context menus retain their existing appearance |
| ToolBar / ToolBarTray | Horizontal and vertical bands, locked/unlocked grip, resizing and real overflow popup; verify keyboard focus, explicit item styles and theme changes with overflow open |
| StatusBar / StatusBarItem | Text and separators remain readable and understated; native docking and host content are preserved |
| GroupBox | Header, access keys, content alignment, disabled state and nested controls remain legible; empty Header does not leave a blank line |

## P0 refinement regression checks

- TextBox: empty focused placeholder, read-only copy, multiline scroll settings, focus and validation priority.
- ComboBox: mouse opening must not draw an inner outline on the selected item; selection uses a full-row fill and left mark. Compare mouse hover and keyboard browsing (including editable ComboBox), full-row FocusCue outline, disabled entry, unchanged text inset, custom accent, Light/Dark/HighContrast and 125–200% scaling. Use a real opened popup; check Escape, Enter and native selection.
- FormField: access key, description, required marker and preservation of host-bound automation/validation metadata.
- SearchBox: Chinese/Japanese IME composition, Enter, Escape, rapid edits and explicit repeat search.
- NumberBox: invalid draft inline message, high precision, minimum/maximum and keyboard order.
- DataGrid: cell focus overlay without content movement; editable grid row validation, automatic row height.
- Toast / Tag: protected messages queue instead of disappearing, timing starts on display, keyboard dismissal returns focus without stealing a host-assigned target.
- SettingsCard / NavigationView: long translated text, compact layout, iconless navigation, selection visibility.
- MessageBox: long translated labels wrap and details remain selectable; test small work areas and destructive dismissal.
- Button / ProgressBar: system animation preference, rapid reversals, hidden and unloaded indeterminate progress; no extra toggle animation.

## P1 visual refinement checks

- Compare default and compact density; verify custom resource overrides, active/inactive selection and non-moving keyboard focus.
- Inspect long text in tab headers, column headers, window title, menu entries and section headers.
- Verify menu icon/shortcut alignment, long menu scrolling, SplitButton open/close feedback, and equal-width segments.
- Verify breadcrumb overflow shows complete trailing segments and all ancestors remain selectable from its menu.
- Confirm larger tree disclosure and slider thumb targets, checkbox/radio row clicks, and nested disabled surfaces at 100%, 150%, and 200% DPI.

## Gallery navigation

- Select each category using mouse and arrow keys; the page header and content must match.
- Resize to the minimum window size; sidebar theme selection stays available, and only the current page scrolls.
- Edit a field, select a date or open an expander, visit another category and return; demo state must remain intact.
- Switch Light/Dark/System on each page and return to a previously visited page; resources should update without recreating its controls.
- Exercise the Feedback dialogs and loading overlay, Data grids, Desktop shell menus/overflow and Window caption controls after switching categories.

## Keyboard and focus scenarios

1. Use **Tab** to reach buttons, inputs, tabs, tree items and lists; the focus cue
   should follow keyboard navigation and should never be clipped.
2. Click a TreeView item with the mouse; check the selection is retained **without**
   an extra keyboard-focus outline. Then use keyboard navigation to obtain the cue.
3. Select a DataGrid row, focus an unrelated control, and return to the grid.
   Active, inactive, and hovered selected states must remain distinguishable.
4. Toggle a theme while a field has focus, and again while an invalid field is
   visible. Neither state should disappear or keep the old theme color.
5. Resize the window narrow enough to exercise compact tabs and horizontal/vertical
   scrollbars; labels and focus cues should not clip.

## Windows display / accessibility matrix

| Configuration | What to inspect |
| --- | --- |
| 100% scaling | Text, 1-DIP borders, focus outlines, row selection, tabs |
| 125% scaling | Border alignment, text clipping, scrollbars and header spacing |
| 150% scaling | Row and tab sizes, dialog content, popup placement |
| 200% scaling | High-DPI clipping, focus visibility and window chrome |
| Mixed-DPI monitors | Move a shown window between monitors; check title bar, popups, positioning and redraw |
| Windows **Contrast themes** | Test actual Windows light/dark contrast schemes, System mode switching, explicit HighContrast preview, paired selection colors, focus, disabled text, dialog and popup readability |

Disabled text does not use the normal text-contrast criterion. Input edges,
selection indicators and focus cues should remain discoverable; contrast
numbers alone are not a substitute for visual inspection.

## P2 accessibility and localization checks

| Area | Required Windows check |
| --- | --- |
| Keyboard-only | Tab / Shift+Tab across every page; Alt+Space, access keys, F4/Alt+Down, Escape, arrows, popup return and breadcrumb overflow focus |
| Narrator / Accessibility Insights | Names, required state, help text, live announcements for errors and loading; native selection and editable text patterns; no duplicate announcements or hidden breadcrumb controls |
| Locales | en-US, de-DE decimal separator, zh-CN IME, ja-JP IME, ar-SA RTL, and long translated labels; host Language and FlowDirection |
| Display | 100/125/150/200% and mixed-monitor moves; Showcase scale readout, popup placement, text wrapping, hit areas and maximize/restore |
| Contrast | Windows contrast changes while running, explicit preview, ordinary Light/Dark restoration, host overrides and detached palettes |
| Gallery | Ctrl+F, query by control name, no-results recovery, copy XAML, preserved page state, theme/scale readout |

Automated contracts cover palette completeness, contrast pairs, required metadata ownership, decimal localization and gallery wiring. They do not replace Narrator, mixed-DPI or visual testing.

## Accent color acceptance

- Verify Default matches the original palette byte-for-byte in Light/Dark. Compare System, preset and custom colors on already-created controls, including hover, pressed, focus and editor selection.
- Test saturated, near-black, near-white and grayscale seeds in both themes; check text/action contrast and actual composited editor selection.
- Change Windows accent while using explicit Light or Dark with system accent enabled; check active views and detached popups after the theme event.
- Verify custom mode is suspended in high contrast and restored when leaving it; the Showcase indicates the effective mode.
- Verify later host dictionaries override generated brushes, semantic status colors stay independent, preference events are distinct from effective palette events, and repeated applies do not grow merged dictionaries.
- Use keyboard to select each preset, enter an invalid and valid hex color, apply and reset. Confirm color settings are not unexpectedly persisted or written to Windows.
- Actual Windows runtime checks remain pending until performed.

## Final polish acceptance

- Verify selection marks against active selection backgrounds in default Light/Dark, custom accent and contrast palettes.
- Verify full-cell DataGrid validation and focus, selected calendar focus, disabled contrast buttons and selectors, and ComboBox editable/read-only, long labels, padding and scroll behavior.
- Check password placeholders, number drafts and IME confirmation, debounce changes, bounded notification queues and hidden-only breadcrumb menus.
- Verify manager replacement after disposal, accent state distinction, Foundation resource previews, and the collapsed appearance panel at the minimum gallery size.

## Showcase browsing and layout

- Verify the three navigation groups, persistent selected category while interacting with a demo, independent page scroll positions and Reset demo behavior.
- Search for ArcNumberBox, BreadcrumbBar, EditableDataGridStyle and ProgressBar; verify matching categories, section jumps, result count, Down Arrow navigation, clear-search recovery and no-result feedback. Ctrl+F focuses and selects the existing query.
- Verify category-local section jumps, the bounded XAML panel, copy feedback and the collapsible appearance settings at minimum window size and 100/125/150/200% DPI.
- Check Foundation swatch completeness and live ARGB labels in Default/System/Custom accent and Light/Dark/HighContrast modes. Compare visual token sizes against their actual resources.
- Check editable and read-only grid samples, wrapped inputs, independently reported search submissions, and the separate window chrome preview. The preview closes when its page unloads; resetting a demo must not change global theme settings.

## Deferred style loading

- Open the Data grids gallery page and explicitly load the editable, compact and read-only styles. Verify that the editable grid uses automatic row sizing without a BAML type conversion exception.
- The editable-grid regression test resolves the compiled named style, shows a real grid, and checks the effective row height in Light and Dark. A source-only XAML check cannot replace this test.

## Acceptance recording

- **Automated:** Windows CI must pass Build, Test, Pack and independent NuGet
  consumer smoke check for the PR head commit.
- **Manual:** A Windows operator records the OS version, display scales tested,
  Light/Dark/System checks, any screenshots, and any issues in the PR discussion.
- **Not yet manually certified:** Until that record exists, the visual/DPI and
  contrast-theme rows above are **pending**, not passed.

Avoid introducing new theme infrastructure for isolated visual defects. Prefer
reusing semantic color resources and fixing only the demonstrated control state.
