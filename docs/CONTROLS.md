# Controls and usage

[Home](../README.md) · [Integration and themes](INTEGRATION.md) · [Architecture](ARCHITECTURE.md)

This guide covers the full ArcWpf theme. Named styles are opt-in unless otherwise noted. Examples use native WPF controls and host-owned data and commands; the library does not supply application logic.

## Controls and forms

The **full** `Theme.xaml` provides the styles described below. Many controls get an implicit visual style; special-purpose variants are named and opt-in.

### Buttons and typography

```xml
<StackPanel Orientation="Horizontal">
  <Button Content="Save" Style="{StaticResource PrimaryButton}"/>
  <Button Content="Cancel" Style="{StaticResource SecondaryButton}"/>
  <Button Content="More" Style="{StaticResource GhostButton}"/>
  <Button Content="Delete" Style="{StaticResource DangerButton}"/>
</StackPanel>

<TextBlock Text="Workspace" Style="{StaticResource TextHeadline}"/>
<TextBlock Text="Select an item" Style="{StaticResource TextMuted}"/>
<Border Style="{StaticResource SurfaceCard}">
  <TextBlock Text="Card content"/>
</Border>
```

Useful named resources include `PrimaryButton`, `SecondaryButton`, `GhostButton`, `DangerButton`, `IconButton`, `TextHeadline`, `TextTitle`, `TextMuted`, `TextCaption`, `SurfaceCard`, and `PaneSplitter`. Named styles are optional; check the [Showcase](../samples/ArcWpf.Showcase/) for rendered combinations.

### Toggle buttons, dates, and lists

The full theme automatically styles native `ToggleButton`, `DatePicker`, `Calendar`, `ListView`, `ListViewItem`, and `GridViewColumnHeader`. Use `ArcIconToggleButtonStyle` or `ArcSwitchStyle` for opt-in variants; these remain native ToggleButtons and retain commands, binding and three-state support. Give icon-only toggles an automation name. Standard and icon toggles update their visual states immediately. Only the opt-in switch uses a subtle 150 ms thumb slide and short press feedback; new transitions snap when Windows client-area animation is disabled. Native checked state, focus and commands are immediate.

Date controls preserve native parsing, culture, blackout dates, date ranges and calendar display modes. ListView keeps native view templates, column resizing/reordering, selection and virtualization settings. Sorting remains an application responsibility (for example, a GridViewColumnHeader click handler and ICollectionView.SortDescriptions); the theme does not imply a sort order.

```xml
<ToggleButton Content="Notifications" Style="{StaticResource ArcSwitchStyle}" IsChecked="{Binding NotificationsEnabled}"/>
<DatePicker SelectedDate="{Binding StartDate}"/>
<Calendar SelectionMode="SingleRange"/>
<ListView ItemsSource="{Binding Items}"/>
```

### Desktop application controls

The full theme styles `RichTextBox`, `Menu`, `ToolBar`, `ToolBarTray`, `StatusBar` and `StatusBarItem` automatically. The named `ArcRichTextBoxStyle`, `ArcMenuStyle`, `ArcToolBarStyle`, `ArcToolBarTrayStyle`, `ArcStatusBarStyle` and `ArcStatusBarItemStyle` are available for local overrides.

- RichTextBox retains native FlowDocument editing, selection, read-only mode, undo and commands. Set document-specific typography or explicit run colors in the host.
- Menu items inherit a scoped role-aware style; top-level items open downward and submenu rows reuse the context-menu style. Use `ArcMenuItemStyle` explicitly if a host resource scope overrides it. Existing context menus continue to use their named styles.
- ToolBar uses native band layout, overflow panels and WPF toolbar-specific item style keys. Set `ToolBar.OverflowMode` on children and `ToolBarTray.IsLocked` when a fixed toolbar is preferred. Supply a localized automation name for the toolbar; explicit item styles take priority.
- StatusBar keeps native DockPanel item layout, separators and host-defined content.

```xml
<DockPanel>
    <Menu DockPanel.Dock="Top">
        <MenuItem Header="_File"><MenuItem Header="_Open"/></MenuItem>
    </Menu>
    <ToolBarTray DockPanel.Dock="Top" IsLocked="True">
        <ToolBar AutomationProperties.Name="Formatting options">
            <Button Content="Bold" Command="EditingCommands.ToggleBold"/>
        </ToolBar>
    </ToolBarTray>
    <StatusBar DockPanel.Dock="Bottom">
        <StatusBarItem Content="Ready"/>
    </StatusBar>
    <RichTextBox/>
</DockPanel>
```

### Keyboard focus and state consistency

Call `FocusCue.Install()` **once** during application startup, as the Showcase does.
ArcWpf then uses the same keyboard-only cue for Buttons (including icon buttons),
TabItems, TreeViewItems, DataGridCells, themed ListBoxItems, CheckBoxes, and
RadioButtons. Mouse selection keeps its selection or hover feedback without
an extra keyboard-only outline. A field's active input border remains visible
while typing, including after switching themes.

Do not set `FocusCue.Visible` in application code; it is a presentation signal
managed by the library. Control styles subscribe directly to that attached
property, so keyboard modality changes repaint immediately. Standard WPF
selection, validation, data binding, and tab navigation remain native.

### Labels, placeholders, and validation

```xml
<ui:FormField Label="Email address" Error="{Binding EmailError}">
  <TextBox Text="{Binding Email, UpdateSourceTrigger=PropertyChanged}"
           assist:InputAssist.Placeholder="name@example.com"/>
</ui:FormField>

<ui:FormField Label="Password">
  <PasswordBox assist:InputAssist.Placeholder="Enter password"/>
</ui:FormField>
```

