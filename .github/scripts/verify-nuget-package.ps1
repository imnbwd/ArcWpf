param(
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$PackageDir
)

$ErrorActionPreference = 'Stop'
$packagePath = Join-Path $PackageDir "ArcWpf.$Version.nupkg"
if (-not (Test-Path -LiteralPath $packagePath -PathType Leaf)) {
    throw "Expected package is missing: $packagePath"
}

# Verify the packed assembly, README, license and icon, not just the pack exit status.
Add-Type -AssemblyName System.IO.Compression
$archive = [System.IO.Compression.ZipFile]::OpenRead($packagePath)
try {
    $names = @($archive.Entries | ForEach-Object { $_.FullName })
    if ('README.md' -notin $names) { throw 'NuGet package is missing README.md.' }
    if ('LICENSE' -notin $names) { throw 'NuGet package is missing LICENSE.' }

    $manifest = @($archive.Entries | Where-Object { $_.FullName -match '^[^/]+\.nuspec$' })
    if ($manifest.Count -ne 1) { throw 'Expected exactly one NuGet manifest.' }
    $reader = [System.IO.StreamReader]::new($manifest[0].Open())
    try { [xml]$nuspec = $reader.ReadToEnd() } finally { $reader.Dispose() }
    $license = $nuspec.SelectSingleNode("//*[local-name()='metadata']/*[local-name()='license']")
    if ($null -eq $license -or $license.GetAttribute('type') -ne 'expression' -or $license.InnerText -ne 'Apache-2.0') {
        throw 'NuGet manifest must declare Apache-2.0 license expression.'
    }

    $icon = $nuspec.SelectSingleNode("//*[local-name()='metadata']/*[local-name()='icon']")
    $iconPath = 'assets/branding/icon.png'
    if ($null -eq $icon -or $icon.InnerText -ne $iconPath -or $iconPath -notin $names) {
        throw 'NuGet package is missing its declared icon.'
    }
    $stream = $archive.GetEntry($iconPath).Open()
    try {
        $header = [byte[]]::new(24)
        $stream.ReadExactly($header, 0, $header.Length)
        if ([BitConverter]::ToString($header, 0, 8) -ne '89-50-4E-47-0D-0A-1A-0A' -or
            [BitConverter]::ToString($header, 12, 12) -ne '49-48-44-52-00-00-00-80-00-00-00-80') {
            throw 'The package icon must be a 128 x 128 PNG.'
        }
    }
    finally { $stream.Dispose() }

    if (-not @($names | Where-Object { $_ -match '^lib/net10\.0-windows[^/]*/ArcWpf\.dll$' }).Count) {
        throw 'NuGet package does not contain the net10.0-windows ArcWpf assembly.'
    }
}
finally {
    $archive.Dispose()
}

# This project references ONLY the generated NuGet package: never ArcWpf.csproj.
$consumer = 'tests/ArcWpf.PackageSmoke/ArcWpf.PackageSmoke.csproj'
dotnet restore "$consumer" --source "$PackageDir" -p:ArcWpfPackageVersion="$Version"
if ($LASTEXITCODE -ne 0) { throw 'Standalone NuGet consumer restore failed.' }
dotnet build "$consumer" --no-restore --configuration Release -p:ArcWpfPackageVersion="$Version"
if ($LASTEXITCODE -ne 0) { throw 'Standalone NuGet consumer build failed.' }
