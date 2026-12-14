using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ArpitaApp
{
    /// <summary>Draws Atlas's speech bubble: a cream card with a red border, his lead-in line,
    /// the fact, and a little tail pointing at him.</summary>
    internal static class Bubble
    {
        public const float MaxTextWidth = 270;
        public const float Pad = 14, Tail = 12;

        /// <summary>tailX: where (from the bubble's left) the tail points; tailDown: tail on the bottom edge.</summary>
        public static Bitmap Render(string lead, string text, double k, bool tailDown, float tailX = -1)
        {
            using (var measure = new Bitmap(1, 1))
            using (Graphics mg = Graphics.FromImage(measure))
            {
                Font leadFont = Theme.F((float)(14 * k));
                Font textFont = Theme.F((float)(15 * k), false);
                float maxW = (float)(MaxTextWidth * k);
                SizeF ls = string.IsNullOrEmpty(lead) ? SizeF.Empty : mg.MeasureString(lead, leadFont, (int)maxW);
                SizeF ts = mg.MeasureString(text, textFont, (int)maxW);
                float pad = (float)(Pad * k), tail = (float)(Tail * k);
                float w = (float)Math.Ceiling(Math.Max(ls.Width, ts.Width) + pad * 2 + 4);
                float gap = ls.Height > 0 ? (float)(4 * k) : 0;
                float h = (float)Math.Ceiling(ls.Height + gap + ts.Height + pad * 2);
                w = Math.Max(w, (float)(120 * k));

                var bmp = new Bitmap((int)w + 4, (int)(h + tail) + 4, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);
                    float top = tailDown ? 2 : 2 + tail;
                    var card = new RectangleF(2, top, w, h);
                    float tx = tailX < 0 ? w / 2 : Math.Max(pad + tail, Math.Min(w - pad - tail, tailX));
                    using (GraphicsPath path = Shape(card, (float)(12 * k), tx, tail, tailDown))
                    {
                        using (var shadow = new SolidBrush(Color.FromArgb(40, 98, 12, 24)))
                        {
                            g.TranslateTransform(0, (float)(2 * k));
                            g.FillPath(shadow, path);
                            g.ResetTransform();
                        }
                        using (var fill = new SolidBrush(Theme.Cream)) g.FillPath(fill, path);
                        using (var pen = new Pen(Theme.Crimson, (float)(2.5 * k))) g.DrawPath(pen, path);
                    }
                    float y = top + pad;
                    if (ls.Height > 0)
                    {
                        using (var b = new SolidBrush(Theme.Crimson))
                            g.DrawString(lead, leadFont, b, new RectangleF(2 + pad, y, maxW + 4, ls.Height + 2));
                        y += ls.Height + gap;
                    }
                    using (var b = new SolidBrush(Theme.Ink))
                        g.DrawString(text, textFont, b, new RectangleF(2 + pad, y, maxW + 4, ts.Height + 2));
                }
                return bmp;
            }
        }

        private static GraphicsPath Shape(RectangleF r, float rad, float tx, float tail, bool down)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            if (!down) { p.AddLine(tx - tail, r.Top, tx, r.Top - tail); p.AddLine(tx, r.Top - tail, tx + tail, r.Top); }
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            if (down) { p.AddLine(tx + tail, r.Bottom, tx, r.Bottom + tail); p.AddLine(tx, r.Bottom + tail, tx - tail, r.Bottom); }
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
