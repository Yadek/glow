using System.Drawing.Drawing2D;

namespace Glow.UI;

internal enum Glyph { Monitor, Pair, Sun, Moon, Refresh, Settings, Up, Down, Check, Forward, Back }

internal static class Ink
{
    internal static void Round(Graphics g, Color color, RectangleF r, float radius)
    {
        float d = Math.Min(2 * radius, Math.Min(r.Width, r.Height));
        if (d <= 0) return;
        using var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    internal static void Icon(Graphics g, Glyph glyph, Color color, float x, float y, float side)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(x, y);
        g.ScaleTransform(side / 24f, side / 24f);
        using var pen = new Pen(color, 1.85f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

        void Rays(int n, float r, float length)
        {
            for (int i = 0; i < n; i++)
            {
                double angle = i * Math.PI / 4;
                float dx = (float)Math.Cos(angle), dy = -(float)Math.Sin(angle);
                const float cy = 12;
                g.DrawLine(pen, 12 + dx * r, cy + dy * r, 12 + dx * (r + length), cy + dy * (r + length));
            }
        }

        switch (glyph)
        {
            case Glyph.Pair:
            case Glyph.Monitor:
                bool pair = glyph == Glyph.Pair;
                float top = pair ? 3 : 4;
                float left = pair ? 6 : 2;
                float bottom = pair ? 15 : 17;
                using (var shape = new GraphicsPath())
                {
                    shape.AddArc(left, top, 4, 4, 180, 90);
                    shape.AddArc(18, top, 4, 4, 270, 90);
                    shape.AddArc(18, bottom - 4, 4, 4, 0, 90);
                    shape.AddArc(left, bottom - 4, 4, 4, 90, 90);
                    shape.CloseFigure();
                    g.DrawPath(pen, shape);
                }
                if (pair)
                {
                    g.DrawLine(pen, 2, 8, 2, 17);
                    g.DrawArc(pen, 2, 15, 4, 4, 90, 90);
                    g.DrawLine(pen, 4, 19, 17, 19);
                }
                else
                {
                    g.DrawLine(pen, 12, 17, 12, 21);
                    g.DrawLine(pen, 8, 21, 16, 21);
                }
                break;
            case Glyph.Sun:
                g.DrawEllipse(pen, 7.25f, 7.25f, 9.5f, 9.5f);
                Rays(8, 8f, 2.3f);
                break;
            case Glyph.Moon:
                using (var path = new GraphicsPath())
                {
                    path.AddBezier(10.2f, 2.8f, 5, 3.8f, 1.4f, 9, 3.4f, 15);
                    path.AddBezier(3.4f, 15, 6.4f, 23.5f, 18.7f, 23.3f, 21, 13.8f);
                    path.AddBezier(21, 13.8f, 13, 17.4f, 6.4f, 10.4f, 10.2f, 2.8f);
                    path.CloseFigure();
                    g.DrawPath(pen, path);
                }
                break;
            case Glyph.Refresh:
                g.DrawArc(pen, 4, 4, 16, 16, 12, 310);
                g.DrawLines(pen, new PointF[] { new(19.2f, 2.8f), new(19.2f, 8), new(14, 8) });
                break;
            case Glyph.Settings:
                // Six teeth and a circular hub, authored on the same grid as the sun.
                var points = new List<PointF>();
                for (int i = 0; i < 6; i++)
                {
                    foreach (var (angle, radius) in new[] { (-19, 8f), (-12, 10.6f), (12, 10.6f), (19, 8f), (30, 7.6f) })
                    {
                        double a = (60 * i + angle - 90) * Math.PI / 180;
                        points.Add(new(12 + radius * (float)Math.Cos(a), 12 + radius * (float)Math.Sin(a)));
                    }
                }
                g.DrawPolygon(pen, points.ToArray());
                g.DrawEllipse(pen, 8.5f, 8.5f, 7, 7);
                break;
            case Glyph.Up:
            case Glyph.Down:
                int d = glyph == Glyph.Down ? 3 : -3;
                g.DrawLines(pen, new Point[] { new(5, 12 - d), new(12, 12 + d), new(19, 12 - d) });
                break;
            case Glyph.Check:
                g.DrawLines(pen, new Point[] { new(4, 12), new(10, 18), new(20, 6) });
                break;
            case Glyph.Forward:
            case Glyph.Back:
                int dx = glyph == Glyph.Forward ? 3 : -3;
                g.DrawLines(pen, new Point[] { new(12 - dx, 5), new(12 + dx, 12), new(12 - dx, 19) });
                break;
        }
        g.Restore(state);
    }
}

internal sealed class GlyphIcon(Glyph kind) : Control
{
    protected override void OnPaint(PaintEventArgs e)
    {
        int side = Math.Min(Width, Height);
        Ink.Icon(e.Graphics, kind, ForeColor, 0, (Height - side) / 2f, side);
    }
}
