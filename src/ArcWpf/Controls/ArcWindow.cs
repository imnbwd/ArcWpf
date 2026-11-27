using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace ArcWpf.Controls;

public class ArcWindow : Window
{
    private const string NonFullscreenProperty = "NonRudeHWND";
    private static readonly IntPtr NonFullscreenValue = new(1);
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;
    private const int MonitorDefaultToNearest = 2;
    private const int WmDpiChanged = 0x02E0;
    private const int WmDisplayChange = 0x007E;
    private const double DefaultTitleBarHeight = 48;

    private readonly WindowChrome _chrome;
    private HwndSource? _source;
    private IntPtr _nonFullscreenWindow;
    private UIElement? _titleBar;
    private Button? _systemMenuButton;
    private Button? _minimizeButton;
    private Button? _maximizeButton;
    private Button? _closeButton;

    public static readonly DependencyProperty TitleBarContentProperty =
        DependencyProperty.Register(
            nameof(TitleBarContent),
            typeof(object),
            typeof(ArcWindow),
            new PropertyMetadata(null, OnChromeContentChanged));

    public static readonly DependencyProperty TitleBarCenterProperty =
        DependencyProperty.Register(
            nameof(TitleBarCenter),
            typeof(object),
            typeof(ArcWindow),
            new PropertyMetadata(null, OnChromeContentChanged));

    // Host windows may reclaim title-bar space in narrow layouts.
    public static readonly DependencyProperty ShowTitleTextProperty =
        DependencyProperty.Register(nameof(ShowTitleText), typeof(bool), typeof(ArcWindow),
            new PropertyMetadata(true));

    // Presentation-only flags. ResizeMode remains the authority for whether
    // Windows supports minimizing/maximizing through native system operations.
    // Both default to true so existing ArcWindow title bars are unchanged.
    public static readonly DependencyProperty ShowMinimizeButtonProperty =
        DependencyProperty.Register(nameof(ShowMinimizeButton), typeof(bool), typeof(ArcWindow),
            new PropertyMetadata(true));

    public static readonly DependencyProperty ShowMaximizeButtonProperty =
        DependencyProperty.Register(nameof(ShowMaximizeButton), typeof(bool), typeof(ArcWindow),
            new PropertyMetadata(true));

    public static readonly DependencyProperty MaximizedPaddingProperty =
        DependencyProperty.Register(
            nameof(MaximizedPadding),
            typeof(Thickness),
            typeof(ArcWindow),
            new PropertyMetadata(new Thickness(0)));

    /// <summary>Host-supplied title-bar image. The native Window.Icon remains the host's responsibility.</summary>
    public static readonly DependencyProperty TitleBarIconProperty =
        DependencyProperty.Register(nameof(TitleBarIcon), typeof(ImageSource), typeof(ArcWindow),
            new PropertyMetadata(null));

    public ImageSource? TitleBarIcon
    {
        get => (ImageSource?)GetValue(TitleBarIconProperty);
        set => SetValue(TitleBarIconProperty, value);
    }

    private static readonly PropertyChangedCallback OnChromeLabelChanged =
        (sender, _) => ((ArcWindow)sender).UpdateChromeText();

    public static readonly DependencyProperty SystemMenuTextProperty =
        DependencyProperty.Register(nameof(SystemMenuText), typeof(string), typeof(ArcWindow),
            new PropertyMetadata("System menu", OnChromeLabelChanged));
    public static readonly DependencyProperty MinimizeTextProperty =
        DependencyProperty.Register(nameof(MinimizeText), typeof(string), typeof(ArcWindow),
            new PropertyMetadata("Minimize", OnChromeLabelChanged));
    public static readonly DependencyProperty MaximizeTextProperty =
        DependencyProperty.Register(nameof(MaximizeText), typeof(string), typeof(ArcWindow),
            new PropertyMetadata("Maximize", OnChromeLabelChanged));
    public static readonly DependencyProperty RestoreTextProperty =
        DependencyProperty.Register(nameof(RestoreText), typeof(string), typeof(ArcWindow),
            new PropertyMetadata("Restore", OnChromeLabelChanged));
    public static readonly DependencyProperty CloseTextProperty =
        DependencyProperty.Register(nameof(CloseText), typeof(string), typeof(ArcWindow),
            new PropertyMetadata("Close", OnChromeLabelChanged));

