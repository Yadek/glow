![Glow — Monitor brightness for Windows](assets/banner.png)

[Русский](README.ru.md) &nbsp; / &nbsp; [Compatibility](docs/compatibility.md) &nbsp; / &nbsp; [FAQ](docs/faq.md)

# External monitor brightness from the Windows tray

Drag one slider to dim every screen, or adjust just the bright one. Glow changes the monitor’s own brightness over **DDC/CI**. You can also give each display a different night mode setting.

<a href="https://github.com/Yadek/glow/releases/latest"><img src="assets/download-en.png" width="276" alt="Download Glow for Windows — installer or portable EXE"></a>

Free and open source for **Windows 10 and 11 x64**. Both downloads include .NET.

The download opens the latest stable release. **This branch previews the redesign.** Version 1.2.1 still has the previous interface.

<p align="center">
  <img src="assets/screens/en-dark-200.png" width="46%" alt="Glow brightness sliders for all monitors, a Dell at 72% and an LG at 42%">
  &nbsp;
  <img src="assets/screens/en-light-night-200.png" width="46%" alt="Night mode in the light theme, enabled on the LG at 48% warmth and off on the Dell">
</p>

<p align="center">Windows captures with simulated displays. <a href="assets/demo.gif">Watch the six-second demo</a></p>

## Get started

1. Open [Releases](https://github.com/Yadek/glow/releases/latest) and expand **Assets** if needed.
2. Run **Glow-Setup-x.y.z.exe** to install, or save **Glow-x.y.z-portable.exe** and run it directly. Both save preferences in your Windows profile. [Read the 1.2.1 setup note](docs/faq.md#which-file-should-i-download) if you also use another program named Glow.
3. Click Glow near the clock. Check the hidden tray icons if you don’t see it. On 1.2.1, choose **Each monitor separately** to show individual screens.

## Using the new controls

| To do this | In Glow |
| --- | --- |
| Dim just one screen | Drag the scale under its name. Click the percentage to type an exact value, then press Enter. |
| Match several monitors | Move **All monitors**. Its number keeps the group target when you adjust another screen independently. Click the heading to fold the list. |
| Warm one display | Open **Night mode** at the bottom, then use that display’s switch or warmth slider. A dash in the group switch means the screens differ. |
| Warm every display | Use the switch beside **Night mode** or middle-click the tray icon. |
| Adjust with keys | Tab to a slider. Arrows step by 1, Page Up and Page Down by 10. Home and End reach the limits. Esc cancels an edit, returns from night mode or closes the panel. |
| Set startup and updates | Right-click the tray icon. In-app updates run Setup. To stay portable, replace the EXE manually. |

## If a control is missing

**No brightness slider?** Enable DDC/CI in your monitor’s own menu. Press F5 in the new panel or restart Glow. Test a direct HDMI or DisplayPort cable if a dock, adapter or KVM is in the path. For a built-in laptop screen, try Windows brightness settings.

**No warmth?** Night mode uses graphics gamma ramps, so it can work without DDC/CI. HDR, Windows Night light and other color tools can interfere. Glow reapplies saved warmth when the PC wakes or you sign back in. The display controls whether its backlight setting persists.

Still stuck? [Check the cable and display](docs/compatibility.md), [read the FAQ](docs/faq.md) or [report your setup](https://github.com/Yadek/glow/issues/new/choose).

## Which brightness utility fits?

| Choose | When you want |
| --- | --- |
| **Glow** | Manual hardware brightness and per-monitor night mode in a small native flyout, with a portable option. |
| [Twinkle Tray](https://github.com/xanderfrangos/twinkle-tray) | Scheduled changes, hotkeys or normalization across displays. |
| [Monitorian](https://github.com/emoacht/Monitorian) | Custom display names or adjustable brightness ranges. |
| [PowerToys Power Display](https://learn.microsoft.com/en-us/windows/powertoys/power-display) | Profiles, input switching or command-line control. |

Looking for a ClickMonitorDDC alternative? Glow covers manual brightness. Compare [profiles, shortcuts and other display controls](docs/research.md) if you use more of its features.

## Build and contribute

With the .NET 8 SDK on Windows, run `dotnet build Glow.sln -c Release`. Glow uses C# and WinForms. [Build and test instructions](CONTRIBUTING.md) cover the portable executable, installer and Windows captures.

[Architecture](docs/architecture.md) &nbsp; / &nbsp; [Design](DESIGN.md) &nbsp; / &nbsp; [Verification](docs/qa.md) &nbsp; / &nbsp; [Feature data](docs/features.json) &nbsp; / &nbsp; [MIT license](LICENSE)