- `FormField.Label` shows a label and adds automation naming when the child does not already have host-provided metadata.
- `FormField.Error` displays an error, applies an invalid visual state, and provides accessible help text while respecting existing host bindings.
- `FormField.Description` provides optional help text; `IsRequired` displays a required marker (the host still validates). Labels can use WPF access keys, e.g. `_Name`. TextBox keeps its placeholder visible when empty, forwards scroll settings, and uses a distinct read-only surface.
- `InputAssist.Placeholder` works with the themed text/password input templates.
- PasswordBox placeholder tracking stores **only empty/non-empty state**, not the password in a bindable string property. Use your application's password-handling policy; ArcWpf does not provide a password-string binding API.
- `InputAssist.IsInvalid="True"` is available for explicit validation states without using a FormField.

### Slider, ProgressBar and GroupBox

The full `Theme.xaml` now implicitly styles native WPF `Slider`, `ProgressBar` and `GroupBox` controls. Their optional named equivalents are `ArcSliderStyle`, `ArcProgressBarStyle` and `ArcGroupBoxStyle`. Colors update with Light/Dark/System theme changes; `WindowOnly.xaml` intentionally leaves them unstyled.

```xml
<Slider x:Name="Volume" Minimum="0" Maximum="100" Value="45"
        TickFrequency="5" IsSnapToTickEnabled="True" />
<ProgressBar Minimum="0" Maximum="100"
             Value="{Binding Value, ElementName=Volume}"/>
<ProgressBar IsIndeterminate="True"/>
<GroupBox Header="_Playback options">
  <CheckBox Content="Enable notifications"/>
</GroupBox>
```

- **Slider:** 24-DIP thumb hit target with a smaller visible glyph, 4-DIP track with accent-filled minimum side, keyboard-only focus ring, hover/drag/disabled states. Supports horizontal/vertical orientation, tick placement, direction reversal, `IsSnapToTickEnabled` and native drag/keyboard commands. Its template uses WPF's `PART_Track`.
- **ProgressBar:** 6-DIP progress indicator, responsive repeating animation in indeterminate mode, horizontal/vertical orientation and disabled state. WPF still measures `PART_Indicator` against `PART_Track` for determinate `Value`. The earlier `ThemedProgressBar` named style remains available as an alias.
- **GroupBox:** 8-DIP radius, clear header separator, 16-DIP content padding, native Header/HeaderTemplate support, access keys and normal nested keyboard navigation. An unset Header collapses the header row. For self-contained cards without grouping semantics, prefer `SurfaceCard`.

Neither `Slider` nor `GroupBox` introduces a new C# control class. Call `FocusCue.Install()` once on application startup for the Slider keyboard-only focus cue.

### Expander: themed disclosure panels

The full `Theme.xaml` applies `ArcExpanderStyle` implicitly to ordinary WPF `Expander` controls. It uses the same surface, border, 8-DIP radius, 40-DIP header and semantic Light/Dark brushes as other ArcWpf controls. The complete header is clickable; hover, pressed, disabled and keyboard-only focus states follow the existing `FocusCue` convention.

```xml
<Expander Header="Advanced settings" IsExpanded="False">
  <StackPanel>
    <TextBlock Text="Advanced options"/>
    <CheckBox Content="Enable extra logging" Margin="0,8,0,0"/>
  </StackPanel>
</Expander>
```

`IsExpanded` remains the standard bindable WPF dependency property; header templates, custom headers, content templates, and `ExpandDirection` (Down / Up / Left / Right) remain supported. `Padding` controls **expanded content** spacing; the header has a consistent built-in hit target. For a local explicit style, set `Style="{StaticResource ArcExpanderStyle}"`. The palette updates automatically when `ThemeManager` switches modes, without replacing the control.

Like other control styles, `Expander` is **not** styled by `WindowOnly.xaml`. Call `FocusCue.Install()` once at startup for keyboard-only focus outlines.

### TabControl: standard and compact tabs

The full `Theme.xaml` styles ordinary WPF `TabControl` and `TabItem` **implicitly** with an understated accent underline, a connected hairline rule, light/dark semantic brushes, hover, disabled and keyboard-only focus states. Tabs keep native WPF selection, content, item templates, and keyboard navigation; the control does not implement browser-style close/reorder behavior.

```xml
<TabControl SelectedIndex="{Binding SelectedSectionIndex, Mode=TwoWay}">
  <TabItem Header="General">
    <TextBlock Text="General settings" Margin="12"/>
  </TabItem>
  <TabItem Header="Appearance">
    <TextBlock Text="Appearance settings" Margin="12"/>
  </TabItem>
</TabControl>

<!-- Compact, 32-DIP settings tabs. Explicit TabItems need the matching style. -->
<TabControl Style="{StaticResource CompactTabControlStyle}">
  <TabItem Header="General" Style="{StaticResource CompactTabItemStyle}">
    <TextBlock Text="Settings" Margin="12"/>
  </TabItem>
</TabControl>
```

The standard height is 40 DIP, the compact height is 32 DIP. `ArcTabControlStyle`, `ArcTabItemStyle`, `CompactTabControlStyle`, and `CompactTabItemStyle` are named customization points. Header/content templates can contain any host UI. Use `TabControl.Padding` for your content spacing and `TabItem.Padding` for label spacing.

