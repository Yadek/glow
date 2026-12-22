# Which displays can Glow control?

Glow runs on **Windows 10 and 11 (x64)**. Both [release downloads](https://github.com/Yadek/glow/releases/latest) include the .NET runtime. For setup instructions, see the [FAQ](faq.md).

A display can appear in Glow even when only one control works. Brightness changes a setting inside the monitor over DDC/CI. Night mode adjusts the colors Windows sends to the display through a gamma ramp.

| Your setup | Hardware brightness | Night mode |
| --- | --- | --- |
| External monitor with DDC/CI enabled | Available if Windows can read a valid range and write changes | Depends on the graphics driver and display mode |
| External monitor with DDC/CI off or blocked | Unavailable until the connection passes brightness commands | Can still work |
| Built-in laptop panel | Often unavailable. Glow has no separate laptop brightness driver | Can still work |
| Dock, KVM or video adapter | Test the full cable path, then compare a direct connection | Check each display in Windows |
| Duplicate or mirrored displays | Windows may expose only one target. Try **Extend** for separate controls | Independent warmth requires separate display targets |
| HDR enabled | Depends on whether the monitor accepts brightness commands in this mode | Unreliable. Test in SDR |

Even two setups with the same monitor model can give different results.

## Test hardware brightness

1. Open the **monitor's own menu** using the buttons or joystick on its bezel. Look for **DDC/CI**, sometimes under System or Other, and enable it if available.
2. Choose **Rescan displays** in Glow (F5) or quit and relaunch the app. Open the individual display controls and select the display you want to test.
3. Move brightness by about ten percentage points. Check the brightness setting in the monitor menu, then return to your original value. The monitor may use a different numerical scale.
4. If the control is missing or the value stays unchanged, temporarily close other monitor utilities. If possible, connect the monitor directly to the PC, bypassing any dock, adapter or KVM. Restart Glow and repeat the same test.

A direct connection that works points to a difference in the connection path. A picture on the screen only confirms video output. Glow also needs a working control channel. Windows exposes the monitor's range through [GetMonitorBrightness](https://learn.microsoft.com/en-us/windows/win32/api/highlevelmonitorconfigurationapi/nf-highlevelmonitorconfigurationapi-getmonitorbrightness). A successful read alone cannot establish that the monitor will accept a write.

## Test night mode independently

Open **Night mode**, expand **All monitors** if needed, enable one display and raise warmth while viewing a white background. If you see no tint, check that you have the right display, temporarily turn off Windows Night light or other color utilities, and compare with HDR disabled. Restore your preferred settings after the test.

Microsoft documents that [gamma ramps can be overwritten or silently ignored](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/nf-wingdi-setdevicegammaramp), and that their behavior in HDR is undefined. Glow requests a neutral ramp on exit. If you rely on a calibration loader, you may need to reload your calibration afterward.

## Share a working or failing setup

Open a [monitor compatibility report](https://github.com/Yadek/glow/issues/new/choose). Include the model, Windows and Glow versions, connection path, DDC/CI setting, HDR state and the result of **each** test. If the problem starts only after sleep, mention whether restarting Glow helps. Leave out serial numbers and raw EDID dumps.

[Common questions](faq.md) · [How Glow finds displays](architecture.md) · [Project overview](../README.md)
