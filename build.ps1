#requires -Version 5.1
param(
    [switch]$BundleRuntime,
    [switch]$SkipTools
)
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $root
$web = Join-Path $root 'web'
$packaging = Join-Path $root 'packaging'
$sources = @(
    (Join-Path $root 'src\DualSenseStudio.cs'),
    (Join-Path $root 'src\ChiakiWindowHost.cs'),
    (Join-Path $root 'src\StudioForm.cs'),
    (Join-Path $root 'src\WebView2Bootstrap.cs')
)
$manifest = Join-Path $root 'src\app.manifest'
$icon = Join-Path $root 'assets\app.ico'
$build = Join-Path $root 'build'
$dist = Join-Path $root 'dist'
$zip = Join-Path $build 'web.zip'
$out = Join-Path $dist 'PS5KBM.exe'
$pluginX64 = Join-Path $root 'plugin\build\x64\mouseaim_hook.dll'
$pluginX86 = Join-Path $root 'plugin\build\Win32\mouseaim_hook.dll'
$pluginDef = Join-Path $root 'plugin\mouseaim.def'

function Find-ToolDir {
    param([string]$Local, [string]$Sibling)
    if (Test-Path $Local) { return $Local }
    if (Test-Path $Sibling) { return $Sibling }
    return $Local
}
$chiakiSource = Find-ToolDir (Join-Path $root 'vendor\chiaki-ng-Win') (Join-Path $repoRoot 'chiaki-ng-Win')
$myinputSource = Find-ToolDir (Join-Path $root 'vendor\MyInput_Windows') (Join-Path $repoRoot 'MyInput_Windows')
$chiakiDest = Join-Path $dist 'chiaki-ng-Win'
$myinputDest = Join-Path $dist 'MyInput_Windows'