**Header and content alignment are independent.** Set `TabControl.HorizontalContentAlignment="Stretch"` and `VerticalContentAlignment="Stretch"` to make the selected content fill its available area. ArcWpf's `TabItem` style follows these TabControl values by default, while an explicit `TabItem.HorizontalContentAlignment` / `VerticalContentAlignment` overrides the content alignment of that particular tab. Neither changes the header position, which stays centered by default. To align a header differently, set `assist:TabAlignmentAssist.HeaderHorizontalAlignment` / `HeaderVerticalAlignment` on its `TabItem` (with `xmlns:assist="clr-namespace:ArcWpf.Behaviors;assembly=ArcWpf"`). ArcWpf resynchronizes the native selected-content presenter after a tab switch, so live alignment changes remain effective; `TabAlignmentAssist.SyncSelectedContentAlignment="False"` opts out if you supply a custom control template.

Headers stay on **one row** (or one column for Left/Right); the header strip gets a horizontal/vertical scrollbar if space is insufficient, and the selected header is automatically revealed after keyboard or programmatic selection and resizing. `TabStripPlacement` Top/Bottom/Left/Right is supported, including a position-matched accent indicator. Overflow is intentionally **not** a browser-style auto-shrinking tab strip. To avoid unreadable labels, cap the width of exceptionally long headers or supply a trimming `HeaderTemplate` and tooltip.

The full style applies only where `Theme.xaml` is merged. `WindowOnly.xaml` does not bring in tab styles. If you already have a custom TabControl, give it an explicit `Style` or scope your resource dictionary. Keyboard-only focus rings integrate with `FocusCue.Install()` as described above.

### DataGrid, ListBox, and selection

DataGrid retains the elevated `SurfaceBrush` by default so it fits in cards and dialogs.
For an edge-to-edge file list or workspace table, opt in to
`WorkspaceDataGridStyle` (using `WindowBackgroundBrush`). This is a
**visual-only** override; set read-only and column behavior separately when needed.
For the common read-only file list, use `ReadOnlyWorkspaceDataGridStyle`:
it derives from `ReadOnlyDataGridStyle`, combines its read-only/column defaults
with the flat workspace background, and still allows local property overrides.

ComboBox dropdown items use a full-row selection background and left indicator. Native `IsHighlighted` supplies background feedback; only `FocusCue.Visible` supplies a row-wide focus outline. The outline and marker do not affect content padding or native selection. Call `FocusCue.Install()` once for keyboard focus feedback.

TextBox, PasswordBox and ComboBox use `InputBorderBrush` for their resting outline,
`InputHoverBorderBrush` on hover, and `FocusBorderBrush` while focused;
validation errors still take precedence. Secondary buttons have a stronger
neutral outline, while primary, danger and ghost variants keep their own borders.
Tabs now use `AccentTextBrush` for the selection indicator, improving contrast
without changing the primary button accent. TreeView uses the same
`FocusCue.Visible` keyboard-focus signal as buttons, tabs and grids; call
`FocusCue.Install()` once on application startup to distinguish keyboard from mouse focus.

The Showcase includes embedded read-only, full-width workspace, editable and compact DataGrids. See [visual acceptance checklist](UX-VISUAL-ACCEPTANCE.md)
for Light/Dark, interaction-state, Windows contrast-theme, and DPI checks.

Use the named read-only style when the view should not permit editing or row creation:

```xml
<DataGrid ItemsSource="{Binding Items}"
          AutoGenerateColumns="False"
          Height="240"
          Style="{StaticResource ReadOnlyDataGridStyle}">
  <DataGrid.Columns>
    <DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="*"/>
    <DataGridTextColumn Header="Status" Binding="{Binding Status}" Width="120"/>
  </DataGrid.Columns>
</DataGrid>

<ListBox ItemsSource="{Binding Choices}"
         Style="{StaticResource ThemedListBox}"/>
```

**Important:** the implicit DataGrid style changes appearance only; it does **not** change WPF's editing, column generation, or row creation defaults. `ReadOnlyDataGridStyle` explicitly opts into read-only behavior. Do not globally force read-only behavior in the host.

DataGrid rows/cells, TreeView items, and the opt-in `ThemedListBoxItem` distinguish hover
(`HoverBrush`), selected (`SelectedBrush`), and selected after focus leaves the control
(`InactiveSelectedBrush`). Keyboard focus remains a separate outline where supported;
the DataGrid's active selection stripe disappears when selection becomes inactive.
Hosts can override the semantic brushes without replacing templates.

TextBox, PasswordBox, and editable ComboBox use `EditorSelectionBrush` at the normal-theme `SelectionOpacity=0.60` (1.0 in HighContrast) for visibly distinct text selection. The paler `SelectedBrush` is for list/tree/grid row selection, **not** text editing; selected text remains readable in both themes.

### Context menus

Menu item styling is deliberately **opt-in** to avoid changing ordinary WPF top-level menu bars:

```xml
<Button Content="Right-click me" Style="{StaticResource SecondaryButton}">
  <Button.ContextMenu>
    <ContextMenu>
      <MenuItem Header="Open" Style="{StaticResource ContextMenuItemStyle}"/>
      <Separator Style="{StaticResource ContextMenuSeparatorStyle}"/>
      <MenuItem Header="Delete" Style="{StaticResource ContextMenuItemStyle}"
                assist:MenuAssist.IsDanger="True"/>
    </ContextMenu>
  </Button.ContextMenu>
</Button>
```

Apply `ContextMenuItemStyle` to submenu `MenuItem` elements too, and `ContextMenuSeparatorStyle` to **each** ContextMenu separator (including submenu separators). Do not globally assign the context-menu item style to all WPF `MenuItem` elements. This also avoids deferred XAML resource-resolution failures.

### Basic primitives and splitters

`Label` and `Hyperlink` are themed automatically in the full theme. Label retains its native access key and Target; links remain underlined and retain native commands/navigation. Use `ArcRepeatButtonStyle` and `ArcThumbStyle` explicitly for standalone repeat actions and drag handles; built-in range controls keep their own templates. The host owns drag behavior and any keyboard alternative for drag-only interactions.

