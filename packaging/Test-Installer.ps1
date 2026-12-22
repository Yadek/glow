#Requires -Version 7.0
#Requires -RunAsAdministrator
# This exercises a real machine-wide install. Use only a fresh disposable Windows VM.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Installer,
    [ValidateNotNullOrEmpty()][string]$LegacyInstaller
)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows -or -not [Environment]::Is64BitProcess) { throw 'Use x64 PowerShell on Windows.' }
$setup = (Resolve-Path -LiteralPath $Installer).Path
$legacyHash = 'f2e8fbb8630144884b73d20da6d97b7b6139e06188078f32d19c47a41b373780'
if ((Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash -eq $legacyHash) {
    throw 'The v1.2.1 installer may only be used as -LegacyInstaller.'
}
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
$sentinel = $null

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
    if ($sentinel -and $sentinel.HasExited) { throw "$Step closed an unrelated Glow.exe." }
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

function Measure-Idle([System.Diagnostics.Process]$App) {
    # Allow for the stable build's 4s startup timer and 15s update request timeout.
    Start-Sleep -Seconds 21
    if ($App.HasExited) { throw 'Glow exited during warmup.' }
    $App.Refresh()
    $before = $App.TotalProcessorTime
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-Sleep -Seconds 10
    $App.Refresh()
    if ($App.HasExited) { throw 'Glow exited during idle measurement.' }
    $cpu = $App.TotalProcessorTime - $before
    $clock.Stop()
    Write-Host ('Idle over {0:N2} s: CPU {1:N2} ms ({2:N3}% of one logical core), working set {3:N2} MiB, private bytes {4:N2} MiB' -f
        $clock.Elapsed.TotalSeconds, $cpu.TotalMilliseconds, (100 * $cpu.TotalSeconds / $clock.Elapsed.TotalSeconds),
        ($App.WorkingSet64 / 1MB), ($App.PrivateMemorySize64 / 1MB))
}

try {
    if ($LegacyInstaller) {
        # Keep the verified file open without write/delete sharing through setup.
        $original = (Resolve-Path -LiteralPath $LegacyInstaller).Path
        $stream = [IO.File]::OpenRead($original)
        try {
            if ((Get-FileHash -InputStream $stream -Algorithm SHA256).Hash -ne $legacyHash) {
                throw 'Expected the original Glow-Setup-1.2.1.exe SHA-256.'
            }
            # The old installer terminates every process named Glow.exe.
            if (Get-Process Glow -ErrorAction SilentlyContinue) { throw 'Unsafe legacy install. Glow.exe is running.' }
            Invoke-Setup Install121 $original "/DIR=`"$target`""
        } finally {
            $stream.Dispose()
        }
        $oldApp = Wait-ForInstance
        if ((Get-ItemPropertyValue $uninstallKey DisplayVersion) -ne '1.2.1' -or
            (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -ne '594707135214b4297d34131ab7646c0df6e794ad83d22943bb82308112586fdb') {
            throw 'Unexpected installed v1.2.1 executable or registration.'
        }
        # Simulate the user disabling startup after a default v1.2.1 install.
        Remove-ItemProperty $runKey -Name Glow
    }

    Copy-Item "$env:SystemRoot\System32\ping.exe" $other
    $sentinel = Start-Process $other '-t 127.0.0.1' -WindowStyle Hidden -PassThru
    if (-not $LegacyInstaller) {
        Invoke-Setup Fresh $setup "/DIR=`"$target`""
        if (-not (Test-Path $exe) -or -not (Test-Path $uninstallKey) -or
            (Get-InstalledInstance) -or $null -ne (Get-Startup)) { throw 'Unexpected fresh install state.' }
    }

    if (-not (Test-Path $prefs)) { New-Item $prefs | Out-Null }
    New-ItemProperty $prefs -Name TestMarker -Value 42 -PropertyType DWord | Out-Null
    Invoke-Setup LegacyUpdate $setup
    $legacy = Wait-ForInstance
    if ($LegacyInstaller -and (-not $oldApp.HasExited -or (Get-ItemPropertyValue $uninstallKey DisplayVersion) -eq '1.2.1')) {
        throw 'Setup did not replace v1.2.1.'
    }
    if ($null -ne (Get-Startup)) { throw 'Silent update enabled startup.' }

    if (-not (Test-Path $runKey)) { New-Item $runKey | Out-Null }
    $custom = "`"$exe`" /tray"
    New-ItemProperty $runKey -Name Glow -Value $custom -PropertyType String | Out-Null
    Invoke-Setup PackageUpdate $setup '/GLOWUPDATE=0'
    if (-not $legacy.HasExited -or (Get-InstalledInstance)) { throw 'Package update left Glow running.' }

    Invoke-Setup AppUpdate $setup '/GLOWUPDATE=1'
    $updated = Wait-ForInstance
    if (-not $LegacyInstaller) { Measure-Idle $updated }
    if ((Get-Startup) -ne $custom -or (Get-ItemPropertyValue $prefs TestMarker) -ne 42) {
        throw 'Silent update changed startup or removed existing preferences.'
    }

    Invoke-Setup Uninstall (Join-Path $target 'unins000.exe')
    if (-not $updated.HasExited -or (Test-Path $exe) -or (Test-Path $uninstallKey) -or
        (Test-Path $prefs) -or $null -ne (Get-Startup)) { throw 'Uninstall left Glow state behind.' }
    Write-Host 'Installer smoke test passed.'
} finally {
    if ($sentinel -and -not $sentinel.HasExited) { $sentinel.Kill(); $sentinel.WaitForExit() }
    Write-Host "Installer logs in $root"
}
