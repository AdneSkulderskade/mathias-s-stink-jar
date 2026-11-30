# Run as an early Run PowerShell Script step. Safe to run again after Windows Setup.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$ts = New-Object -ComObject Microsoft.SMS.TSEnvironment
$culture = [Globalization.CultureInfo]::InvariantCulture
if ([string]::IsNullOrWhiteSpace([string]$ts.Value('MSJStartUtc'))) {
    $ts.Value('MSJStartUtc') = [DateTime]::UtcNow.ToString('o', $culture)
}

function Read-HardwareClass {
    param([string]$Name, [string[]]$Property)
    try {
        Get-WmiObject -Namespace 'root\cimv2' -Class $Name -Property $Property -ErrorAction Stop
    } catch {
        Write-Warning "Hardware provider $Name is unavailable."
    }
}

function Clean-Value {
    param([object]$Value)
    $v = (([string]$Value) -replace '\s+', ' ').Trim()
    if ($v -and $v -notmatch '^(to be filled by o\.?e\.?m\.?|system product name|system serial number|default string|unknown|not specified|none)$') {
        return $v
    }
    return ''
}

function Save-Reading {
    param([string]$Key, [string]$Value)
    # A missing provider after a reboot should preserve a successful earlier reading.
    if (-not [string]::IsNullOrWhiteSpace($Value)) { $ts.Value($Key) = $Value }
}

$computer = Read-HardwareClass 'Win32_ComputerSystem' @('Manufacturer','Model','TotalPhysicalMemory') |
    Select-Object -First 1
$make = Clean-Value $computer.Manufacturer
$model = Clean-Value $computer.Model
if ($make -match 'Lenovo') {
    $product = Read-HardwareClass 'Win32_ComputerSystemProduct' @('Version') | Select-Object -First 1
    $family = Clean-Value $product.Version
    if ($family -and $family -notmatch '^(SDK|ThinkPad$|ThinkCentre$)') { $model = $family }
}
if ($make -and $model -and -not $model.StartsWith($make, [StringComparison]::OrdinalIgnoreCase)) {
    $model = "$make $model"
}
Save-Reading 'MSJModel' $model

$cpuNames = @(Read-HardwareClass 'Win32_Processor' @('Name') | ForEach-Object {
    $label = Clean-Value ($_.Name -replace '\((R|TM)\)', '')
    if ($label) { $label }
} | Select-Object -Unique)
Save-Reading 'MSJProcessor' ($cpuNames -join ' + ')

# Prefer installed DIMM capacity. Firmware-reserved memory can reduce the OS-visible fallback.
$modules = @(Read-HardwareClass 'Win32_PhysicalMemory' @('Capacity'))
$capacities = @($modules | Where-Object { $_.Capacity -and [double]$_.Capacity -gt 0 })
$bytes = 0.0
if ($modules.Count -gt 0 -and $capacities.Count -eq $modules.Count) {
    $bytes = [double](($capacities | Measure-Object -Property Capacity -Sum).Sum)
} elseif ($computer -and $computer.TotalPhysicalMemory) {
    $bytes = [double]$computer.TotalPhysicalMemory
}
if ($bytes -gt 0) { Save-Reading 'MSJMemory' (($bytes / 1GB).ToString('0.#', $culture) + ' GiB') }

$disks = @(Read-HardwareClass 'Win32_DiskDrive' @('Size') | Where-Object { $_.Size -and [double]$_.Size -gt 0 })
if ($disks.Count -gt 0) {
    $size = [double](($disks | Measure-Object -Property Size -Sum).Sum)
    if ($size -ge 1e12) { $storage = ($size / 1e12).ToString('0.##', $culture) + ' TB' }
    else { $storage = ($size / 1e9).ToString('0.#', $culture) + ' GB' }
    if ($disks.Count -gt 1) { $storage += " / $($disks.Count) disks" }
    Save-Reading 'MSJStorage' $storage
}
$bios = Read-HardwareClass 'Win32_BIOS' @('SerialNumber') | Select-Object -First 1
Save-Reading 'MSJSerial' (Clean-Value $bios.SerialNumber)
