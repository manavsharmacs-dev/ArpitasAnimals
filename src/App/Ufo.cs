using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace ArpitaApp
{
    /// <summary>
    /// Manny the cow's UFO: a pixel-art flying saucer (glass dome with a tiny green alien, blinking rim lights)
    /// and a see-through tractor beam with drifting sparkles. Drawn at native pixel size, then scaled
    /// up with hard pixels to match the animals.
    /// </summary>
    internal static class Ufo
    {
        public const int W = 30;          // saucer width in native pixels
        public const int SaucerH = 13;    // saucer height (beam starts below)
        public const int CenterY = 8;     // saucer centre row (where the app anchors it)

        private static readonly Color Outline = Color.FromArgb(255, 38, 36, 52);
        private static readonly Color Metal = Color.FromArgb(255, 168, 174, 190);
        private static readonly Color MetalHi = Color.FromArgb(255, 216, 222, 234);
        private static readonly Color MetalLo = Color.FromArgb(255, 112, 116, 134);
        private static readonly Color Glass = Color.FromArgb(205, 172, 230, 242);
        private static readonly Color GlassHi = Color.FromArgb(235, 236, 252, 255);
        private static readonly Color Alien = Color.FromArgb(255, 128, 208, 108);
        private static readonly Color AlienEye = Color.FromArgb(255, 20, 24, 20);
        private static readonly Color Emitter = Color.FromArgb(255, 210, 255, 190);
        private static readonly Color[] Lights =
        {
            Color.FromArgb(255, 255, 214, 74), Color.FromArgb(255, 255, 96, 110), Color.FromArgb(255, 120, 230, 255),
        };

        /// <summary>Renders saucer + beam. beamPx: beam length in native pixels (0 = beam off).
        /// k: final scale (animal scale x DPI). time drives the blinking and sparkles.</summary>
        public static Bitmap Render(int beamPx, double k, double time, out int width, out int beamBottomWidth)
        {
            beamPx = Math.Max(0, beamPx);
            int bw = beamPx > 0 ? Math.Min(40, 10 + beamPx / 5) : 0;     // beam widens toward the bottom
            int w = Math.Max(W, bw + 2);
            int h = SaucerH + beamPx;
            int ox = (w - W) / 2;
            var px = new Color[w, h];

            // ---- beam (behind the saucer) ----
            if (beamPx > 0)
            {
                for (int y = 0; y < beamPx; y++)
                {
                    double t = y / (double)Math.Max(1, beamPx - 1);
                    double half = 4 + (bw / 2.0 - 4) * t;
                    int y0 = SaucerH - 2 + y;
                    if (y0 >= h) break;
                    for (int x = 0; x < w; x++)
                    {
                        double d = Math.Abs(x + 0.5 - w / 2.0);
                        if (d > half) continue;
                        bool edge = d > half - 1;
                        int a = edge ? 120 : 62 + (int)(18 * Math.Sin(time * 6 + y * 0.35));
                        px[x, y0] = Color.FromArgb(a, 196, 255, 176);
                    }
                }
                // sparkles drifting up the beam
                for (int i = 0; i < 6; i++)
                {
                    double p = ((time * 0.45 + i / 6.0) % 1.0);
                    int y0 = SaucerH + (int)((1 - p) * (beamPx - 2));
                    int x0 = w / 2 + (int)(Math.Sin(i * 2.1 + time * 1.7) * (3 + bw / 4.0 * (1 - p)));
                    if (y0 >= 0 && y0 < h && x0 >= 0 && x0 < w) px[x0, y0] = Color.FromArgb(230, 255, 255, 230);
                }
            }

            // ---- saucer ----
            Func<double, double, double, double, double, double, bool> inEll = (x, y, cx, cy, rx, ry) =>
                ((x - cx) * (x - cx)) / (rx * rx) + ((y - cy) * (y - cy)) / (ry * ry) <= 1.0;
            for (int y = 0; y < SaucerH; y++)
                for (int x = 0; x < W; x++)
                {
                    double fx = x + 0.5, fy = y + 0.5;
                    bool dome = fy <= 6.5 && inEll(fx, fy, 15, 6, 6, 5.5);
                    bool body = inEll(fx, fy, 15, 8.2, 14.5, 3.3);
                    Color c = Color.Empty;
                    if (dome)
                    {
                        c = Glass;
                        if (inEll(fx, fy, 15, 5.2, 2.6, 2.4)) c = Alien;                               // the little alien
                        if ((x == 14 || x == 16) && y == 5) c = AlienEye;
                        if ((x == 11 && y == 3) || (x == 12 && y == 2)) c = GlassHi;
                    }
                    if (body)
                    {
                        c = fy < 7.6 ? MetalHi : fy > 9.4 ? MetalLo : Metal;
                        if (y == 8 && x % 4 == 2)                                                        // rim lights
                            c = Lights[((x / 4) + (int)(time * 4)) % Lights.Length];
                    }
                    if (y == 11 && x >= 12 && x <= 17) c = Emitter;                                      // beam emitter
                    if (c != Color.Empty) px[x + ox, y] = c;
                }
            // outline around everything solid (not the translucent beam)
            var solid = new bool[w, h];
            for (int y = 0; y < SaucerH; y++)
                for (int x = 0; x < w; x++)
                    solid[x, y] = px[x, y].A > 200;
            for (int y = 0; y < SaucerH; y++)
                for (int x = 0; x < w; x++)
                {
                    if (solid[x, y]) continue;
                    bool near = (x > 0 && solid[x - 1, y]) || (x < w - 1 && solid[x + 1, y]) || (y > 0 && solid[x, y - 1]) || (y < SaucerH - 1 && solid[x, y + 1]);
                    if (near && !(y >= SaucerH - 2 && x >= ox + 11 && x <= ox + 18)) px[x, y] = Outline;
                }

            // ---- scale up with hard pixels ----
            int s = Math.Max(1, (int)Math.Round(k));
            var bmp = new Bitmap(w * s, h * s, PixelFormat.Format32bppArgb);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = px[x, y];
                    if (c.A == 0) continue;
                    for (int dy = 0; dy < s; dy++)
                        for (int dx = 0; dx < s; dx++)
                            bmp.SetPixel(x * s + dx, y * s + dy, c);
                }
            width = w;
            beamBottomWidth = bw;
            return bmp;
        }
    }
}
