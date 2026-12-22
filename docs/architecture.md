# How Glow controls displays

Glow is a single Windows Forms process targeting `net8.0-windows` and `win-x64`. The [project file](../src/Glow/Glow.csproj) enables per-monitor DPI awareness (PerMonitorV2) and self-contained single-file publishing. Two independent paths lead from the tray to a display.

```text
TrayContext
  ├─ BrightnessPopup → DisplayManager → BrightnessMonitor → Dxva2 (DDC/CI)
  └─ NightMode → display device context → GDI gamma ramp

DisplayCatalog supplies display identities to both paths.
AppSettings persists user choices in HKCU.
```

## From launch to first adjustment

1. [Program](../src/Glow/Program.cs) acquires a named mutex and runs [TrayContext](../src/Glow/UI/TrayContext.cs) on the WinForms message loop. A second instance in the same session returns immediately.
2. [NightMode](../src/Glow/NightShift/NightMode.cs) enumerates screens, migrates legacy preferences and applies each screen's saved warmth. This path can run before any DDC/CI probing.
3. [BrightnessPopup](../src/Glow/UI/BrightnessPopup.cs) uses [DisplayManager](../src/Glow/Monitors/DisplayManager.cs) to obtain the current display targets. Each target has display information and an optional brightness controller. A missing controller leaves the display available for night mode.
4. Moving a brightness slider sends a percentage to the controller. Moving the group slider sends the same requested percentage to every capable target. While levels differ, the group control keeps its own target. On opening or rescanning, a uniform set of levels seeds the control with the shared value. If levels differ and there is no previous target, Glow uses the rounded mean.

[TrayMenu](../src/Glow/UI/TrayMenu.cs) exposes quick actions on right-click. [GlowDialog](../src/Glow/UI/GlowDialog.cs) renders preferences and update prompts. A single check can run at a time. While it runs, the tray tooltip and menu item show progress.

The [display rows](../src/Glow/UI/BrightnessPopup.Rows.cs) route slider changes and numeric edits through the same brightness handler. Programmatic updates use `SetValueQuiet` to avoid writing a value back while refreshing the controls.

The popup opens at the cursor's display scale and fits its working area. A long list scrolls. A generation counter prevents a slow scan from rebuilding a dismissed popup. [Theme](../src/Glow/UI/Theme.cs) reads Windows light/dark preferences, high contrast and animation settings. [Strings](../src/Glow/Localization/Strings.cs) selects Russian for a Russian UI culture and English otherwise.

## What identifies a display?

[DisplayCatalog](../src/Glow/Monitors/DisplayCatalog.cs) enumerates logical monitors with `EnumDisplayMonitors`. The distinction between a display key and a live Windows handle matters when a screen moves between ports.

| Field | Source | Use |
| --- | --- | --- |
| `Key` | Sanitized vendor/product and instance segments from the device interface path, falling back to the device name | Per-display preferences. A new port can produce a new key. |
| `Name` | Monitor name descriptor in the registry's EDID block, then the PnP identifier, then a localized display number | Presentation. Two identical models can share this name. |
| `DeviceName` | Windows display name such as `\\.\DISPLAY1` | Target for a GDI device context |
| `HMonitor` | Logical monitor handle | Lookup of physical monitors for brightness |

The [interop declarations](../src/Glow/Native/NativeMethods.cs) describe the native structures and functions used by both paths.

## Hardware brightness

### Discovery and hot-plug

`DisplayManager.RefreshAsync` reuses a complete list until invalidated or forced. Concurrent callers share the same scan. Before probing again, the manager retires the previous list and waits off the UI thread for the old monitors to finish writing. If a display change invalidates a scan in progress, it releases the partial results and tries again.

For each logical handle, Glow keeps the first physical monitor whose `GetMonitorBrightness` call reports a valid range and a current value inside it. The enumerator immediately releases all other handles. Mirrored panels sharing a logical handle can therefore lack independent controls.

### A slider drag

[BrightnessMonitor](../src/Glow/Monitors/BrightnessMonitor.cs) converts percentages to hardware units using `round(min + (max − min) × percent / 100)`. A single worker per active monitor drains a pending value. Later requests replace any waiting value while a slow write completes. Separate monitors can progress independently.

