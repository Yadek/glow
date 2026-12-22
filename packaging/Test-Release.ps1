#Requires -Version 7.0
# Verify the published binaries and pins without running either executable.
[CmdletBinding()]
param([string]$AssetDirectory)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$scoop = Get-Content "$PSScriptRoot/scoop/glow-brightness.json" -Raw | ConvertFrom-Json
$version = $scoop.version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Expected a stable version.' }

$release = Invoke-RestMethod "https://api.github.com/repos/Yadek/glow/releases/tags/v$version"
if ($release.draft -or $release.prerelease -or $release.tag_name -cne "v$version") {
    throw "Expected a published stable release for v$version."
}

function Test-Asset([string]$Name) {
    $asset = $release.assets | Where-Object name -CEQ $Name
    $url = "https://github.com/Yadek/glow/releases/download/v$version/$Name"
    if ($asset.browser_download_url -cne $url) { throw "Unexpected or missing URL for $Name." }

    if ($AssetDirectory) {
        $path = Join-Path $AssetDirectory $Name
    } else {
        $path = New-TemporaryFile
    }
    try {
        if (-not $AssetDirectory) { Invoke-WebRequest $url -OutFile $path }
        $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        if ($asset.digest -ne "sha256:$hash") { throw "GitHub digest mismatch for $Name." }
        Write-Host "$Name  $hash"
        return @{ url = $url; hash = $hash }
    } finally {
        if (-not $AssetDirectory) { Remove-Item -LiteralPath $path }
    }
}

$portable = Test-Asset "Glow-$version-portable.exe"
$setup = Test-Asset "Glow-Setup-$version.exe"
$arch = $scoop.architecture.'64bit'
if ($arch.url -cne "$($portable.url)#/GlowBrightness.exe" -or $arch.hash -ne $portable.hash -or
    $scoop.autoupdate.architecture.'64bit'.url.Replace('$version', $version) -cne $arch.url) {
    throw 'Check the Scoop URL, update template and digest.'
}

# These checks match the simple scalar fields in our manifests. Run winget
# validate separately for full schema checks.
foreach ($suffix in '', '.installer', '.locale.en-US') {
    $manifest = Get-Content "$PSScriptRoot/winget/Yadek.Glow$suffix.yaml"
    if ("PackageVersion: $version" -cnotin $manifest) { throw "WinGet version mismatch in Yadek.Glow$suffix.yaml." }
    if ($suffix -eq '.installer' -and (
        "  InstallerUrl: $($setup.url)" -cnotin $manifest -or
        "  InstallerSha256: $($setup.hash)" -notin $manifest)) {
        throw 'Check the WinGet URL and digest.'
    }
}

[xml]$spec = Get-Content "$PSScriptRoot/chocolatey/glow-brightness.nuspec" -Raw
$install = Get-Content "$PSScriptRoot/chocolatey/tools/chocolateyInstall.ps1" -Raw
if ($spec.package.metadata.version -ne $version -or
    $install -cnotmatch "(?m)^\s*url64bit\s*=\s*'$([regex]::Escape($setup.url))'\s*$" -or
    $install -notmatch "(?m)^\s*checksum64\s*=\s*'$($setup.hash)'\s*$") {
    throw 'Check the Chocolatey version, URL and digest.'
}
Write-Host "All three packages match the two v$version release assets."