$wvRoot = Join-Path $root 'vendor\webview2'
$wvSdk = Join-Path $wvRoot 'sdk\lib\net462'
$wvCore = Join-Path $wvSdk 'Microsoft.Web.WebView2.Core.dll'
$wvWinForms = Join-Path $wvSdk 'Microsoft.Web.WebView2.WinForms.dll'
$wvLoader = Join-Path $wvRoot 'sdk\runtimes\win-x64\native\WebView2Loader.dll'
$wvRuntimeVersion = '158.0.4370.33'
$wvRuntime = Join-Path $wvRoot ('runtime\' + $wvRuntimeVersion + '\Microsoft.WebView2.FixedVersionRuntime.' + $wvRuntimeVersion + '.x64')

foreach ($pluginFile in @($pluginX64, $pluginX86, $pluginDef)) {
    if (!(Test-Path $pluginFile)) { throw ('Missing plugin file: ' + $pluginFile + ' - run plugin\build_plugin.ps1 first.') }
}

foreach ($wvFile in @($wvCore, $wvWinForms, $wvLoader)) {
    if (!(Test-Path $wvFile)) { throw ('Missing WebView2 SDK file: ' + $wvFile) }
}
if ($BundleRuntime -and !(Test-Path (Join-Path $wvRuntime 'msedgewebview2.exe'))) {
    throw ('Missing WebView2 fixed runtime: ' + $wvRuntime)
}

function Invoke-RobocopyMirror {
    param(
        [string]$Source,
        [string]$Destination
    )
    $roboArgs = @(
        $Source, $Destination, '/MIR', '/NFL', '/NDL', '/NJH', '/NJS', '/NP', '/R:2', '/W:2'
    )
    $robo = Start-Process -FilePath 'robocopy.exe' -ArgumentList $roboArgs -Wait -PassThru -NoNewWindow
    if ($robo.ExitCode -ge 8) {
        throw ('robocopy failed with exit code ' + $robo.ExitCode + ': ' + $Source + ' -> ' + $Destination)
    }
}

New-Item -ItemType Directory -Force -Path $build, $dist | Out-Null
if (Test-Path $zip) { Remove-Item $zip -Force }

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

# Zip the web UI, excluding the development-only page.
$zipStream = [System.IO.File]::Open($zip, [System.IO.FileMode]::Create)
try {
    $archive = New-Object System.IO.Compression.ZipArchive($zipStream, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        Get-ChildItem $web -Recurse -File | Where-Object {
            $_.Name -ne 'dev.html' -and $_.Extension -ne '.pyc'
        } | ForEach-Object {
            $rel = $_.FullName.Substring($web.Length + 1).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $_.FullName, $rel,
                [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $archive.Dispose()
    }
}
finally {
    $zipStream.Dispose()
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (!(Test-Path $csc)) { throw 'Could not find the .NET Framework C# compiler (csc.exe).' }

$references = @(
    'System.dll',
    'System.Core.dll',
    'System.Windows.Forms.dll',
    'System.Drawing.dll',
    'System.IO.Compression.dll',
    'System.IO.Compression.FileSystem.dll',
    'System.Web.Extensions.dll'
) | ForEach-Object { '/reference:' + $_ }
$references += @(
    ('/reference:' + $wvCore),
    ('/reference:' + $wvWinForms)
)

$arguments = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/debug-',
    '/codepage:65001',
    ('/win32manifest:' + $manifest),
    ('/win32icon:' + $icon),
    ('/resource:' + $zip + ',web.zip'),
    ('/resource:' + $pluginX64 + ',mouseaim_x64.dll'),
    ('/resource:' + $pluginX86 + ',mouseaim_x86.dll'),
    ('/resource:' + $pluginDef + ',mouseaim.def'),
    ('/resource:' + $wvCore + ',PS5KBM.WebView2.Core.dll'),
    ('/resource:' + $wvWinForms + ',PS5KBM.WebView2.WinForms.dll'),
    ('/resource:' + $wvLoader + ',PS5KBM.WebView2Loader.dll'),
    ('/out:' + $out)
) + $references + $sources

& $csc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "csc failed with exit code $LASTEXITCODE"
}

# The WebView2 wrappers and native loader are embedded in the exe. The app
# extracts them on first run, so the executable can be moved by itself.
$runtimeDest = Join-Path $dist 'runtime\WebView2'
if ($BundleRuntime) {
    # Optional offline package: ship the fixed runtime when the PC has no
    # Evergreen WebView2 runtime and cannot download one.
    $runtimeMarker = Join-Path $runtimeDest 'runtime-version.txt'
    $runtimeReady = (Test-Path (Join-Path $runtimeDest 'msedgewebview2.exe')) -and
        (Test-Path $runtimeMarker) -and
        ((Get-Content $runtimeMarker -Raw).Trim() -eq $wvRuntimeVersion)
    if (!$runtimeReady) {
        New-Item -ItemType Directory -Force -Path $runtimeDest | Out-Null
        $robo = Start-Process -FilePath 'robocopy.exe' -ArgumentList @(
            $wvRuntime, $runtimeDest, '/MIR', '/NFL', '/NDL', '/NJH', '/NJS', '/NP', '/R:2', '/W:2'
        ) -Wait -PassThru -NoNewWindow
        if ($robo.ExitCode -ge 8) {
            throw ('robocopy failed with exit code ' + $robo.ExitCode)
        }
        Set-Content -Path $runtimeMarker -Value $wvRuntimeVersion -Encoding ASCII
    }
}
elseif (Test-Path $runtimeDest) {
    Remove-Item (Join-Path $dist 'runtime') -Recurse -Force
}

# Assemble the portable bundle. Users never download the two tools or pick
# paths: they sit beside PS5KBM.exe and the app detects them there.
if (!$SkipTools) {
    if (!(Test-Path (Join-Path $chiakiSource 'chiaki.exe'))) {
        throw ('Missing bundled chiaki-ng: ' + $chiakiSource)
    }
    if (!(Test-Path (Join-Path $myinputSource 'x64\myinput_inject.exe'))) {
        throw ('Missing bundled MyInput: ' + $myinputSource)
    }

    Invoke-RobocopyMirror $chiakiSource $chiakiDest

    # Rebuild MyInput from source rather than mirroring dist: old logs and
    # user test configs must never ship in a public build.
    if (Test-Path $myinputDest) { Remove-Item $myinputDest -Recurse -Force }
    $myinputConfigs = Join-Path $myinputDest 'Configs'
    $myinputPlugin = Join-Path $myinputDest 'plugins\mouseaim'
    New-Item -ItemType Directory -Force -Path @(
        (Join-Path $myinputDest 'x64'),
        (Join-Path $myinputDest 'Win32'),
        $myinputConfigs,
        (Join-Path $myinputPlugin 'x64'),
        (Join-Path $myinputPlugin 'Win32')
    ) | Out-Null

    $myinputLauncher = Join-Path $myinputSource 'myinput.exe'
    if (Test-Path $myinputLauncher) {
        Copy-Item $myinputLauncher (Join-Path $myinputDest 'myinput.exe') -Force
    }
    Copy-Item (Join-Path $myinputSource 'x64\*') (Join-Path $myinputDest 'x64') -Recurse -Force
    Copy-Item (Join-Path $myinputSource 'Win32\*') (Join-Path $myinputDest 'Win32') -Recurse -Force

    $defaultConfig = Join-Path $myinputSource 'Configs\_default.ini'
    if (!(Test-Path $defaultConfig)) { throw ('Missing MyInput default config: ' + $defaultConfig) }
    Copy-Item $defaultConfig $myinputConfigs -Force

    $gtaConfig = Join-Path $myinputSource 'Configs\gta6.ini'
    if (Test-Path $gtaConfig) {
        Copy-Item $gtaConfig $myinputConfigs -Force
    } else {
        Write-Warning 'MyInput\Configs\gta6.ini is missing; the first launch will generate it.'
    }

    # Keep the bundled plugin in sync with the DLLs embedded in PS5KBM.exe.
    Copy-Item $pluginX64 (Join-Path $myinputPlugin 'x64\mouseaim_hook.dll') -Force
    Copy-Item $pluginX86 (Join-Path $myinputPlugin 'Win32\mouseaim_hook.dll') -Force
    Copy-Item $pluginDef (Join-Path $myinputPlugin 'mouseaim.def') -Force
}

# Readme and license notices are part of the portable output.
if (Test-Path $packaging) {
    Get-ChildItem $packaging -File | ForEach-Object {
        Copy-Item $_.FullName (Join-Path $dist $_.Name) -Force
    }
}
$licensesDest = Join-Path $dist 'licenses'
$packagingLicenses = Join-Path $packaging 'licenses'
if (Test-Path $packagingLicenses) {
    New-Item -ItemType Directory -Force -Path $licensesDest | Out-Null
    Get-ChildItem $packagingLicenses -File | ForEach-Object {
        Copy-Item $_.FullName (Join-Path $licensesDest $_.Name) -Force
    }
}

# Fallback for older checkouts that only have the sibling source trees.
$chiakiLicense = Join-Path $repoRoot 'chiaki-ng-main\COPYING'
$myinputLicense = Join-Path $repoRoot 'myinput-main\LICENSE'
if (!(Test-Path (Join-Path $licensesDest 'chiaki-ng-COPYING.txt')) -and (Test-Path $chiakiLicense)) {
    New-Item -ItemType Directory -Force -Path $licensesDest | Out-Null
    Copy-Item $chiakiLicense (Join-Path $licensesDest 'chiaki-ng-COPYING.txt') -Force
}
if (!(Test-Path (Join-Path $licensesDest 'myinput-LICENSE.txt')) -and (Test-Path $myinputLicense)) {
    New-Item -ItemType Directory -Force -Path $licensesDest | Out-Null
    Copy-Item $myinputLicense (Join-Path $licensesDest 'myinput-LICENSE.txt') -Force
}

$rootLicense = Join-Path $root 'LICENSE'
if (Test-Path $rootLicense) {
    Copy-Item $rootLicense (Join-Path $dist 'LICENSE.txt') -Force
}

# Remove artifacts from older builds so dist only contains the current exe.
foreach ($stale in @('DualSenseStudio.exe', 'Microsoft.Web.WebView2.Core.dll',
                    'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.dll')) {
    $path = Join-Path $dist $stale
    if (Test-Path $path) { Remove-Item $path -Force }
}
Get-ChildItem $dist -Recurse -File -Include '*.bak', '*.log', 'probe.ini' -ErrorAction SilentlyContinue |
    Remove-Item -Force

$exe = Get-Item $out
$hash = (Get-FileHash $out -Algorithm SHA256).Hash

# Publish a checksum file next to the exe so users can verify a download.
$sumsPath = Join-Path $dist 'SHA256SUMS.txt'
$sumLines = @()
$sumLines += ($hash.ToLower() + '  PS5KBM.exe')
foreach ($extra in @('README.txt', 'THIRD-PARTY-NOTICES.txt', 'LICENSE.txt')) {
    $extraPath = Join-Path $dist $extra
    if (Test-Path $extraPath) {
        $extraHash = (Get-FileHash $extraPath -Algorithm SHA256).Hash
        $sumLines += ($extraHash.ToLower() + '  ' + $extra)
    }
}
Set-Content -Path $sumsPath -Value $sumLines -Encoding ASCII

Write-Host ''
Write-Host ("Built  : " + $exe.FullName)
Write-Host ("Size   : " + [math]::Round($exe.Length / 1MB, 2) + " MB")
Write-Host ("Web zip: " + [math]::Round((Get-Item $zip).Length / 1MB, 2) + " MB")
Write-Host ("SHA256 : " + $hash)
Write-Host ("Sums   : " + $sumsPath)
