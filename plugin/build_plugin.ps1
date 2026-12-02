# Builds the mouseaim MyInput plugin for x64 and Win32.
# Requires Visual Studio 2022/2026 with the C++ desktop workload.

$ErrorActionPreference = 'Stop'

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$vcvars = $null
foreach ($candidate in @(
    'C:\Program Files\Microsoft Visual Studio\18\Community\VC\Auxiliary\Build\vcvarsall.bat',
    'C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\VC\Auxiliary\Build\vcvarsall.bat',
    'C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvarsall.bat',
    'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvarsall.bat'
)) {
    if (Test-Path $candidate) { $vcvars = $candidate; break }
}
if (-not $vcvars) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path $vswhere) {
        $install = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
        if ($install) {
            $candidate = Join-Path $install 'VC\Auxiliary\Build\vcvarsall.bat'
            if (Test-Path $candidate) { $vcvars = $candidate }
        }
    }
}
if (-not $vcvars) {
    throw 'vcvarsall.bat not found. Install the Visual Studio C++ desktop workload.'
}

$source = Join-Path $here 'mouseaim.cpp'
$buildRoot = Join-Path $here 'build'
New-Item -ItemType Directory -Force -Path $buildRoot | Out-Null

function Build-Arch([string]$arch, [string]$archDir) {
    $outDir = Join-Path $buildRoot $archDir
    $objDir = Join-Path $outDir 'obj'
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
    New-Item -ItemType Directory -Force -Path $objDir | Out-Null

    $bat = Join-Path $env:TEMP ('mouseaim_build_' + $arch + '.bat')
    $lines = @(
        '@echo off',
        ('call "' + $vcvars + '" ' + $arch + ' >nul'),
        ('cl /nologo /LD /O2 /MT /W4 /EHsc /D_USRDLL /D_CRT_SECURE_NO_WARNINGS ' +
            ('"' + $source + '"') +
            (' /Fo:"' + $objDir + '"') +
            (' /Fd:"' + $objDir + '\mouseaim.pdb"') +
            (' /Fe:"' + (Join-Path $outDir 'mouseaim_hook.dll') + '"') +
            ' /link user32.lib winmm.lib /INCREMENTAL:NO')
    )
    Set-Content -Path $bat -Value $lines -Encoding ASCII
    try {
        & cmd.exe /c $bat
        if ($LASTEXITCODE -ne 0) {
            throw ("Build failed for " + $arch + " (exit " + $LASTEXITCODE + ")")
        }
    } finally {
        Remove-Item -Force $bat -ErrorAction SilentlyContinue
    }

    $dll = Join-Path $outDir 'mouseaim_hook.dll'
    if (-not (Test-Path $dll)) {
        throw ("Expected output not found: " + $dll)
    }
    Get-Item $dll | Select-Object FullName, Length
}

Build-Arch 'x64' 'x64'
Build-Arch 'x86' 'Win32'
