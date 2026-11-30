[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$kit = Split-Path -Parent $PSScriptRoot
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'
$wpf = Join-Path $fx 'WPF'
$common = @('/nologo','/optimize+','/platform:anycpu',
    "/reference:$wpf\WindowsBase.dll", "/reference:$wpf\PresentationCore.dll",
    "/reference:$wpf\PresentationFramework.dll", "/reference:$fx\System.Xaml.dll")
$panel = Join-Path $kit 'MsjDisplay.dll'
$source = @('Readings.cs','Instrument.cs','DeploymentPanel.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $csc @common '/target:library' "/out:$panel" @source
if ($LASTEXITCODE -ne 0) { throw 'The display assembly failed to compile.' }
& $csc @common '/target:winexe' "/out:$kit\Preview.exe" "/reference:$panel" (Join-Path $PSScriptRoot 'Preview.cs')
if ($LASTEXITCODE -ne 0) { throw 'The preview failed to compile.' }
