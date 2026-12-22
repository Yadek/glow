# Working on Glow

Glow is a C# Windows Forms tray app for Windows 10 and 11 x64. Start with [the architecture](docs/architecture.md) for runtime behavior, [DESIGN.md](DESIGN.md) for UI changes and [CONTRIBUTING.md](CONTRIBUTING.md) for local packaging.

## Build and verification

Run from the repository root on Windows with the .NET 8 SDK.

```sh
dotnet build Glow.sln -c Release
dotnet run --project tests/Glow.Displays -c Release
dotnet run --project tests/Glow.Updates -c Release
dotnet run --project tests/Glow.Smoke -c Release
git diff --check
```

On macOS or Linux, add `-p:EnableWindowsTargeting=true` to the build or publish command. The WinForms smoke harness requires Windows to run natively. On Windows, exit the existing tray instance and use `dotnet run --project src/Glow/Glow.csproj -c Release` to try the UI. Local builds share the current user's registry profile with installed and portable builds.

Distinguish compilation, automated checks, Windows UI observations and physical monitor results in the handoff. Label simulated data and preview renders. Use the [QA notes](docs/qa.md) to select relevant checks.

## Where changes belong

- **Display detection** lives in [DisplayCatalog](src/Glow/Monitors/DisplayCatalog.cs). Keep discovery independent of slow DDC/CI calls. A display can support gamma control even when brightness is unavailable. Use the display key for persistence. Device names, model labels and physical handles have different lifetimes.
- **Brightness** lives in [DisplayManager](src/Glow/Monitors/DisplayManager.cs) and [BrightnessMonitor](src/Glow/Monitors/BrightnessMonitor.cs). Preserve range conversion and coalescing of pending writes per display. Release each physical handle once and account for writes in progress during rescan or exit.
- **Night mode** lives in [NightMode](src/Glow/NightShift/NightMode.cs). Preserve the mixed state, per-display settings and event-driven reapplication. Flush pending intensity changes on normal exit. Avoid background polling.
- **Settings** live in [AppSettings](src/Glow/Settings/AppSettings.cs). Preserve existing registry paths, DWORD meanings, the unset group value and legacy migration. Check upgrades with an existing profile as well as fresh defaults.
- **UI** lives in [src/Glow/UI](src/Glow/UI). Keep WinForms control access on the UI thread. Dispose replaced GDI objects, unsubscribe from system events and stop transient timers. Check keyboard navigation, contrast, reduced motion, mixed DPI and missing hardware capabilities.
- **Language** lives in [Strings.cs](src/Glow/Localization/Strings.cs). Add English and Russian text together, including accessible names and errors. Keep the [English](README.md) and [Russian](README.ru.md) READMEs, [features.json](docs/features.json) and [llms.txt](llms.txt) consistent with shipped behavior.

## Distribution

Keep the installer AppId, per-user startup value and the updater's `Glow-Setup-<version>.exe` asset contract compatible. The [build workflow](.github/workflows/build.yml) uses version tags for publication. For local verification, use the [packaging commands](CONTRIBUTING.md#package-locally) without pushing a tag.
