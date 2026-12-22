#Requires -Version 7.0
#Requires -RunAsAdministrator
# This exercises a real machine-wide install. Use only a fresh disposable Windows VM.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Installer)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows -or -not [Environment]::Is64BitProcess) { throw 'Use x64 PowerShell on Windows.' }
$setup = (Resolve-Path -LiteralPath $Installer).Path
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$prefs = 'HKCU:\Software\Glow'
$uninstallKey = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{B7A1F2C0-9E3D-4A7B-8C21-5F0E3A9D1C44}_is1'
function Get-Startup {
    (Get-ItemProperty -LiteralPath $runKey -ErrorAction SilentlyContinue).Glow
}

foreach ($path in $prefs, $uninstallKey, "$env:APPDATA\Glow", "$env:LOCALAPPDATA\Glow", "$env:ProgramFiles\Glow",
                   "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\Glow") {
    if (Test-Path -LiteralPath $path) { throw "Test requires a clean VM. Already present at $path" }
}
if ($null -ne (Get-Startup) -or (Get-Process Glow -ErrorAction SilentlyContinue)) {
    throw 'Test requires a clean VM with no Glow startup entry or running instance.'
}

$root = Join-Path $env:TEMP "Glow test $(New-Guid)"
$target = Join-Path $root 'Installed app'
$exe = Join-Path $target 'Glow.exe'
$other = Join-Path $root 'Glow.exe'
New-Item $root -ItemType Directory | Out-Null
# A separate process with the same base name must survive every step.
Copy-Item "$env:SystemRoot\System32\ping.exe" $other
$sentinel = Start-Process $other '-t 127.0.0.1' -WindowStyle Hidden -PassThru

function Invoke-Setup([string]$Step, [string]$Path, [string]$Options = '') {
    Write-Host "Testing $Step"
    $log = Join-Path $root "$Step.log"
    $arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=`"$log`" $Options"
    # Start-Process -Wait would also wait for the relaunched tray application.
    $process = Start-Process $Path $arguments -PassThru
    if (-not $process.WaitForExit(90000) -or $process.ExitCode -ne 0) {
        Get-Content $log -Tail 60 -ErrorAction SilentlyContinue
        throw "$Step failed or timed out."
    }
    if ($sentinel.HasExited) { throw "$Step closed an unrelated Glow.exe." }
}

function Get-InstalledInstance {
    Get-Process Glow -ErrorAction SilentlyContinue | Where-Object Path -EQ $exe
}

function Wait-ForInstance {
    for ($i = 0; $i -lt 50; $i++) {
        $app = Get-InstalledInstance
        if ($app -and -not $app.WaitForExit(1500)) { return $app }
        Start-Sleep -Milliseconds 200
    }
    throw 'Glow did not stay running after update.'
}

try {
    Invoke-Setup Fresh $setup "/DIR=`"$target`""
    if (-not (Test-Path $exe) -or -not (Test-Path $uninstallKey) -or
        (Get-InstalledInstance) -or $null -ne (Get-Startup)) { throw 'Unexpected fresh install state.' }

    New-Item $prefs -Force | Out-Null
    New-ItemProperty $prefs -Name TestMarker -Value 42 -PropertyType DWord | Out-Null
    Invoke-Setup LegacyUpdate $setup
    $legacy = Wait-ForInstance
    if ($null -ne (Get-Startup)) { throw 'Silent update enabled startup.' }

    if (-not (Test-Path $runKey)) { New-Item $runKey | Out-Null }
    $custom = "`"$exe`" /tray"
    New-ItemProperty $runKey -Name Glow -Value $custom -PropertyType String | Out-Null
    Invoke-Setup PackageUpdate $setup '/GLOWUPDATE=0'
    if (-not $legacy.HasExited -or (Get-InstalledInstance)) { throw 'Package update left Glow running.' }

    Invoke-Setup AppUpdate $setup '/GLOWUPDATE=1'
    $updated = Wait-ForInstance
    if ((Get-Startup) -ne $custom -or (Get-ItemPropertyValue $prefs TestMarker) -ne 42) {
        throw 'Silent update changed startup or removed existing preferences.'
    }

    Invoke-Setup Uninstall (Join-Path $target 'unins000.exe')
    if (-not $updated.HasExited -or (Test-Path $exe) -or (Test-Path $uninstallKey) -or
        (Test-Path $prefs) -or $null -ne (Get-Startup)) { throw 'Uninstall left Glow state behind.' }
    Write-Host 'Installer smoke test passed.'
} finally {
    if (-not $sentinel.HasExited) { $sentinel.Kill(); $sentinel.WaitForExit() }
    Write-Host "Installer logs in $root"
}
