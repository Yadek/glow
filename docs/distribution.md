# Distributing Glow on Windows

[GitHub Releases](https://github.com/Yadek/glow/releases/latest) is the download source. The [package files](../packaging) are local candidates for **[v1.2.1](https://github.com/Yadek/glow/releases/tag/v1.2.1)**. They install that release, which predates the redesign. No package or directory listing is implied by these files. Obtain maintainer approval before any submission.

## Choose a channel

| Channel | Candidate | Next check |
| --- | --- | --- |
| WinGet | [Yadek.Glow](../packaging/winget), machine-wide Inno Setup | Test install, upgrade detection and removal in Windows Sandbox. |
| Scoop Extras | [glow-brightness](../packaging/scoop/glow-brightness.json), portable EXE | Test the Start menu shortcut, update and removal as a standard user. |
| Chocolatey | [glow-brightness](../packaging/chocolatey), machine-wide Inno Setup | Pack locally and verify Chocolatey's automatic uninstaller. |
| Microsoft Store | Existing EXE route, listing text below | Obtain signing credentials and verify the signed release in Partner Center. |
| AlternativeTo and open-source directories | Listing text and comparison below | Check existing entries by repository URL and prepare real screenshots of the submitted version. |
| Awesome Windows | System Utilities | Wait for eligibility and human review. |

**Before distributing the redesign**, refresh the pins after its stable release. The [v1.2.1 installer](https://github.com/Yadek/glow/blob/v1.2.1/installer/glow.iss) force-closes processes named `Glow.exe`, including unrelated tools, and launches Glow even on a silent install. Test that version only in a clean VM. Prefer the revised installer for public package submissions.

## Verify the release

From the repository root, run PowerShell 7. The [checker](../packaging/Test-Release.ps1) reads the version from Scoop, rejects drafts and prereleases, retrieves the tagged release from GitHub and verifies the SHA-256 digest of each file against both GitHub and the package pins. It never runs the binaries. To reuse downloaded files, pass `-AssetDirectory` with the folder containing both original filenames. Both modes need access to GitHub's API.

```powershell
pwsh -File ./packaging/Test-Release.ps1
```

| File | SHA-256 verified from v1.2.1 |
| --- | --- |
| [Glow-Setup-1.2.1.exe](https://github.com/Yadek/glow/releases/download/v1.2.1/Glow-Setup-1.2.1.exe) | `f2e8fbb8630144884b73d20da6d97b7b6139e06188078f32d19c47a41b373780` |
| [Glow-1.2.1-portable.exe](https://github.com/Yadek/glow/releases/download/v1.2.1/Glow-1.2.1-portable.exe) | `594707135214b4297d34131ab7646c0df6e794ad83d22943bb82308112586fdb` |

For each new stable version, update all three WinGet files, the Scoop manifest, the Chocolatey specification and install script, and this table. Check the release date, versioned links, display name, publisher, Inno AppId and uninstall key against a Windows installation. Hash the final uploaded bytes after signing. Always use version-specific downloads for packages.

## Test the installer from this branch

Compile [the installer](../CONTRIBUTING.md#package-locally) on Windows. Run [the smoke test](../packaging/Test-Installer.ps1) as administrator on a **fresh disposable Windows VM**. It installs and uninstalls software and writes test values to the current user's registry.

```powershell
./packaging/Test-Installer.ps1 -Installer (Get-Item 'installer/Output/Glow-Setup-*.exe').FullName
```

The test keeps an unrelated `Glow.exe` alive, checks initial setup, repeats setup with the legacy updater arguments, and checks startup preferences, relaunch and uninstall. For an actual upgrade from v1.2.1 with its original uninstall log, supply the path to the verified old Setup file as `-LegacyInstaller` on a clean runner. The build workflow offers this as an optional manual check.

The [revised installer](../installer/glow.iss) accepts `/GLOWUPDATE=1` for a silent in-app update and `/GLOWUPDATE=0` for silent package installs and upgrades. Without that switch, silent setup relaunches if the target executable already existed, for compatibility with older updaters. Silent setup leaves the startup value unchanged.

## Test local packages

Use separate clean Windows environments. The three packages share user settings in `HKCU\Software\Glow`. Inno uninstall removes them. Decline in-app updates during package testing because the updater downloads the installer, even in the portable build.

### WinGet

The [submission checklist](https://github.com/microsoft/winget-pkgs/blob/master/doc/FirstContribution.md) requires a multi-file manifest and local validation. Run the following in a disposable Windows environment with WinGet installed. Enabling local manifests requires an elevated shell.

```powershell
winget validate --manifest .\packaging\winget
winget settings --enable LocalManifestFiles
winget install --manifest .\packaging\winget --silent
winget list --name Glow
winget uninstall --manifest .\packaging\winget --silent
```

Confirm Apps & Features identifies Glow by its Inno product code. When eligible, the proposed upstream directory is `manifests/y/Yadek/Glow/1.2.1/`. Check for duplicate IDs and pending requests before preparing a single-version change.

### Scoop Extras

[Scoop Main's glow](https://github.com/ScoopInstaller/Main/blob/master/bucket/glow.json) is a Markdown reader. This candidate uses a distinct name and a GUI shortcut without adding a command to PATH. It leaves per-user preferences in the registry.

```powershell
scoop install .\packaging\scoop\glow-brightness.json
scoop info glow-brightness
# Open Glow Brightness from Start. Disable Run at startup, then exit Glow.
scoop uninstall glow-brightness
```

Verify the next stable release with the bucket's checkver and autoupdate tools. Follow the [Scoop contribution process](https://github.com/ScoopInstaller/.github/blob/main/.github/CONTRIBUTING.md) for a new package proposal before opening any upstream change.

### Chocolatey

Use an elevated shell in a clean VM with Chocolatey installed. The [install script](../packaging/chocolatey/tools/chocolateyInstall.ps1) uses [Install-ChocolateyPackage](https://docs.chocolatey.org/en-us/create/functions/install-chocolateypackage/) with an x64 URL and checksum. The package contains no bundled EXE.

```powershell
Push-Location .\packaging\chocolatey
choco pack .\glow-brightness.nuspec --output-directory "$env:TEMP"
choco install glow-brightness --source "$env:TEMP" --version 1.2.1 -y
choco uninstall glow-brightness -y
Pop-Location
```

Check for leftover program files, the uninstall entry and any startup value. Add a public package source link once the recipe is available on the default branch. Review [moderation requirements](https://docs.chocolatey.org/en-us/community-repository/moderation/) before submission.

## Listing material

- **Title** · Glow — Monitor Brightness
- **Platform** · Windows 10 and 11, x64, English and Russian
- **License and price** · MIT, free
- **Links** · [Project](https://github.com/Yadek/glow) · [Stable download](https://github.com/Yadek/glow/releases/latest) · [Support](https://github.com/Yadek/glow/issues)
- **Tags** · monitor brightness, DDC/CI, multiple monitors, night mode, system tray

**Short description**

> Adjust external monitor brightness from the Windows tray. Warm one screen or change them all together.

**Description**

> Open Glow next to the Windows clock. Move one slider to dim every compatible monitor, or adjust just the screen that's too bright. Glow changes the monitor's own backlight over DDC/CI.
>
> At night, warm an individual screen while keeping another neutral. Night mode uses display gamma and can work on SDR screens without DDC/CI. HDR and other color tools can interfere.
>
> Choose the installer or run the standalone EXE directly. Both save preferences in your Windows profile.

**Capture brief** · Show a real two-monitor session with different brightness levels, then a single display with night mode enabled. Include a tray view for orientation. Match every screenshot to the version being listed and disclose any simulated devices.

### Microsoft Store

Use the first two description paragraphs for the Store listing. List the category as Utilities & tools, and add “Requires a DDC/CI-compatible monitor for hardware brightness” under system requirements. Keep the portable download choice in directory listings.

Use the [MSI/EXE submission route](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msi/app-package-requirements) with the offline x64 installer. Neither v1.2.1 EXE has an embedded Authenticode signature. Microsoft requires trusted code signing for the installer and its PE payloads. Verify these first, reserve an available name, prepare accurate privacy disclosures and real screenshots, and use an immutable versioned HTTPS URL for each release. Test `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /GLOWUPDATE=0` on the signed build. An EXE submission uses Partner Center fields and does not require an MSIX manifest.

### Directories

- **[AlternativeTo](https://alternativeto.net/faq/)** accepts app suggestions from verified accounts. Use the listing material above and disclose the relationship to Glow. Suggest Twinkle Tray and Monitorian as related Windows tools for the external brightness workflow.
- **[Awesome Windows](https://github.com/0PandaDEV/awesome-windows/blob/main/CONTRIBUTING.md)** requires at least 50 stars and either 30 days of history or a commit within the last 30 days. Respect the project's contribution policy. A maintainer can evaluate the System Utilities category and write an original entry after the thresholds are met.
- **[OpenAlternative](https://openalternative.co/submit)** accepts open-source alternatives to proprietary tools. For [DisplayBuddy on Windows](https://displaybuddy.app/windows), limit the comparison to external monitor brightness. Glow does not provide its input switching or resolution controls.
- **[OpenSourceAlternative.to](https://opensourcealternative.to/submit)** lists self-hosting as a criterion. Skip this directory unless its editors confirm desktop utilities qualify.

For timing and measurement, see the [organic growth plan](discovery.md#organic-growth-plan).
