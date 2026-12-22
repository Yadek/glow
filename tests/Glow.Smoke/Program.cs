using Glow.UI;
using Glow.Monitors;
using System.Reflection;

// Capture the baseline at 200% without editing the original form.
internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Directory.CreateDirectory("captures");
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (bool dark in new[] { true, false })
        {
            typeof(Theme).GetField("_isDark", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, dark);
            using var form = new BrightnessPopup(new DisplayManager());
            var type = form.GetType();
            type.GetField("_scale", flags)!.SetValue(form, 2f);
            form.Width = 640;
            type.GetMethod("SeedMasterValues", flags)!.Invoke(form, null);
            form.Height = (int)type.GetMethod("BuildContent", flags)!.Invoke(form, null)!;
            form.Show();
            Application.DoEvents();
            using var image = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(image, form.ClientRectangle);
            image.Save($"captures/before-{(dark ? "dark" : "light")}.png", System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
