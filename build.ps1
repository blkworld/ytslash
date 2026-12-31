param(
    [string]$OutDir = '',
    [string]$CopyTo = 'C:\Users\Admin\Desktop\Py'
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
if (-not $root) { $root = Split-Path -Parent $MyInvocation.MyCommand.Path }
if (-not $OutDir) { $OutDir = Join-Path $root 'dist' }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fxDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpfDir = Join-Path $fxDir 'WPF'

function New-FontResources([string]$resPath) {
    $rw = New-Object System.Resources.ResourceWriter($resPath)
    $streams = @()
    try {
        foreach ($f in (Get-ChildItem (Join-Path $root 'Fonts') -Filter '*.ttf')) {
            $key = 'fonts/' + $f.Name.ToLowerInvariant()
            $bytes = [System.IO.File]::ReadAllBytes($f.FullName)
            $ms = New-Object System.IO.MemoryStream(,$bytes)
            $streams += $ms
            $rw.AddResource($key, $ms)
        }
        $iconPath = Join-Path $root '.github\media\icon.png'
        if (Test-Path $iconPath) {
            $iconBytes = [System.IO.File]::ReadAllBytes($iconPath)
            $iconMs = New-Object System.IO.MemoryStream(,$iconBytes)
            $streams += $iconMs
            $rw.AddResource('icon.png', $iconMs)
        }
        $rw.Generate()
    }
    finally {
        $rw.Close()
        foreach ($ms in $streams) { $ms.Dispose() }
    }
}

$appGRes = Join-Path $OutDir 'YtSlash.g.resources'
$setupGRes = Join-Path $OutDir 'Setup.g.resources'
$appExe = Join-Path $OutDir 'YtSlash.exe'
$setupExe = Join-Path $OutDir 'Setup.exe'

# Remove legacy/portable build leftovers if present
Remove-Item (Join-Path $OutDir 'YTDownloader.exe'), (Join-Path $OutDir 'YTDownloader-Setup.exe'), `
            (Join-Path $OutDir 'YTDownloader.g.resources'), (Join-Path $OutDir 'YTDownloader-Setup.g.resources'), `
            $appExe `
            -ErrorAction SilentlyContinue

New-FontResources $appGRes
New-FontResources $setupGRes

$commonRefs = @(
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Xaml.dll',
    "/reference:$(Join-Path $fxDir 'System.IO.Compression.dll')",
    "/reference:$(Join-Path $fxDir 'System.IO.Compression.FileSystem.dll')",
    "/reference:$(Join-Path $wpfDir 'WindowsBase.dll')",
    "/reference:$(Join-Path $wpfDir 'PresentationCore.dll')",
    "/reference:$(Join-Path $wpfDir 'PresentationFramework.dll')"
)

# 1. Compile YtSlash.exe payload (embedded inside Setup.exe)
$appArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    "/out:$appExe",
    "/win32icon:$(Join-Path $root 'app.ico')",
    "/win32manifest:$(Join-Path $root 'app.manifest')",
    "/resource:$(Join-Path $root 'UI.xaml'),UI.xaml",
    "/resource:$appGRes,YtSlash.g.resources"
) + $commonRefs + @(
    (Join-Path $root 'AssemblyInfo.cs'),
    (Join-Path $root 'Program.cs'),
    (Join-Path $root 'ThemeHelper.cs'),
    (Join-Path $root 'FolderPicker.cs'),
    (Join-Path $root 'YtDlpService.cs'),
    (Join-Path $root 'DependencyManager.cs')
)

& $csc @appArgs
if ($LASTEXITCODE -ne 0) { throw "csc.exe failed building YtSlash.exe payload ($LASTEXITCODE)" }

# 2. Compile Setup.exe (installer + uninstaller embedding YtSlash.exe)
$setupArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/define:IS_SETUP',
    "/out:$setupExe",
    "/win32icon:$(Join-Path $root 'app.ico')",
    "/win32manifest:$(Join-Path $root 'app.manifest')",
    "/resource:$(Join-Path $root 'SetupUI.xaml'),SetupUI.xaml",
    "/resource:$appExe,YtSlash.exe",
    "/resource:$setupGRes,Setup.g.resources"
) + $commonRefs + @(
    (Join-Path $root 'AssemblyInfo.cs'),
    (Join-Path $root 'InstallerProgram.cs'),
    (Join-Path $root 'ThemeHelper.cs'),
    (Join-Path $root 'FolderPicker.cs'),
    (Join-Path $root 'DependencyManager.cs'),
    (Join-Path $root 'ShortcutHelper.cs')
)

& $csc @setupArgs
if ($LASTEXITCODE -ne 0) { throw "csc.exe failed building Setup.exe ($LASTEXITCODE)" }

# Remove intermediate build resources & payload so only Setup.exe remains
Remove-Item $appGRes, $setupGRes, $appExe -ErrorAction SilentlyContinue

Write-Host "Built: $setupExe ($([math]::Round((Get-Item $setupExe).Length / 1KB, 1)) KB)"

if ($CopyTo -and (Test-Path $CopyTo)) {
    Remove-Item (Join-Path $CopyTo 'YTDownloader.exe'), (Join-Path $CopyTo 'YTDownloader-Setup.exe'), (Join-Path $CopyTo 'YtSlash.exe') -ErrorAction SilentlyContinue
    Copy-Item $setupExe (Join-Path $CopyTo 'Setup.exe') -Force
    Write-Host "Copied artifact to: $CopyTo"
}
