using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaApp
{
    /// <summary>
    /// A cute picture of what the animals are doing right now: drawn fresh from the animals themselves
    /// (not a screenshot, so nothing else on her screen ends up in it), on a sky that matches the time of
    /// day, with their homes, the snow and a little caption. Saved to Pictures\Arpita's Animals.
    /// </summary>
    internal static class Postcard
    {
        public static Bitmap Render(World w, IReadOnlyList<DesktopPet> pets, SpriteLibrary art, RectD screen, double floorY, DateTime when, Shore shore = null, List<Dictionary<string, object>> decorations = null)
        {
            const int band = 330, caption = 64, border = 14;
            int width = (int)Math.Min(1600, Math.Max(600, screen.MaxX - screen.MinX));
            double sx = width / Math.Max(1, screen.MaxX - screen.MinX);
            int H = band + caption + border * 2, W = width + border * 2;
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Theme.FillRound(g, new RectangleF(0, 0, W - 1, H - 1), 26, Theme.Cream);
                Theme.StrokeRound(g, new RectangleF(1.5f, 1.5f, W - 4, H - 4), 26, Theme.Crimson, 4);

                var scene = new Rectangle(border, border, width, band);
                GraphicsState st = g.Save();
                using (var clip = RoundRect(scene, 16)) g.SetClip(clip);
                bool night = w.MoonUp;
                using (var sky = new LinearGradientBrush(scene, night ? Color.FromArgb(24, 30, 70) : Color.FromArgb(120, 190, 240),
                                                         night ? Color.FromArgb(88, 60, 130) : Color.FromArgb(250, 220, 200), 90f))
                    g.FillRectangle(sky, scene);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SmoothingMode = SmoothingMode.None;

                int groundY = scene.Bottom - 26;
                if (shore != null) floorY = shore.Bottom - 26;      // the picture starts at the bottom of the water
                if (shore == null)
                // ground line: the taskbar becomes a snowy or grassy strip
                using (var ground = new SolidBrush(w.SnowDepth > 0.05 ? Color.FromArgb(240, 246, 255) : w.Look.Grass != null ? Color.FromArgb((int)w.Look.Grass[2]) : Color.FromArgb(118, 182, 96)))
                    g.FillRectangle(ground, scene.X, groundY, scene.Width, 26);

                Func<double, float> X = px => (float)(scene.X + (px - screen.MinX) * sx);
                Func<double, float> Y = py => (float)(groundY - (py - floorY));

                // sun or moon
                if (w.DayNightOn)
                {
                    SkyArt.Position(w, new RectD(screen.MinX, screen.MinY, screen.Width, floorY + band - 20 - screen.MinY), floorY, out double ox, out double oy);
                    Frame orb = SkyArt.Now(w, w.Now);
                    using (Bitmap b = SpriteLibrary.ToBitmap(orb.Px, orb.W, orb.H, 3))
                        g.DrawImage(b, X(ox) - b.Width / 2f, Math.Max(scene.Y + 4, Y(oy) - b.Height / 2f));
                }
                if (night)
                {
                    var rnd = new Random(7);
                    using (var star = new SolidBrush(Color.FromArgb(230, 255, 250, 210)))
                        for (int i = 0; i < 40; i++) g.FillRectangle(star, scene.X + rnd.Next(scene.Width), scene.Y + rnd.Next(band - 80), 2, 2);
                }

                if (shore != null)
                {
                    // The land and water, exactly as it looks on her desktop.
                    var world = new ShoreArt { Decorations = decorations ?? new List<Dictionary<string, object>>() };
                    using (var view = new Bitmap((int)shore.Width, band, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics vg = Graphics.FromImage(view)) world.Paint(vg, shore, w, pets, art, shore.Bottom, band);
                        g.DrawImage(view, scene);
                    }
                }
                else
                {
                // homes
                foreach (Home h in w.Homes)
                {
                    Frame f = WorldView.Decorated(WorldView.Picture(h.Kind.Kind, w, DateTime.Now), w.SnowDepth, w.Look, w.Now);
                    if (f == null) continue;
                    double k = h.Kind.Scale * sx;
                    using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, k))
                        g.DrawImage(b, X(h.X) - b.Width / 2f, Y(floorY) - b.Height);
                }

                // the animals, in their current poses (hats on at Christmas and Halloween)
                foreach (DesktopPet p in pets)
                {
                    if (p.Done || p.Errand is Visit { Indoors: true }) continue;
                    Frame f = art.Oriented(p.CurrentFrame, p.FacingRight);
                    int pad = 0;
                    if (w.Look.Hat != "") f = Hats.Wear(f, p, w.Look.Hat, out pad);
                    double k = p.Scale * sx;
                    float left = X(p.Pos.X) - (float)(p.Sprites.Anchor(p.CurrentFrame, p.FacingRight) * k);
                    float top = Y(p.Pos.Y) - (float)((p.Sprites.GroundRow + 1 + pad) * k);
                    using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, k)) g.DrawImage(b, left, top);
                }

                }

                // falling snow, hearts, treats
                var rs = new Random(3);
                if (w.Flakes)
                    using (var flake = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                        for (int i = 0; i < 140; i++) g.FillRectangle(flake, scene.X + rs.Next(scene.Width), scene.Y + rs.Next(band - 26), 3, 3);
                foreach (Treat t in w.Treats)
                    if (Pix.Treats.TryGetValue(t.Food, out Frame tf))
                        using (Bitmap b = SpriteLibrary.ToBitmap(tf.Px, tf.W, tf.H, 2)) g.DrawImage(b, X(t.X) - b.Width / 2f, Y(t.Y) - b.Height);
                foreach (Effect e in w.Effects)
                {
                    Frame ef = e.Kind == "heart" ? Pix.Heart : e.Kind == "water_heart" ? Pix.WaterHeart : null;
                    if (ef != null) using (Bitmap b = SpriteLibrary.ToBitmap(ef.Px, ef.W, ef.H, 2)) g.DrawImage(b, X(e.X) - b.Width / 2f, Y(e.Y));
                }
                g.Restore(st);

                // caption
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                string title = "Arpita's Animals ♥";
                string sub = when.ToString("dddd, MMMM d, yyyy · h:mm tt") + (night ? " · night" : "") + (w.Outside != null ? " · " + w.Outside.Degrees + "° in " + w.Outside.Town : "") + (w.Flakes ? " · snowing" : "");
                Theme.Text(g, title, Theme.F(22), Theme.Crimson, border + 8, band + border + 10);
                float tw = Theme.Measure(g, sub, Theme.F(14, false));
                Theme.Text(g, sub, Theme.F(14, false), Theme.InkSoft, W - border - 8 - tw, band + border + 18);
            }
            return bmp;
        }

        private static GraphicsPath RoundRect(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, rad * 2, rad * 2, 180, 90);
            p.AddArc(r.Right - rad * 2, r.Y, rad * 2, rad * 2, 270, 90);
            p.AddArc(r.Right - rad * 2, r.Bottom - rad * 2, rad * 2, rad * 2, 0, 90);
            p.AddArc(r.X, r.Bottom - rad * 2, rad * 2, rad * 2, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Saves it to Pictures\Arpita's Animals and returns the file path.</summary>
        public static string Save(Bitmap card, DateTime when)
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Arpita's Animals");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "Postcard " + when.ToString("yyyy-MM-dd HH.mm.ss") + ".png");
            card.Save(path, ImageFormat.Png);
            return path;
        }
    }
}