For a resizable grid, use `ArcColumnSplitterStyle` or `ArcRowSplitterStyle` in a dedicated 8-DIP gutter with adjacent resizable rows or columns. Both preserve native keyboard resizing. The existing `PaneSplitter` stays unchanged for legacy shell layouts. `ThemedListBox` applies `ThemedListBoxItem` automatically, including generated containers, and honors host scroll settings.

### Modern application controls

The full theme also registers six lightweight composite controls in `ArcWpf.Controls`.
They reuse native WPF input, command, menu and selection behavior, semantic brushes and the same control sizing as the rest of ArcWpf. No additional packages are needed.

| Control | Main API | Behavior |
| --- | --- | --- |
| `ArcSearchBox` | `Text`, `Placeholder`, `SearchCommand`, `AutoSearch`, `SearchDelay`, `SearchSubmitted` | Enter submits; Esc or the clear button clears and submits an empty query. Optional debouncing (300 ms default); the host owns actual search and cancellation. |
| `ArcNumberBox` | `Value` (decimal), `Minimum`, `Maximum`, `Step`, `DecimalPlaces`, `IsReadOnly`, `HasInvalidText`, `Commit()` | Culture-aware native text editing; Enter/focus loss commits, Esc restores, Up/Down or held buttons step. Invalid drafts stay visible and never change Value. |
| `ArcInfoBar` | `Title`, `Message`, `Severity`, `IsOpen`, `IsClosable`, `ActionCommand`, `ActionContent`, `Closed` | Inline, dismissible feedback. Bind IsOpen for persistent host state. |
| `ArcToastHost` | `Show()`, `Clear()`, `MaxVisible`, `MaxPending` | Scoped in-app notification stack; default five seconds for ordinary messages; warnings, errors and actionable messages persist by default. Pauses while hovered/focused, clears when unloaded. |
| `ArcSplitButton` | `Content`, `Command`, `CommandParameter`, `CommandTarget`, `DropDownMenu`, `PrimaryClick` | Separate primary and menu actions. Native ContextMenu supports keyboard navigation, F4 / Alt+Down opens it. |
| `ArcSegmentedControl` | Native `ItemsSource`, `SelectedItem`, `SelectedValue`, `SelectedIndex`, `ItemTemplate` | Single selection (including no selection); native ListBox keyboard and selection automation. |

```xml
<ui:ArcSearchBox Text="{Binding Query}" SearchCommand="{Binding SearchCommand}"
                 AutoSearch="True" AutomationProperties.Name="Search files"/>
<ui:ArcNumberBox Value="{Binding Quantity}" Minimum="0" Maximum="100"
                 Step="1" AutomationProperties.Name="Quantity"/>
<ui:ArcInfoBar Severity="Success" Title="Saved" Message="Settings updated."
               IsOpen="{Binding ShowSaved}"/>
<ui:ArcSplitButton Content="Export" Command="{Binding ExportCommand}">
  <ui:ArcSplitButton.DropDownMenu>
    <ContextMenu DataContext="{Binding PlacementTarget.DataContext, RelativeSource={RelativeSource Self}}">
      <MenuItem Header="Export JSON" Style="{StaticResource ContextMenuItemStyle}"
                Command="{Binding ExportJsonCommand}"/>
    </ContextMenu>
  </ui:ArcSplitButton.DropDownMenu>
</ui:ArcSplitButton>
<ui:ArcSegmentedControl ItemsSource="{Binding ViewModes}"
                         SelectedItem="{Binding SelectedMode}" AutomationProperties.Name="View mode"/>
```

Place a toast host above the window content in a Grid, without a full-screen hit-test layer:

```xml
<Grid>
  <!-- Existing application content -->
  <ContentControl Content="{Binding CurrentView}"/>
  <ui:ArcToastHost x:Name="Toasts" Panel.ZIndex="10" Margin="16"/>
</Grid>
```

```csharp
Toasts.Show("Saved", "Your changes were saved.", ArcInfoBarSeverity.Success);
Toasts.Show("Offline", "Check your connection.", ArcInfoBarSeverity.Warning, TimeSpan.Zero);
```

Toast is not an OS notification service. Hosts own notification placement, translations, and action commands. Use Show/Clear rather than modifying Items/ItemsSource directly; when MaxVisible (default 4) is reached, an unhovered, unfocused transient ordinary toast may be replaced. If all visible messages are protected, incoming messages wait until a slot opens; their timeout starts when displayed. Lowering MaxVisible does not force-close important messages. Use inline InfoBar for feedback that must remain available. Toast duration is paused while the host is hidden. Calls must be made on the owning UI dispatcher.

SearchCommand receives the current query as its parameter, including an empty query on clear. Debounced submission waits for IME composition to commit and avoids repeating the last submitted query; explicit Enter/Submit still supports deliberate refresh. AutoSearch defaults off and does not submit a prepopulated value at load. NumberBox uses CurrentCulture for parsing/formatting unless its optional `Culture` is set (e.g. `CultureInfo.GetCultureInfo("de-DE")`); changing Culture restores the committed value rather than reinterpreting a draft. Set WPF Language and FlowDirection on the host for localized native controls; DecimalPlaces controls the minimum number of displayed decimals (-1 uses general decimal formatting); significant digits are never hidden by rounding. Invalid drafts do not update the committed value. HasInvalidText reports draft validity; ShowInvalidText exposes visible feedback after a failed commit attempt. IME composition does not trigger premature submission. Minimum wins if Maximum is set below it, and Value is coerced to the range. Hosts should bind HasInvalidText or call Commit() before accepting a form. Use AutomationProperties.Name on composite inputs and localize their button labels and invalid-message text.

