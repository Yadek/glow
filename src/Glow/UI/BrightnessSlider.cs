using System.Drawing.Drawing2D;

namespace Glow.UI;

internal sealed class BrightnessSlider : Control
{
    private int _pointer;
    private int _value;
    private bool _hot;
    private bool _drag;
    private int _wheel;

    public event EventHandler? ValueChanged;
    public bool IsWarmth { get; init; }
    public bool Muted { get; set; }
    public int Value
    {
        get => _value;
        set
        {
            if (_value == Math.Clamp(value, 0, 100)) return;
            SetValueQuiet(value);
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public BrightnessSlider()
    {
        DoubleBuffered = ResizeRedraw = TabStop = true;
        SetStyle(ControlStyles.Selectable, true);
        AccessibleRole = AccessibleRole.Slider;
        Cursor = Cursors.Hand;
    }

    public void SetValueQuiet(int value)
    {
        _value = Math.Clamp(value, 0, 100);
        Invalidate();
        if (IsHandleCreated)
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new SliderInfo(this);

    private sealed class SliderInfo(BrightnessSlider owner) : ControlAccessibleObject(owner)
    {
        public override string? Value
        {
            get => owner.Value + "%";
            set
            {
                if (owner.Enabled && int.TryParse(value?.TrimEnd('%'), out int v))
                    owner.Value = v;
            }
        }
        public override AccessibleStates State => base.State | AccessibleStates.Focusable;
    }

    private float End => Height * .375f;
    private float Run => Math.Max(1f, Width - End * 2);
    private int At(int x) => (int)Math.Round((x - End) * 100 / Run);

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float unit = Height / 32f, x = End + Run * _value / 100, y = Height / 2f;
        float h = (_hot || _drag ? 7 : 6) * unit;
        Color active = !Enabled || Muted ? Theme.Edge : IsWarmth ? Theme.Warm : Theme.Bright;
        float thumb = (_drag ? 6 : _hot ? 5 : 4) * unit;
        float gap = thumb / 2 + unit * 3;
        float left = End - 3 * unit;
        float right = Width - left;
        if (Theme.Contrast)
        {
            Ink.Round(g, active, new(left, y - h / 2, x - gap - left, h), h / 2);
            Ink.Round(g, Theme.Track, new(x + gap, y - h / 2, right - x - gap, h), h / 2);
        }
        else
        {
            using var lit = new LinearGradientBrush(new PointF(left, 0), new PointF(Math.Max(x, left + 1), 0),
                Muted ? Theme.Edge : Theme.IsDark ? Color.FromArgb(141, 146, 155) : Color.FromArgb(119, 124, 132), active);
            using var unlit = new SolidBrush(Theme.Track);
            using var pen = new Pen(lit, Math.Max(1f, 1.65f * unit)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var off = new Pen(unlit, pen.Width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (int i = 0; i <= 60; i++)
            {
                float px = End + Run * i / 60;
                if (Math.Abs(px - x) < gap) continue;
                // Give precision feedback locally without a background animation loop.
                float r = 2 + i * .095f;
                if ((_hot || _drag) && Theme.Animate)
                {
                    float proximity = Math.Max(0, 1 - Math.Abs(_pointer - px) / (unit * 32));
                    r += 3 * proximity * proximity;
                }
                g.DrawLine(px < x ? pen : off, px, y - unit * r, px, y + unit * r);
            }
        }
        float mark = (_drag ? 23 : _hot ? 22 : 20) * unit;
        Ink.Round(g, !Enabled ? Theme.Secondary : Theme.Text,
            new(x - thumb / 2, y - mark / 2, thumb, mark), thumb / 2);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -1, -1), Theme.Focus, BackColor);
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int? next = e.KeyCode switch
        {
            Keys.Up or Keys.Right => Value + 1,
            Keys.Down or Keys.Left => Value - 1,
            Keys.PageUp => Value + 10,
            Keys.PageDown => Value - 10,
            Keys.Home => 0,
            Keys.End => 100,
            _ => null
        };
        if (next is null) return;
        e.SuppressKeyPress = true;
        Value = next.Value;
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; _wheel = 0; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture) { _drag = false; Invalidate(); }
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Focus();
        Capture = _drag = true;
        Value = At(e.X);
        Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _pointer = e.X;
        if (_drag) Value = At(e.X);
        if (Theme.Animate) Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left) Capture = _drag = false;
        Invalidate();
    }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Leave scrolling a long list alone unless the pointer is over this track.
        if (!ClientRectangle.Contains(e.Location)) { base.OnMouseWheel(e); return; }
        _wheel += e.Delta;
        Value += (_wheel / SystemInformation.MouseWheelScrollDelta) * 5;
        _wheel %= SystemInformation.MouseWheelScrollDelta;
        if (e is HandledMouseEventArgs handled) handled.Handled = true;
    }
}
