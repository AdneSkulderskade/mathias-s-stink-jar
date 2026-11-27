# Build a separate BootExtra folder from an extracted Onevinn runtime.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$RuntimeFolder,
    [Parameter(Mandatory=$true)][string]$Destination
)
$ErrorActionPreference = 'Stop'
$source = (Get-Item -LiteralPath $RuntimeFolder).FullName
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
$output = [IO.Path]::GetFullPath($output).TrimEnd('\','/')
if (Test-Path -LiteralPath $output) { throw 'Choose a new destination directory.' }
if ($output.StartsWith($source.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Choose a destination outside the vendor runtime.'
}
foreach ($required in 'TSBackground.exe','TSBackground.exe.config','TSBClasses.dll') {
    if (-not (Test-Path -LiteralPath (Join-Path $source $required) -PathType Leaf)) {
        throw "Select the vendor directory that contains $required."
    }
}
foreach ($required in 'MsjDisplay.dll','Layout\Deployment.xaml','Assets\Background.jpg') {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $required) -PathType Leaf)) {
        throw "The theme is missing $required."
    }
}
$parent = [IO.Path]::GetDirectoryName($output)
[void][IO.Directory]::CreateDirectory($parent)
$stage = Join-Path $parent ('msj-build-' + [guid]::NewGuid().ToString('N'))
$target = Join-Path $stage 'TSBackground'
[void][IO.Directory]::CreateDirectory($target)
try {
    foreach ($item in (Get-ChildItem -LiteralPath $source -Force)) {
        if ($item.Name -notin 'Layout','Backgrounds','MsjDisplay.dll') {
            Copy-Item -LiteralPath $item.FullName -Destination $target -Recurse -Force
        }
    }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Layout') -Destination $target -Recurse
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'MsjDisplay.dll') -Destination $target
    $backgrounds = [IO.Directory]::CreateDirectory((Join-Path $target 'Backgrounds'))
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Assets\Background.jpg') -Destination $backgrounds.FullName

    $configFile = Join-Path $target 'TSBackground.exe.config'
    $config = New-Object System.Xml.XmlDocument
    $config.PreserveWhitespace = $true
    $config.XmlResolver = $null
    $config.Load($configFile)
    $settings = $config.SelectSingleNode('/configuration/appSettings')
    if (-not $settings) { throw 'The TSBackground configuration has no appSettings element.' }
    $changes = [ordered]@{
        StartUpGrids = 'General'
        ReplaceTSProgressUI = 'True'
        HideCircularAnimation = 'True'
        ShowSpinnerAnimation = 'False'
        ProgressUIBackColor = 'Transparent'
        ProgressUIForeColor = 'Transparent'
        ProgressUITextColor = 'Transparent'
        ActivityIndicatorBackColor = 'Transparent'
        ProgressTextColor = 'Transparent'
        SubProgressTextColor = 'Transparent'
        ProgressBarBackColor = 'Transparent'
        ProgressBarForeColor = 'Transparent'
        WaitSpinnerColor = 'Transparent'
        SuccessStepName = 'Status (Success)'
        RemoteControlPort = ''
        CaptureF8 = 'False'
    }
    foreach ($key in $changes.Keys) {
        $item = $settings.SelectSingleNode("add[@key='$key']")
        if (-not $item) { $item = $settings.AppendChild($config.CreateElement('add')); $item.SetAttribute('key', $key) }
        $item.SetAttribute('value', [string]$changes[$key])
    }
    # Remove vendor sample credentials from a new visual-only runtime.
    foreach ($key in 'DebugPassword','UserGroupDN','LogonDomain') {
        $item = $settings.SelectSingleNode("add[@key='$key']")
        if ($item) { $item.SetAttribute('value', '') }
    }
    $config.Save($configFile)
    [IO.Directory]::Move($stage, $output)
} finally {
    if ([IO.Directory]::Exists($stage)) {
        $resolved = [IO.Path]::GetFullPath($stage)
        if ([IO.Path]::GetDirectoryName($resolved) -eq $parent -and
            [IO.Path]::GetFileName($resolved) -match '^msj-build-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
Write-Output "Boot-image prestart source: $output"