### Composite interaction controls

These composite controls use the same full-theme resources; they do not add routing, a settings store or application state management.

| Control | Simple use | Extensibility |
| --- | --- | --- |
| `ArcBreadcrumbBar` | Add `ArcBreadcrumbItem` children or bind ItemsSource; the final item represents the current location. | Native per-item Command, ItemInvoked event with item/index, ItemTemplate and overflow ancestor menu. |
| `ArcEmptyState` | Title, Description, optional Icon. | ActionContent + ActionCommand, ActionCommandParameter, arbitrary extra Content. |
| `ArcBadge` / `ArcTag` | Content and Tone (Neutral, Accent, Information, Success, Warning, Error). | IsRemovable, RemoveRequested or RemoveCommand + parameter; host removes the item. |
| `ArcNavigationView` | Add ArcNavigationItem entries with Content and Icon, set SelectedIndex. | Native ItemsSource, SelectedItem, SelectedValue, ItemTemplate, ItemContainerStyle, GroupStyle, bindable IsPaneOpen and pane widths. |
| `ArcSkeleton` | Height / Width, Shape (Rectangle or Circle). | IsAnimated opt-out; pulses only while loaded, visible and Windows animations are enabled. |
| `ArcSettingsCard` | Header, Description, optional Icon, native editor as Content. | HeaderTemplate, ContentTemplate and independent ActionCommand / ActionContent / ActionLabel. |

```xml
<ui:ArcBreadcrumbBar ItemInvoked="OnBreadcrumbInvoked">
  <ui:ArcBreadcrumbItem Content="Workspace"/>
  <ui:ArcBreadcrumbItem Content="Reports"/>
  <ui:ArcBreadcrumbItem Content="November"/>
</ui:ArcBreadcrumbBar>
<ui:ArcEmptyState Title="No files" Description="Upload your first file."
                  Icon="{StaticResource IconFolder}" ActionContent="Upload"
                  ActionCommand="{Binding UploadCommand}"/>
<ui:ArcBadge Content="Ready" Tone="Success"/>
<ui:ArcTag Content="{Binding FilterName}" IsRemovable="True"
           RemoveCommand="{Binding RemoveFilterCommand}" RemoveCommandParameter="{Binding}"/>
<ui:ArcNavigationView SelectedIndex="0">
  <ui:ArcNavigationItem Content="Files" Icon="{StaticResource IconFolder}"/>
  <ui:ArcNavigationItem Content="Settings" Icon="{StaticResource IconSettings}"/>
</ui:ArcNavigationView>
<ui:ArcSkeleton Height="12" Width="160"/>
<ui:ArcSkeleton Shape="Circle" Height="40" IsAnimated="False"/>
<ui:ArcSettingsCard Header="Notifications" Description="Receive status updates."
                    Icon="{StaticResource IconInfo}">
  <ToggleButton Style="{StaticResource ArcSwitchStyle}" IsChecked="{Binding NotificationsEnabled}"
                AutomationProperties.Name="Receive notifications"/>
</ui:ArcSettingsCard>
```

BreadcrumbBar keeps a contiguous suffix of complete path segments and exposes an ancestor menu when width is insufficient; the current location alone may be shortened to fit. Hidden ancestors remain accessible from the menu; the host updates the path on ItemInvoked. The overflow menu lists only hidden ancestors and forwards their native button actions. Constrain width in a Grid or DockPanel to enable overflow. Use data items or ArcBreadcrumbItem children, not arbitrary visual containers. Set OverflowLabel for localization.

NavigationView is a ListBox, not a router. Set OpenPaneWidth / CompactPaneWidth rather than a local Width if the pane should collapse. Use Icon for a compact icon-only mode; items without icons show the first text element of their label in compact mode, with full tooltip text. Set ArcNavigationItem.Label explicitly for custom data items or templates. Supply an accessible name for custom item templates. Data-bound icons can be mapped in a native ItemContainerStyle targeting ArcNavigationItem. For grouped data, use ICollectionView.GroupDescriptions and a GroupStyle with ContainerStyle="{StaticResource ArcNavigationGroupStyle}". Group headers hide in compact mode.

Skeleton is decorative and does not intercept pointer input; the host should expose a loading status and swap the actual content when ready. EmptyState and SettingsCard show their action only when a command is supplied (EmptyState also requires ActionContent). SettingsCard automatically stacks its editor/action below the heading at widths under 360 DIP; set CompactThreshold to customize this breakpoint (0 disables it). SettingsCard deliberately keeps editor and navigation actions separate; use a descriptive ActionLabel for icon-only actions. Tags never modify host collections by themselves; use a command or event to perform the removal. Tone indicates meaning but text should also communicate the state.

Editable grids can opt into `EditableDataGridStyle` (native row headers and automatic row height). Validation is visible without the native row error adorner; keyboard focus is painted over the cell without changing its content inset.

### Visual density and component refinements

- The design token dictionary includes shared semantic sizes (24/32/36/40 DIP), glyph sizes, row and section padding, selection indicators, popup bounds and disabled opacity. Existing resource keys are retained.
- `CompactListViewStyle` and `CompactDataGridStyle` opt into 32-DIP rows. Existing default lists and grids remain unchanged apart from the themed dialog list minimum row height (30 to 32 DIP). Native sorting, selection, editing and virtualization are preserved.
- `EqualWidthSegmentedControlStyle` fills the available width with equal segments; the default style stays content-sized and scrollable. `CompactEmptyStateStyle` reduces surrounding padding without replacing its content template.
- GridView and tabs expose plain-text header tooltips, not custom visual headers; default tab headers are capped at 280 DIP and can be overridden with MaxWidth. The window title area is capped at 300 DIP.
- Context menus reserve a consistent icon column, and long menus have bounded scrollable surfaces. SplitButton visually indicates when its menu is open. The tree disclosure and slider thumb have larger hit targets while preserving visible glyph sizes.

