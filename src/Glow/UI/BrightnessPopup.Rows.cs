using Glow.Localization;
using Glow.Monitors;
using Glow.NightShift;
using Glow.Settings;

namespace Glow.UI;

internal sealed partial class BrightnessPopup
{
    private sealed record Row(DisplayTarget? Target, BrightnessSlider? Light, ActionButton? Number,
        BrightnessSlider Heat, ActionButton Toggle, Label Caption);
    private readonly List<Row> _rows = new();
    private TextBox? _editor;
    private BrightnessSlider? _editing;
    private int _tab;

    private void ClearContent()
    {
        CloseEditor(false);
        _tips.RemoveAll();
        _rows.Clear();
        _tab = 0;
        AutoScrollPosition = Point.Empty;
        while (Controls.Count > 0) Controls[0].Dispose();
    }

    private T Add<T>(Control parent, T item, Rectangle bounds, string? hint = null) where T : Control
    {
        item.Bounds = bounds;
        item.BackColor = parent.BackColor;
        item.TabIndex = _tab++;
        parent.Controls.Add(item);
        if (hint != null) _tips.SetToolTip(item, hint);
        return item;
    }

    private Label Caption(Control parent, string text, Rectangle bounds, Color color, int size, bool strong = false) =>
        Add(parent, new Label
        {
            Text = text, UseMnemonic = false, AutoSize = false, AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft, Font = Face(size, strong), ForeColor = color
        }, bounds);

    private void AddHeader(bool loading)
    {
        Add(this, new GlyphIcon(Glyph.Mark) { ForeColor = Theme.Sun, TabStop = false },
            new(S(16), S(10), S(28), S(32)));
        Caption(this, "Glow", new(S(50), S(8), _width - S(146), S(36)), Theme.Text, 18, true);
        ActionButton Tool(Glyph glyph, string title, int right) => Add(this, new ActionButton
        {
            Symbol = glyph, AccessibleName = title, ForeColor = Theme.Secondary
        }, new(_width - S(right), S(10), S(32), S(32)), title);
        var scan = Tool(Glyph.Refresh, Strings.Rescan, 80);
        scan.Enabled = !loading;
        scan.Click += (_, _) => Scan();
        Tool(Glyph.Settings, Strings.Settings, 44).Click += (_, _) =>
        {
            Dismiss();
            SettingsRequested?.Invoke();
        };
    }

    private void AddNotice(string message, bool loading)
    {
        var label = Caption(this, message, new(S(12), S(56), _width - S(24), S(48)), Theme.Text, 14);
        label.TextAlign = ContentAlignment.MiddleCenter;
        if (loading) return;
        var retry = Add(this, new ActionButton
        {
            Primary = true, Text = Strings.Rescan, Font = Face(14, true)
        }, new((_width - S(176)) / 2, S(116), S(176), S(36)));
        retry.Click += (_, _) => Scan();
    }

