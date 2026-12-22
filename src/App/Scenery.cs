using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ArpitaCore;
using OllyCore;

namespace ArpitaApp
{
    /// <summary>A picture kept ready for the screen: premultiplied pixels in a Windows bitmap, so a piece of it
    /// can be shown in a see-through window without redrawing anything.</summary>
    internal sealed class ScreenImage : IDisposable
    {
        public readonly int W, H;
        public IntPtr Dc { get; private set; }
        private IntPtr bitmap, old;

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFO { public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, Xppm, Yppm, ClrUsed, ClrImportant, Colors; }
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO info, uint usage, out IntPtr bits, IntPtr section, uint offset);

        public ScreenImage(Canvas c, double scale)
        {
            W = Math.Max(1, (int)Math.Round(c.W * scale)); H = Math.Max(1, (int)Math.Round(c.H * scale));
            var info = new BITMAPINFO { Size = 40, Width = W, Height = -H, Planes = 1, BitCount = 32 };
            Dc = Native.CreateCompatibleDC(IntPtr.Zero);
            bitmap = CreateDIBSection(Dc, ref info, 0, out IntPtr bits, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) throw new InvalidOperationException("Couldn't make a " + W + "x" + H + " picture");
            old = Native.SelectObject(Dc, bitmap);
            var row = new int[W];
            var sx = new int[W];
            for (int x = 0; x < W; x++) sx[x] = Math.Min(c.W - 1, (int)(x / scale));
            int last = -1;
            for (int y = 0; y < H; y++)
            {
                int sy = Math.Min(c.H - 1, (int)(y / scale));
                if (sy != last)
                {
                    last = sy;
                    for (int x = 0; x < W; x++)
                    {
                        uint p = c.Px[sy * c.W + sx[x]], a = p >> 24;
                        row[x] = a == 255 ? unchecked((int)p) : a == 0 ? 0
                            : unchecked((int)((a << 24) | (((p >> 16) & 255) * a / 255 << 16) | (((p >> 8) & 255) * a / 255 << 8) | ((p & 255) * a / 255)));
                    }
                }
                Marshal.Copy(row, 0, bits + y * W * 4, W);
            }
        }

