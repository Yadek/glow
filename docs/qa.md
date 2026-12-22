# Glow 2.0.0 verification

[Glow 2.0.0](https://github.com/Yadek/glow/releases/tag/v2.0.0) · [Windows build and upgrade](https://github.com/Yadek/glow/actions/runs/51131529440) · [Windows UI](https://github.com/Yadek/glow/actions/runs/51129941909)

The Windows build tested fresh setup, an upgrade from the original **1.2.1** installer, startup preferences, relaunch and removal. The UI tests ran at the [same commit](https://github.com/Yadek/glow/commit/bb6ea347d732c72f6a38e5651fd18a1f1177629a) with simulated displays.

Both public EXEs matched the [published hashes](distribution.md#verify-the-release). In separate console tests, the update check from 1.2.1 found `Glow-Setup-2.0.0.exe` through GitHub’s live stable endpoint. The 2.0.0 check returned no further update. The tests queried release metadata and did not interact with UAC.

## Before and after

<p>
  <img src="../assets/screens/before-dark.png" width="40%" alt="Original popup with separate cards, two sliders on every card and a collapse strip">
  &nbsp;
  <img src="../assets/screens/en-dark-200.png" width="44%" alt="Redesign with aligned values, three brightness scales and night controls in the footer">
</p>

Both images are Windows captures at the same scale with two simulated monitors. The original controls come from [the baseline harness](https://github.com/Yadek/glow/tree/18c2539/tests/Glow.Smoke) before the UI changes. The expanded fixture changed from 320 × 394 to 352 × 268 logical pixels. The extra width accommodates the percentage editor and a full row for each scale. Individual warmth controls take one more click to open. The group switch stays visible.

[Original light theme](../assets/screens/before-light.png) · [Light theme now](../assets/screens/en-light-200.png) · [Russian at 100%](../assets/screens/ru-dark-100.png) · [Russian at 125%](../assets/screens/ru-light-125.png)

## Screen review

| Surface | Findings and changes |
| --- | --- |
| [Brightness](../assets/screens/en-dark-200.png) | Initial pass kept redundant sun icons, a logo header and a repeated night row. Removed them, compared three scale treatments and retained the rising luminance scale. Percentages accept direct entry. |
| [Group only](../assets/screens/compact.png) | Folding the list preserves the group target and still updates hidden displays. Failed writes also reach the collapsed header. Leaving an unchanged group field does not synchronize screens. Enter explicitly reapplies the target. |
| [Night mode](../assets/screens/ru-dark-night-200.png) | A Russian caption was clipped at 125% in the first pass. The separate view gives it space and a text-width assertion. Switch position, a dash for mixed states and warmth values carry the meaning without relying on hue. |
| [Long names](../assets/screens/en-dark-scroll.png) | The original hardware hint could overlap the device name. Moved it below, ellipsized the model and retained the full accessible name. Duplicate models have a numeric prefix. Checked a nine-display list for a vertical scrollbar only. |
| [Missing DDC/CI](../assets/screens/ru-dark-no-ddc.png) | Preserved the display and the independent night control. Explained the missing backlight control in its place. |
| [Discovery](../assets/screens/ru-dark-error.png) and [write failures](../assets/screens/write-failed.png) | The first scan no longer blocks opening. Discovery failures and empty results have a retry. A failed write restores the last confirmed value on the device row and identifies the failing control. |
| [Tray menu](../assets/screens/ru-dark-menu.png) and [settings](../assets/screens/ru-light-settings.png) | Retained direct actions, mixed and checked states, with a second route to settings from the popup. Show why animation is unavailable. Use the system taskbar theme for the tray mark. |
| [Update decision](../assets/screens/ru-dark-update.png) | Show the version and explain the installer and restart, including portable mode. Default to Later. Failed checks no longer imply the current version is the latest. Status uses the tray tooltip and menu. |

## Automated checks

| Test | Result |
| --- | --- |
| [Display simulation](../tests/Glow.Displays) | Passed. Nonzero device minimum, rejected read/write, rollback, forced refresh, overlapping input, concurrent invalidation, pending writes and handle release. |
| [Update fixtures](../tests/Glow.Updates) | Stable and prerelease cases passed offline. Includes matching release asset, digest, failure handling and temporary file cleanup. |
| [WinForms](../tests/Glow.Smoke) | Passed 28 combinations of English and Russian, light and dark, and 100/125/150/175/200/225/250% layout inputs. The harness switches to the warmth view and checks the footer text width. It exercises keyboard events, individual and group drags, direct entry, unedited focus loss, expansion, night switches, failure messages and persistence on hide. |
| Contrast | Both surfaces checked against primary, secondary, warm and error text at 4.5:1 or above. Active scale contrast checked at 3:1 and primary button text at 4.5:1. These token checks cannot certify accessibility. |
| Packaging | Windows x64 single-file publish and Inno Setup compilation passed. The runner installed Glow, checked legacy and current silent update arguments, autostart, saved state and uninstall while an unrelated process with the same filename survived. A second run started with the hash-verified published v1.2.1 installer, then upgraded and removed Glow. |
| Package candidates | WinGet and Scoop files validated against their schemas. Chocolatey XML and PowerShell checked with a simulated installer. Release pins verified against GitHub and downloaded stable binaries. The current candidates target 2.0.0. |

### Performance sample

The test launched the installed 2.0.0 executable with default settings, waited 21 seconds and sampled the process for 10.00 seconds. Windows reported 0.00 ms of new CPU time in that interval, a 124.55 MiB working set and 52.55 MiB of private bytes at the end. [Measurement code](../packaging/Test-Installer.ps1). This single idle measurement has limited timer resolution. It does not characterize startup, dragging, animation or a real display driver.

## Capture method

[Run the tests](../CONTRIBUTING.md#verify-the-change) on Windows. The smoke project links the actual WinForms controls and replaces monitor, night and settings services with deterministic in-memory inputs. It captures live controls via `DrawToBitmap`, without a desktop, taskbar or composited window shadow. Dialogs show fixture values. The [demo](../assets/demo.gif) sequences 92 frames at 15 fps. It shows simulated input. It cannot demonstrate a physical brightness change or real-time latency.

To regenerate the demo from the repository root with FFmpeg after a Windows smoke run, use this command.

```sh
ffmpeg -framerate 15 -i captures/frames/%03d.png -filter_complex "[0:v]split[a][b];[a]palettegen=max_colors=200:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle" -loop 0 assets/demo.gif
```

## Remaining hands-on checks

- Use real Windows 10 and 11 desktops with mixed DPI, a moved taskbar and high contrast. Verify live DPI switches, Narrator navigation, focus order, pointer capture and reduced motion. The runner supplied scales to the panel without changing Windows display settings.
- Compare requests to the monitor’s on-screen value with direct cables, a dock and a KVM. Check HDR, competing gamma utilities, hot-plug, sleep, unlock and a multi-GPU setup. Follow [the compatibility tests](compatibility.md).
- Check UAC cancellation, the live end-to-end update prompt and interactive installation as a standard user entering a different administrator’s credentials. Inno Setup warns about mixing an elevated installer and per-user profile paths. The tests used a single administrator account.
- Run each package manager in a disposable Windows environment before submission. The checks do not submit any listings.

## Design review inputs

| Resource | Application |
| --- | --- |
| [UI UX Pro Max](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill) | Used the design-system and keyboard/focus searches. Retained low motion, density and contrast guidance. The suggested indigo palette conflicted with the brief. |
| [Awesome Design MD](https://github.com/VoltAgent/awesome-design-md) | Read the Linear, Raycast and Apple examples for tonal separation, product-first composition and paired light/dark presentation. Authored [Glow’s own system](../DESIGN.md). |
| [Hallmark](https://github.com/Nutlope/hallmark) | A single recognizable device across the mark, panel and artwork. Real UI on GitHub. |
| [Taste Skill](https://github.com/Leonxlnx/taste-skill) | Kept local actions beside their displays, stabilized column alignment and preserved the group target. |
| [Unslop by Damir Sokolovsky](https://github.com/heydamir/unslop) | Reviewed each surface above for excess chrome, repetitive symbols, color noise and unhelpful copy. |
| [Impeccable](https://github.com/pbakaus/impeccable) | Native audit of keyboard states, clipped text, accessibility, resizing, recovery and contrast. The optional concept generator stopped at its telemetry choice. No consent was given. |
| [Motion AI Kit](https://motion.dev/docs/ai-kit) | Read the hosted animation skill. Adapted opacity, reduced-motion and direct manipulation principles to WinForms timers and paint events. |

The reviews used native source and Windows captures. Browser-only template generators and CSS linters do not assess WinForms.
