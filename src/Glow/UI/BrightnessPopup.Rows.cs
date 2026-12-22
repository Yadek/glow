using Glow.Localization;
using Glow.Monitors;
using Glow.NightShift;
using Glow.Settings;

namespace Glow.UI;

internal sealed partial class BrightnessPopup
{
    private sealed record Row(DisplayTarget? Target, BrightnessSlider? Light, ActionButton? Number,
        BrightnessSlider? Heat, ActionButton? Toggle);
    private ActionButton? _nightToggle;
    private readonly List<Row> _rows = new();
    private TextBox? _editor;
    private BrightnessSlider? _editing;
    private int _tab;

    private void ClearContent()
    {
        CloseEditor(false);
        _tips.RemoveAll();
        _rows.Clear();
        _nightToggle = null;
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

    private void SwitchPage()
    {
        _nightPage = !_nightPage;
        BeginInvoke(() => { if (Visible) Rebuild(); });
    }

    private ActionButton Toggle(Control parent, int y, string name) =>
        Add(parent, new ActionButton
        {
            Name = "night", Switch = true, ForeColor = Theme.Text,
            AccessibleName = $"{name}, {Strings.NightLight}"
        }, new(parent.Width - S(60), y, S(48), S(32)));

    private void AddFooter(int y)
    {
        var footer = new Panel
        {
            Bounds = new(0, S(y), _width, S(56)), BackColor = Theme.Background,
            TabIndex = _tab++, TabStop = false
        };
        Controls.Add(footer);
        footer.Controls.Add(new Panel { BackColor = Theme.Border, Bounds = new(0, 0, _width, 1) });
        string destination = _nightPage ? Strings.Title : Strings.NightLight;
        int buttonWidth = Math.Min(S(_nightPage ? 112 : 166), _width - S(_nightPage ? 236 : 168));
        var page = Add(footer, new ActionButton
        {
            Name = "page", Text = destination, ForeColor = Theme.Text, Font = Face(14, true),
            Leading = _nightPage ? Glyph.Back : Glyph.Moon, Symbol = _nightPage ? null : Glyph.Forward
        }, new(S(12), S(12), buttonWidth, S(32)), destination);
        page.Click += (_, _) => SwitchPage();
        if (!_nightPage)
        {
            _nightToggle = Toggle(footer, S(12), Strings.AllMonitors);
            _nightToggle.Left = _width - S(152);
            _nightToggle.Click += (_, _) => { NightMode.ToggleAll(); SyncNight(); };
        }
        else
        {
            var label = Caption(footer, Strings.NightLight, new(_width - S(222), S(12), S(118), S(32)), Theme.Warm, 13);
            label.TextAlign = ContentAlignment.MiddleRight;
        }
        footer.Controls.Add(new Panel { BackColor = Theme.Border, Bounds = new(_width - S(92), S(18), 1, S(20)) });
        ActionButton Tool(Glyph glyph, string title, int right) => Add(footer, new ActionButton
        {
            Symbol = glyph, AccessibleName = title, ForeColor = Theme.Secondary
        }, new(_width - S(right), S(12), S(32), S(32)), title);
        Tool(Glyph.Refresh, Strings.Rescan, 80).Click += (_, _) => Scan();
        Tool(Glyph.Settings, Strings.Settings, 44).Click += (_, _) =>
        {
            Dismiss();
            SettingsRequested?.Invoke();
        };
    }

    private void AddNotice(string message, bool loading)
    {
        var label = Caption(this, message, new(S(16), S(loading ? 28 : 20), _width - S(32), S(60)), Theme.Text, 14);
        label.TextAlign = ContentAlignment.MiddleCenter;
        if (loading) { label.Name = "scanning"; return; }
        var retry = Add(this, new ActionButton
        {
            Primary = true, Text = Strings.Rescan, Font = Face(14, true)
        }, new((_width - S(176)) / 2, S(92), S(176), S(36)));
        retry.Click += (_, _) => Scan();
    }

    private void AddGroup(DisplayTarget? display, int y, string name)
    {
        bool master = display is null;
        bool brightness = display?.SupportsBrightness ?? _displays.Displays.Any(d => d.SupportsBrightness);
        var group = new Panel
        {
            Bounds = new(0, S(y), _width, S(y + 68) - S(y)), BackColor = Theme.Surface,
            TabIndex = _tab++, TabStop = false, AccessibleName = name,
            AccessibleRole = AccessibleRole.Grouping
        };
        Controls.Add(group);

        Control title;
        if (master)
        {
            var expand = Add(group, new ActionButton
            {
                Name = "expand", Leading = Glyph.Pair, Symbol = _expanded ? Glyph.Up : Glyph.Down,
                Text = name, ForeColor = Theme.Text, Font = Face(14, true),
                AccessibleName = $"{name}, {(_expanded ? Strings.Collapse : Strings.EachMonitor)}"
            }, new(S(12), S(4), Math.Min(S(160), _width - S(_nightPage ? 136 : 90)), S(32)), _expanded ? Strings.Collapse : Strings.EachMonitor);
            expand.Click += (_, _) =>
            {
                _expanded = !_expanded;
                AppSettings.PopupExpanded = _expanded;
                BeginInvoke(() => { if (Visible) Rebuild(focusExpander: true); });
            };
            title = expand;
        }
        else
        {
            Add(group, new GlyphIcon(Glyph.Monitor) { ForeColor = Theme.Secondary, TabStop = false },
                new(S(18), S(4), S(18), S(32)));
            title = Caption(group, name, new(S(44), S(4), _width - S(_nightPage ? 174 : 116), S(32)),
                Theme.Text, 14, true);
            title.AccessibleName = name;
        }

        var track = new Rectangle(S(10), S(34), _width - S(20), S(32));
        if (_nightPage)
        {
            var heat = Add(group, new BrightnessSlider
            {
                Name = "warmth", IsWarmth = true, AccessibleName = $"{name}, {Strings.Warmth}"
            }, track);
            var pct = Add(group, new ActionButton
            {
                Name = "temperature", Font = Face(14), ForeColor = Theme.Secondary,
                AccessibleName = $"{name}, {Strings.Warmth}"
            }, new(_width - S(122), S(4), S(56), S(32)));
            pct.Click += (_, _) => EditPercent(heat, pct);
            var toggle = Toggle(group, S(4), name);
            toggle.Click += (_, _) =>
            {
                if (display == null) NightMode.ToggleAll();
                else NightMode.SetEnabled(display.Key, !NightMode.Get(display.Key).Enabled);
                SyncNight();
            };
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
            _rows.Add(new(display, null, pct, heat, toggle));
            return;
        }

        if (!brightness)
        {
            Caption(group, Strings.NoDdcHint, new(S(18), S(32), _width - S(36), S(32)), Theme.Secondary, 13);
            return;
        }
        var light = Add(group, new BrightnessSlider
        {
            Name = "brightness", AccessibleName = $"{name}, {Strings.Title}"
        }, track);
        light.SetValueQuiet(display?.Brightness?.Percent ?? _brightness);
        var number = Add(group, new ActionButton
        {
            Name = "percent", Text = light.Value + "%", Font = Face(15), ForeColor = Theme.Text,
            AccessibleName = $"{name}, {Strings.SetPercent}"
        }, new(_width - S(66), S(4), S(56), S(32)), Strings.SetPercent);
        number.Click += (_, _) => EditPercent(light, number);
        light.ValueChanged += (_, _) => SetBrightness(display, light.Value);
        _rows.Add(new(display, light, number, null, null));

        // A collapsed group has no device controls to report failures on.
        foreach (var target in _displays.Displays)
        {
            if ((master ? _expanded : display != target) || target.Brightness is not { } monitor) continue;
            void ReportFailure()
            {
                if (!IsHandleCreated || IsDisposed) return;
                try
                {
                    BeginInvoke(() =>
                    {
                        if (light.IsDisposed || !Visible) return;
                        if (!master)
                        {
                            light.SetValueQuiet(monitor.Percent);
                            number.Text = light.Value + "%";
                        }
                        title.ForeColor = Theme.Error;
                        string hint = $"{target.Name} — {Strings.WriteFailed}";
                        if (master) title.Text = Strings.NoResponse;
                        else title.Text = $"{Strings.NoResponse} — {name}";
                        title.AccessibleName = hint;
                        _tips.SetToolTip(title, hint);
                        AccessibilityNotifyClients(AccessibleEvents.SystemAlert, -1);
                    });
                }
                catch (InvalidOperationException) { /* closed while the driver was writing */ }
            }
            monitor.WriteFailed += ReportFailure;
            group.Disposed += (_, _) => monitor.WriteFailed -= ReportFailure;
        }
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
        void State(ActionButton toggle, bool? on)
        {
            toggle.SetSwitch(on);
            _tips.SetToolTip(toggle, $"{Strings.NightLight} — {toggle.AccessibleDescription}");
        }
        if (_nightToggle != null) State(_nightToggle, NightMode.AllEnabled);
        foreach (var row in _rows)
        {
            if (row.Heat == null) continue;
            var display = row.Target;
            bool? on = display == null ? NightMode.AllEnabled : NightMode.Get(display.Key).Enabled;
            int value = display == null ? _warmth : NightMode.Get(display.Key).Intensity;
            row.Heat.Muted = on == false;
            row.Heat.SetValueQuiet(value);
            row.Number!.Text = value + "%";
            row.Number.ForeColor = on == true ? Theme.Warm : Theme.Secondary;
            State(row.Toggle!, on);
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
            CloseEditor(true, reapply: true);
            slider.Focus();
        };
        _editor.Leave += (_, _) => CloseEditor(true);
        _editor.Focus();
        _editor.SelectAll();
    }

    private void CloseEditor(bool commit, bool reapply = false)
    {
        if (_editor == null) return;
        var field = _editor;
        var slider = _editing!;
        _editor = null;
        _editing = null;
        if (commit && int.TryParse(field.Text, out int value))
        {
            value = Math.Clamp(value, 0, 100);
            if (reapply && value == slider.Value && _rows.Any(r => r.Target == null && r.Light == slider))
                SetBrightness(null, value);
            else slider.Value = value;
        }
        field.Dispose();
        if (!commit && Visible && !slider.IsDisposed) slider.Focus();
    }
}
