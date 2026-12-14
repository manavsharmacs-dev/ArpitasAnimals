using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ArpitaApp
{
    /// <summary>Colours, fonts and small drawing helpers for the Arpita's Animals look.</summary>
    internal static class Theme
    {
        public static readonly Color Crimson = Color.FromArgb(150, 24, 40);
        public static readonly Color CrimsonDark = Color.FromArgb(98, 12, 24);
        public static readonly Color CrimsonLight = Color.FromArgb(186, 48, 64);
        public static readonly Color Red = Color.FromArgb(214, 40, 58);
        public static readonly Color ButtonRed = Color.FromArgb(200, 30, 50);
        public static readonly Color ButtonRedHover = Color.FromArgb(224, 52, 70);
        public static readonly Color Cream = Color.FromArgb(255, 250, 244);
        public static readonly Color CreamText = Color.FromArgb(255, 236, 214);
        public static readonly Color Ink = Color.FromArgb(92, 52, 44);
        public static readonly Color InkSoft = Color.FromArgb(140, 100, 90);
        public static readonly Color Body = Color.FromArgb(70, 50, 45);
        public static readonly Color Muted = Color.FromArgb(236, 220, 214);
        public static readonly Color MutedHover = Color.FromArgb(244, 230, 224);
        public static readonly Color Locked = Color.FromArgb(240, 226, 218);
        public static readonly Color LockedLine = Color.FromArgb(200, 170, 160);
        public static readonly Color LockedText = Color.FromArgb(170, 140, 130);
        public static readonly Color CardLine = Color.FromArgb(150, 90, 90);
        public static readonly Color Green = Color.FromArgb(96, 170, 92);
        public static readonly Color Gold = Color.FromArgb(246, 196, 64);
        public static readonly Color BgTop = Color.FromArgb(255, 236, 228);
        public static readonly Color BgBottom = Color.FromArgb(245, 196, 194);

        private static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        /// <summary>UI font in logical pixels (cached). Segoe UI on Windows.</summary>
        public static Font F(float px, bool bold = true)
        {
            string key = px + (bold ? "b" : "r");
            if (!fonts.TryGetValue(key, out Font f))
            {
                f = new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                fonts[key] = f;
            }
            return f;
        }

        public static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            if (d <= 0.5f) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius))
            using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, RectangleF r, float radius, Color c, float width)
        {
            var inner = new RectangleF(r.X + width / 2, r.Y + width / 2, r.Width - width, r.Height - width);
            using (GraphicsPath p = Round(inner, Math.Max(0, radius - width / 2)))
            using (var pen = new Pen(c, width)) g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string s, Font f, Color c, float x, float y)
        {
            using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic);
        }

        public static void TextCentered(Graphics g, string s, Font f, Color c, RectangleF r)
        {
            using (var b = new SolidBrush(c))
            using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(s, f, b, r, sf);
            }
        }

        public static void TextWrapped(Graphics g, string s, Font f, Color c, RectangleF r, bool center = false)
        {
            using (var b = new SolidBrush(c))
            using (var sf = new StringFormat { Alignment = center ? StringAlignment.Center : StringAlignment.Near, Trimming = StringTrimming.Word })
                g.DrawString(s, f, b, r, sf);
        }

        public static float Measure(Graphics g, string s, Font f) =>
            g.MeasureString(s, f, int.MaxValue, StringFormat.GenericTypographic).Width;

        // ---------- Pixel icons ----------

        private static readonly string[] HeartRows =
        {
            ".XX.XX.",
            "XXXXXXX",
            "XXXXXXX",
            ".XXXXX.",
            "..XXX..",
            "...X...",
        };

        /// <summary>A pixel heart: 7x6 cells of size `cell`. Filled red, or an outline when empty.</summary>
        public static void Heart(Graphics g, float x, float y, float cell, bool filled, Color? fill = null, Color? line = null)
        {
            Color f = fill ?? Red;
            Color o = line ?? Crimson;
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var fb = new SolidBrush(f))
            using (var ob = new SolidBrush(o))
            {
                for (int ry = 0; ry < HeartRows.Length; ry++)
                    for (int rx = 0; rx < 7; rx++)
                    {
                        if (HeartRows[ry][rx] != 'X') continue;
                        bool edge = IsEdge(rx, ry);
                        if (!filled && !edge) continue;
                        g.FillRectangle(filled ? (edge ? ob : fb) : ob, x + rx * cell, y + ry * cell, cell, cell);
                    }
                if (filled) g.FillRectangle(Brushes.White, x + 1 * cell, y + 1 * cell, cell, cell);   // shine
            }
            g.SmoothingMode = old;
        }

        private static bool IsEdge(int x, int y)
        {
            foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
            {
                int nx = x + d[0], ny = y + d[1];
                if (ny < 0 || ny >= HeartRows.Length || nx < 0 || nx >= 7 || HeartRows[ny][nx] != 'X') return true;
            }
            return false;
        }

        public static void Gear(Graphics g, PointF c, float r, Color color, Color hole)
        {
            using (var b = new SolidBrush(color))
            {
                var state = g.Save();
                g.TranslateTransform(c.X, c.Y);
                for (int i = 0; i < 8; i++)
                {
                    g.FillRectangle(b, -r * 0.22f, -r * 1.08f, r * 0.44f, r * 0.5f);
                    g.RotateTransform(45);
                }
                g.Restore(state);
                g.FillEllipse(b, c.X - r * 0.8f, c.Y - r * 0.8f, r * 1.6f, r * 1.6f);
            }
            using (var hb = new SolidBrush(hole)) g.FillEllipse(hb, c.X - r * 0.32f, c.Y - r * 0.32f, r * 0.64f, r * 0.64f);
        }

        public static void Play(Graphics g, RectangleF r, Color c)
        {
            using (var b = new SolidBrush(c))
                g.FillPolygon(b, new[] { new PointF(r.X, r.Y), new PointF(r.Right, r.Y + r.Height / 2), new PointF(r.X, r.Bottom) });
        }

        public static void House(Graphics g, RectangleF r, Color c)
        {
            using (var b = new SolidBrush(c))
            {
                g.FillPolygon(b, new[] { new PointF(r.X + r.Width / 2, r.Y), new PointF(r.Right, r.Y + r.Height * 0.48f), new PointF(r.X, r.Y + r.Height * 0.48f) });
                g.FillRectangle(b, r.X + r.Width * 0.18f, r.Y + r.Height * 0.45f, r.Width * 0.64f, r.Height * 0.55f);
            }
        }
    }
}
