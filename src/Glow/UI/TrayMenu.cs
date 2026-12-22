using Glow.Localization;

namespace Glow.UI;

internal sealed class TrayMenu : ContextMenuStrip
{
    internal ToolStripMenuItem Night { get; } = new(Strings.ToggleNightAll);
    internal ToolStripMenuItem Startup { get; } = new(Strings.RunAtStartup);
    internal ToolStripMenuItem Animation { get; } = new(Strings.AnimateIcon);
    internal ToolStripMenuItem Settings { get; } = new(Strings.Settings);
    internal ToolStripMenuItem Updates { get; } = new(Strings.CheckUpdates);
    internal ToolStripMenuItem Quit { get; } = new(Strings.Exit);
    private readonly Font _face = new(Theme.Face, 10f);

    internal TrayMenu()
    {
        Font = _face;
        ShowImageMargin = false;
        ShowCheckMargin = true;
        Items.AddRange(new ToolStripItem[] { Night, new ToolStripSeparator(), Startup, Animation,
            Settings, Updates, new ToolStripSeparator(), Quit });
        foreach (ToolStripItem item in Items)
            if (item is ToolStripMenuItem) item.Padding = new Padding(4, 6, 8, 6);
        Renderer = new MenuRenderer();
    }

    internal void UpdateColors()
    {
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        foreach (ToolStripItem item in Items) item.ForeColor = Theme.Text;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _face.Dispose();
    }

    private sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) => e.Graphics.Clear(Theme.Surface);
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            var color = Theme.Contrast && e.Item.Selected ? SystemColors.HighlightText : Theme.Bright;
            if (e.Item is ToolStripMenuItem { CheckState: CheckState.Indeterminate })
            {
                using var pen = new Pen(color, 2);
                e.Graphics.DrawLine(pen, r.Left, r.Top + r.Height / 2, r.Right, r.Top + r.Height / 2);
            }
            else Ink.Icon(e.Graphics, Glyph.Check, color, r.X, r.Y, r.Height);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Ink.Round(e.Graphics, e.Item.Pressed ? Theme.Pressed : Theme.Hover,
                new(4, 1, e.Item.Width - 8, e.Item.Height - 2), 5);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Theme.Secondary
                : Theme.Contrast && e.Item.Selected ? SystemColors.HighlightText : Theme.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new Pen(Theme.Border);
            e.Graphics.DrawLine(pen, 10, e.Item.Height / 2, e.Item.Width - 10, e.Item.Height / 2);
        }
    }
}