- `Percent` exposes the latest requested value while work is pending. `Current` tracks the last successful hardware read or write.
- If the last write fails, the controller falls back to the previous confirmed value and raises `WriteFailed` on the worker thread. UI code must marshal that notification to the WinForms thread.
- `CloseAsync` stops accepting requests. It releases the native handle once the worker finishes, including any final pending value.

Glow does not continuously poll the monitor. **Rescan displays** requests a fresh reading after an adjustment with the monitor's own buttons.

## Night mode and display events

`NightMode` keeps an enabled flag and intensity per key. A group toggle turns night mode off if every screen is on. Otherwise it enables all screens, including when their states differ.

Each application creates a display device context, writes three 256-entry gamma tables with `SetDeviceGammaRamp`, then releases the context. The calculation interpolates from a neutral 6500 K reference to a 2700 K target. These numbers guide the RGB calculation. The resulting color temperature depends on the display. If the driver reports failure, Glow tries progressively milder ramps and caches the accepted blend per device.

| Event | Response |
| --- | --- |
| Display settings change | Invalidate brightness discovery, reapply night mode and refresh the popup if open |
| Resume | Invalidate discovery, reapply night mode and retry once after three seconds for late-waking screens |
| Session unlock or console reconnect | Reapply night mode |
| User preference change | Refresh the theme and disable icon animation if Windows requests reduced motion or high contrast |
| Normal tray exit or session ending | Flush pending intensity changes and request a neutral ramp |

System event callbacks can run outside the UI thread. Night mode protects its state with a lock. A one-shot timer coalesces intensity changes over 500 ms. A neutral ramp does not restore a previous custom calibration. See [display compatibility](compatibility.md) for HDR and color management limits.

## Stored preferences

[AppSettings](../src/Glow/Settings/AppSettings.cs) reads and writes DWORD values under `HKCU\Software\Glow`. Missing settings use defaults. An inaccessible registry can prevent changes from surviving a restart.

| Location | Meaning |
| --- | --- |
| `PopupExpanded`, `AnimateTrayIcon` | Popup layout and tray icon preference. Fresh profiles show individual displays and keep tray animation off. |
| `MasterBrightness`, `MasterNightIntensity` | Group targets. The in-memory sentinel `-1` means unset. A saved target is never a command to set hardware brightness on wake. |
| `Displays\<key>\NightEnabled`, `Displays\<key>\NightIntensity` | Per-display night mode. Default intensity is 50%. |
| `DisplaysMigrated` | Guards the one-time transfer of global night settings from 1.1.2 and earlier to displays available during migration |

[StartupManager](../src/Glow/Startup/StartupManager.cs) separately manages the `Glow` value in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. It stores the quoted executable path. Portable and installed builds use the same registry locations.

## Updates and packaging

[Updater](../src/Glow/Update/Updater.cs) queries the latest stable release of `Yadek/glow` on GitHub and compares the numeric major, minor and build components with the running assembly. [BuildInfo](../src/Glow/BuildInfo.cs) reads the informational version before the `+` metadata separator. Stable builds schedule a one-time check four seconds after startup. A prerelease suffix disables that check. Manual checks from a prerelease can offer the stable release with the same numeric version.

A successful check with no newer release returns `null`. Network errors, malformed replies and a missing installer on a newer release surface as errors. Glow expects the matching versioned installer at the repository's GitHub Releases URL. After user confirmation, Glow streams Setup to a uniquely named temporary executable and checks the SHA-256 digest when supplied by GitHub. Launching Setup can trigger a Windows elevation prompt. This also applies to the portable build.

The [build workflow](../.github/workflows/build.yml) publishes the single executable and packages it using [Inno Setup](../installer/glow.iss). Keep the `Glow-Setup-<version>.exe` asset name compatible with the updater. The portable download uses the same published application binary.

Silent setup preserves the login preference. The `/GLOWUPDATE=1` switch requests relaunch after a silent update. Older updaters omit it, so Setup also checks for an existing executable at the destination. Package managers can request `/GLOWUPDATE=0` to suppress relaunch.

[Build and test](../CONTRIBUTING.md) · [Feature data](features.json) · [FAQ](faq.md)
