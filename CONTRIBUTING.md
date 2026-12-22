# Contributing to Glow

A monitor report can narrow down a hardware issue without a code change. [Choose a report form](https://github.com/Yadek/glow/issues/new/choose) for a working or failing setup, a bug or a feature request. English and Russian are both welcome. For questions, open a blank issue.

Include the monitor model and the complete path from computer to display. A comparison like “direct HDMI works, USB-C dock to HDMI fails” is particularly helpful. Check [brightness and night mode separately](docs/compatibility.md), and leave private device identifiers out of reports.

## Build and run

Use Windows 10 or 11 x64 and the [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0). Run the commands from the repository root in PowerShell. If you plan to submit a pull request, clone your fork instead.

```powershell
git clone https://github.com/Yadek/glow.git
cd glow
git switch -c fix/describe-your-change
dotnet build Glow.sln -c Release
dotnet run --project src/Glow/Glow.csproj -c Release
```

Exit any running copy first. A named mutex keeps a second copy from opening. The application starts in the notification area and uses the same per-user settings as a release build. Use a separate Windows test account for migration or uninstall tests.

On macOS or Linux you can check compilation with `dotnet build Glow.sln -c Release -p:EnableWindowsTargeting=true`. The tray UI and native display APIs require Windows to run.

## Find the relevant code

| Task | Start here |
| --- | --- |
| Display detection and hardware brightness | [Monitors](src/Glow/Monitors) and [Win32 interop](src/Glow/Native/NativeMethods.cs) |
| Per-display warmth, sleep and session changes | [NightMode](src/Glow/NightShift/NightMode.cs) and [TrayContext](src/Glow/UI/TrayContext.cs) |
| Sliders, tray and settings UI | [UI](src/Glow/UI), [design guide](DESIGN.md) and [English/Russian strings](src/Glow/Localization/Strings.cs) |
| Persistence and login | [AppSettings](src/Glow/Settings/AppSettings.cs) and [StartupManager](src/Glow/Startup/StartupManager.cs) |
| Updates and packaging | [Updater](src/Glow/Update/Updater.cs), [installer](installer/glow.iss) and [build workflow](.github/workflows/build.yml) |

The [architecture guide](docs/architecture.md) explains how the display cache, native handles, write queue and registry settings fit together.

## Verify the change

The [display tests](tests/Glow.Displays/Glow.Displays.csproj) simulate native calls and run on .NET 8 across platforms. The [updater tests](tests/Glow.Updates/Glow.Updates.csproj) use offline responses and a fixed fixture version. The [WinForms smoke harness](tests/Glow.Smoke/Glow.Smoke.csproj) runs on Windows with simulated display data. Hardware checks still need real displays.

```powershell
dotnet run --project tests/Glow.Displays -c Release
dotnet run --project tests/Glow.Updates -c Release
dotnet run --project tests/Glow.Updates -c Release -p:Version=1.2.1-beta.1 -- preview
dotnet run --project tests/Glow.Smoke -c Release
git diff --check
```

Choose the Windows checks that exercise your change. Record the environment, what you tried, the result and any checks you could not run. See the [QA notes](docs/qa.md) for coverage.

- **UI** — test one screen, several screens and long names. Try both languages and themes, keyboard focus, reduced motion and Windows scaling from 100% to 250%.
- **Brightness** — compare the value in the monitor's own menu after a rapid drag. Test a display without DDC/CI, a rescan and a disconnect during use.
- **Night mode** — try different states on two screens. Check sleep, unlock, normal exit and restart.
- **Settings or updates** — test an existing profile, startup on and off, a declined update and a failed network request. Keep portable and installed scenarios separate.

## Regenerate brand artwork

For artwork changes, use Node.js and npm from the repository root. On Windows you can use the installed Segoe UI fonts. Review the rendered text, icon edges and changed files before including regenerated assets in a pull request.

```powershell
npm install --prefix tools --no-save "@resvg/resvg-js@2.6.2"
node tools/brand.mjs
```

The WinForms application itself builds without Node.js.

## Package locally

Publish the self-contained Windows executable. For a cross-build, append `-p:EnableWindowsTargeting=true` to the publish command.

```powershell
dotnet publish src/Glow/Glow.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -o publish
```

The portable binary is `publish/Glow.exe`. To package it on Windows, install a recent [Inno Setup 6](https://jrsoftware.org/isinfo.php) with [x64compatible support](https://jrsoftware.org/inno-setup/documentation/topic_archidentifiers.htm). Adjust the compiler path if necessary. Pass the application version to Setup so a local installer matches the executable.

```powershell
$version = dotnet msbuild src/Glow/Glow.csproj -nologo -getProperty:Version
$numeric = ($version -split '-')[0]
$iscc = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
& $iscc "/DAppVersion=$version" "/DAppVersionNumeric=$numeric" `
  "/DSourceExe=$PWD\publish\Glow.exe" "installer\glow.iss"
```

The output is `installer/Output/Glow-Setup-<version>.exe`. Compiling Setup does not install it. Running Setup can close a running Glow process.

## Submit a pull request

Describe what changes for the user and how to reproduce it. For UI work, include before and after images where possible. Identify the OS, language, display scale and whether the images use simulated data.

Keep [English](README.md) and [Russian](README.ru.md) documentation in sync. Update [feature metadata](docs/features.json) and the [FAQ](docs/faq.md) when behavior changes. By contributing, you agree to license your work under the [MIT license](LICENSE).

## Release notes for maintainers

The [release configuration](.github/release.yml) groups merged pull requests by the `enhancement`, `bug` and `documentation` labels, with a fallback for other changes. Use a PR title that makes sense in the changelog.

Add version-specific notes in `.github/release-notes/X.Y.Z.md` before tagging. The workflow falls back to [the general download guide](.github/release-notes.md) if no matching file exists.

Version tags such as `vX.Y.Z` trigger release automation. A suffix such as `-beta.1` denotes a prerelease and suppresses automatic checks on startup. Verify branch artifacts, upgrade behavior, both download names and the [distribution notes](docs/distribution.md) before publishing an approved release. An ordinary contribution needs no version tag.
