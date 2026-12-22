using Glow.Localization;

namespace Glow.UI;

// Use the Windows title bar for Alt+F4, moving, system menu and screen-reader support.
internal sealed class GlowDialog : Form
{
    private readonly List<Font> _faces = new();
    private const int W = 364;
    private ActionButton? _updates;

    internal void UpdateState(bool checking, string status)
    {
        if (_updates == null) return;
        _updates.Text = status;
        _updates.Enabled = !checking;
    }

    private GlowDialog(string title)
    {
        SuspendLayout();
        Text = title;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        KeyPreview = true;
        TopMost = true;
    }

    private Font Face(int size, bool strong = false)
    {
        var font = new Font(strong ? Theme.Strong : Theme.Face, size, GraphicsUnit.Pixel);
        _faces.Add(font);
        return font;
    }

    private void Line(string text, int y, int height, int size, bool strong = false, int width = W - 40)
    {
        Controls.Add(new Label
        {
            Text = text, UseMnemonic = false, Font = Face(size, strong), Bounds = new(20, y, width, height),
            TextAlign = ContentAlignment.MiddleLeft, ForeColor = strong ? Theme.Text : Theme.Secondary
        });
    }

    private ActionButton Button(string text, int y, DialogResult result, bool primary, int x = W - 136, int w = 116)
    {
        var button = new ActionButton
        {
            Text = text, DialogResult = result, Primary = primary, Font = Face(14, true),
            ForeColor = Theme.Text, BackColor = Theme.Surface, Bounds = new(x, y, w, 36)
        };
        Controls.Add(button);
        return button;
    }

    internal static GlowDialog Notice(string title, string body, bool confirm = false)
    {
        var form = new GlowDialog("Glow");
        int y = body.Length == 0 ? 72 : 148;
        form.ClientSize = new(W, y + 56);
        form.Line(title, 12, 52, 17, true);
        if (body.Length > 0) form.Line(body, 60, 76, 14);
        if (confirm)
        {
            form.CancelButton = form.Button(Strings.Later, y, DialogResult.Cancel, false, W - 260);
            form.Button(Strings.Install, y, DialogResult.Yes, true);
            form.AcceptButton = form.CancelButton;
        }
        else
            form.AcceptButton = form.CancelButton = form.Button(Strings.Close, y, DialogResult.OK, true);
        form.ResumeLayout(true);
        return form;
    }

    internal static GlowDialog Preferences(string version, bool startup, bool animate,
        Func<bool, bool> changeStartup, Action<bool> changeAnimation, bool checking)
    {
        var form = new GlowDialog("Glow — " + Strings.Settings);
        form.Line($"Glow  {version}", 12, 36, 18, true);
        void Option(string text, int y, bool value, Func<bool, bool> apply, bool enabled = true)
        {
            form.Line(text, y, 32, 14, width: W - 96);
            var button = new ActionButton
            {
                Switch = true, AccessibleName = text, Enabled = enabled, BackColor = Theme.Surface,
                ForeColor = Theme.Text, Bounds = new(W - 62, y, 48, 32)
            };
            button.SetSwitch(value);
            button.Click += (_, _) => button.SetSwitch(apply(button.Selected != true));
            form.Controls.Add(button);
        }
        Option(Strings.RunAtStartup, 60, startup, changeStartup);
        bool motion = Theme.MotionAllowed;
        Option(Strings.AnimateIcon, 100, animate, on => { changeAnimation(on); return on; }, motion);
        if (!motion) form.Line(Strings.MotionOff, 134, 24, 13);
        int y = motion ? 156 : 176;
        form.ClientSize = new(W, y + 56);
        form._updates = form.Button(Strings.CheckUpdates, y, DialogResult.Retry, false, 10, 206);
        form.UpdateState(checking, checking ? Strings.Checking : Strings.CheckUpdates);
        form.CancelButton = form.Button(Strings.Close, y, DialogResult.Cancel, true);
        form.ResumeLayout(true);
        return form;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyChrome(Handle);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) foreach (var face in _faces) face.Dispose();
    }
}
