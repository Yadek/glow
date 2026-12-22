using System.Diagnostics;
using Glow.Localization;
using Glow.Monitors;
using Glow.Native;
using Glow.NightShift;
using Glow.Settings;

namespace Glow.UI;

internal sealed partial class BrightnessPopup : Form
{
    private readonly DisplayManager _displays;
    private readonly ToolTip _tips = new() { InitialDelay = 450, ReshowDelay = 100 };
    private readonly Dictionary<(float, bool), Font> _fonts = new();
    private readonly System.Windows.Forms.Timer _fade = new() { Interval = 15 };
    private long _started;
    private long _lastHide = -1000;
    private int _generation;
    private bool _nightPage;
    private bool _expanded = AppSettings.PopupExpanded;
    private float _scale = 1;
    private int _width;
    private Screen? _screen;
    private int _brightness = AppSettings.MasterBrightness;
    private int _warmth = AppSettings.MasterNightIntensity;
    private bool _dirty;
    internal event Action? SettingsRequested;

    internal BrightnessPopup(DisplayManager displays)
    {
        _displays = displays;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = DoubleBuffered = KeyPreview = true;
        Text = Strings.TrayTooltip;
        _fade.Tick += (_, _) =>
        {
            double progress = Math.Min(1, Stopwatch.GetElapsedTime(_started).TotalMilliseconds / 120);
            Opacity = 1 - .5 * Math.Pow(1 - progress, 3);
            if (progress >= 1) _fade.Stop();
        };
    }

    internal void ToggleFromTray()
    {
        if (Visible) { Dismiss(); return; }
        if (Environment.TickCount64 - _lastHide < 250) return;
        Theme.Refresh();
        var cursor = Cursor.Position;
        _nightPage = false;
        _screen = Screen.FromPoint(cursor);
        SetScale(ScaleForPoint(cursor));
        Location = _screen.WorkingArea.Location;
        if (IsHandleCreated) Theme.ApplyChrome(Handle);
        bool read = _displays.IsStale;
        if (!read) SeedMasterValues();
        Rebuild(read ? Strings.Scanning : null);
        bool animate = Theme.MotionAllowed;
        Opacity = animate ? .5 : 1;
        Show();
        Activate();
        if (animate)
        {
            _started = Stopwatch.GetTimestamp();
            _fade.Start();
        }
        if (read) Scan(false);
    }

    internal async void Scan(bool force = true)
    {
        if (!Visible) return;
        int generation = ++_generation;
        _screen = Screen.FromControl(this);
        SetScale(ScaleForPoint(new Point(_screen.Bounds.Left, _screen.Bounds.Top)));
        if (force || _rows.Count > 0 || !Controls.ContainsKey("scanning")) Rebuild(Strings.Scanning);
        try
        {
            await _displays.RefreshAsync(force);
            if (generation != _generation || IsDisposed || !Visible) return;
            NightMode.Reapply();
            SeedMasterValues();
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            if (!IsDisposed && Visible && generation == _generation) Rebuild(Strings.ScanError);
            return;
        }
        Rebuild();
    }

    internal void Dismiss()
    {
        if (!Visible) return;
        _lastHide = Environment.TickCount64;
        _generation++;
        _fade.Stop();
        Persist();
        Hide();
        Opacity = 1;
        ClearContent();
    }

    internal void SeedMasterValues()
    {
        _brightness = Seed(_brightness, _displays.Displays.Where(d => d.SupportsBrightness)
            .Select(d => d.Brightness!.Percent));
        _warmth = Seed(_warmth, _displays.Displays.Select(d => NightMode.Get(d.Key).Intensity));
    }

    internal static int Seed(int current, IEnumerable<int> values)
    {
        var items = values.ToArray();
        if (items.Length == 0) return current;
        if (items.All(v => v == items[0])) return items[0];
        return current == AppSettings.UnsetMaster ? (int)Math.Round(items.Average()) : current;
    }

    private void Persist()
    {
        if (!_dirty) return;
        _dirty = false;
        if (_brightness >= 0) AppSettings.MasterBrightness = _brightness;
        if (_warmth >= 0) AppSettings.MasterNightIntensity = _warmth;
    }

