using System.Drawing;

namespace ArpitaApp.Mancade
{
    internal static class Cabinet
    {
        public static readonly RectangleF Bounds = new RectangleF(824, 398, 104, 140);

        public static void Draw(Graphics g, bool hover, ArcadeAssets assets, double time)
        {
            var strip = assets?.Load(hover ? "cabinet-hover" : "cabinet-idle");
            if (strip != null)
            {
                int frame = hover ? (int)(time / 0.2) % 2 : 0;
                g.DrawImage(strip, Bounds, new RectangleF(frame * 26, 0, 26, 35), GraphicsUnit.Pixel);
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
