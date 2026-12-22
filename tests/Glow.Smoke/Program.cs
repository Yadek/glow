using Glow.UI;
using Glow.Monitors;
using Glow.NightShift;
using Glow.Localization;
using Glow.Settings;
using System.Globalization;
using System.Reflection;
using System.Drawing.Imaging;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Directory.CreateDirectory("captures/frames");
        Check(BrightnessPopup.Seed(-1, [80, 40]) == 60, "initial average");
        Check(BrightnessPopup.Seed(52, [80, 40]) == 52, "preserve master");
        Check(BrightnessPopup.Seed(52, [80, 80]) == 80, "adopt common value");
        foreach (bool dark in new[] { true, false })
        {
            Theme.Use(dark);
            string mode = dark ? "dark" : "light";
            foreach (var color in new[] { Theme.Background, Theme.Surface })
            {
                foreach (var fg in new[] { Theme.Text, Theme.Secondary, Theme.Warm, Theme.Error })
                    Check(Theme.Ratio(color, fg) >= 4.5, "text contrast");
                Check(Theme.Ratio(color, Theme.Bright) >= 3, "slider contrast");
            }
            Check(Theme.Ratio(Theme.Bright, Theme.OnAccent) >= 4.5, "button contrast");
            foreach (string language in new[] { "en", "ru" })
            {
                CultureInfo.CurrentUICulture = new(language);
                var manager = new DisplayManager();
                using var popup = new BrightnessPopup(manager);
                popup.SeedMasterValues();
                string id = $"{language}-{mode}";
                foreach (int percent in new[] { 100, 125, 150, 175, 200, 225, 250 })
                {
                    popup.SetScale(percent / 100f);
                    popup.LayoutContent(new(1440, 1280));
                    popup.Show();
                    Application.DoEvents();
                    Check(popup.Width == 352 * percent / 100, "width at " + percent);
                    Check(popup.Controls.Find("brightness", true).Length == 3, "three sliders");
                    foreach (var panel in popup.Controls.OfType<Panel>())
                        foreach (Control c in panel.Controls)
                            Check(panel.ClientRectangle.Contains(c.Bounds), $"clipped {id} {percent} {c.Name} {c.Bounds}");
                    Capture(popup, $"{id}-{percent}");
                    {
                        ((ActionButton)popup.Controls.Find("page", true)[0]).PerformClick();
                        Application.DoEvents();
                        Check(popup.Controls.Find("warmth", true).Length == 3, "night page");
                        var footer = popup.Controls.OfType<Panel>().Last();
                        var label = footer.Controls.OfType<Label>().Single();
                        Check(label.PreferredWidth <= label.Width, $"night caption {language} {percent}");
                        Capture(popup, $"{id}-night-{percent}");
                        ((ActionButton)popup.Controls.Find("page", true)[0]).PerformClick();
                        Application.DoEvents();
                    }
                }
                popup.SetScale(1.5f);
                popup.LayoutContent(new(900, 850), Strings.Scanning);
                Capture(popup, id + "-loading");
                popup.LayoutContent(new(900, 850), Strings.ScanError);
                Capture(popup, id + "-error");
                manager.Displays.Clear();
                popup.LayoutContent(new(900, 850));
                Capture(popup, id + "-empty");
                const string name = "Wide color & graphics monitor with a very long model name 27U-QHD";
                manager.Displays.Add(new("A", name, null));
                popup.LayoutContent(new(900, 850));
                Check(popup.Controls.Find("night", true).Length == 1 && popup.Controls.Find("brightness", true).Length == 0,
                    "night only without DDC/CI");
                Capture(popup, id + "-no-ddc");
                for (int i = 0; i < 8; i++) manager.Displays.Add(new(i.ToString(), name, new(80)));
                popup.LayoutContent(new(900, 560));
                Application.DoEvents();
                Capture(popup, id + "-scroll");
                Check(popup.VerticalScroll.Visible && !popup.HorizontalScroll.Visible && popup.Height <= 560, "vertical overflow");
                using var settings = GlowDialog.Preferences("2.0.0", true, false, value => value, _ => { }, false);
                settings.Show();
                Capture(settings, id + "-settings");
                using var update = GlowDialog.Notice(Strings.UpdateAvailable("v2.0.0"), Strings.InstallerNotice, true);
                update.Show();
                Capture(update, id + "-update");
                using var menu = new TrayMenu();
                menu.UpdateColors();
                menu.Night.CheckState = CheckState.Indeterminate;
                menu.Startup.Checked = true;
                menu.Show(new Point(5, 5));
                Capture(menu, id + "-menu");
                menu.Close();
            }
        }
        GlowIcon.Refresh();
        foreach (int side in new[] {16, 20, 24, 32, 40})
        {
            using var icon = GlowIcon.Create(side);
            using var image = icon.ToBitmap();
            image.Save($"captures/tray-{side}.png", ImageFormat.Png);
        }
        Console.WriteLine("Passed 28 layout variants, contrast, dialogs, menu, loading, errors, empty and scrolling.");
        Exercise();
        Console.WriteLine("Input and display state tests passed.");
    }

    private static void Exercise()
    {
        CultureInfo.CurrentUICulture = new("en");
        Theme.Use(true);
        var manager = new DisplayManager();
        using var popup = new BrightnessPopup(manager);
        popup.SetScale(1.5f);
        popup.SeedMasterValues();
        popup.LayoutContent(new(1000, 740));
        popup.Show();
        Application.DoEvents();
        BrightnessSlider Slider(int i) => (BrightnessSlider)popup.Controls.Find("brightness", true)[i];
        ActionButton Button(string name, int i = 0) => (ActionButton)popup.Controls.Find(name, true)[i];
        var first = Slider(1);
        Check(first.AccessibilityObject.Role == AccessibleRole.Slider && first.AccessibilityObject.Value == "72%", "slider role and value");
        void Key(Keys k) => Invoke(first, "OnKeyDown", new KeyEventArgs(k));
        Key(Keys.Home); Check(first.Value == 0, "Home");
        Key(Keys.End); Key(Keys.PageDown); Key(Keys.Left); Check(first.Value == 89, "step");
        first.Value = 72;
        Check(Slider(0).Value == 60, "independent master");
        int frame = 0;
        void Record() => Capture(popup, $"frames/{frame++:D3}");
        void Drag(int index, int to, int steps)
        {
            var slider = Slider(index);
            int start = slider.Value;
            for (int i = 0; i <= steps; i++)
            {
                double value = start + (to - start) * (1 - Math.Cos(Math.PI * i / steps)) / 2;
                int x = (int)Math.Round(slider.Height * .375 + value / 100 * (slider.Width - slider.Height * .75));
                var args = new MouseEventArgs(MouseButtons.Left, 1, x, slider.Height / 2, 0);
                Invoke(slider, i == 0 ? "OnMouseDown" : "OnMouseMove", args);
                Record();
                if (i == steps) Invoke(slider, "OnMouseUp", args);
            }
        }
        for (int i = 0; i < 10; i++) Record();
        Drag(1, 23, 18);
        Check(manager.Displays[0].Brightness!.Percent == 23 && Slider(2).Value == 42, "individual drag");
        for (int i = 0; i < 9; i++) Record();
        Button("page").PerformClick();
        Application.DoEvents();
        for (int i = 0; i < 10; i++) Record();
        Button("night", 1).PerformClick();
        Check(NightMode.AllEnabled == true, "individual night");
        for (int i = 0; i < 10; i++) Record();
        Button("page").PerformClick();
        Application.DoEvents();
        Drag(0, 84, 19);
        Check(Slider(1).Value == 84 && Slider(2).Value == 84, "master drag");
        for (int i = 0; i < 14; i++) Record();
        first = Slider(1);
        Button("percent", 1).PerformClick();
        var field = first.Parent!.Controls.OfType<TextBox>().Single();
        field.Text = "37";
        Invoke(field, "OnKeyDown", new KeyEventArgs(Keys.Enter));
        Check(first.Value == 37, "editable percentage");
        Button("percent").PerformClick();
        first.Focus();
        Check(first.Value == 37, "leave unedited master without changing hardware");
        Button("expand").PerformClick();
        Application.DoEvents();
        Check(!AppSettings.PopupExpanded && popup.Controls.Find("brightness", true).Length == 1, "collapsed");
        Capture(popup, "compact");
        manager.Displays[0].Brightness!.Fail();
        Application.DoEvents();
        Check(Button("expand").Text == Strings.NoResponse, "collapsed failure");
        Capture(popup, "compact-failure");
        Slider(0).Value = 65;
        Check(manager.Displays.All(d => d.Brightness?.Percent == 65), "hidden targets");
        Button("expand").PerformClick();
        Application.DoEvents();
        manager.Displays[0].Brightness!.Fail();
        Application.DoEvents();
        Capture(popup, "write-failed");
        popup.Dismiss();
        Check(AppSettings.MasterBrightness == 65 && !popup.Visible, "hide and persist");
    }

    private static void Invoke(Control item, string method, EventArgs args) =>
        item.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(item, [args]);

    private static void Capture(Control view, string path)
    {
        view.Update();
        using var image = new Bitmap(view.Width, view.Height);
        view.DrawToBitmap(image, new(Point.Empty, view.Size));
        image.Save($"captures/{path}.png", ImageFormat.Png);
    }

    private static void Check(bool success, string test)
    {
        if (!success) throw new InvalidOperationException(test);
    }
}
