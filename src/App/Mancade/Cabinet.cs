using System.Drawing;

namespace ArpitaApp.Mancade
{
    internal static class Cabinet
    {
        public static readonly RectangleF Bounds = new RectangleF(824, 398, 104, 140);

        public static void Draw(Graphics g, bool hover, ArcadeAssets assets, double time, string clip, bool reduced)
        {
            string name;
            int frame = 0;
            if (clip == "activated") { name = clip; frame = System.Math.Min(3, (int)(time / 0.08)); }
            else if (clip == "return" && time < 0.30 && !reduced) { name = clip; frame = (int)(time / 0.1); }
            else if (hover) { name = "hover"; frame = (int)(time / 0.2) % 2; }
            else if (time < 0.5 && !reduced) name = "idle";
            else { name = "glow"; frame = (int)(System.Math.Max(0, time - 0.5) / 0.5) % 4; }
            if (reduced) frame = 0;
            var strip = assets?.Load("cabinet-" + name);
            if (strip != null && strip.Height == 35 && strip.Width >= (frame + 1) * 26)
            {
                g.DrawImage(strip, Bounds, new RectangleF(frame * 26, 0, 26, 35), GraphicsUnit.Pixel);
                var marquee = new RectangleF(Bounds.X + 20, Bounds.Y + 14, 64, 14);
                using (var b = new SolidBrush(Theme.Crimson)) g.FillRectangle(b, marquee);
                Theme.TextCentered(g, "MANCADE", Theme.F(11), Theme.Gold, marquee);
                if (hover) Theme.TextCentered(g, "Mancade", Theme.F(14), Theme.Gold, new RectangleF(800, 544, 150, 24));
                return;
            }
            void Fill(int rgb, int x, int y, int w, int h)
            {
                using (var b = new SolidBrush(Color.FromArgb(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255)))
                    g.FillRectangle(b, Bounds.X + x * 4, Bounds.Y + y * 4, w * 4, h * 4);
            }
            Fill(0x362436, 2, 33, 23, 2);
            Fill(0x382339, 3, 1, 20, 33);
            Fill(0xa52c4c, 4, 2, 18, 30);
            Fill(0xf5c351, 5, 3, 16, 4);
            Fill(hover ? 0x76f3dc : 0x399caa, 6, 8, 14, 12);
            Fill(0x26304c, 7, 9, 12, 10);
            Fill(0x72e4cc, 9, 11, 3, 3); Fill(0xf6c54a, 14, 14, 3, 3);
            Fill(0x71344e, 4, 20, 18, 5);
            Fill(0xf5c351, 8, 19, 1, 3); Fill(0xf05e76, 7, 18, 3, 2);
            Fill(0x76f3dc, 15, 21, 2, 1); Fill(0xf5c351, 18, 21, 2, 1);
            Fill(0x6d2845, 6, 26, 14, 5); Fill(0xf5c351, 12, 27, 2, 3);
            if (hover) Theme.TextCentered(g, "Mancade", Theme.F(14), Theme.Gold, new RectangleF(800, 544, 150, 24));
        }
    }
}
