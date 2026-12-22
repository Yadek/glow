using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

namespace Glow.UI;

internal static class GlowIcon
{
    // A solid silhouette reads even at 16 px. Optional animation changes only its warmth.
    public static Icon Create(int size, double phase = 0)
    {
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ink.Round(g, Theme.Contrast ? SystemColors.Window : Color.FromArgb(25, 27, 30),
                new RectangleF(0, 0, size, size), size * .23f);
            var gold = Color.FromArgb(255, 202 - (int)(66 * phase), 101 - (int)(24 * phase));
            Ink.Icon(g, Glyph.Monitor, Theme.Contrast ? SystemColors.WindowText : gold,
                size * .06f, size * .04f, size * .88f);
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