        public void Dispose()
        {
            if (Dc == IntPtr.Zero) return;
            Native.SelectObject(Dc, old);
            Native.DeleteObject(bitmap);
            Native.DeleteDC(Dc);
            Dc = IntPtr.Zero;
        }
    }

    /// <summary>
    /// Pixel-art scenery for the land and water, painted by code. One scenery pixel is 2 points, the same as
    /// the animals'. The Mac app paints the same pictures in mac/Sources/Scenery.swift.
    /// </summary>
    internal static partial class Scenery
    {
        public const double Px = 2;
        /// <summary>Points of land above its waterline, below it (the shore slopes under the water), and room for trees.</summary>
        public const double LandAbove = 116, LandBelow = 28, TreeRoom = 104;
        /// <summary>Waves and glints repeat every 128 points, so sliding them loops forever.</summary>
        public const double WaveLoop = 128;

        private struct Rgb
        {
            public double R, G, B;
            public Rgb(double r, double g, double b) { R = r; G = g; B = b; }
            public Rgb Mix(Rgb o, double t) => new Rgb(R + (o.R - R) * t, G + (o.G - G) * t, B + (o.B - B) * t);
            public uint Argb(double a = 1) => ((uint)(a * 255 + 0.5) << 24) | ((uint)R << 16) | ((uint)G << 8) | (uint)B;
        }
        private static Rgb C(double r, double g, double b) => new Rgb(r, g, b);
        private static Rgb C(uint argb) => new Rgb(argb >> 16 & 255, argb >> 8 & 255, argb & 255);
        private static void Set(Canvas c, int x, int y, Rgb k, double a = 1) => c.Blend(x, y, 1, 1, k.Argb(a));

        /// <summary>Repeatable "random" in 0..1, so the scenery looks the same every time.</summary>
        public static double Hash(int a, int b = 0)
        {
            unchecked
            {
                ulong n = (ulong)((long)a * 374761393L + (long)b * 668265263L + 1274126177L);
                n = (n ^ (n >> 13)) * 1274126177UL;
                n ^= n >> 16;
                return n % 10007 / 10007.0;
            }
        }
        private static double Noise(double x, int seed)
        {
            int i = (int)Math.Floor(x);
            double f = x - i, s = f * f * (3 - 2 * f);
            return Hash(i, seed) * (1 - s) + Hash(i + 1, seed) * s;
        }
        private static readonly double[] Bayer = { .5 / 16, 8.5 / 16, 2.5 / 16, 10.5 / 16, 12.5 / 16, 4.5 / 16, 14.5 / 16, 6.5 / 16, 3.5 / 16, 11.5 / 16, 1.5 / 16, 9.5 / 16, 15.5 / 16, 7.5 / 16, 13.5 / 16, 5.5 / 16 };
        private static double Dither(int x, int y) => Bayer[(y & 3) * 4 + (x & 3)];

        private static void Blob(Canvas c, int cx, int cy, int rx, int ry, Rgb light, Rgb mid, Rgb dark, Rgb line)
        {
            for (int y = -ry - 1; y <= ry + 1; y++)
                for (int x = -rx - 1; x <= rx + 1; x++)
                {
                    double d = Math.Pow(x / (rx + 0.5), 2) + Math.Pow(y / (ry + 0.5), 2), o = Math.Pow(x / (rx + 1.5), 2) + Math.Pow(y / (ry + 1.5), 2);
                    if (d <= 1)
                    {
                        double v = y / (double)Math.Max(1, ry) + x / (double)Math.Max(1, rx) * 0.35 + (Hash(cx + x, cy + y) - 0.5) * 0.35;
                        Set(c, cx + x, cy + y, v < -0.35 ? light : v < 0.4 ? mid : dark);
                    }
                    else if (o <= 1) Set(c, cx + x, cy + y, line);
                }
        }

        // ================= the land =================

        /// <summary>snow: 0 (none) to 3 (deep), settling on the grass, bushes and palms.</summary>
        public static Canvas Land(double width, int snow = 0, SeasonLook look = null, WorldPlace place = WorldPlace.Beach)
        {
            look = look ?? SeasonLook.Plain;
            PlaceLook here = Look(place);
            bool beachy = place == WorldPlace.Beach;          // the seasons colour the beach; the other worlds keep their own look
            if (!Places.Snows(place)) snow = 0;
            if (!beachy && SpriteLibrary.ReadPng("Art.places." + Places.Key(place) + "-land.png") is Frame painted) return Painted(width, painted, snow);
            int w = (int)(width / Px) + 1, sky = (int)(TreeRoom / Px), shore = sky + (int)(LandAbove / Px);
            var c = new Canvas(w, shore + (int)(LandBelow / Px));
            Rgb edge = C(38, 84, 44), g1 = C(138, 190, 84), g2 = C(108, 168, 72), g3 = C(86, 146, 62), s1 = C(244, 220, 160), s2 = C(230, 200, 138), wet = C(196, 160, 104);
            Rgb b1 = C(126, 184, 86), b2 = C(86, 146, 66), b3 = C(58, 112, 54), white = C(255, 255, 255), cold = C(220, 235, 250);
            if (!beachy) { edge = here.Grass[0]; g1 = here.Grass[1]; g2 = here.Grass[2]; g3 = here.Grass[3]; b1 = here.Bush[0]; b2 = here.Bush[1]; b3 = here.Bush[2]; s1 = here.Shore[0]; s2 = here.Shore[1]; wet = here.Shore[2]; }
            if (beachy && look.Grass != null) { edge = C(look.Grass[0]); g1 = C(look.Grass[1]); g2 = C(look.Grass[2]); g3 = C(look.Grass[3]); }
            if (beachy && look.Bush != null) { b1 = C(look.Bush[0]); b2 = C(look.Bush[1]); b3 = C(look.Bush[2]); }
            int Top(int x) => sky + 2 + (int)(Noise(x / 46.0, 1) * 6 + Noise(x / 11.0, 2) * 2);
            int Beach(int x) => shore - 17 + (int)(Noise(x / 38.0, 3) * 7 + Noise(x / 9.0, 4) * 2);

            if (beachy) { Palm(c, (int)(w * 0.055), Top((int)(w * 0.055)) + 5, 1); Palm(c, (int)(w * 0.93), Top((int)(w * 0.93)) + 5, -1); }
            for (int i = 0; i < (beachy ? 9 : 0); i++)
            {
                int x = (int)((i + 0.25 + Hash(i, 7) * 0.5) / 9 * w), r = 6 + (int)(Hash(i, 8) * 5);
                Blob(c, x, Top(x) - 1, r, r * 2 / 3, b1, b2, b3, edge);
                Blob(c, x + r, Top(x) + 1, r * 2 / 3, r / 2, b1, b2, b3, edge);
            }
            for (int x = 0; x < w; x++)
            {
                int t = Top(x), b = Beach(x);
                for (int y = t; y < c.H; y++)
                {
                    if (y < b)
                    {
                        double depth = (y - t) / (double)Math.Max(1, b - t);
                        double v = Noise(x / 17.0 + y / 5.0, 20 + y / 4) + (Hash(x, y) - 0.5) * 0.25 + depth * 0.25;
                        Rgb k = y == t ? edge : y == t + 1 ? g1 : v > 0.78 ? g1 : v > 0.36 ? g2 : g3;
                        if (snow > 0 && y > t)
                        {
                            double drift = Noise(x / 23.0 + y / 7.0, 60 + y / 5) + (Hash(x, y + 99) - 0.5) * 0.3;
                            if (drift > 1.0 - snow * 0.24) k = drift > 1.12 - snow * 0.24 ? white : cold;
                        }
                        Set(c, x, y, k);
                    }
                    else if (y < b + 2) Set(c, x, y, y == b ? g3 : s1);
                    else
                    {
                        bool damp = y > shore - 5 + (int)(Noise(x / 24.0, 5) * 3);
                        Set(c, x, y, damp ? wet : Hash(x, y) > 0.93 ? wet : Noise(x / 13.0, 30 + y / 3) > 0.6 ? s1 : s2);
                    }
                }
                if (Hash(x, 11) > 0.72) { Set(c, x, t - 1, edge); if (Hash(x, 12) > 0.6) Set(c, x, t - 2, edge); }
                if (Hash(x, 13) > 0.7) Set(c, x, b + 1, g3);
            }
            Rgb[] petals = { C(255, 255, 255), C(255, 160, 188), C(255, 214, 92), C(190, 150, 236) };
            if (!beachy) petals = here.Flowers;
            else if (look.Flowers != null) petals = Array.ConvertAll(look.Flowers, C);
            double blooms = !beachy ? 0.45 : look.Base == "spring" ? 0.65 : look.Base == "autumn" || look.Id == "holi" ? 0.5 : 0.3;
            for (int i = 0; i < w / 9; i++)
            {
                int x = (int)(Hash(i, 40) * w), t = Top(x) + 6, b = Beach(x) - 3;
                if (b <= t) continue;
                int y = t + (int)(Hash(i, 41) * (b - t));
                if (Hash(i, 42) < blooms && snow < 2)
                {
                    Rgb p = petals[(int)(Hash(i, 43) * petals.Length) % petals.Length];
                    Set(c, x, y + 1, p); Set(c, x - 1, y, p); Set(c, x + 1, y, p); Set(c, x, y - 1, p); Set(c, x, y, C(250, 190, 60)); Set(c, x, y + 2, edge);
                }
                else { Set(c, x, y, edge); Set(c, x, y - 1, g3); Set(c, x - 1, y - 1, edge); Set(c, x + 1, y - 2, edge); Set(c, x + 1, y - 1, g3); }
            }
            for (int i = 0; i < (beachy ? w / 60 : 0); i++)
            {
                int x = (int)(Hash(i, 50) * w), y = shore - 9 + (int)(Hash(i, 51) * 4);
                if (Hash(i, 52) < 0.5) Blob(c, x, y, 2 + (int)(Hash(i, 53) * 2), 1, C(214, 212, 206), C(172, 170, 168), C(130, 128, 130), C(86, 82, 86));
                else { c.Fill(x, y, 3, 1, C(255, 190, 180).Argb()); Set(c, x + 1, y - 1, C(255, 214, 204)); c.Fill(x, y + 1, 3, 1, C(206, 130, 126).Argb()); }
            }
            if (snow > 0)
                // A white cap along every top edge: the back of the grass, the bushes, the palms.
                for (int x = 0; x < w; x++)
                    for (int y = 1; y < sky + 14; y++)
                        if ((c.Px[y * w + x] >> 24) > 200 && (c.Px[(y - 1) * w + x] >> 24) == 0)
                        {
                            for (int k = 0; k < snow && y + k < c.H; k++) if ((c.Px[(y + k) * w + x] >> 24) > 200) Set(c, x, y + k, k == snow - 1 && snow > 1 ? cold : white);
                            y += 4;
                        }
            if (beachy) Things(c, w, look, Top, Beach);
            return c;
        }

        /// <summary>The other worlds' land is painted (tools/place_art.py): repeated across the screen, with the snow settling on it.</summary>
        private static Canvas Painted(double width, Frame f, int snow)
        {
            int w = (int)(width / Px) + 1, sky = (int)(TreeRoom / Px);
            var c = new Canvas(w, f.H);
            for (int y = 0; y < f.H; y++) for (int x = 0; x < w; x++) c.Px[y * w + x] = f.Px[y * f.W + x % f.W];
            Rgb white = C(255, 255, 255), cold = C(220, 235, 250);
            if (snow > 0)
                for (int x = 0; x < w; x++)
                    for (int y = 1; y < sky + 14; y++)
                        if ((c.Px[y * w + x] >> 24) > 200 && (c.Px[(y - 1) * w + x] >> 24) == 0)
                        {
                            for (int k = 0; k < snow && y + k < c.H; k++) if ((c.Px[(y + k) * w + x] >> 24) > 200) Set(c, x, y + k, k == snow - 1 && snow > 1 ? cold : white);
                            y += 4;
                        }
            return c;
        }

        /// <summary>What's lying about at this time of year: pumpkins, diyas, snowmen (homes/out_&lt;id&gt;.png, 30 x 30 each).</summary>
        private static void Things(Canvas c, int w, SeasonLook look, Func<int, int> top, Func<int, int> beach)
        {
            Frame f = look.Id == "" ? null : SpriteLibrary.LoadHome("out_" + look.Id);
            if (f == null) return;
            BigTrees(c, w, look, top, beach);
            int kinds = f.W / 30, n = Math.Max(3, w / 64);
            for (int i = 0; i < n; i++)
            {
                int x = (int)((i + 0.2 + Hash(i, 70) * 0.6) / n * w), foot = top(x) + 10 + (int)(Hash(i, 71) * Math.Max(1, beach(x) - top(x) - 12)), k = i % kinds * 30;
                if (Math.Abs(x - 0.2 * w) < 78) continue;      // her cottage stands here
                for (int yy = 0; yy < 30; yy++)
                    for (int xx = 0; xx < 30; xx++)
                    {
                        uint p = f.Px[yy * f.W + k + xx];
                        if (p >> 24 != 0) Set(c, x - 15 + xx, foot - 29 + yy, C(p), (p >> 24) / 255.0);
                    }
            }
        }

        /// <summary>Christmas trees (and snowy firs in winter), taller than anybody (homes/tree_&lt;id&gt;.png).</summary>
        private static void BigTrees(Canvas c, int w, SeasonLook look, Func<int, int> top, Func<int, int> beach)
        {
            Frame t = SpriteLibrary.LoadHome("tree_" + look.Id);
            if (t == null) return;
            foreach (double at in new[] { 0.385, 0.62, 0.9 })
            {
                int x = (int)(at * w), foot = Math.Min(Math.Max(t.H - 1, top(x) + 10), beach(x) - 3);
                for (int yy = 0; yy < t.H; yy++) for (int xx = 0; xx < t.W; xx++) { uint p = t.Px[yy * t.W + xx]; if (p >> 24 != 0) Set(c, x - t.W / 2 + xx, foot - t.H + 1 + yy, C(p), (p >> 24) / 255.0); }
            }
        }

        private static void Palm(Canvas c, int x, int foot, int lean)
        {
            Rgb line = C(74, 48, 34), bark = C(168, 118, 74), bark2 = C(134, 90, 56), dark = C(34, 92, 50), mid = C(70, 146, 66), light = C(126, 192, 84);
            const int height = 36;
            int tx = x, ty = foot;
            for (int k = 0; k < height; k++)
            {
                double t = k / (double)height;
                int cx = x + lean * (int)(t * t * 9), y = foot - k;
                Set(c, cx - 2, y, line); Set(c, cx + 2, y, line);
                for (int d = -1; d <= 1; d++) Set(c, cx + d, y, k % 5 == 0 ? line : d == 1 ? bark2 : bark);
                tx = cx; ty = y;
            }
            foreach (var f in new[] { new[] { -19, 1 }, new[] { 19, 1 }, new[] { -15, 6 }, new[] { 15, 6 }, new[] { -8, 9 }, new[] { 9, 9 } })
            {
                int n = Math.Abs(f[0]);
                for (int k = 0; k <= n; k++)
                {
                    double t = k / (double)n;
                    int px = tx + (f[0] > 0 ? k : -k), py = ty - (int)(f[1] * Math.Sin(t * Math.PI * 0.75) * 1.2) + (int)(t * t * (13 - f[1] * 0.6)), hang = 1 + (int)(4 * Math.Sin(t * Math.PI));
                    Set(c, px, py - 1, dark); Set(c, px, py, light);
                    for (int d = 1; d <= Math.Max(1, hang); d++) Set(c, px, py + d, d == hang ? dark : mid);
                }
            }
            Blob(c, tx - 2, ty + 2, 2, 2, C(170, 110, 66), C(130, 80, 48), C(96, 58, 38), line);
            Blob(c, tx + 2, ty + 3, 2, 2, C(170, 110, 66), C(130, 80, 48), C(96, 58, 38), line);
        }

        // ================= the sea =================

        private static readonly Rgb SeaTop = C(86, 196, 214);
        private static Rgb SeaColor(double t, PlaceLook here)
        {
            double[] at = here.SeaAt;
            Rgb[] k = here.Sea;
            for (int i = 1; i < at.Length; i++) if (t <= at[i]) return k[i - 1].Mix(k[i], (t - at[i - 1]) / (at[i] - at[i - 1]));
            return k[4];
        }

        private static int Dune(int x, int h) => h - (int)(Shore.Seabed / Px) + (int)(Noise(x / 52.0, 71) * 9);

        /// <summary>The whole sea: surface at the top, seabed at the bottom.</summary>
        public static Canvas Sea(double width, double depth, WorldPlace place = WorldPlace.Beach)
        {
            PlaceLook here = Look(place);
            int w = (int)(width / Px) + 1, h = (int)(depth / Px), bed = (int)(Shore.Seabed / Px);
            var c = new Canvas(w, h);
            const int bands = 18;
            var colors = new uint[bands + 1];
            for (int i = 0; i <= bands; i++) colors[i] = SeaColor(i / (double)bands, here).Argb();
            for (int y = 0; y < h; y++)
            {
                double v = y / (double)h * bands;
                for (int x = 0; x < w; x++) c.Px[y * w + x] = colors[Math.Min(bands, (int)(v + Dither(x, y)))];
            }
            for (int r = 0; r < 9; r++)          // sunbeams
            {
                double x0 = (r + Hash(r, 60) * 0.8) / 9 * w * 1.15 - 10, wide = 7 + Hash(r, 61) * 16, len = h * (0.4 + Hash(r, 62) * 0.35);
                for (int y = 0; y < (int)len; y++)
                {
                    double a = here.Beam * (1 - y / len);
                    int left = (int)(x0 - y * 0.28), span = (int)(wide + y * 0.09);
                    for (int x = left; x < left + span; x++) if (a * 6 > Dither(x & 3, y) * 0.55) Set(c, x, y, C(210, 246, 250), a);
                }
            }
            Rgb sand = here.Bed;
            for (int x = 0; x < w; x++)
            {
                for (int y = h - bed - 8 - (int)(Noise(x / 70.0, 70) * 18); y < h; y++) Set(c, x, y, here.Far);
                int near = Dune(x, h);
                for (int y = near; y < h; y++)
                {
                    double t = (y - near) / (double)bed;
                    bool ripple = Math.Sin(y * 0.9 + Noise(x / 16.0, 72) * 7) > 0.72;
                    Rgb k = place == WorldPlace.Beach ? sand.Mix(C(112, 132, 140), 0.25 + t * 0.4) : sand.Mix(here.Far.Mix(C(112, 132, 140), 0.5), 0.25 + t * 0.4);
                    Set(c, x, y, y == near ? here.BedTop : ripple ? k.Mix(place == WorldPlace.Beach ? C(60, 90, 110) : here.Far, 0.22) : k);
                }
            }
            PaintBed(c, place, w, h, bed);
            for (int i = 0; i < (place == WorldPlace.Beach ? w / 46 : 0); i++)
            {
                int x = (int)((i + Hash(i, 80)) * 46), y = h - bed + 8 + (int)(Hash(i, 81) * 12), r = 4 + (int)(Hash(i, 82) * 9);
                double k = Hash(i, 83);
                if (k < 0.42) Blob(c, x, y, r, r * 2 / 3, C(120, 140, 152), C(86, 106, 122), C(60, 78, 96), C(34, 48, 66));
                else if (k < 0.85) Coral(c, x, y + 4, 9 + r, (int)(Hash(i, 84) * 3));
                else Star(c, x, y + 6);
            }
            return c;
        }

        private static void Star(Canvas c, int x, int y)
        {
            foreach (var p in new[] { new[] { 0, -3 }, new[] { 0, -2 }, new[] { -3, -1 }, new[] { -2, -1 }, new[] { 2, -1 }, new[] { 3, -1 }, new[] { -2, 2 }, new[] { 2, 2 }, new[] { -1, 1 }, new[] { 1, 1 } }) Set(c, x + p[0], y + p[1], C(190, 92, 58));
            foreach (var p in new[] { new[] { 0, -1 }, new[] { -1, -1 }, new[] { 1, -1 }, new[] { -1, 0 }, new[] { 0, 0 }, new[] { 1, 0 }, new[] { 0, 1 } }) Set(c, x + p[0], y + p[1], C(250, 150, 84));
        }

        public static void Coral(Canvas c, int x, int y, int size, int kind)
        {
            Rgb hi, mid, line;
            switch (kind % 3)
            {
                case 0: hi = C(255, 160, 168); mid = C(238, 96, 116); line = C(140, 44, 76); break;
                case 1: hi = C(255, 208, 130); mid = C(244, 152, 74); line = C(150, 78, 48); break;
                default: hi = C(220, 176, 250); mid = C(170, 116, 220); line = C(88, 54, 136); break;
            }
            void Branch(double bx, double by, double ang, double len, int fat, int depth)
            {
                double px = bx, py = by;
                for (int i = 0; i < (int)len; i++) { px += Math.Cos(ang); py -= Math.Sin(ang); c.Fill((int)px - fat, (int)py, fat * 2 + 1, 1, line.Argb()); }
                if (depth > 0)
                {
                    Branch(px, py, ang + 0.5 + Hash((int)bx, depth) * 0.3, len * 0.72, Math.Max(1, fat - 1), depth - 1);
                    Branch(px, py, ang - 0.5 - Hash((int)by, depth) * 0.3, len * 0.72, Math.Max(1, fat - 1), depth - 1);
                }
                double qx = bx, qy = by;
                for (int i = 0; i < (int)len; i++) { qx += Math.Cos(ang); qy -= Math.Sin(ang); Set(c, (int)qx, (int)qy, mid); if (fat > 1) Set(c, (int)qx - 1, (int)qy, hi); }
                if (depth == 0) Set(c, (int)px, (int)py, hi);
            }
            Branch(x, y, Math.PI / 2, size * 0.42, 2, 2);
        }

        /// <summary>Seaweed swaying (frame 0..3). thin = a clump of sea grass. (x, foot): where it grows from.</summary>
        private static void Weed(Canvas c, int x0, int foot, int height, bool thin, int seed, int frame, WorldPlace place = WorldPlace.Beach)
        {
            Rgb[] wk = Look(place).Weed;
            Rgb dark = wk[0], mid = wk[1], hi = wk[2];
            for (int s = 0; s < (thin ? 6 : 3); s++)
            {
                int tall = (int)(height * (0.6 + Hash(s, seed) * 0.4)), root = x0 - 15 + (thin ? 8 + s * 3 : 9 + s * 6);
                for (int k = 0; k < tall; k++)
                {
                    double t = k / (double)height;
                    int x = root + (int)Math.Round(Math.Sin(k * 0.16 + frame * Math.PI / 2 + s) * 3.2 * t), y = foot - k;
                    if (thin) { Set(c, x, y, k > tall - 4 ? hi : mid); Set(c, x + 1, y, dark); continue; }
                    Set(c, x - 1, y, dark); Set(c, x, y, k % 6 < 3 ? mid : hi); Set(c, x + 1, y, mid); Set(c, x + 2, y, dark);
                    if (k % 7 == 3 && k < tall - 3)
                    {
                        int d = k / 7 % 2 == 0 ? -1 : 1, e = d < 0 ? x - 2 : x + 3;
                        Set(c, e, y, mid); Set(c, e + d, y - 1, mid); Set(c, e, y - 1, hi); Set(c, e + d, y, dark);
                    }
                }
            }
        }

        /// <summary>Height (points) of the strip of living seabed: kelp, sea grass and her decorations.</summary>
        public const double BedStrip = 300;

        /// <summary>What grows on the seabed, in one of its four swaying frames.</summary>
        public static Canvas Bed(double width, IEnumerable<Dictionary<string, object>> decorations, int frame, WorldPlace place = WorldPlace.Beach)
        {
            if (place != WorldPlace.Beach) decorations = null;          // her decorations are on the beach's seabed
            int w = (int)(width / Px) + 1, h = (int)(BedStrip / Px);
            var c = new Canvas(w, h);
            int n = Math.Max(4, (int)(width / 150));
            for (int i = 0; i < n; i++)
            {
                bool thin = Hash(i, 91) < 0.4;
                int x = (int)((i + 0.15 + Hash(i, 93) * 0.7) / n * w), foot = h - 1 - (int)((Shore.Seabed - 26 - Hash(i, 94) * 22) / Px);
                Weed(c, x, foot, thin ? 20 : 46 + (int)(Hash(i, 92) * 60), thin, i, (frame + i) % 4, place);
            }
            int k = 0;
            foreach (var d in decorations ?? new Dictionary<string, object>[0])
            {
                string kind = d.TryGetValue("kind", out object kv) ? kv as string : "coral";
                double dx = Convert.ToDouble(d["x"]), dy = Convert.ToDouble(d["y"]);
                int x = (int)(dx / 1280 * w), foot = h - 1 - (int)(UpFromBed(dy) / Px);
                if (kind == "coral") Coral(c, x, foot, 26, k);
                else if (kind == "shell") Shell(c, x, foot);
                else Weed(c, x, foot, kind == "grass" ? 22 : 62, kind == "grass", 200 + k, (frame + k) % 4);
                k++;
            }
            return c;
        }
        /// <summary>Decorations are saved on the old 1280x760 canvas (y 590..650): that's 8..98 points up from the bottom of the sea.</summary>
        public static double UpFromBed(double savedY) => 8 + (650 - MathUtil.Clamp(savedY, 590, 650)) * 1.5;
        public static double SavedY(double up) => MathUtil.Clamp(650 - (up - 8) / 1.5, 590, 650);

        private static void Shell(Canvas c, int x, int y)
        {
            for (int yy = 0; yy < 9; yy++)
                for (int xx = -8; xx <= 8; xx++)
                {
                    double d = Math.Pow(xx / 8.0, 2) + Math.Pow((yy - 0) / 9.0, 2);
                    if (d <= 1) Set(c, x + xx, y - yy, d > 0.82 || yy == 0 ? C(150, 84, 96) : Math.Abs(xx) % 4 == 2 ? C(232, 150, 160) : C(255, 214, 204));
                }
        }

        // ================= waves =================

        /// <summary>Points the back strip reaches above and below the front edge of the water.</summary>
        public const double BackUp = Shore.WaterTop + 10, BackDown = 4;
        /// <summary>The top of the water seen at a shallow angle, with the small waves along the beach.</summary>
        public static Canvas BackStrip(double width, WorldPlace place = WorldPlace.Beach)
        {
            PlaceLook here = Look(place);
            int w = (int)((width + WaveLoop) / Px) + 1, h = (int)((BackUp + BackDown) / Px);
            var c = new Canvas(w, h);
            int face = (int)(10 / Px) + 3;
            for (int y = face; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double t = (y - face) / (double)(h - face);
                    Set(c, x, y, t + Dither(x, y) * 0.3 > 0.7 ? here.Top0 : here.Top1);
                }
            for (int i = 0; i < 14; i++)
            {
                int x = (int)(Hash(i, 100) * 64), y = face + 4 + (int)(Hash(i, 101) * Math.Max(1, h - face - 7)), n = 3 + (int)(Hash(i, 102) * 6);
                for (int k = 0; k < w; k += 64) c.Fill(k + x, y, n, 1, (i % 3 == 0 ? C(232, 251, 253) : place == WorldPlace.Beach ? C(160, 234, 238) : here.Top1.Mix(C(255, 255, 255), 0.35)).Argb());
            }
            PaintPads(c, place, face);
            Crest(c, false, 10, place);
            return c;
        }

        public const double FrontUp = 6, FrontDown = 78;
        /// <summary>The front edge of the water: its waves, and a tint over whatever is floating in it.</summary>
        public static Canvas FrontStrip(double width, WorldPlace place = WorldPlace.Beach)
        {
            Rgb front = Look(place).Front;
            int w = (int)((width + WaveLoop) / Px) + 1, h = (int)((FrontUp + FrontDown) / Px);
            var c = new Canvas(w, h);
            for (int y = 10; y < h; y++)
            {
                double a = 0.46 * Math.Min(1, (h - y) / 8.0);
                uint k = front.Argb(a);
                for (int x = 0; x < w; x++) c.Px[y * w + x] = k;
            }
            Crest(c, true, 10, place);
            return c;
        }

        private static void Crest(Canvas c, bool front, int rows, WorldPlace place = WorldPlace.Beach)
        {
            PlaceLook here = Look(place);
            Rgb second = place == WorldPlace.Beach ? C(170, 232, 240) : here.Sea[0].Mix(C(255, 255, 255), 0.4);
            for (int x = 0; x < c.W; x++)
            {
                double a = x / 64.0 * 2 * Math.PI;
                int t = 3 + (int)Math.Round(Math.Sin(a * 2 + (front ? 0 : 2)) * 1.3 + Math.Sin(a * 3) * 0.8);
                for (int y = t; y < rows; y++)
                {
                    int k = y - t;
                    Rgb col = k == 0 ? C(244, 253, 255) : k == 1 ? second : front ? here.Front : here.Top1;
                    c.Px[y * c.W + x] = col.Argb(k < 2 ? 0.95 : front ? 0.46 : 1);
                }
            }
        }

        // ================= little things =================

        /// <summary>Part of one of the painted strips in places/ (the koi, the whales).</summary>
        private static Canvas Cell(string name, int w, int i, Canvas into = null, int ox = 0, int oy = 0)
        {
            Frame f = SpriteLibrary.ReadPng("Art.places." + name + ".png");
            Canvas c = into ?? new Canvas(w, f?.H ?? 1);
            if (f != null) for (int y = 0; y < f.H; y++) for (int x = 0; x < w; x++) { uint p = f.Px[y * f.W + i * w + x]; if (p >> 24 != 0) c.Px[(y + oy) * c.W + x + ox] = p; }
            return c;
        }
        /// <summary>Three koi swimming together.</summary>
        private static Canvas Koi(int i)
        {
            var c = new Canvas(84, 44);
            for (int k = 0; k < 3; k++) Cell("koi", 30, (i + k) % 4, c, new[] { 50, 22, 0 }[k], new[] { 13, 0, 28 }[k]);
            return c;
        }
        /// <summary>Far off: the shadow of a humpback in the Arctic (six frames), a koi near the top of the pond. Null at the beach.</summary>
        public static Canvas Distant(WorldPlace place, int i, int frame) => place == WorldPlace.Arctic ? Cell("whale", 230, frame) : place == WorldPlace.Garden ? Cell("koi", 30, i * 2 + 1) : null;

        /// <summary>A school of three fish, facing right.</summary>
        public static Canvas School(int i, WorldPlace place = WorldPlace.Beach)
        {
            if (place == WorldPlace.Garden) return Koi(i);
            var c = new Canvas(58, 28);
            Rgb[][] fish = Look(place).Fish;
            Rgb[] kinds = { fish[0][0], fish[1][0], fish[2][0] };
            for (int k = 0; k < 3; k++)
            {
                Rgb body = i == 2 && k == 2 && place == WorldPlace.Beach ? C(244, 130, 160) : kinds[(i + (place == WorldPlace.Beach ? 0 : k)) % 3], mark = fish[(i + (place == WorldPlace.Beach ? 0 : k)) % 3][1], line = body.Mix(C(30, 40, 80), 0.6), belly = body.Mix(C(255, 255, 255), 0.35);
                int ox = k * 20, oy = new[] { 9, 0, 17 }[k];
                int[][] rows = { new[] { 7, 9 }, new[] { 5, 11 }, new[] { 4, 12 }, new[] { 4, 13 }, new[] { 4, 12 }, new[] { 5, 11 }, new[] { 7, 9 } };
                for (int y = 0; y < 7; y++) for (int x = rows[y][0]; x <= rows[y][1]; x++) Set(c, ox + x, oy + y + 1, x == rows[y][0] || x == rows[y][1] || y == 0 || y == 6 ? line : y < 3 ? body : belly);
                foreach (var p in new[] { new[] { 3, 4 }, new[] { 2, 3 }, new[] { 2, 5 }, new[] { 1, 2 }, new[] { 1, 6 }, new[] { 1, 3 }, new[] { 1, 5 } }) Set(c, ox + p[0], oy + p[1], line);
                Set(c, ox + 11, oy + 3, C(20, 24, 40));
                if (place == WorldPlace.Beach) { if (i != 1) c.Fill(ox + 8, oy + 2, 1, 5, 0xFFFFFFFF); }
                else if (place == WorldPlace.Arctic) { if (k % 2 == 0) c.Fill(ox + 6, oy + 5, 6, 2, mark.Argb()); else c.Fill(ox + 5, oy + 3, 7, 1, mark.Argb()); }      // an Arctic char's red belly; a stripe
                else { c.Fill(ox + 5 + k % 3, oy + 2, 3, 3, mark.Argb()); if (k % 2 == 1) c.Fill(ox + 9, oy + 5, 2, 2, mark.Argb()); }      // koi patches
            }
            return c;
        }
        public static Canvas Flip(Canvas a)
        {
            var c = new Canvas(a.W, a.H);
            for (int y = 0; y < a.H; y++) for (int x = 0; x < a.W; x++) c.Px[y * a.W + x] = a.Px[y * a.W + a.W - 1 - x];
            return c;
        }

        public static Canvas Bubble(int d)
        {
            var c = new Canvas(d, d);
            double r = d / 2.0;
            for (int y = 0; y < d; y++) for (int x = 0; x < d; x++)
            {
                double q = Math.Sqrt(Math.Pow(x + 0.5 - r, 2) + Math.Pow(y + 0.5 - r, 2));
                if (q <= r) Set(c, x, y, C(224, 248, 255), q > r - 1.1 ? 0.85 : 0.14);
            }
            Set(c, Math.Max(1, d / 3), Math.Max(1, d / 3), C(255, 255, 255));
            return c;
        }
    }
}
