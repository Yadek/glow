using System.Drawing.Drawing2D;

namespace Glow.UI;

// Keep Button's native keyboard, default-action and accessibility behavior.
internal sealed class ActionButton : Button
{
    public Glyph? Symbol { get; init; }
    public Glyph? Leading { get; init; }
    public bool Primary { get; init; }
    public bool Switch { get; init; }
    public bool? Selected { get; private set; }
    private bool _hot;
    private bool _pressed;

    public ActionButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        UseMnemonic = false;
        DoubleBuffered = true;
    }

    public void SetSwitch(bool? state)
    {
        Selected = state;
        AccessibleRole = AccessibleRole.CheckButton;
        AccessibleDescription = state switch
        {
            true => Localization.Strings.On, false => Localization.Strings.Off, null => Localization.Strings.Mixed
        };
        if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
        Invalidate();
    }

    protected override AccessibleObject CreateAccessibilityInstance() =>
        Switch ? new SwitchInfo(this) : base.CreateAccessibilityInstance();

    private sealed class SwitchInfo(ActionButton owner) : ButtonBaseAccessibleObject(owner)
    {
        public override AccessibleStates State => base.State | (owner.Selected switch
        {
            true => AccessibleStates.Checked, null => AccessibleStates.Mixed, _ => AccessibleStates.None
        });
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _pressed = e.Button == MouseButtons.Left; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) _pressed = false; Invalidate(); }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); _pressed = e.KeyCode == Keys.Space; Invalidate(); }
    protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); _pressed = false; Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); _pressed = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = Height / 32f;
        bool active = Enabled && (_hot || _pressed);
        Color fg = !Enabled ? Theme.Secondary : active && Theme.Contrast ? SystemColors.HighlightText
            : Primary ? Theme.OnAccent : ForeColor;
        Color bg = Primary ? _pressed ? Theme.Secondary : Theme.Bright
            : active ? _pressed ? Theme.Pressed : Theme.Hover : BackColor;
        if (bg != BackColor)
            Ink.Round(g, bg, ClientRectangle, s * 6);
        if (Primary && _hot && !_pressed)
            Ink.Round(g, Color.FromArgb(24, fg), ClientRectangle, s * 6);

        if (Switch)
        {
            float x = Width / 2f - 18 * s;
            Color rail = Selected == true && Enabled ? Theme.Bright : Theme.Edge;
            Ink.Round(g, rail, new(x, 6 * s, 36 * s, 20 * s), 10 * s);
            if (Selected != true)
                Ink.Round(g, BackColor, new(x + 1.5f * s, 7.5f * s, 33 * s, 17 * s), 9 * s);
            float knob = (_pressed ? 14 : _hot ? 13 : 12) * s;
            float cx = x + (Selected == true ? 26 : 10) * s;
            if (Selected is null)
                Ink.Round(g, fg, new(x + 12 * s, 14.5f * s, 12 * s, 3 * s), 1.5f * s);
            else
                Ink.Round(g, Selected == true ? Theme.OnAccent : Theme.Secondary,
                    new(cx - knob / 2, (Height - knob) / 2, knob, knob), knob / 2);
        }
        else
        {
            Rectangle text = ClientRectangle;
            if (Leading is Glyph leading)
            {
                Ink.Icon(g, leading, fg, 6 * s, 7 * s, 18 * s);
                text.X = (int)(34 * s);
                text.Width -= text.X;
            }
            if (Symbol is Glyph glyph)
            {
                bool single = string.IsNullOrEmpty(Text);
                float size = (single ? 18 : 15) * s;
                float iconX = single ? (Width - size) / 2 : Width - size - 6 * s;
                if (!single && Leading != null)
                    iconX = Math.Min(iconX, text.X + TextRenderer.MeasureText(g, Text, Font, Size.Empty,
                        TextFormatFlags.NoPadding).Width + 8 * s);
                Ink.Icon(g, glyph, fg, iconX, (Height - size) / 2, size);
                if (!single) text.Width -= (int)(size + 4 * s);
            }
            TextRenderer.DrawText(g, Text, Font, text, fg, TextFormatFlags.VerticalCenter |
                (Leading.HasValue ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -2, -2), Primary ? fg : Theme.Focus, bg);
    }
}
