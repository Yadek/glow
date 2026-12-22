# Glow FAQ

This guide follows the source in this revision. Earlier downloads such as 1.2.1 have a different menu and lack **Rescan displays**. On those builds, exit and restart Glow to repeat detection.

## Which file should I download?

Open the [latest stable release](https://github.com/Yadek/glow/releases/latest) and look under **Assets**. Replace `x.y.z` below with the release number. Both builds target Windows 10 and 11 on x64 and include the .NET runtime.

| File | How to start |
| --- | --- |
| `Glow-Setup-x.y.z.exe` | Run Setup, approve the administrator prompt, choose whether to start Glow with Windows and finish the wizard. Launch Glow from Start if needed. |
| `Glow-x.y.z-portable.exe` | Save the file in a folder you want to keep, then run it directly. No installation step is required. |

If you're installing **1.2.1**, save your work and close other programs named `Glow.exe` first. That version's installer can close unrelated programs with this filename. See the [version-specific installation notes](distribution.md).

The **Source code** archives are for developers. See [building from source](../CONTRIBUTING.md) to compile your own copy.

## I launched Glow. Where is the window?

Look in the Windows notification area near the clock, including the hidden icons menu. Left-click Glow for the sliders. Right-click for **Settings**, **Check for updates** and **Exit Glow**. Starting another copy while Glow is running in the same session leaves the existing tray icon in place.

## Why is the tray animation unavailable?

Open **Settings** from the popup or tray menu. **Animate tray icon** is optional. Glow keeps the icon still when Windows turns animations off or uses a high contrast theme.

## How do I adjust a slider precisely?

Click the brightness percentage, enter a number from 0 to 100 and press Enter. Escape cancels the edit.

For small adjustments, focus the slider with Tab. Arrow keys move one percentage point, Page Up and Page Down move ten, and Home and End reach the minimum and maximum. The mouse wheel changes five points per step. Press F5 to rescan. Escape goes back from night mode or closes the brightness panel.

## Why is there no brightness control on one display?

Glow needs to read a brightness range from that monitor using DDC/CI. Check the setting on the monitor itself and choose **Rescan displays** in Glow. On a laptop's internal panel, try the Windows brightness slider. If a dock or adapter is involved, compare a direct connection using the [compatibility guide](compatibility.md).

## The number changed and then jumped back. What happened?

The slider shows your request immediately. If the monitor rejects the write, Glow returns to the last confirmed value. Press F5 to rescan. If the problem recurs, try the [direct connection test](compatibility.md#test-hardware-brightness).

## Why does the group value stay at 60% when I set one display to 40%?

While the displays differ, **All monitors** keeps the group target. If all displays agree when you reopen Glow, it shows their common value. Each monitor maps the percentage onto its own hardware range, so two monitors set to 60% may look different.

## Does changing brightness add a dark overlay?

No. Glow asks the monitor to change its brightness setting. The minimum slider position means the lowest brightness the device reports. It does not power off the display.

## Can I warm just one monitor?

Yes. Click **Night mode** in the footer. Expand **All monitors** if needed, then use an individual switch or move its warmth slider. A dash in the group switch means some displays have night mode on and others have it off. Middle-clicking the tray icon turns it on everywhere from a mixed state. Middle-click again to turn it off everywhere.

Warmth can work without DDC/CI. For an unchanged or flickering tint, check HDR, Windows Night light and other color software using the [night mode test](compatibility.md#test-night-mode-independently).

## Can Glow change brightness on a schedule?

Glow provides manual controls. If you need time-based automation, see [how other Windows utilities handle schedules and profiles](research.md#windows-options).

## Does monitor control work offline?

Yes. Brightness and warmth use local Windows APIs. Checking for a new version and downloading it require access to GitHub.

## What comes back after sleep or a restart?

Glow reapplies saved night mode settings after startup, resume, unlock and display changes. The monitor controls whether its hardware brightness survives a power cycle. Glow does not replay the group brightness target on wake.

Moving a monitor to another port or dock can change its Windows device identity. If the old warmth setting no longer applies, set it for the new connection.

## Will portable mode keep settings beside the executable?

No. Glow saves preferences in the current user's registry under `HKEY_CURRENT_USER\Software\Glow`. Both downloads share that profile. If you enabled **Run at startup**, disable it before moving the portable file, then enable it again from the new location.

## How do I update without switching from portable to installed?

Download the new portable file from [Releases](https://github.com/Yadek/glow/releases/latest), exit Glow and replace the old copy. Keep the same path and filename if you use startup. The in-app update prompt offers **Setup**, which installs Glow even if you launched a portable copy.

**Check for updates** looks for a newer stable release on GitHub. To try a prerelease, choose it manually from [all releases](https://github.com/Yadek/glow/releases). Prerelease builds skip the automatic check at startup. A manual check can still offer the stable version.

## How do I remove Glow?

For an installed copy, exit Glow and uninstall it through **Settings → Apps** in Windows. The uninstaller removes Glow preferences for the current user, which also affects a portable copy using that profile. For a portable copy, turn off startup, exit Glow and delete the executable. Deleting the file leaves the saved preferences in place.

[Report a problem or ask a question](https://github.com/Yadek/glow/issues/new/choose) · [English overview](../README.md) · [На русском](../README.ru.md)
