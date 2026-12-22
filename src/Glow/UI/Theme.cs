using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace Glow.UI;

internal static class Theme
{
    internal const string Face = "Segoe UI";
    internal const string Strong = "Segoe UI Semibold";
    internal static bool IsDark { get; private set; }
    internal static bool Contrast => SystemInformation.HighContrast;
    internal static Color Focus { get; private set; }

    static Theme() => Refresh();

    internal static void Refresh()
    {
        Animate = MotionAllowed;
        bool dark = false;
        int? accent = null;
        try
        {
            using var apps = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            dark = apps?.GetValue("AppsUseLightTheme") is 0;
            using var dwm = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            accent = dwm?.GetValue("AccentColor") as int?;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException) { }
        Use(dark, accent.HasValue ? ColorTranslator.FromWin32(accent.Value & 0xFFFFFF) : null);
    }

    internal static void Use(bool dark, Color? accent = null)
    {
        IsDark = Contrast ? SystemColors.Window.GetBrightness() < 0.5 : dark;
        Focus = !Contrast && accent is Color c && Ratio(c, Surface) >= 3 && Ratio(c, Background) >= 3
            ? c : Text;
    }

    internal static double Ratio(Color a, Color b)
    {
        static double Linear(double value) => value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
        static double Lum(Color c) => .2126 * Linear(c.R / 255d) + .7152 * Linear(c.G / 255d) + .0722 * Linear(c.B / 255d);
        double x = Lum(a), y = Lum(b);
        return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
    }

    private static Color Pair(int dark, int light, Color system) =>
        Contrast ? system : Color.FromArgb(unchecked((int)0xFF000000) | (IsDark ? dark : light));

    internal static Color Background => Pair(0x191A1C, 0xF3F4F5, SystemColors.Window);
    internal static Color Surface => Pair(0x202123, 0xFFFFFF, SystemColors.Window);
    internal static Color Border => Pair(0x38393C, 0xDFE0E2, SystemColors.WindowText);
    internal static Color Text => Pair(0xF6F6F4, 0x191C20, SystemColors.WindowText);
    internal static Color Secondary => Pair(0xB9BFC6, 0x515A65, SystemColors.WindowText);
    internal static Color Hover => Pair(0x363A40, 0xE5E8EB, SystemColors.Highlight);
    internal static Color Pressed => Pair(0x41464C, 0xD6DADE, SystemColors.Highlight);
    internal static Color Track => Pair(0x494B50, 0xD1D3D7, SystemColors.WindowText);
    internal static Color Edge => Pair(0x838991, 0x767D84, SystemColors.WindowText);
    internal static Color Bright => Pair(0xF1F2F4, 0x222427, SystemColors.Highlight);
    internal static Color Warm => Pair(0xECC797, 0x874A1C, SystemColors.Highlight);
    internal static Color OnAccent => Pair(0x191A1C, 0xFFFFFF, SystemColors.HighlightText);
    internal static Color Error => Pair(0xFFAC99, 0xA32C14, SystemColors.WindowText);

    internal static bool Animate { get; private set; }
    internal static bool MotionAllowed => !Contrast &&
        SystemParametersInfo(0x1042 /* SPI_GETCLIENTAREAANIMATION */, 0, out bool enabled, 0) && enabled;

    internal static void ApplyChrome(IntPtr handle)
    {
        int corner = 2, dark = IsDark ? 1 : 0, border = ColorTranslator.ToWin32(Border);
        DwmSetWindowAttribute(handle, 33, ref corner, sizeof(int));
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        DwmSetWindowAttribute(handle, 34, ref border, sizeof(int));
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    private static extern bool SystemParametersInfo(uint action, uint param, out bool value, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
}