### Accessibility, localization and DPI

Call `FocusCue.Install()` once; keyboard focus is distinct from selection and stays visible on subsequent focus interactions in contrast mode. Use AutomationProperties.Name on icon-only controls and composite inputs, and HelpText for additional context. FormField forwards the plain access-key label, description and required metadata without replacing host bindings; errors, busy messages and inline feedback raise coalesced live-region events after layout. NumberBox retains native editable text and button automation patterns (its decimal API is not exposed as a lossy double-valued range pattern).

Set the host's WPF Language and FlowDirection as appropriate, pass translated labels through existing control properties and dialog options, and optionally set NumberBox.Culture. No application-wide translation service is imposed. Test IME, decimal separators, long translations and right-to-left layout in the actual host.

The Showcase and independent NuGet smoke executable opt into PerMonitorV2 through app.manifest. A consuming application's own manifest controls DPI awareness; a class library cannot change the host's process DPI mode. Keep DIP dimensions and layout rounding rather than applying an extra manual scale transform. See [visual acceptance](UX-VISUAL-ACCEPTANCE.md) for the Windows validation matrix.

### Final visual refinements

Selection marks use AccentTextBrush so they remain visible over neutral and accent-tinted selection backgrounds. DataGrid cell focus and validation are independent of content padding. Selected calendar days use OnAccentBrush for the focus outline. Contrast mode has a dedicated DisabledTextBrush and distinct disabled button chrome; ordinary theme opacity is unchanged. ComboBox popups open without animation, forward scroll settings and honor content padding. Password placeholders remain visible until text is entered.

NumberBox preserves HasInvalidText as draft validity and uses ShowInvalidText for presentation after a failed commit; composition input does not submit prematurely. SearchBox reschedules pending work when debounce settings change. ToastHost.MaxPending defaults to 32 (zero disables queuing); oldest replaceable waiting messages are dropped first, otherwise the newest waiting message is rejected and returned closed. Inspect IsOpen if delivery matters. Breadcrumb overflow lists only hidden ancestors.

The Foundation gallery page centralizes live semantic colors, typography, spacing, radii, control dimensions and interaction examples. The sidebar appearance panel is collapsible.

## Loading and busy states

ArcWpf provides two **opt-in**, MVVM-friendly loading controls in the full `Theme.xaml`:

- `ArcLoadingIndicator`: a compact, indeterminate ring for buttons, rows, toolbars, or empty areas. It supports `IsActive`, `IndicatorSize` (8–128 DIP; default 24), `Message`, and `IsAnimated`.
- `ArcLoadingOverlay`: a `ContentControl` that covers **only its own content**. Bind `IsLoading`; configure `LoadingMessage`, `IndicatorSize` (default 32), `LoadingDelay` (default 150 ms), and `BlocksInput` (default true). `IsShowing` is read-only and reflects whether the delay has elapsed.

```xml
<ui:ArcLoadingIndicator IsActive="{Binding IsRefreshing}"
                        IndicatorSize="16"
                        Message="{Binding LoadingLabel}"/>

<ui:ArcLoadingOverlay IsLoading="{Binding IsLoading}"
                      LoadingMessage="Loading files..."
                      LoadingDelay="0:0:0.15">
  <DataGrid ItemsSource="{Binding Files}"
            Style="{StaticResource ReadOnlyDataGridStyle}"/>
</ui:ArcLoadingOverlay>
```

For a bare spinner, give an accessible name if `Message` is empty (e.g., `AutomationProperties.Name="Loading files"`). Supply host-localized status strings; ArcWpf does not choose the language. Status controls use polite live-region metadata. The indicator honors Windows' reduced-animation preference, including changes while running; `IsAnimated="False"` also forces the static fallback. Animation stops when inactive, hidden, or unloaded.

`LoadingDelay` prevents a flash during short requests. `BlocksInput=True` disables keyboard interaction with hosted content and intercepts pointer input **immediately** while busy, even during the visual delay. Set it to false only for non-blocking background refreshes. Do not put the action that dismisses loading *inside* a blocking overlay, and do not block the UI dispatcher while awaiting work.

Loading indicates indeterminate work; for measurable transfers use the existing determinate `ProgressBar` instead. The overlays do not implement cancellation, timeouts, retries, or async orchestration: those remain owned by the host and its ViewModel.

## Message dialogs

`ArcMessageBox` displays a synchronous **modal** dialog on the WPF UI thread. It uses the same title-bar, typography, action buttons, palette, and selection styling as the host. **Pass an explicit owner whenever possible** for correct modality and centering.

### Information, success, warning, and error

```csharp
using ArcWpf.Controls;

// Inside an ArcWindow/Window code-behind:
ArcMessageBox.Show("Settings saved.", "Saved", ArcMessageBoxIcon.Success, owner: this);

ArcMessageBox.Show(new ArcMessageBoxOptions
{
    Title = "Connection failed",
    Message = "The request could not be completed.",
    Icon = ArcMessageBoxIcon.Error,
    Details = "A more technical, selectable explanation."
}, owner: this);
```

Optional `Details` expands on demand; the message and details fields are selectable and scrollable.

### Confirm an action safely

