$ErrorActionPreference = 'Stop'

if (-not [Environment]::Is64BitOperatingSystem -or $env:ChocolateyForceX86 -eq 'true') {
    throw 'Glow requires a 64-bit Windows installation and the x64 package.'
}

$packageArgs = @{
    packageName    = $env:ChocolateyPackageName
    fileType       = 'exe'
    url64bit       = 'https://github.com/Yadek/glow/releases/download/v2.0.0/Glow-Setup-2.0.0.exe'
    checksum64     = 'd188655e61b8dcae18de39c47c4907865e6583299dfb8eb94a91418c2f2868e2'
    checksumType64 = 'sha256'
    silentArgs     = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /GLOWUPDATE=0 /MERGETASKS="!autostart,!desktopicon"'
    validExitCodes = @(0)
}
Install-ChocolateyPackage @packageArgs
