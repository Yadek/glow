# How people adjust an external monitor

**22 December 2026** · [Glow overview](../README.md) · [Compatibility tests](compatibility.md) · [Search and growth](discovery.md)

Someone with two monitors wants to lower the brighter one without touching the other. The shortest useful path in Glow is **open the tray icon, find the display by name and move its slider**. A separate control can send the same target to every compatible display. Keeping those two actions distinct matters more than adding more monitor commands.

This review covers published interfaces, documentation, release notes, user reviews and issue reports. Versions below were checked against GitHub's latest stable release for each project, with exceptions marked. Screenshots in project documentation can predate a release. No competitor binaries were run, and the reports below cannot establish how common a problem is.

## Windows options

| Product and version | What works especially well | Implication for Glow |
| --- | --- | --- |
| [Windows 11 Quick Settings](https://support.microsoft.com/en-us/windows/hardware/display-graphics/change-display-brightness-and-color-in-windows) · [26H2 release line](https://learn.microsoft.com/en-us/windows/release-health/windows11-release-information) | A slider in a familiar taskbar panel. Microsoft says the brightness control may be absent with an external monitor. | Follow the taskbar interaction. Explain why a laptop screen and a desktop monitor can have different controls. |
| [Twinkle Tray 1.17.2](https://github.com/xanderfrangos/twinkle-tray/releases/tag/v1.17.2) | The [Windows 11 screenshot](https://raw.githubusercontent.com/xanderfrangos/twinkle-tray/gh-pages/assets/img/tt-screenshot-w11.jpg) keeps three display names, tracks and values in a narrow flyout. [Schedules, normalization and hotkeys](https://github.com/xanderfrangos/twinkle-tray#features) support repeat adjustments. | Put monitor controls before settings. Keep the scope of each adjustment visible. Users who need automatic schedules should consider Twinkle Tray. |
| [Monitorian 4.16.17 installer](https://github.com/emoacht/Monitorian/releases/tag/4.16.17-Installer) | In the [200% view](https://raw.githubusercontent.com/emoacht/Monitorian/master/Images/Screenshot_main.png), three values line up on the right. [Renaming and adjustable ranges](https://github.com/emoacht/Monitorian) help with identical models or panels that look different at 50%. | Reserve space for 100% in both languages. Make duplicate names distinguishable even after truncation. Explain that matching percentages can give different light levels. |
| [ClickMonitorDDC 7.2](https://www.softpedia.com/get/System/System-Miscellaneous/ClickMonitorDDC.shtml) · historical listing, June 2020 | Tray values, profiles and hotkeys shorten repetitive changes. A [reviewer](https://alternativeto.net/software/clickmonitordcc/about/) particularly valued reading back the value after using the physical buttons. | Preserve quick access from the tray and offer a rescan for changes made with the monitor buttons. Glow covers a subset of these workflows. The version is from an archive listing, with no current upstream release verified. |
| [PowerToys 0.103.3551](https://github.com/microsoft/PowerToys/releases/tag/v0.103.3551) · [Power Display](https://learn.microsoft.com/en-us/windows/powertoys/power-display) | A flyout with linked brightness, per-monitor capabilities, profiles and a command line. It scales hardware ranges and delays sending rapid slider changes. | Keep feedback under the pointer immediate and limit hardware writes. Recommend Power Display when switching inputs or running scripts is the main job. |
| [Win10_BrightnessSlider 1.8.31](https://github.com/blackholeearth/Win10_BrightnessSlider/releases/tag/v1.8.31) | A focused slider utility. Its release notes document a first-click failure caused by the popup appearing beyond the screen edge. | Test the first open on a secondary display, including different scaling and a taskbar on another edge. |

[Twinkle Tray 1.18.0 beta 2](https://github.com/xanderfrangos/twinkle-tray/releases/tag/v1.18.0-beta2) describes optional software brightness via gamma. That prerelease feature is excluded from the stable comparison. Glow uses gamma for warmth and DDC/CI for hardware brightness.

## macOS interaction references

These apps serve a different platform. Their controls illustrate how to make the target display, action and feedback clear.

| Product | Useful interaction | Evidence from users |
| --- | --- | --- |
| [Lunar 6.11.3](https://github.com/alin23/Lunar/releases/tag/v6.11.3) | [Adaptive brightness and Sync Mode](https://lunar.fyi/) can remove repeated manual adjustments. The [6.11.1 fixes](https://github.com/alin23/Lunar/releases/tag/v6.11.1) also show how easy it is for a menu to close on a click inside it. | A [reviewer](https://alternativeto.net/software/lunar/about/) valued adjusting three displays separately. In Glow, keep the popup open when focus passes from a slider to its adjacent switch. |
| [BetterDisplay 5.4.2](https://github.com/waydabber/BetterDisplay/releases/tag/v5.4.2) | [Menu bar controls](https://github.com/waydabber/BetterDisplay) combine display selection with scaling, color and hardware controls. | A [review](https://alternativeto.net/software/betterdisplay/about/) highlights virtual displays. [Issue 6221](https://github.com/waydabber/BetterDisplay/issues/6221) reports working writes and failed reads through one dock. Ask for the entire connection path when diagnosing brightness. |
| [MonitorControl 4.4.0](https://github.com/MonitorControl/MonitorControl/releases/tag/v4.4.0) | [Menu sliders, media keys and on-screen feedback](https://github.com/MonitorControl/MonitorControl#major-features) support frequent small changes. | [Reviewers](https://alternativeto.net/software/monitorcontrol/about/) singled out familiar brightness keys. In Glow, support precise adjustment with the keyboard while the slider has focus. |

## What breaks the workflow

| Report | What to check in Glow |
| --- | --- |
| A [Twinkle Tray review](https://alternativeto.net/software/twinkle-tray/about/) describes delayed changes on one machine. Other reviewers praised simplicity. [Issue 1374](https://github.com/xanderfrangos/twinkle-tray/issues/1374) reports an intermittent missing flyout. | Give immediate opening feedback while discovering displays. Distinguish discovery in progress from an empty result. Check that dismissal during a scan never reopens the popup. |
| [Twinkle Tray issue 979](https://github.com/xanderfrangos/twinkle-tray/issues/979) describes displays drifting apart during linked changes. [Monitorian issue 820](https://github.com/emoacht/Monitorian/issues/820) reports a correct hardware change but a stale value on reopening. | Set all displays to 60%, move just one to 40%, then reopen. Check both device readings against the monitors' own menus. The group target should remain 60%. Record any rounding from the device range. |
| A [Monitorian reviewer](https://alternativeto.net/software/monitorian/about/) used the app because the physical buttons were broken. [Issue 795](https://github.com/emoacht/Monitorian/issues/795) requests numeric entry after repeated attempts to hit an exact value. | Test setting 37% without requiring pixel-perfect dragging. Arrow keys should make single steps, and the number should stay aligned. Clicking a percentage in this branch also allows direct entry. |
| [Monitorian issue 809](https://github.com/emoacht/Monitorian/issues/809) asks for color temperature next to brightness. [A Windows user](https://learn.microsoft.com/en-us/answers/questions/4069863/night-light-setting-does-not-work-on-my-one-monito) describes inconsistent Night light across a dock. | Keep warmth available independently of hardware brightness. Turn it on for one screen and verify the group's mixed state. Check HDR, sleep and unlock separately. |

These reports include closed tickets and older reviews. They supply regression scenarios. They do not establish that the current products still exhibit those symptoms.

## Priorities for Glow

The starting point was [commit 551780f](https://github.com/Yadek/glow/tree/551780f47829ca54de2ef6c7b03d77aa592fcce7). The original popup refreshed displays before showing, individual rows started collapsed on a fresh multi-monitor profile, and the custom slider skipped the tab order. The existing background write queue and independent group targets are worth preserving.

1. **Open and adjust.** For a new two-monitor profile, aim for a tray click and a single drag. Respect a returning user's saved expansion preference. With one display, avoid a second copy of the same slider.
2. **Make failures local.** A monitor with unavailable brightness still has a name and a potential night mode control. Offer a concrete check such as enabling DDC/CI in its menu. Avoid diagnosing the monitor from a single failed read.
3. **Show scope and state.** Keep monitor names, values and focus visible at 100–250% scaling in English and Russian. Avoid communicating night mode through color alone. Verify that focus follows scrolling and that Escape closes the popup.
4. **Protect the last adjustment.** During a fast drag, confirm the final hardware value after release. Repeat with a dock, a direct cable and a monitor that exposes a range other than 0–100. Record any difference between requested and observed settings.

These are design and test recommendations. See [the hardware test procedure](compatibility.md) for what can be verified on a particular setup.
