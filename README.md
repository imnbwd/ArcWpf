# ArcWpf

![ArcWpf logo](assets/branding/icon.png)

[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)
[![Platform: Windows / WPF](https://img.shields.io/badge/platform-Windows%20%7C%20WPF-0078D4)](https://learn.microsoft.com/dotnet/desktop/wpf/)

**A lightweight WPF UI library for modern Windows desktop applications.**

ArcWpf brings a consistent visual system to native WPF controls, with custom window chrome, adaptive themes, accent colors, and reusable application controls. It works with ordinary XAML, data binding, commands, and your existing MVVM approach, without introducing an application framework or third-party runtime packages.

- **Native-first:** styles for familiar WPF controls; retain standard editing, selection, commands and keyboard behavior.
- **Adaptive design:** Light, Dark, System and HighContrast themes, custom/system accent colors, semantic brushes and reusable design tokens.
- **Application-ready primitives:** window chrome, search and numeric inputs, navigation, feedback, loading states, settings cards and modal dialogs.
- **Developer experience:** interactive Showcase, copyable XAML examples, theme switching, keyboard focus cues, localization hooks and DPI-aware window integration.

**Status:** early development. Automated package releases target public NuGet.org after successful validation and Trusted Publishing authorization. The project license is Apache-2.0 (see [License](#license)); repository access and package publication are managed separately.

[Quick start](#five-minute-integration) · [Component catalog](#component-catalog) · [Theming](#theming) · [Showcase](#showcase) · [Documentation](#documentation)

## Preview

ArcWpf Showcase running on Windows, with the Foundation page displayed in both themes. Select either screenshot to view it at full resolution.

| Light theme | Dark theme |
| :---: | :---: |
| [![ArcWpf Showcase — Light theme](assets/showcase-light.png)](assets/showcase-light.png) | [![ArcWpf Showcase — Dark theme](assets/showcase-dark.png)](assets/showcase-dark.png) |

Explore the interactive [Showcase](#showcase) to try the controls, switch themes and customize accent colors.

## Requirements

- Windows and the .NET 10 SDK with WPF desktop support.
- A host targeting `net10.0-windows` with `<UseWPF>true</UseWPF>`.
- One ArcWpf project/package reference and one top-level resource entry.

## Installation

### Project reference

Reference the source project (adjust the relative path):

```xml
<ItemGroup>
  <ProjectReference Include="..\ArcWpf\src\ArcWpf\ArcWpf.csproj" />
</ItemGroup>
```

Use a Git submodule if you need a pinned source revision. Do not copy individual control source files into the host.

### NuGet

ArcWpf is packable and configured for automatic NuGet.org releases after successful main-branch validation. Once the package has been published and indexed, install an exact published version from the default NuGet.org source. For local evaluation, run from the repository root:

```powershell
dotnet pack src/ArcWpf/ArcWpf.csproj -c Release -p:PackageVersion=0.1.0 -o ./artifacts/packages
```

Configure that folder as a local package source and reference the exact version you built:

```xml
<PackageReference Include="ArcWpf" Version="0.1.0" />
```

The version above is an example, not a published version. For NuGet.org installation and the automatic main-branch release process, see the [NuGet publishing guide](docs/NUGET_PUBLISHING.md). Once Trusted Publishing is configured, successful main pushes and manual main runs publish versioned packages; PRs and feature branches only validate.

## Five-minute integration

The following examples show a new WPF application using the full ArcWpf visual system.

### 1. Configure the WPF project

In `MyApp.csproj`, ensure the WPF properties and ArcWpf reference exist:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\ArcWpf\src\ArcWpf\ArcWpf.csproj" />
  </ItemGroup>
</Project>
```

Use only the `ProjectReference` block if your project already has its own configuration. NuGet consumers should replace it with `PackageReference`.

### 2. Merge the theme in App.xaml

Merge **one** top-level entry, once, before any ArcWpf-themed windows are created:

```xml
<Application x:Class="MyApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
  <Application.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="/ArcWpf;component/Themes/Theme.xaml"/>
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </Application.Resources>
</Application>
```

The `/ArcWpf;component/...` URI points to resources **compiled into the ArcWpf assembly**, not a relative file in your application.

### 3. Initialize and dispose ThemeManager

In `App.xaml.cs`:

```csharp
using System.Windows;
using ArcWpf.Behaviors;
using ArcWpf.Theming;

namespace MyApp;

public partial class App : Application
{
    public ThemeManager? Themes { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        Themes = new ThemeManager(Resources);
        Themes.Apply(ThemePreference.System); // Light / Dark / System / HighContrast

        FocusCue.Install(); // Keyboard-only focus cues; call once per app.
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Themes?.Dispose(); // Unsubscribes from Windows appearance events.
        base.OnExit(e);
    }
}
```

Create the manager on the **WPF UI dispatcher** after merging `Theme.xaml` and before showing windows. ArcWpf does not persist user settings; your host should store the selected mode and supply it to `Apply(...)` on the next start.

### 4. Use ArcWindow

In `MainWindow.xaml`:

```xml
<ui:ArcWindow x:Class="MyApp.MainWindow"
              xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
              xmlns:ui="clr-namespace:ArcWpf.Controls;assembly=ArcWpf"
              xmlns:assist="clr-namespace:ArcWpf.Behaviors;assembly=ArcWpf"
              Title="My App"
              Width="900" Height="600"
              WindowStartupLocation="CenterScreen"
              Style="{StaticResource ArcWindowStyle}">
  <StackPanel Margin="24">
    <TextBlock Text="Welcome to ArcWpf"
               Style="{StaticResource TextHeadline}"/>

    <ui:FormField Label="Project name" Margin="0,16,0,0">
      <TextBox assist:InputAssist.Placeholder="Enter a name"/>
    </ui:FormField>

    <Button Content="Save" HorizontalAlignment="Left" Margin="0,16,0,0"
            Style="{StaticResource PrimaryButton}"/>
  </StackPanel>
</ui:ArcWindow>
```

In `MainWindow.xaml.cs`, the class **must inherit the same root type** used in XAML:

```csharp
using ArcWpf.Controls;

namespace MyApp;

public partial class MainWindow : ArcWindow
{
    public MainWindow()
    {
        InitializeComponent();
    }
}
```

You now have the ArcWpf custom window, styles, and system-aware theme behavior.

## Component catalog

The full theme styles native WPF controls. Named variants are opt-in; custom controls live in `ArcWpf.Controls`. The [control guide](docs/CONTROLS.md) contains detailed behavior, examples and sample links.

### Native controls and named styles

| Area | Controls | Named styles and variants |
| --- | --- | --- |
| Actions | Button, RepeatButton, ToggleButton, Thumb | `PrimaryButton`, `SecondaryButton`, `GhostButton`, `DangerButton`, `IconButton`, `ArcRepeatButtonStyle`, `ArcToggleButtonStyle`, `ArcIconToggleButtonStyle`, `ArcSwitchStyle`, `ArcThumbStyle` |
| Inputs | TextBox, PasswordBox, ComboBox, CheckBox, RadioButton, Label, Hyperlink, RichTextBox | `InputAssist.Placeholder`, `InputAssist.IsInvalid`, `ArcLabelStyle`, `ArcHyperlinkStyle`, `ArcRichTextBoxStyle` |
| Date and time | DatePicker, Calendar | Native date selection, blackout dates and culture |
| Lists | ListBox, ListView, GridView, TreeView | `ThemedListBox`, `ThemedListBoxItem`, `ArcListViewStyle`, `CompactListViewStyle` |
| Data | DataGrid, DataGridRow, DataGridCell | `ReadOnlyDataGridStyle`, `EditableDataGridStyle`, `CompactDataGridStyle`, `WorkspaceDataGridStyle`, `ReadOnlyWorkspaceDataGridStyle` |
| Layout and navigation | TabControl, TabItem, Expander, GroupBox, GridSplitter | `ArcTabControlStyle`, `CompactTabControlStyle`, `CompactTabItemStyle`, `ArcExpanderStyle`, `ArcGroupBoxStyle`, `ArcColumnSplitterStyle`, `ArcRowSplitterStyle`, `PaneSplitter` |
| Range | Slider, ProgressBar, ScrollBar | `ArcSliderStyle`, `ArcProgressBarStyle`, `ThemedProgressBar` |
| Desktop shell | Menu, ContextMenu, MenuItem, ToolBar, ToolBarTray, StatusBar | `ContextMenuItemStyle`, `ContextMenuSeparatorStyle`, `ArcMenuStyle`, `ArcToolBarStyle`, `ArcStatusBarStyle` |
| Typography and surfaces | TextBlock, Border | `TextHeadline`, `TextTitle`, `TextMuted`, `TextCaption`, `FieldLabelStyle`, `SurfaceCard` |

ThemedListBox, standalone RepeatButton, Thumb, GridSplitter and context-menu item styles are explicitly opt-in. Native DataGrid defaults remain editable unless the host opts into read-only behavior.

### Custom controls

| Control | Purpose | Usage |
| --- | --- | --- |
| `ArcWindow` | Custom window chrome and caption content | [Window guide](docs/INTEGRATION.md#arcwindow-and-custom-title-bars) |
| `FormField` | Label, help, required marker and validation | [Forms](docs/CONTROLS.md#labels-placeholders-and-validation) |
| `ArcSearchBox` | Explicit/debounced search | [SearchBox](docs/CONTROLS.md#searchbox) |
| `ArcNumberBox` | Decimal input with range and step | [NumberBox](docs/CONTROLS.md#numberbox) |
| `ArcSplitButton` / `ArcSegmentedControl` | Primary/menu actions and peer selection | [Actions](docs/CONTROLS.md#splitbutton-and-segmented-selection) |
| `ArcBreadcrumbBar` / `ArcBreadcrumbItem` | Hierarchical location and overflow | [Navigation](docs/CONTROLS.md#breadcrumbbar-and-navigationview) |
| `ArcNavigationView` / `ArcNavigationItem` | Collapsible navigation selector | [Navigation](docs/CONTROLS.md#breadcrumbbar-and-navigationview) |
| `ArcInfoBar` / `ArcToastHost` | Inline and transient feedback | [Feedback](docs/CONTROLS.md#infobar-and-toasthost) |
| `ArcBadge` / `ArcTag` | Status and removable tags | [Composite controls](docs/CONTROLS.md#composite-interaction-controls) |
| `ArcEmptyState` / `ArcSkeleton` | Empty and loading placeholders | [Composite controls](docs/CONTROLS.md#composite-interaction-controls) |
| `ArcSettingsCard` | Responsive settings rows | [Composite controls](docs/CONTROLS.md#composite-interaction-controls) |
| `ArcLoadingIndicator` / `ArcLoadingOverlay` | Busy states | [Loading](docs/CONTROLS.md#loading-and-busy-states) |
| `ArcMessageBox` | Strongly typed modal message dialogs | [Dialogs](docs/CONTROLS.md#message-dialogs) |

### Everyday usage

The snippets assume the namespaces in Quick start and host-owned properties/commands for bindings. Place sibling controls in a layout panel.

```xml
<Button Content="Save" Style="{StaticResource PrimaryButton}"
        Command="{Binding SaveCommand}"/>
<ToggleButton Content="Notifications" Style="{StaticResource ArcSwitchStyle}"
              IsChecked="{Binding NotificationsEnabled}"/>
<ui:FormField Label="_Email" IsRequired="True" Error="{Binding EmailError}">
  <TextBox Text="{Binding Email, UpdateSourceTrigger=PropertyChanged}"
           assist:InputAssist.Placeholder="name@example.com"/>
</ui:FormField>
<ui:ArcSearchBox Text="{Binding Query, Mode=TwoWay}" AutoSearch="True"
                 SearchCommand="{Binding SearchCommand}"
                 AutomationProperties.Name="Search files"/>
<ui:ArcNumberBox Value="{Binding Quantity, Mode=TwoWay}" Minimum="0" Maximum="100"
                 Step="1" AutomationProperties.Name="Quantity"/>
```

```xml
<DataGrid ItemsSource="{Binding Files}" Style="{StaticResource ReadOnlyDataGridStyle}">
  <DataGrid.Columns>
    <DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="*"/>
    <DataGridTextColumn Header="Status" Binding="{Binding Status}" Width="120"/>
  </DataGrid.Columns>
</DataGrid>

<ui:ArcInfoBar Severity="Success" Title="Saved" Message="Settings updated."/>
<ui:ArcLoadingOverlay IsLoading="{Binding IsLoading}" LoadingMessage="Refreshing files...">
  <ListView ItemsSource="{Binding Files}"/>
</ui:ArcLoadingOverlay>
```

```csharp
// From a Window on its UI dispatcher:
var result = ArcMessageBox.Show(new ArcMessageBoxOptions
{
    Title = "Delete selected items?",
    Message = "This action cannot be undone.",
    Icon = ArcMessageBoxIcon.Warning,
    Buttons = ArcMessageBoxButtons.YesNo,
    Destructive = true
}, owner: this);
// Act only if result == ArcMessageBoxResult.Yes.
```

For navigation, context menus, toast queues, numeric validation, keyboard behavior, localization and more, follow the [full usage guide](docs/CONTROLS.md).

## Theming

```csharp
using System.Windows.Media;
using ArcWpf.Theming;

// On the owning UI dispatcher, using the existing application ThemeManager:
themes.Apply(ThemePreference.System);
themes.Apply(ThemePreference.Dark);
themes.SetAccentColor(Color.FromRgb(124, 58, 237));
themes.UseSystemAccentColor();
themes.ResetAccentColor();
// Restore appearance and accent in one operation:
themes.Apply(ThemePreference.Light, AccentColorMode.Custom,
    Color.FromRgb(47, 95, 191));
```

| Resource entry | Scope |
| --- | --- |
| `/ArcWpf;component/Themes/Theme.xaml` | Complete palettes, tokens, typography, chrome and control styles |
| `/ArcWpf;component/Themes/WindowOnly.xaml` | Palettes, tokens, typography and chrome only; general control styles are not imported |

Merge one entry, not both. System appearance follows Windows app appearance and contrast settings. HighContrast overrides the requested accent while retaining the preference; explicit Light and Dark remain fixed. Custom accent roles are generated for the effective palette. Host-local overrides remain possible; validate their contrast.

Use `DynamicResource` for colors, `StaticResource` for stable named styles:

```xml
<Border Style="{StaticResource SurfaceCard}" Background="{DynamicResource SurfaceBrush}">
  <TextBlock Text="Workspace" Foreground="{DynamicResource PrimaryTextBrush}"
             Style="{StaticResource TextTitle}"/>
</Border>
```

The host owns persistence, localization, and resource overrides. One active ThemeManager owns a resource dictionary; dispose it on exit. Call FocusCue.Install() once on the UI dispatcher. See [theme and accent APIs, detached popups, custom title bars and troubleshooting](docs/INTEGRATION.md).

## Showcase

Run the interactive component gallery on Windows:

```powershell
dotnet run --project samples/ArcWpf.Showcase/ArcWpf.Showcase.csproj
```

Explore 11 categories and 43 demo sections, live appearance and accent controls, 40 semantic color swatches, measured design tokens, search (Ctrl+F), section jumps, copyable example XAML, per-page reset and a separate window chrome preview. The [Showcase source](samples/ArcWpf.Showcase/) is the reference implementation for actual component usage. The [preview above](#preview) shows the actual Foundation page in Light and Dark. To refresh the screenshots, follow the [Showcase screenshot guide](docs/SHOWCASE-SCREENSHOTS.md).

## Documentation

| Guide | Contents |
| --- | --- |
| [Integration, themes and window chrome](docs/INTEGRATION.md) | ThemeManager lifecycle, accent modes, title-bar slots, MVVM, resource overrides, troubleshooting |
| [Controls and usage](docs/CONTROLS.md) | Native and custom components, XAML and C# recipes, behavior, keyboard and accessibility |
| [Architecture](docs/ARCHITECTURE.md) | Resource ordering, implementation boundaries and source provenance |
| [NuGet publishing](docs/NUGET_PUBLISHING.md) | Build, authenticate, install and release |
| [Visual acceptance](docs/UX-VISUAL-ACCEPTANCE.md) | Theme, contrast, DPI and runtime checks |

## Build and contribute

```powershell
git clone https://github.com/imnbwd/ArcWpf.git
cd ArcWpf
dotnet build ArcWpf.slnx -c Release
dotnet test tests/ArcWpf.Tests/ArcWpf.Tests.csproj -c Release
```

The solution contains the library, interactive Showcase and Windows STA tests. The independent NuGet consumer smoke project is validated from a locally packed package, not a project reference. See the [NuGet publishing guide](docs/NUGET_PUBLISHING.md).

Report reproducible issues with the ArcWpf revision, .NET/Windows version, theme, accent, DPI, a minimal XAML sample and the full inner exception when relevant. Prefer small, focused changes with regression tests. Test actual shown windows, menus and deferred templates; successful compilation does not prove correct WPF runtime behavior.

ArcWpf is presentation-only: no storage services, DI container, navigation router, application-specific business logic or required MVVM framework.

## License

ArcWpf adopts the [Apache License, Version 2.0](LICENSE), SPDX identifier `Apache-2.0`, for code the project has the right to license. The full license text is included in the repository and packaged with the NuGet library.

ArcWpf was extracted and adapted from an earlier internal WPF application. The Apache-2.0 designation applies to code the project has the right to license; preserve applicable copyright and attribution notices, and verify rights to relicense extracted portions before external distribution. Repository visibility and package publication are managed separately from the license.