    public string SystemMenuText { get => (string)GetValue(SystemMenuTextProperty); set => SetValue(SystemMenuTextProperty, value); }
    public string MinimizeText { get => (string)GetValue(MinimizeTextProperty); set => SetValue(MinimizeTextProperty, value); }
    public string MaximizeText { get => (string)GetValue(MaximizeTextProperty); set => SetValue(MaximizeTextProperty, value); }
    public string RestoreText { get => (string)GetValue(RestoreTextProperty); set => SetValue(RestoreTextProperty, value); }
    public string CloseText { get => (string)GetValue(CloseTextProperty); set => SetValue(CloseTextProperty, value); }

    public ArcWindow()
    {
        _chrome = new WindowChrome
        {
            CaptionHeight = GetTitleBarHeight() + 1,
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        };
        WindowChrome.SetWindowChrome(this, _chrome);
        CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, (_, _) => SystemCommands.MinimizeWindow(this)));
        CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, (_, _) => SystemCommands.CloseWindow(this)));
        StateChanged += (_, _) =>
        {
            UpdateChromeMetrics();
            UpdateChromeText();
        };
        SizeChanged += (_, _) =>
        {
            if (WindowState == WindowState.Maximized)
                UpdateChromeMetrics();
        };
    }

    public object? TitleBarContent
    {
        get => GetValue(TitleBarContentProperty);
        set => SetValue(TitleBarContentProperty, value);
    }

    public object? TitleBarCenter
    {
        get => GetValue(TitleBarCenterProperty);
        set => SetValue(TitleBarCenterProperty, value);
    }

    public bool ShowTitleText
    {
        get => (bool)GetValue(ShowTitleTextProperty);
        set => SetValue(ShowTitleTextProperty, value);
    }

    /// <summary>
    /// Shows the minimize caption button when ResizeMode allows minimizing.
    /// Hiding it does not disable the native minimize command.
    /// </summary>
    public bool ShowMinimizeButton
    {
        get => (bool)GetValue(ShowMinimizeButtonProperty);
        set => SetValue(ShowMinimizeButtonProperty, value);
    }

    /// <summary>
    /// Shows the shared maximize/restore caption button when ResizeMode permits it.
    /// Hiding it does not change native maximize, restore, resize or snap behavior.
    /// </summary>
    public bool ShowMaximizeButton
    {
        get => (bool)GetValue(ShowMaximizeButtonProperty);
        set => SetValue(ShowMaximizeButtonProperty, value);
    }

    public Thickness MaximizedPadding
    {
        get => (Thickness)GetValue(MaximizedPaddingProperty);
        set => SetValue(MaximizedPaddingProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachChromeButtons();
        _titleBar = GetTemplateChild("TitleBar") as UIElement;
        _systemMenuButton = GetTemplateChild("SystemMenuButton") as Button;
        _minimizeButton = GetTemplateChild("MinimizeButton") as Button;
        _maximizeButton = GetTemplateChild("MaximizeButton") as Button;
        _closeButton = GetTemplateChild("CloseButton") as Button;
        if (_titleBar != null)
            _titleBar.MouseRightButtonUp += TitleBar_MouseRightButtonUp;

        if (_systemMenuButton != null)
        {
            _systemMenuButton.Click += SystemMenu_Click;
            _systemMenuButton.PreviewMouseLeftButtonDown += SystemMenu_PreviewMouseLeftButtonDown;
        }

        if (_minimizeButton != null)
            _minimizeButton.Click += Minimize_Click;
        if (_maximizeButton != null)
            _maximizeButton.Click += Maximize_Click;
        if (_closeButton != null)
            _closeButton.Click += Close_Click;

        UpdateChromeText();
        RefreshChromeHitTest();
        if (_source is not null)
            UpdateChromeMetrics();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _source = PresentationSource.FromVisual(this) as HwndSource;
        _source?.AddHook(WindowMessageHook);

        // Shell can mistake maximized custom chrome for fullscreen and lower the taskbar.
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero && GetProp(hwnd, NonFullscreenProperty) == IntPtr.Zero &&
            SetProp(hwnd, NonFullscreenProperty, NonFullscreenValue))
        {
            _nonFullscreenWindow = hwnd;
        }

        ApplyCornerPreference();
        UpdateChromeMetrics();
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_nonFullscreenWindow != IntPtr.Zero)
        {
            if (GetProp(_nonFullscreenWindow, NonFullscreenProperty) == NonFullscreenValue)
                _ = RemoveProp(_nonFullscreenWindow, NonFullscreenProperty);
            _nonFullscreenWindow = IntPtr.Zero;
        }

        DetachChromeButtons();
        _source?.RemoveHook(WindowMessageHook);
        _source = null;
        base.OnClosed(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Space && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
        {
            ShowSystemMenuAtDevicePoint(PointToScreen(new Point(8, GetTitleBarHeight())));
            e.Handled = true;
            return;
        }

        base.OnPreviewKeyDown(e);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg is WmDpiChanged or WmDisplayChange)
        {
            // Let WPF handle WM_DPICHANGED and its suggested bounds. Refresh
            // only our custom chrome AFTER the new monitor DPI/layout is applied.
            Dispatcher.BeginInvoke(UpdateChromeMetrics, DispatcherPriority.Loaded);
        }
        return IntPtr.Zero;
    }

    private void ToggleMaximize()
    {
        if (ResizeMode is ResizeMode.NoResize or ResizeMode.CanMinimize)
            return;

        if (WindowState == WindowState.Maximized)
            SystemCommands.RestoreWindow(this);
        else
            SystemCommands.MaximizeWindow(this);
    }

    // Match the GridLength used by Window.xaml's title-bar row. The fallback
    // supports windows constructed before host resources are merged.
    private double GetTitleBarHeight() =>
        TryFindResource("TitleBarGridLength") is GridLength height && height.IsAbsolute && height.Value > 0
            ? height.Value
            : DefaultTitleBarHeight;

    private void UpdateChromeMetrics()
    {
        if (WindowState == WindowState.Maximized)
        {
            MaximizedPadding = GetMaximizedInset();
            _chrome.CaptionHeight = MaximizedPadding.Top + GetTitleBarHeight();
            _chrome.ResizeBorderThickness = new Thickness(0);
        }
        else
        {
            MaximizedPadding = new Thickness(0);
            _chrome.CaptionHeight = GetTitleBarHeight() + 1;
            _chrome.ResizeBorderThickness = new Thickness(6);
        }
    }

    private void UpdateChromeText()
    {
        SetChromeText(_systemMenuButton, SystemMenuText);
        SetChromeText(_minimizeButton, MinimizeText);
        SetChromeText(_closeButton, CloseText);
        SetChromeText(_maximizeButton, WindowState == WindowState.Maximized ? RestoreText : MaximizeText);
    }

    private static void SetChromeText(Button? button, string label)
    {
        if (button is null) return;
        button.ToolTip = label;
        System.Windows.Automation.AutomationProperties.SetName(button, label);
    }

    private void SystemMenu_Click(object sender, RoutedEventArgs e)
    {
        if (_systemMenuButton is null)
            return;
        // Anchor the native menu immediately below the icon, aligned to its left edge.
        var origin = _systemMenuButton.PointToScreen(new Point(0, _systemMenuButton.ActualHeight));
        ShowSystemMenuAtDevicePoint(origin);
    }

    private void ShowSystemMenuAtDevicePoint(Point deviceScreenLocation)
    {
        // PointToScreen returns physical pixels. SystemCommands.ShowSystemMenu takes
        // logical screen coordinates and applies the window DPI scale internally.
        // Convert exactly once to avoid misplaced menus on high-DPI / mixed-DPI displays.
        if (PresentationSource.FromVisual(this)?.CompositionTarget is not { } target)
            return;

        var logicalScreenLocation = DeviceToLogicalScreenPoint(deviceScreenLocation, target.TransformFromDevice);
        SystemCommands.ShowSystemMenu(this, logicalScreenLocation);
    }

    internal static Point DeviceToLogicalScreenPoint(Point deviceScreenLocation, Matrix transformFromDevice) =>
        transformFromDevice.Transform(deviceScreenLocation);

    private void SystemMenu_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2)
            return;
        e.Handled = true;
        SystemCommands.CloseWindow(this);
    }

    private void TitleBar_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<Button>(e.OriginalSource as DependencyObject) != null)
            return;
        ShowSystemMenuAtDevicePoint(PointToScreen(e.GetPosition(this)));
    }

    public void RefreshChromeHitTest() =>
        Dispatcher.BeginInvoke(ApplyChromeHitTest, DispatcherPriority.Loaded);

    private void ApplyChromeHitTest()
    {
        // Buttons opt into client hits. Empty caption space stays draggable.
        // Empty header host panels remain draggable; only child controls opt in.
        if (GetTemplateChild("TitleExtras") is DependencyObject extras)
            MarkInteractiveChrome(extras);
        if (GetTemplateChild("TitleCenter") is DependencyObject center)
            MarkInteractiveChrome(center);
    }

    private static void OnChromeContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ArcWindow window)
            window.RefreshChromeHitTest();
    }

    private static void MarkInteractiveChrome(DependencyObject node)
    {
        if (node is ButtonBase or TextBoxBase or PasswordBox or Selector or Slider or ScrollBar)
            WindowChrome.SetIsHitTestVisibleInChrome((IInputElement)node, true);
        if (node is not Visual && node is not System.Windows.Media.Media3D.Visual3D) return;
        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
            MarkInteractiveChrome(VisualTreeHelper.GetChild(node, i));
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void Close_Click(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    private void DetachChromeButtons()
    {
        if (_titleBar != null)
            _titleBar.MouseRightButtonUp -= TitleBar_MouseRightButtonUp;
        if (_systemMenuButton != null)
        {
            _systemMenuButton.Click -= SystemMenu_Click;
            _systemMenuButton.PreviewMouseLeftButtonDown -= SystemMenu_PreviewMouseLeftButtonDown;
        }

        if (_minimizeButton != null)
            _minimizeButton.Click -= Minimize_Click;
        if (_maximizeButton != null)
            _maximizeButton.Click -= Maximize_Click;
        if (_closeButton != null)
            _closeButton.Click -= Close_Click;
    }

    private void ApplyCornerPreference()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
            return;
        var preference = DwmwcpRound;
        _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref preference, sizeof(int));
    }

    private Thickness GetMaximizedInset()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        var info = new MonitorInfo { cbSize = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
            return new Thickness(7);

        // Maximized windows extend past the monitor. Pad to the work area, not the monitor,
        // so the caption and the taskbar are both fully on screen.
        if (!GetWindowRect(hwnd, out var window))
            return new Thickness(7);
        var dpi = VisualTreeHelper.GetDpi(this);
        return new Thickness(
            Math.Max(0, (info.Work.Left - window.Left) / dpi.DpiScaleX),
            Math.Max(0, (info.Work.Top - window.Top) / dpi.DpiScaleY),
            Math.Max(0, (window.Right - info.Work.Right) / dpi.DpiScaleX),
            Math.Max(0, (window.Bottom - info.Work.Bottom) / dpi.DpiScaleY));
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node != null)
        {
            if (node is T match)
                return match;
            node = node switch
            {
                FrameworkContentElement content => content.Parent ?? ContentOperations.GetParent(content),
                ContentElement content => ContentOperations.GetParent(content),
                Visual or System.Windows.Media.Media3D.Visual3D => VisualTreeHelper.GetParent(node),
                _ => LogicalTreeHelper.GetParent(node)
            };
        }

        return null;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int pvAttribute, int cbAttribute);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetProp(IntPtr hwnd, string name);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SetProp(IntPtr hwnd, string name, IntPtr value);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr RemoveProp(IntPtr hwnd, string name);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out RectBounds lpRect);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int cbSize;
        public RectBounds Monitor;
        public RectBounds Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectBounds
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