    private int S(int n) => (int)Math.Round(n * _scale);
    internal void SetScale(float scale)
    {
        if (_scale == scale) return;
        ClearContent();
        foreach (var font in _fonts.Values) font.Dispose();
        _fonts.Clear();
        _scale = scale;
    }

    private Font Face(float size, bool strong = false)
    {
        if (!_fonts.TryGetValue((size, strong), out var font))
            _fonts[(size, strong)] = font = new Font(strong ? Theme.Strong : Theme.Face, size * _scale, GraphicsUnit.Pixel);
        return font;
    }

    private static float ScaleForPoint(Point point)
    {
        var pt = new NativeMethods.POINT { X = point.X, Y = point.Y };
        var monitor = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
        return monitor != IntPtr.Zero && NativeMethods.GetDpiForMonitor(monitor,
            NativeMethods.MDT_EFFECTIVE_DPI, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96f : 1;
    }

    private void Rebuild(string? message = null, bool focusExpander = false)
    {
        Screen screen = _screen ?? Screen.FromControl(this);
        Rectangle work = screen.WorkingArea;
        int margin = S(12);
        LayoutContent(new(work.Width - 2 * margin, work.Height - 2 * margin), message, focusExpander);
        Location = new(work.Left > screen.Bounds.Left ? work.Left + margin : work.Right - Width - margin,
            work.Top > screen.Bounds.Top ? work.Top + margin : work.Bottom - Height - margin);
    }

    // Work area and scale are explicit to exercise constrained desktops in the Windows smoke test.
    internal void LayoutContent(Size limit, string? message = null, bool focusExpander = false)
    {
        SuspendLayout();
        ClearContent();
        AutoScroll = false;
        AutoScrollMinSize = Size.Empty;
        BackColor = Theme.Surface;
        var displays = _displays.Displays;
        bool loading = message == Strings.Scanning;
        if (message is null && displays.Count == 0) message = Strings.NoMonitors;
        bool master = displays.Count > 1;
        int groups = master ? 1 + (_expanded ? displays.Count : 0) : 1;
        int total = message != null ? (loading ? 116 : 156) : 64 + 68 * groups;
        int height = S(total);
        bool scroll = height > limit.Height;
        ClientSize = new(Math.Min(S(352), limit.Width), Math.Min(height, limit.Height));
        _width = ClientSize.Width - (scroll ? Math.Max(S(18), SystemInformation.VerticalScrollBarWidth) : 0);

        if (message is not null) AddNotice(message, loading);
        else
        {
            int y = 4;
            if (master)
            {
                AddGroup(null, y, Strings.AllMonitors);
                y += 68;
            }
            if (!master || _expanded)
            {
                int i = 0;
                foreach (var display in displays)
                {
                    i++;
                    string name = displays.Count(d => d.Name == display.Name) > 1
                        ? $"{i}. {display.Name}" : display.Name;
                    AddGroup(display, y, name);
                    y += 68;
                }
            }
            AddFooter(y + 4);
            SyncNight();
        }
        AutoScroll = scroll;
        if (scroll) AutoScrollMinSize = new(0, height);
        ResumeLayout(true);
        var first = Controls.Find(focusExpander ? "expand" : _nightPage ? "warmth" : "brightness", true).FirstOrDefault()
                    ?? Controls.Find("night", true).FirstOrDefault();
        ActiveControl = first;
        if (first != null && Visible) first.Focus();
    }

    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Dismiss(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.ApplyChrome(Handle); }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            if (_editor is not null) CloseEditor(false);
            else if (_nightPage) SwitchPage();
            else Dismiss();
            return true;
        }
        if (keyData == Keys.F5 && Visible) { Scan(); return true; }
        if (keyData == (Keys.Alt | Keys.F4)) { Dismiss(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Persist();
            ClearContent();
            _tips.Dispose();
            _fade.Dispose();
            foreach (var font in _fonts.Values) font.Dispose();
        }
        base.Dispose(disposing);
    }
}