    private void AddGroup(DisplayTarget? display, int y, string name)
    {
        bool master = display is null;
        bool brightness = display?.SupportsBrightness ?? _displays.Displays.Any(d => d.SupportsBrightness);
        var group = new Panel
        {
            Bounds = new(0, S(y), _width, S(y + 104) - S(y)),
            BackColor = master ? Theme.Background : Theme.Surface,
            TabIndex = _tab++, TabStop = false, AccessibleName = name,
            AccessibleRole = AccessibleRole.Grouping
        };
        Controls.Add(group);
        if (!master)
        {
            int inset = y == 52 || y == 156 ? 0 : S(16);
            group.Controls.Add(new Panel { BackColor = Theme.Border, Bounds = new(inset, 0, _width - inset * 2, 1) });
        }

        var title = Caption(group, name, new(S(16), S(6), _width - S(master ? 172 : 32), S(28)),
            Theme.Text, 14, true);
        title.AccessibleName = name;
        if (master)
        {
            var expand = Add(group, new ActionButton
            {
                Name = "expand", Symbol = _expanded ? Glyph.Up : Glyph.Down,
                Text = _expanded ? Strings.Collapse : Strings.EachMonitor, ForeColor = Theme.Secondary,
                Font = Face(13), AccessibleDescription = Strings.EachMonitor
            }, new(_width - S(139), S(4), S(132), S(32)));
            expand.Click += (_, _) =>
            {
                _expanded = !_expanded;
                AppSettings.PopupExpanded = _expanded;
                BeginInvoke(() => { if (Visible) Rebuild(focusExpander: true); });
            };
        }

        BrightnessSlider? light = null;
        ActionButton? number = null;
        void Symbol(Glyph kind, Color color, int top) =>
            Add(group, new GlyphIcon(kind) { ForeColor = color, TabStop = false },
                new(S(16), S(top), S(20), S(32)));
        Symbol(Glyph.Sun, brightness ? Theme.Sun : Theme.Secondary, 34);
        if (brightness)
        {
            light = Add(group, new BrightnessSlider { Name = "brightness", AccessibleName = $"{name}, {Strings.Title}" },
                new(S(38), S(34), _width - S(108), S(32)));
            light.SetValueQuiet(display?.Brightness?.Percent ?? _brightness);
            number = Add(group, new ActionButton
            {
                Name = "percent", Text = light.Value + "%", Font = Face(15, true), ForeColor = Theme.Text,
                AccessibleName = $"{name}, {Strings.SetPercent}"
            }, new(_width - S(68), S(34), S(60), S(32)), Strings.SetPercent);
            number.Click += (_, _) => EditPercent(light, number);
            light.ValueChanged += (_, _) => SetBrightness(display, light.Value);
            if (display?.Brightness is { } monitor)
            {
                void ReportFailure()
                {
                    if (!IsHandleCreated || IsDisposed) return;
                    try
                    {
                        BeginInvoke(() =>
                        {
                            if (light.IsDisposed || !Visible) return;
                            light.SetValueQuiet(monitor.Percent);
                            number.Text = light.Value + "%";
                            title.ForeColor = Theme.Error;
                            title.Text = $"{name} — {Strings.WriteFailed}";
                            title.AccessibleName = title.Text;
                            _tips.SetToolTip(title, title.Text);
                            AccessibilityNotifyClients(AccessibleEvents.SystemAlert, -1);
                        });
                    }
                    catch (InvalidOperationException) { /* closed while the driver was writing */ }
                }
                monitor.WriteFailed += ReportFailure;
                group.Disposed += (_, _) => monitor.WriteFailed -= ReportFailure;
            }
        }
        else Caption(group, Strings.NoDdcHint, new(S(44), S(34), _width - S(52), S(32)), Theme.Secondary, 13);

        Symbol(Glyph.Moon, Theme.Secondary, 66);
        int start = Math.Min(S(148), _width / 2);
        var caption = Caption(group, Strings.NightLight, new(S(44), S(66), start - S(44), S(32)), Theme.Secondary, 13);
        var heat = Add(group, new BrightnessSlider
        {
            Name = "warmth", IsWarmth = true, AccessibleName = $"{name}, {Strings.Warmth}"
        }, new(start, S(66), Math.Max(S(36), _width - start - S(70)), S(32)));
        heat.ValueChanged += (_, _) =>
        {
            if (display == null)
            {
                _dirty = true;
                _warmth = heat.Value;
                NightMode.SetAllIntensity(_warmth);
                if (NightMode.AllEnabled != true) NightMode.SetAllEnabled(true);
            }
            else
            {
                NightMode.SetIntensity(display.Key, heat.Value);
                if (!NightMode.Get(display.Key).Enabled) NightMode.SetEnabled(display.Key, true);
            }
            SyncNight();
        };
        var toggle = Add(group, new ActionButton
        {
            Name = "night", Switch = true, ForeColor = Theme.Text, AccessibleName = $"{name}, {Strings.NightLight}"
        }, new(_width - S(62), S(66), S(48), S(32)));
        toggle.Click += (_, _) =>
        {
            if (display == null) NightMode.ToggleAll();
            else NightMode.SetEnabled(display.Key, !NightMode.Get(display.Key).Enabled);
            SyncNight();
        };
        _rows.Add(new(display, light, number, heat, toggle, caption));
    }

    private void SetBrightness(DisplayTarget? target, int value)
    {
        if (target == null) { _dirty = true; _brightness = value; }
        foreach (var display in _displays.Displays)
            if (target == null || target == display) display.Brightness?.RequestPercent(value);
        foreach (var row in _rows)
        {
            if (row.Light == null || (target != null && target != row.Target)) continue;
            row.Light.SetValueQuiet(value);
            row.Number!.Text = value + "%";
        }
    }

    private void SyncNight()
    {
        foreach (var row in _rows)
        {
            var display = row.Target;
            bool? on = display == null ? NightMode.AllEnabled : NightMode.Get(display.Key).Enabled;
            int value = display == null ? _warmth : NightMode.Get(display.Key).Intensity;
            row.Heat.Muted = on == false;
            row.Heat.SetValueQuiet(value);
            row.Toggle.SetSwitch(on);
            row.Caption.ForeColor = on == true ? Theme.Warm : Theme.Secondary;
            string state = row.Toggle.AccessibleDescription!;
            if (on is null) row.Caption.Text = Strings.Mixed;
            else row.Caption.Text = Strings.NightLight;
            string hint = $"{Strings.NightLight} — {state}";
            _tips.SetToolTip(row.Toggle, hint);
            _tips.SetToolTip(row.Caption, hint);
            _tips.SetToolTip(row.Heat, $"{Strings.Warmth} {value}%");
        }
    }

    private void EditPercent(BrightnessSlider slider, ActionButton button)
    {
        CloseEditor(false);
        _editing = slider;
        _editor = new TextBox
        {
            Text = slider.Value.ToString(), AccessibleName = button.AccessibleName,
            Font = button.Font, BackColor = Theme.Surface, ForeColor = Theme.Text,
            MaxLength = 3, TextAlign = HorizontalAlignment.Center,
            BorderStyle = BorderStyle.FixedSingle, Width = button.Width
        };
        _editor.Location = new(button.Left, button.Top + (button.Height - _editor.Height) / 2);
        button.Parent!.Controls.Add(_editor);
        _editor.BringToFront();
        _editor.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            CloseEditor(true);
            slider.Focus();
        };
        _editor.Leave += (_, _) => CloseEditor(true);
        _editor.Focus();
        _editor.SelectAll();
    }

    private void CloseEditor(bool commit)
    {
        if (_editor == null) return;
        var field = _editor;
        var slider = _editing!;
        _editor = null;
        _editing = null;
        if (commit && int.TryParse(field.Text, out int value))
        {
            value = Math.Clamp(value, 0, 100);
            if (value == slider.Value && _rows.Any(r => r.Target == null && r.Light == slider))
                SetBrightness(null, value);
            else slider.Value = value;
        }
        field.Dispose();
        if (!commit && Visible && !slider.IsDisposed) slider.Focus();
    }
}
