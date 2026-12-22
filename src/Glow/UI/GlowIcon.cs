using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

namespace Glow.UI;

internal static class GlowIcon
{
    // Taskbar and app themes can differ. Do not query the registry on an animation tick.
    private static Color _ink;
    internal static void Refresh()
    {
        _ink = Color.White;
        if (Theme.Contrast) { _ink = SystemColors.WindowText; return; }
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("SystemUsesLightTheme") is 1) _ink = Color.FromArgb(22, 23, 24);
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
    }

    public static Icon Create(int size, double phase = 0)
    {
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(size / 16f, size / 16f);
            g.PixelOffsetMode = PixelOffsetMode.Half;
            // Keep the gaps open at 16 px. At this scale four steps replace six.
            for (int i = 0; i < 3; i++)
            {
                int alpha = 145 + i * 40 + (int)(phase * (90 - 30 * i));
                var color = Theme.Contrast ? _ink : Color.FromArgb(alpha, _ink);
                Ink.Round(g, color, new(3 * i, 2, 1 + .5f * i, 10), .65f);
            }
            Ink.Round(g, _ink, new(9.5f, 2, 6.5f, 10), 1.5f);
            Ink.Round(g, _ink, new(4, 13.5f, 8, 1.5f), .75f);
        }
        IntPtr handle = bmp.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
