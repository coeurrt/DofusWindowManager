param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'artifacts\app'))
$ErrorActionPreference = 'Stop'
$sourceRoot = Join-Path $PSScriptRoot 'DofusWindowManager'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Compilateur .NET Framework introuvable. Utilisez Windows 11 ou Visual Studio avec les outils .NET Framework 4.8.' }
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$output = (Resolve-Path -LiteralPath $OutputDirectory).Path
$iconPath = Join-Path $sourceRoot 'Assets\app.ico'
if (Test-Path -LiteralPath (Join-Path $sourceRoot 'Assets\logo.png')) {
    & (Join-Path $PSScriptRoot 'tools\MakeIcon.ps1') -Png (Join-Path $sourceRoot 'Assets\logo.png') -Ico $iconPath
}
if (-not (Test-Path -LiteralPath $iconPath)) {
    New-Item -ItemType Directory -Force -Path (Split-Path $iconPath) | Out-Null
    Add-Type -AssemblyName System.Drawing
    $bitmap = New-Object System.Drawing.Bitmap 64,64
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.Clear([System.Drawing.Color]::FromArgb(16,21,30))
    $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(181,238,124))
    $graphics.FillRectangle($brush,12,12,25,18)
    $graphics.FillRectangle($brush,27,34,25,18)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(146,159,181)),2
    $graphics.DrawRectangle($pen,10,32,12,20)
    $stream = [System.IO.File]::Create($iconPath)
    $handle = $bitmap.GetHicon()
    try { $icon = [System.Drawing.Icon]::FromHandle($handle); $icon.Save($stream) }
    finally { $stream.Dispose(); $graphics.Dispose(); $brush.Dispose(); $pen.Dispose(); $bitmap.Dispose() }
}
$references = @('System.dll','System.Core.dll','System.Xml.dll','System.Runtime.Serialization.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Xaml.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$references += @('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll') | ForEach-Object { '/reference:' + (Join-Path (Join-Path $framework 'WPF') $_) }
$files = Get-ChildItem -LiteralPath $sourceRoot -Filter '*.cs' -Recurse | Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' } | ForEach-Object { $_.FullName }
$compilerArgs = @('/nologo','/target:winexe','/platform:anycpu','/optimize+','/warn:4','/warnaserror+','/codepage:65001',
    ('/out:' + (Join-Path $output 'DofusWindowManager.exe')),('/win32manifest:' + (Join-Path $sourceRoot 'app.manifest')),
    ('/win32icon:' + $iconPath),('/resource:' + (Join-Path $sourceRoot 'Views\Theme.xaml') + ',Theme.xaml'),
    ('/resource:' + (Join-Path $sourceRoot 'Views\MainView.xaml') + ',MainView.xaml'))
$compilerArgs += '/resource:' + (Join-Path $sourceRoot 'Assets\logo.png') + ',Logo.png'
$compilerArgs += Get-ChildItem -LiteralPath (Join-Path $sourceRoot 'Assets\ClassIcons') -Filter '*.png' -File | Sort-Object Name | ForEach-Object { '/resource:' + $_.FullName + ',ClassIcons.' + $_.Name }
$compilerArgs += '/resource:' + (Join-Path $sourceRoot 'Assets\ClassIcons\sources.json') + ',ClassIcons.sources.json'
& $compiler @compilerArgs @references @files
if ($LASTEXITCODE -ne 0) { throw 'Compilation échouée.' }
Copy-Item -LiteralPath (Join-Path $sourceRoot 'DofusWindowManager.exe.config') -Destination $output -Force
Write-Output ('Compilation réussie : ' + (Join-Path $output 'DofusWindowManager.exe'))