```csharp
var result = ArcMessageBox.Show(new ArcMessageBoxOptions
{
    Title = "Delete selected items?",
    Message = "This action cannot be undone.",
    Icon = ArcMessageBoxIcon.Warning,
    Buttons = ArcMessageBoxButtons.YesNo,
    Destructive = true
}, owner: this);

if (result == ArcMessageBoxResult.Yes)
{
    // Delete only after an explicit affirmative choice.
}
```

Supported buttons and common return values:

| `ArcMessageBoxButtons` | Visible actions | Esc / title-bar close |
| --- | --- | --- |
| `Ok` | OK | `None` |
| `OkCancel` | Cancel, OK | `Cancel` |
| `YesNo` | No, Yes | `No` |
| `YesNoCancel` | Cancel, No, Yes | `Cancel` |
| `RetryCancel` | Cancel, Retry | `Cancel` |

Available icons: `None`, `Information`, `Success`, `Warning`, `Error`, and `Question`.

- Enter activates `DefaultResult` (or the safe built-in default: No/Cancel for confirmations, OK for normal OK/Cancel). `DefaultResult` must be one of the visible buttons.
- `Destructive=true` uses danger styling for the affirmative button and defaults to the non-destructive choice.
- Esc / X will **not** affirm destructive actions.
- The host supplies localized text through `OkText`, `CancelText`, `YesText`, `NoText`, `RetryText`, `ShowDetailsText`, and `HideDetailsText`.
- `ArcMessageBox.Show(...)` must be called from the UI dispatcher. For background work, dispatch the **UI call** onto the WPF dispatcher; don't call it directly from a worker thread.

## Component recipes and API notes

All XAML fragments below assume the full theme and the following declarations on the containing view:

```xml
xmlns:ui="clr-namespace:ArcWpf.Controls;assembly=ArcWpf"
xmlns:assist="clr-namespace:ArcWpf.Behaviors;assembly=ArcWpf"
```

Fragments with bindings require the named properties or commands on your own view model. Add multiple sibling controls to a panel. Links to the Showcase point to runnable examples rather than isolated markup.

### SearchBox

```xml
<ui:ArcSearchBox Text="{Binding Query, Mode=TwoWay}"
                 Placeholder="Search documents"
                 AutoSearch="True" SearchDelay="0:0:0.3"
                 SearchCommand="{Binding SearchCommand}"
                 ClearButtonLabel="Clear search"
                 AutomationProperties.Name="Search documents"/>
```

Use AutoSearch for filtering and leave it false for explicit submission. SearchCommand receives the query string, not the control; the host cancels stale requests and handles asynchronous errors. Submit() explicitly submits the current query. Alternatively handle SearchSubmitted and read Text. Choose one execution path to avoid duplicate work.

### NumberBox

```xml
<ui:ArcNumberBox x:Name="Price" Value="{Binding Price, Mode=TwoWay}"
                 Minimum="0" Maximum="1000" Step="0.25" DecimalPlaces="2"
                 InvalidTextMessage="Enter a valid price."
                 AutomationProperties.Name="Price"/>
```

Value, Minimum, Maximum and Step are decimal values. Culture defaults to CurrentCulture; set it in code when a specific locale is required. DecimalPlaces controls minimum displayed precision, not rounding. Check Commit() before accepting a form; an invalid draft must not be treated as a new value. HasInvalidText and ShowInvalidText are read-only. Localize IncreaseLabel, DecreaseLabel and InvalidTextMessage.

### InfoBar and ToastHost

```xml
<ui:ArcInfoBar Severity="Warning" Title="Connection interrupted"
               Message="Try reconnecting."
               IsOpen="{Binding ShowWarning, Mode=TwoWay}"
               ActionContent="Reconnect" ActionCommand="{Binding ReconnectCommand}"
               CloseButtonLabel="Dismiss warning"/>
```

InfoBar is inline feedback; ToastHost is a scoped notification stack. MaxVisible defaults to 4 and MaxPending defaults to 32. MaxPending=0 disables waiting. On overflow the oldest replaceable waiting message is removed first; if none can be removed, the newest waiting message is rejected. Show returns an ArcInfoBar; check IsOpen when delivery matters. TimeSpan.Zero requests a persistent notification. Use inline feedback for information that must not be lost.

### SplitButton and segmented selection

```xml
<ui:ArcSplitButton Content="Export" Command="{Binding ExportCommand}"
                   DropDownLabel="Export options">
  <ui:ArcSplitButton.DropDownMenu>
    <ContextMenu DataContext="{Binding PlacementTarget.DataContext, RelativeSource={RelativeSource Self}}">
      <MenuItem Header="Export CSV" Style="{StaticResource ContextMenuItemStyle}"
                Command="{Binding ExportCsvCommand}"/>
    </ContextMenu>
  </ui:ArcSplitButton.DropDownMenu>
</ui:ArcSplitButton>

<ui:ArcSegmentedControl Style="{StaticResource EqualWidthSegmentedControlStyle}"
                         SelectedIndex="{Binding SelectedView, Mode=TwoWay}"
                         AutomationProperties.Name="View mode">
  <ListBoxItem Content="List"/>
  <ListBoxItem Content="Grid"/>
</ui:ArcSegmentedControl>
```

Use a bounded set of peer options for segmented selection. The host owns the resulting view and primary/secondary action commands.

### BreadcrumbBar and NavigationView

