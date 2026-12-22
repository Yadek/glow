# Glow design system

Glow opens over someone else’s work. A user should be able to dim the bright screen before returning to a document or a game. The first item in the window is already a control.

<p>
  <img src="assets/screens/en-dark-200.png" width="46%" alt="Brightness view in the dark theme">
  <img src="assets/screens/en-light-night-200.png" width="46%" alt="The same two displays showing warmth and their switches">
</p>

The Windows captures use simulated displays. See [the capture method](docs/qa.md).

## One visual idea

The scale goes from short, dim strokes to tall ones. The strokes on the selected side come into the light. The wider handle shows the precise position, and the number above it remains available for typing or reading aloud. The length and luminance of the strokes convey direction. There are 60 intervals, independent of the 101 selectable integer values. They are visual landmarks, not a calibration in nits.

The [mark](assets/glow.svg) uses six widths of light inside a display with a short foot. At tray size [four strokes](src/Glow/UI/GlowIcon.cs) keep the gaps open. The [cover](assets/banner.png) enlarges this same scale. The [social preview](assets/social-preview.png) is 1280 × 640. Use the supplied [wordmark](assets/wordmark.svg) on dark backgrounds. Rebuild the artwork with the [developer instructions](CONTRIBUTING.md#regenerate-brand-artwork).

## Layout

- Width is 352 logical pixels, capped by the active work area. Inset the popup by 12 from the edge. Respect the taskbar side and leave room for a vertical scrollbar.
- Each display occupies 68 logical pixels. The icon and device name start at approximately 18 and 46. The value is aligned to the trailing edge in a 56-wide button. Keep 100% and the mode switch clear of ellipsized names. Prefix equal model names with a list index. These indices are local to Glow.
- The 32-high slider target spans almost the full row. Group and individual tracks have identical endpoints. No extra frame or title bar inside the popup.
- Show a single monitor directly. For multiple displays, lead with **All monitors**. Its chevron controls disclosure. Restore the saved choice, with an expanded default. The group number is a target, not a continuously changing summary.
- A single 56-high footer holds **Night mode**, its all-display switch, rescan and settings. The label opens the warmth page in place. Keep monitor order and height stable. Use **Brightness** or Escape to go back.
- Keep the regular Windows title bar on dialogs for moving, closing and native navigation. The menu uses WinForms check states, including indeterminate. Use a short action and one recovery suggestion for errors.

## Type and color

[Theme.cs](src/Glow/UI/Theme.cs) owns the palette. Use Segoe UI to cover both Latin and Cyrillic. Device names and the primary footer action are 14 px Semibold. Percentages use 15 px regular, with 14 px on the warmth page. Secondary labels are 13 px. Scale fonts and positions from the same 96 DPI reference. Reserve 17–18 px Semibold for dialog titles.

| Role | Dark | Light |
| --- | --- | --- |
| Display rows | `#202123` | `#FFFFFF` |
| Footer | `#191A1C` | `#F3F4F5` |
| Primary text | `#F6F6F4` | `#191C20` |
| Secondary text | `#B9BFC6` | `#515A65` |
| Active scale endpoint | `#F1F2F4` | `#222427` |
| Inactive scale | `#494B50` | `#D1D3D7` |
| Warmth | `#ECC797` | `#874A1C` |
| Failure | `#FFAC99` | `#A32C14` |

Keep text contrast at least 4.5:1 on its actual background. Use the Windows accent for focus when it passes 3:1 on both surfaces. Otherwise fall back to text color. High contrast uses system colors and a solid track. The switch handle moves between ends and a centered dash means mixed. A disabled setting keeps a visible reason. Never use color alone to identify an error.

## Interaction

| Input | Response |
| --- | --- |
| Pointer drag | Capture until release or capture loss. Redraw the local value immediately. Coalesce hardware writes. |
| Pointer hover | Thicken the handle and lift nearby ticks slightly to show the point of adjustment. Buttons use a neutral fill. |
| Press | Increase handle width, or deepen the button surface. No spring or delayed feedback. |
| Wheel, arrows, Page keys | Move 5, 1 or 10 points respectively. Keep the hardware target clamped to 0–100. |
| Tab, Enter, Escape | Reach all controls, confirm numeric entry, cancel the edit before navigating back or closing. |
| F5 | Rediscover screens. Keep warmth accessible if brightness is unavailable. |

Show the popup immediately. When Windows allows animation, fade from half opacity to full over 120 ms with cubic ease-out. Keep the tray corner fixed and stop the timer at completion. No layout animation, polling or artificial wait. The optional tray animation adjusts stroke brightness at 160 ms intervals. It is off by default. Windows reduced motion disables the fade, local tick lift and tray animation.

## Review a change

Check [both languages](src/Glow/Localization/Strings.cs), both themes, long identical names, unavailable DDC/CI, a split night state, a collapsed group, a failed write and a constrained work area. Compare the 100% and 250% renders before adding any new action. See [QA and the per-surface audit](docs/qa.md).
