param([string]$AppDirectory = (Join-Path $PSScriptRoot 'artifacts\app'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$testDirectory = Join-Path $PSScriptRoot 'artifacts\tests'
New-Item -ItemType Directory -Force -Path $testDirectory | Out-Null
$appPath = Join-Path $AppDirectory 'DofusWindowManager.exe'
Copy-Item -LiteralPath $appPath -Destination $testDirectory -Force
$refs = @('System.dll','System.Core.dll','System.Xml.dll','System.Runtime.Serialization.dll','System.Xaml.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$refs += @('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll') | ForEach-Object { '/reference:' + (Join-Path (Join-Path $framework 'WPF') $_) }
$refs += '/reference:' + $appPath
$testExe = Join-Path $testDirectory 'Dofus.exe'
$testSources = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'tests') -Filter '*.cs' | ForEach-Object { $_.FullName }
& (Join-Path $framework 'csc.exe') /nologo /target:exe /codepage:65001 /warnaserror+ ('/out:' + $testExe) @refs @testSources
if ($LASTEXITCODE -ne 0) { throw 'Compilation des tests échouée.' }
$profile = Join-Path $testDirectory ('run-' + [Guid]::NewGuid().ToString('N'))
& $testExe $profile | Tee-Object -FilePath (Join-Path $testDirectory 'results.txt')
if ($LASTEXITCODE -ne 0) { throw 'Tests échoués.' }
