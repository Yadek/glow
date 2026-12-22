$ErrorActionPreference = 'Stop'

if (-not [Environment]::Is64BitOperatingSystem -or $env:ChocolateyForceX86 -eq 'true') {
    throw 'Glow requires a 64-bit Windows installation and the x64 package.'
}

$packageArgs = @{
    packageName    = $env:ChocolateyPackageName
    fileType       = 'exe'
    url64bit       = 'https://github.com/Yadek/glow/releases/download/v1.2.1/Glow-Setup-1.2.1.exe'
    checksum64     = 'f2e8fbb8630144884b73d20da6d97b7b6139e06188078f32d19c47a41b373780'
    checksumType64 = 'sha256'
    silentArgs     = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /GLOWUPDATE=0 /MERGETASKS="!autostart,!desktopicon"'
    validExitCodes = @(0)
}
Install-ChocolateyPackage @packageArgs
