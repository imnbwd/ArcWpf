#Requires -Version 7.2
[CmdletBinding()]
param([string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows -or -not [Environment]::UserInteractive) {
    throw 'Capture requires an unlocked interactive Windows desktop.'
}

$root = Split-Path -Parent $PSScriptRoot
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $root 'docs/assets/screenshots' }
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$project = Join-Path $root 'samples/ArcWpf.Showcase/ArcWpf.Showcase.csproj'
$exe = Join-Path $root 'samples/ArcWpf.Showcase/bin/Release/net10.0-windows/ArcWpf.Showcase.exe'
$stage = Join-Path ([IO.Path]::GetTempPath()) ('arcwpf-capture-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
if (-not ('ArcWpfCapture' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class ArcWpfCapture
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Rect rect, int size);
    [DllImport("dwmapi.dll")] public static extern int DwmFlush();
}
'@
}

function Save-WindowScreenshot([IntPtr]$Handle, [string]$Destination) {
    # Per-monitor v2: window bounds and screen-copy coordinates are physical pixels.
    $oldContext = [ArcWpfCapture]::SetThreadDpiAwarenessContext([IntPtr](-4))
    if ($oldContext -eq [IntPtr]::Zero) { throw 'Cannot enable DPI-aware screen capture.' }
    try {
        if (-not [ArcWpfCapture]::IsWindowVisible($Handle) -or
            [ArcWpfCapture]::GetForegroundWindow() -ne $Handle) {
            throw 'Showcase is not the visible foreground window. Keep its desktop unobstructed.'
        }
        $rect = [ArcWpfCapture+Rect]::new()
        # DWMWA_EXTENDED_FRAME_BOUNDS excludes invisible resize borders.
        if ([ArcWpfCapture]::DwmGetWindowAttribute($Handle, 9, [ref]$rect, 16) -ne 0) {
            throw 'Cannot obtain the displayed window bounds.'
        }
        $width = $rect.Right - $rect.Left
        $height = $rect.Bottom - $rect.Top
        $bounds = [Drawing.Rectangle]::new($rect.Left, $rect.Top, $width, $height)
        if ($width -lt 790 -or $height -lt 550 -or
            -not ([Windows.Forms.Screen]::AllScreens | Where-Object { $_.Bounds.Contains($bounds) })) {
            throw 'The full window must fit on one monitor. Use at least 1920 x 1080 at 100% scaling.'
        }
        [void][ArcWpfCapture]::DwmFlush()
        $bitmap = [Drawing.Bitmap]::new($width, $height, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $graphics = [Drawing.Graphics]::FromImage($bitmap)
            try {
                # Actual composed desktop pixels, not a generated mockup or a control render.
                $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bounds.Size)
            }
            finally { $graphics.Dispose() }
            if ([ArcWpfCapture]::GetForegroundWindow() -ne $Handle) {
                throw 'Foreground window changed during capture.'
            }
            $bitmap.Save($Destination, [Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $bitmap.Dispose() }
    }
    finally { [void][ArcWpfCapture]::SetThreadDpiAwarenessContext($oldContext) }
}

$shots = @(
    @{ Mode = 'light'; File = 'showcase-light.png' },
    @{ Mode = 'dark'; File = 'showcase-dark.png' },
    @{ Mode = 'accent'; File = 'accent-preview.png' }
)

try {
    Push-Location $root
    try {
        dotnet build $project -c Release
        if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $exe)) {
            throw 'Showcase build failed.'
        }
    }
    finally { Pop-Location }

    foreach ($shot in $shots) {
        Write-Host "Capturing $($shot.File). Do not interact with the desktop."
        $process = Start-Process -FilePath $exe -ArgumentList "--capture-preview=$($shot.Mode)" -PassThru
        try {
            $deadline = [DateTime]::UtcNow.AddSeconds(30)
            do {
                Start-Sleep -Milliseconds 250
                $process.Refresh()
                if ($process.HasExited) { throw "Showcase exited before capture: $($shot.Mode)." }
                $handle = $process.MainWindowHandle
            } while ($handle -eq [IntPtr]::Zero -and [DateTime]::UtcNow -lt $deadline)
            if ($handle -eq [IntPtr]::Zero) { throw 'Showcase window did not open.' }
            [void][ArcWpfCapture]::SetForegroundWindow($handle)
            Start-Sleep -Milliseconds 1500
            $process.Refresh()
            if ($process.HasExited) { throw 'Showcase exited during layout.' }
            Save-WindowScreenshot $handle (Join-Path $stage $shot.File)
        }
        finally {
            $process.Refresh()
            if (-not $process.HasExited) {
                [void]$process.CloseMainWindow()
                if (-not $process.WaitForExit(5000)) { $process.Kill(); $process.WaitForExit() }
            }
            $process.Dispose()
        }
    }

    # Publish the complete local set only after all three captures succeeded.
    New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
    foreach ($shot in $shots) {
        Copy-Item -LiteralPath (Join-Path $stage $shot.File) -Destination (Join-Path $OutputDirectory $shot.File) -Force
    }
    Write-Host "Captured three actual desktop PNGs in $OutputDirectory. Review each image before committing."
}
finally { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue }
