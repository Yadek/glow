# Glow

## Platform and users
Windows 10 and 11, x64. People who work across external displays and want to change the light at their desk without reaching for the monitor buttons. The control must work in the few seconds between other tasks, by pointer or keyboard, in English or Russian.

## Purpose
Click the tray icon, find the right display and set its hardware brightness. Keep an independent control for all compatible displays together. Let people warm one screen in the evening, even when its backlight is inaccessible. Preserve each screen's night setting and the user's choice of expanded or compact controls.

## Operating constraints
A small native .NET 8 WinForms process. Display discovery can be slow. Hardware writes are asynchronous and depend on DDC/CI. Gamma ramps may be overridden, especially in HDR. No login, network dependency for control, idle monitor polling or visual effects that require continuous rendering. The optional update check uses GitHub Releases. Setup and the portable executable share per-user settings.