```xml
<ui:ArcBreadcrumbBar ItemInvoked="OnBreadcrumbInvoked" OverflowLabel="More locations">
  <ui:ArcBreadcrumbItem Content="Workspace"/>
  <ui:ArcBreadcrumbItem Content="Reports"/>
  <ui:ArcBreadcrumbItem Content="November"/>
</ui:ArcBreadcrumbBar>

<ui:ArcNavigationView IsPaneOpen="{Binding IsPaneOpen, Mode=TwoWay}"
                      OpenPaneWidth="200" CompactPaneWidth="48"
                      SelectedIndex="{Binding SelectedPage, Mode=TwoWay}"
                      AutomationProperties.Name="Main navigation">
  <ui:ArcNavigationItem Content="Files" Icon="{StaticResource IconFolder}"/>
  <ui:ArcNavigationItem Content="Settings" Icon="{StaticResource IconSettings}"/>
</ui:ArcNavigationView>
```

```csharp
private void OnBreadcrumbInvoked(object? sender, ArcBreadcrumbInvokedEventArgs e)
{
    // e.Item and e.Index identify the invoked ancestor.
    // Navigate and update the breadcrumb items in the host.
}
```

Use PaneToggleLabel and OverflowLabel for localized affordances. NavigationView is a native selector, not a routing framework; bind the selected item or index to a host-owned view.

### EmptyState, Badge, Tag, Skeleton and SettingsCard

Use EmptyState for a meaningful absence of content, InfoBar for actionable feedback, Badge for a short status, Tag for a removable filter, Skeleton for a temporary content placeholder, and SettingsCard for settings rows. Avoid using color alone to communicate status. The composite examples above cover each type. To handle tag removal, bind RemoveCommand with RemoveCommandParameter or subscribe to RemoveRequested; update the source collection yourself. Use CompactEmptyStateStyle when space is limited. SettingsCard exposes IsCompact for its effective layout and CompactThreshold for the automatic breakpoint.

### Editable and compact DataGrid

```xml
<DataGrid ItemsSource="{Binding EditableRows}"
          Style="{StaticResource EditableDataGridStyle}"
          AutoGenerateColumns="False" CanUserAddRows="False"
          SelectionUnit="CellOrRowHeader">
  <DataGrid.Columns>
    <DataGridTextColumn Header="Name" Binding="{Binding Name, Mode=TwoWay}"/>
    <DataGridTextColumn Header="Status" Binding="{Binding Status, Mode=TwoWay}"/>
  </DataGrid.Columns>
</DataGrid>

<DataGrid ItemsSource="{Binding Rows}"
          Style="{StaticResource CompactDataGridStyle}"
          IsReadOnly="True" CanUserAddRows="False"/>
```

Editable rows require writable properties on host data items. EditableDataGridStyle enables row headers and automatic row sizing (Double.NaN); it does not force IsReadOnly to false. CompactDataGridStyle changes density, not editability. Prefer explicit behavior settings for each view. Read-only styles opt in to non-editable rows and explicit columns.

### Native primitive recipes

```xml
<Label Content="_Name" Target="{Binding ElementName=NameInput}"/>
<TextBox x:Name="NameInput"/>
<TextBlock><Hyperlink Command="{Binding OpenHelpCommand}">Help</Hyperlink></TextBlock>
<RepeatButton Content="+" Style="{StaticResource ArcRepeatButtonStyle}"
              Command="{Binding IncreaseCommand}" AutomationProperties.Name="Increase"/>
<Thumb Style="{StaticResource ArcThumbStyle}" AutomationProperties.Name="Drag handle"/>
<Grid>
  <Grid.ColumnDefinitions>
    <ColumnDefinition Width="*"/>
    <ColumnDefinition Width="8"/>
    <ColumnDefinition Width="*"/>
  </Grid.ColumnDefinitions>
  <TextBlock Text="Left"/>
  <GridSplitter Grid.Column="1" Style="{StaticResource ArcColumnSplitterStyle}"
                AutomationProperties.Name="Resize panes"/>
  <TextBlock Grid.Column="2" Text="Right"/>
</Grid>
```

RepeatButton remains a native command source; Thumb exposes drag events. The theme does not implement host-specific drag operations. Native ScrollBar styling is used by ScrollViewer; configure scroll behavior through the host rather than forcing it in global styles.

## Runnable samples

| Area | Sample |
| --- | --- |
| Foundation, semantic colors and metrics | [FoundationPage](../samples/ArcWpf.Showcase/Pages/FoundationPage.xaml) |
| Buttons, switches, split and segmented controls | [ButtonsPage](../samples/ArcWpf.Showcase/Pages/ButtonsPage.xaml) |
| Inputs, forms, search, numeric and settings controls | [InputsPage](../samples/ArcWpf.Showcase/Pages/InputsPage.xaml) |
| Dates and calendar | [DatesPage](../samples/ArcWpf.Showcase/Pages/DatesPage.xaml) |
| Lists, trees and splitters | [ListsPage](../samples/ArcWpf.Showcase/Pages/ListsPage.xaml) |
| Data grids | [DataGridsPage](../samples/ArcWpf.Showcase/Pages/DataGridsPage.xaml) |
| Tabs, disclosure, breadcrumbs and navigation | [NavigationPage](../samples/ArcWpf.Showcase/Pages/NavigationPage.xaml) |
| Sliders and progress | [ProgressPage](../samples/ArcWpf.Showcase/Pages/ProgressPage.xaml) |
| Menus, toolbars and status | [DesktopPage](../samples/ArcWpf.Showcase/Pages/DesktopPage.xaml) |
| Dialogs, loading and feedback | [FeedbackPage](../samples/ArcWpf.Showcase/Pages/FeedbackPage.xaml) |
| Window chrome | [WindowPage](../samples/ArcWpf.Showcase/Pages/WindowPage.xaml) |

See [integration and themes](INTEGRATION.md) and [visual acceptance](UX-VISUAL-ACCEPTANCE.md).
