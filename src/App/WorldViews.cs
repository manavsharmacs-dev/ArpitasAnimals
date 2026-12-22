using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaApp
{
    // =====================================================================================
    //  Little pixel pictures used by the world: treats, hearts, the Santa hat, sun and moon.
    // =====================================================================================

    internal static class Pix
    {
        public const uint Line = 0xFF3A2630;

        private static readonly Dictionary<char, uint> Pal = new Dictionary<char, uint>
        {
            ['k'] = Line, ['w'] = 0xFFFBF4E8, ['W'] = 0xFFFFFFFF, ['g'] = 0xFFD9CFC2,
            ['r'] = 0xFFD8283E, ['R'] = 0xFF9A1B2E, ['p'] = 0xFFFF7A9A, ['P'] = 0xFFFFC6D6,
            ['y'] = 0xFFF6D04A, ['Y'] = 0xFFC79E22, ['o'] = 0xFFF08A3C,
            ['b'] = 0xFF6FB7E6, ['B'] = 0xFF3C7FB8, ['c'] = 0xFFBFEFFF,
            ['G'] = 0xFF3E8A3A, ['l'] = 0xFF7CC152, ['L'] = 0xFFB4E486,
            ['n'] = 0xFFB07A48, ['N'] = 0xFF7A4E2A, ['d'] = 0xFF5A3A22,
            ['s'] = 0xFFFFE27A, ['v'] = 0xFF5E3A8C, ['S'] = 0xFFFFF6C4, ['m'] = 0xFFF2EBC9, ['M'] = 0xFFCFC6A2,
        };

        public static Frame Map(params string[] rows)
        {
            int h = rows.Length, w = 0;
            foreach (string r in rows) w = Math.Max(w, r.Length);
            var px = new uint[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (Pal.TryGetValue(rows[y][x], out uint c)) px[y * w + x] = c;
            return new Frame(w, h, px);
        }

        public static Frame Mirror(Frame f)
        {
            var px = new uint[f.Px.Length];
            for (int y = 0; y < f.H; y++)
                for (int x = 0; x < f.W; x++) px[y * f.W + x] = f.Px[y * f.W + (f.W - 1 - x)];
            return new Frame(f.W, f.H, px);
        }

        public static readonly Dictionary<string, Frame> Treats = new Dictionary<string, Frame>
        {
            ["bone"] = Map(
                ".kk.......kk.",
                "kwwk.....kwwk",
                "kwwwkkkkkwwwk",
                ".kwwwwwwwwwk.",
                "kwwwkkkkkwwgk",
                "kwgk.....kggk",
                ".kk.......kk."),
            ["fish"] = Map(
                "....kkkkk...k",
                "..kkbbbbbk.kbk",
                ".kbbcbbbbbkbbk",
                "kbkbbbbbbbbbbk",
                ".kbbbBbbbbkbbk",
                "..kkBBBBBk.kBk",
                "....kkkkk...k"),
            ["banana"] = Map(
                "..........kk",
                ".........kNk",
                "........kyk.",
                "kk.....kyyk.",
                "kyk...kyyYk.",
                ".kyykkyyyk..",
                "..kYyyyyk...",
                "...kkkkk...."),
            ["strawberry"] = Map(
                "...kGk...",
                ".kkGlGkk.",
                "kGlGkGlGk",
                "krrrrrrrk",
                "krsrrrsrk",
                ".krrrsrk.",
                ".kRrrrRk.",
                "..kRRRk..",
                "...kkk..."),
            ["lettuce"] = Map(
                "..kkkkk...",
                ".kLLlLLkk.",
                "kLllLllLLk",
                "klLlllLllk",
                "kllGlllGlk",
                ".klGlllGk.",
                "..kkGGkk..",
                "....kk...."),
            ["cookie"] = Map(
                "..kkkkk..",
                ".knnnnnk.",
                "kndnnndnk",
                "knnnnnnnk",
                "knnndnnnk",
                "kdnnnnndk",
                ".knnnnnk.",
                "..kkkkk.."),
        };

        public static readonly Frame Heart = Map(
            ".kk.kk.",
            "kppkppk",
            "kpPpppk",
            "kpppppk",
            ".kpppk.",
            "..kpk..",
            "...k...");

        public static readonly Frame WaterHeart = Map(
            ".c.c.",
            "cbcbc",
            "cbbbc",
            ".cbc.",
            "..c..");

        /// <summary>Santa hat, facing right (pompom flopping back).</summary>
        public static readonly Frame Hat = Map(
            "kk........",
            "kWWk......",
            "kWWrrk....",
            ".krRrrk...",
            "..krrrrrk.",
            ".krrrrrrrk",
            "kWWWWWWWWk",
            "kWgWWgWWWk",
            ".kkkkkkkk.");

        /// <summary>A witch's hat, for Halloween.</summary>
        public static readonly Frame Witch = Map(
            "......kk..",
            ".....kvvk.",
            "....kvvk..",
            "...kvvvk..",
            "...kvvvvk.",
            "..koooook.",
            "..kvvvvvk.",
            "kvvvvvvvvk",
            ".kkkkkkkk.");

        public static readonly uint[] ConfettiColors = { 0xFFFF5FA2, 0xFFFFD34A, 0xFF5FC8FF, 0xFF7CDC6A, 0xFFFFFFFF };
    }

    /// <summary>A plain ARGB pixel buffer with a few drawing helpers (fast enough for per-frame use).</summary>
    internal sealed class Canvas
    {
        public readonly int W, H;
        public readonly uint[] Px;
        public Canvas(int w, int h) { W = Math.Max(1, w); H = Math.Max(1, h); Px = new uint[W * H]; }

        public void Clear() => Array.Clear(Px, 0, Px.Length);

        public void Fill(int x, int y, int w, int h, uint c)
        {
            int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
            for (int yy = y0; yy < y1; yy++)
            {
                int row = yy * W;
                for (int xx = x0; xx < x1; xx++) Px[row + xx] = c;
            }
        }

        /// <summary>Blends a colour with alpha over what's there.</summary>
        public void Blend(int x, int y, int w, int h, uint c)
        {
            uint a = c >> 24;
            if (a >= 255) { Fill(x, y, w, h, c); return; }
            int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(W, x + w), y1 = Math.Min(H, y + h);
            for (int yy = y0; yy < y1; yy++)
                for (int xx = x0; xx < x1; xx++)
                {
                    uint d = Px[yy * W + xx];
                    uint da = d >> 24;
                    if (da == 0) { Px[yy * W + xx] = c; continue; }
                    uint oa = a + da * (255 - a) / 255;
                    uint Mix(int sh) => (((c >> sh) & 255) * a + ((d >> sh) & 255) * (255 - a)) / 255;
                    Px[yy * W + xx] = (oa << 24) | (Mix(16) << 16) | (Mix(8) << 8) | Mix(0);
                }
        }

        /// <summary>Draws a frame with chunky pixels (s screen pixels per art pixel), top-left at (x, y).</summary>
        public void Blit(Frame f, int x, int y, int s, byte alpha = 255)
        {
            for (int fy = 0; fy < f.H; fy++)
                for (int fx = 0; fx < f.W; fx++)
                {
                    uint c = f.Px[fy * f.W + fx];
                    if ((c >> 24) == 0) continue;
                    if (alpha < 255) Blend(x + fx * s, y + fy * s, s, s, (c & 0xFFFFFFu) | ((uint)(((c >> 24) * alpha) / 255) << 24));
                    else Fill(x + fx * s, y + fy * s, s, s, c);
                }
        }

        public Bitmap ToBitmap() => SpriteLibrary.ToBitmap(Px, W, H, 1);
    }

    // =====================================================================================
    //  Santa hats: the hat placed on each frame's head, cached.
    // =====================================================================================

    internal static class Hats
    {
        /// <summary>Rows added above the frame so the hat fits.</summary>
        public const int Pad = 8, PersonPad = 20;
        private static readonly Frame personHat = Bigger(Pix.Hat, 3), personHatLeft = Pix.Mirror(personHat), personWitch = Bigger(Pix.Witch, 3), personWitchLeft = Pix.Mirror(personWitch);
        private static readonly Dictionary<Frame, Dictionary<double, Frame>> resized = new Dictionary<Frame, Dictionary<double, Frame>>();
        private static Frame Resized(Frame f, double k)
        {
            if (!resized.TryGetValue(f, out var by)) resized[f] = by = new Dictionary<double, Frame>();
            if (by.TryGetValue(k, out Frame done)) return done;
            int w = Math.Max(1, (int)Math.Round(f.W * k)), h = Math.Max(1, (int)Math.Round(f.H * k));
            var px = new uint[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f.Px[Math.Min(f.H - 1, (int)(y / k)) * f.W + Math.Min(f.W - 1, (int)(x / k))];
            return by[k] = new Frame(w, h, px);
        }
        private static Frame Bigger(Frame f, int k)
        {
            var px = new uint[f.W * k * f.H * k];
            for (int y = 0; y < f.H * k; y++) for (int x = 0; x < f.W * k; x++) px[y * f.W * k + x] = f.Px[y / k * f.W + x / k];
            return new Frame(f.W * k, f.H * k, px);
        }

        /// <summary>The frame with its hat, if it's wearing one (people take theirs off for the scuba mask), and how many rows that added on top.</summary>
        public static Frame Wear(Frame f, DesktopPet p, string hat, out int pad)
        {
            if ((hat == "witch") != witch) { witch = hat == "witch"; cache.Clear(); smallCache.Clear(); }
            bool person = p.Info.IsPerson;
            pad = person ? PersonPad : Pad;
            if (!person) return On(f, p.FacingRight, p.Info.DesktopScale >= 2.2);
            if (p.InWorld && Shore.InWater(p)) { pad = 0; return f; }
            return On(f, p.FacingRight, false, true, Family.Hats.TryGetValue(p.Info.Id, out double[] fit) ? fit : null);
        }

        /// <summary>Some pictures say where the hat goes: the pixel in one of these colours ("crowns" in the animal's json). For the others it's the top of the body.</summary>
        public static readonly HashSet<uint> Crowns = new HashSet<uint>();

        private static bool witch;
        private static readonly Frame witchLeft = Pix.Mirror(Pix.Witch), smallWitch = Pix.Map("....k..", "...kvk.", "..kvvk.", "..kook.", "kvvvvvk", ".kkkkk."), smallWitchLeft = Pix.Mirror(smallWitch);
        private static readonly Dictionary<Frame, Frame> cache = new Dictionary<Frame, Frame>();
        private static readonly Dictionary<Frame, Frame> smallCache = new Dictionary<Frame, Frame>();
        private static readonly Frame hatLeft = Pix.Mirror(Pix.Hat);
        private static readonly Frame Small = Pix.Map(
            "kk.....",
            "kWrk...",
            ".krrk..",
            ".krrrk.",
            "kWWWWWk",
            ".kkkkk.");
        private static readonly Frame smallLeft = Pix.Mirror(Small);

        /// <summary>The animal's body: the biggest connected blob of pixels (ignores floating "zzz", hearts, sparkles).</summary>
        private static bool[] Body(Frame f)
        {
            int n = f.W * f.H;
            var comp = new int[n];
            var best = new bool[n];
            int bestSize = 0, id = 0;
            var stack = new Stack<int>();
            for (int i = 0; i < n; i++)
            {
                if (comp[i] != 0 || (f.Px[i] >> 24) == 0) continue;
                id++;
                var members = new List<int>();
                stack.Push(i); comp[i] = id;
                while (stack.Count > 0)
                {
                    int c = stack.Pop(); members.Add(c);
                    int cx = c % f.W, cy = c / f.W;
                    foreach (int nb in new[] { cx > 0 ? c - 1 : -1, cx < f.W - 1 ? c + 1 : -1, cy > 0 ? c - f.W : -1, cy < f.H - 1 ? c + f.W : -1 })
                        if (nb >= 0 && comp[nb] == 0 && (f.Px[nb] >> 24) != 0) { comp[nb] = id; stack.Push(nb); }
                }
                if (members.Count > bestSize)
                {
                    bestSize = members.Count;
                    Array.Clear(best, 0, n);
                    foreach (int m in members) best[m] = true;
                }
            }
            return best;
        }

        /// <summary>The frame (already turned the way the animal faces) with a Santa hat on the top of its head.
        /// small: for animals drawn with bigger pixels (Quacky), so every hat looks the same size.</summary>
        public static Frame On(Frame f, bool facingRight, bool small = false, bool person = false, double[] fit = null)
        {
            var c0 = small ? smallCache : cache;
            if (c0.TryGetValue(f, out Frame done)) return done;
            int crown = person ? -1 : Array.FindIndex(f.Px, v => Crowns.Contains(v));
            bool[] body = crown >= 0 ? null : Body(f);
            int top = crown >= 0 ? crown / f.W : -1;
            for (int y = 0; y < f.H && top < 0; y++)
                for (int x = 0; x < f.W; x++)
                    if (body[y * f.W + x]) { top = y; break; }
            int pad = person ? PersonPad : Pad, w = f.W, h = f.H + pad;
            var px = new uint[w * h];
            Array.Copy(f.Px, 0, px, pad * w, f.Px.Length);
            if (top >= 0)
            {
                // The head: the front-most opaque pixel in the top few rows.
                int hx = -1;
                if (crown >= 0) hx = crown % f.W + (facingRight ? 2 : -2);
                else for (int y = top; y < Math.Min(f.H, top + 3); y++)
                    for (int x = 0; x < f.W; x++)
                        if (body[y * f.W + x] && (hx < 0 || (facingRight ? x > hx : x < hx))) hx = x;
                Frame hat = witch ? (person ? (facingRight ? personWitch : personWitchLeft) : small ? (facingRight ? smallWitch : smallWitchLeft) : facingRight ? Pix.Witch : witchLeft) : person ? (facingRight ? personHat : personHatLeft) : small ? (facingRight ? Small : smallLeft) : (facingRight ? Pix.Hat : hatLeft);
                int cx = hx + (facingRight ? -2 : 2);
                if (person)         // on the middle of the hair
                {
                    int sum = 0, n = 0;
                    for (int x = 0; x < f.W; x++) if (body[top * f.W + x] || body[(top + 1) * f.W + x]) { sum += x; n++; }
                    cx = sum / Math.Max(1, n);
                }
                int sink = person ? 7 : 2;
                if (fit != null) { hat = Resized(hat, fit[0]); sink = (int)Math.Round(fit[1] / 2); }        // a smaller head (the people's pictures are half the fine size here)
                int x0 = cx - hat.W / 2, y0 = pad + top + sink - hat.H;
                for (int yy = 0; yy < hat.H; yy++)
                    for (int xx = 0; xx < hat.W; xx++)
                    {
                        uint c = hat.Px[yy * hat.W + xx];
                        int X = x0 + xx, Y = y0 + yy;
                        if ((c >> 24) == 0 || X < 0 || X >= w || Y < 0 || Y >= h) continue;
                        px[Y * w + X] = c;
                    }
            }
            var result = new Frame(w, h, px);
            if (c0.Count > 4000) c0.Clear();
            c0[f] = result;
            return result;
        }
    }

    // =====================================================================================
    //  Sun and moon: one small window that crosses the sky, sitting behind her apps.
    // =====================================================================================

    internal static class SkyArt
    {
        public const int Size = 30;

        /// <summary>The sun or the moon, with a cloud across it when it's cloudy where she is.</summary>
        public static Frame Now(World w, double t)
        {
            Frame f = w.MoonUp ? Moon(t) : Sun(t);
            if (!w.Cloudy) return f;
            bool dark = w.Outside.Kind == "storm" || w.Outside.Kind == "rain";
            uint light = dark ? 0xFFB4BDCEu : 0xFFFFFFFFu, shade = dark ? 0xFF8D98AFu : 0xFFD5E0F0u;
            bool In(int x, int y) => y <= 24 && (Round(x, y, 11, 21, 4.5) || Round(x, y, 17, 18, 5.5) || Round(x, y, 23, 21, 4.5) || y >= 20 && x >= 10 && x <= 24);
            for (int y = 10; y < Size; y++)
                for (int x = 4; x < Size; x++)
                    if (In(x, y)) f.Px[y * Size + x] = !In(x, y + 1) || !In(x, y + 2) ? shade : light;
                    else if (In(x - 1, y) || In(x + 1, y) || In(x, y - 1) || In(x, y + 1)) f.Px[y * Size + x] = Pix.Line;
            if (w.Outside.Kind == "storm" && (int)(t * 2) % 3 != 0)
                foreach (var p in new[] { (17, 25), (16, 26), (17, 26), (18, 26), (17, 27), (16, 28), (16, 29) }) f.Px[p.Item2 * Size + p.Item1] = 0xFFFFD84A;
            return f;
        }
        private static bool Round(int x, int y, double cx, double cy, double r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

        public static Frame Sun(double t)
        {
            var px = new uint[Size * Size];
            double c = (Size - 1) / 2.0;
            int spin = (int)(t * 2) % 2;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    double dx = x - c, dy = y - c, d = Math.Sqrt(dx * dx + dy * dy);
                    uint col = 0;
                    if (d <= 7.5) col = d > 6.6 ? Pix.Line : (dx + dy < -4 ? 0xFFFFF3A8 : dx + dy > 5 ? 0xFFF5B83A : 0xFFFFD84A);
                    else if (d <= 13.5)
                    {
                        // 8 rays, rocking a little
                        double ang = Math.Atan2(dy, dx) + (spin == 1 ? Math.PI / 8 : 0);
                        double k = Math.Abs(Math.Sin(ang * 4));
                        if (k < 0.16 && d >= 9.5) col = 0xFFFFC23A;
                    }
                    px[y * Size + x] = col;
                }
            // a cheeky little face
            px[13 * Size + 12] = Pix.Line; px[13 * Size + 17] = Pix.Line;
            px[16 * Size + 13] = Pix.Line; px[17 * Size + 14] = Pix.Line; px[17 * Size + 15] = Pix.Line; px[16 * Size + 16] = Pix.Line;
            px[15 * Size + 11] = 0xFFFF9E8A; px[15 * Size + 18] = 0xFFFF9E8A;
            return new Frame(Size, Size, px);
        }

        public static Frame Moon(double t)
        {
            var px = new uint[Size * Size];
            double c = (Size - 1) / 2.0;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    double dx = x - c, dy = y - c, d = Math.Sqrt(dx * dx + dy * dy);
                    double ex = x - (c + 4.5), ey = y - (c - 2.5), e = Math.Sqrt(ex * ex + ey * ey);
                    if (d <= 8.5 && e > 7.2)
                        px[y * Size + x] = d > 7.6 || e < 8.1 ? Pix.Line : (dx < -4 ? 0xFFFFF6C4 : 0xFFF2E6A8);
                }
            // craters
            foreach (var p in new[] { (9, 12), (11, 17), (8, 16) }) px[p.Item2 * Size + p.Item1] = 0xFFD6C987;
            // twinkling stars around
            int tw = (int)(t * 1.5);
            var stars = new[] { (24, 4), (4, 4), (26, 22), (19, 2), (2, 24) };
            for (int i = 0; i < stars.Length; i++)
            {
                (int sx, int sy) = stars[i];
                uint sc = (tw + i) % 3 == 0 ? 0xFFFFFFFF : 0xFFFFF0A0;
                px[sy * Size + sx] = sc;
                if ((tw + i) % 2 == 0)
                {
                    if (sx > 0) px[sy * Size + sx - 1] = 0x99FFF0A0;
                    if (sx < Size - 1) px[sy * Size + sx + 1] = 0x99FFF0A0;
                    if (sy > 0) px[(sy - 1) * Size + sx] = 0x99FFF0A0;
                    if (sy < Size - 1) px[(sy + 1) * Size + sx] = 0x99FFF0A0;
                }
            }
            return new Frame(Size, Size, px);
        }

        /// <summary>Centre of the sun/moon in points (y up) for this moment.</summary>
        public static void Position(World w, RectD screen, double floorY, out double x, out double y)
        {
            w.SkyPosition(out double across, out double up);
            double margin = 40;
            x = screen.MinX + margin + across * (screen.MaxX - screen.MinX - 2 * margin);
            double low = floorY + 20, high = floorY + (screen.MaxY - floorY) * 0.78;
            y = low + up * (high - low);
        }
    }

    // =====================================================================================
    //  Desktop helpers: put a window just above the desktop icons (behind every app).
    // =====================================================================================

    internal static class DesktopZ
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string cls, string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, uint cmd);
        private delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc cb, IntPtr l);

        private static IntPtr DesktopHost()
        {
            IntPtr progman = FindWindow("Progman", null);
            if (progman != IntPtr.Zero && FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) return progman;
            IntPtr host = IntPtr.Zero;
            EnumWindows((h, l) =>
            {
                if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { host = h; return false; }
                return true;
            }, IntPtr.Zero);
            return host != IntPtr.Zero ? host : progman;
        }

        /// <summary>Puts the window directly above the desktop (icons and wallpaper), under every app window.</summary>
        public static void BehindApps(IntPtr hwnd)
        {
            try
            {
                IntPtr host = DesktopHost();
                if (host == IntPtr.Zero) return;
                IntPtr above = GetWindow(host, 3 /* GW_HWNDPREV */);
                if (above == hwnd || above == IntPtr.Zero) return;
                Native.SetWindowPos(hwnd, above, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0200);   // NOSIZE NOMOVE NOACTIVATE NOOWNERZORDER
            }
            catch { }
        }
    }

    /// <summary>Taskbar app buttons (where the animals can huddle in the snow), found with UI Automation.
    /// Loaded by reflection so the app still runs (without icon shelters) if UI Automation isn't there.</summary>
    internal static class TaskbarIcons
    {
        private static bool busy;
        public static List<Rectangle> Last = new List<Rectangle>();

        public static void RefreshAsync(Rectangle taskbar)
        {
            if (busy) return;
            busy = true;
            Task.Run(() =>
            {
                try { Last = Find(taskbar); }
                catch (Exception ex) { Log.Write("Taskbar icon scan failed: " + ex.Message); }
                finally { busy = false; }
            });
        }

        private static List<Rectangle> Find(Rectangle taskbar)
        {
            var found = new List<Rectangle>();
            Assembly uia = Assembly.Load("UIAutomationClient, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
            Assembly types = Assembly.Load("UIAutomationTypes, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
            Type ae = uia.GetType("System.Windows.Automation.AutomationElement");
            Type cond = uia.GetType("System.Windows.Automation.Condition");
            Type scope = types.GetType("System.Windows.Automation.TreeScope");
            IntPtr tray = NativeTaskbar();
            if (tray == IntPtr.Zero) return found;
            object root = ae.GetMethod("FromHandle").Invoke(null, new object[] { tray });
            object all = cond.GetField("TrueCondition").GetValue(null);
            object descendants = Enum.ToObject(scope, 4);
            var list = (System.Collections.IEnumerable)ae.GetMethod("FindAll").Invoke(root, new[] { descendants, all });
            foreach (object el in list)
            {
                object info = ae.GetProperty("Current").GetValue(el, null);
                object ct = info.GetType().GetProperty("ControlType").GetValue(info, null);
                string name = (string)ct.GetType().GetProperty("ProgrammaticName").GetValue(ct, null);
                if (name != "ControlType.Button" && name != "ControlType.MenuItem") continue;
                object r = info.GetType().GetProperty("BoundingRectangle").GetValue(info, null);
                double x = (double)r.GetType().GetProperty("X").GetValue(r, null), y = (double)r.GetType().GetProperty("Y").GetValue(r, null);
                double w = (double)r.GetType().GetProperty("Width").GetValue(r, null), h = (double)r.GetType().GetProperty("Height").GetValue(r, null);
                if (double.IsInfinity(x) || w < 24 || w > 120 || h < 24) continue;
                var rect = new Rectangle((int)x, (int)y, (int)w, (int)h);
                if (taskbar.Contains(new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2))) found.Add(rect);
            }
            return found;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string cls, string name);
        private static IntPtr NativeTaskbar() => FindWindow("Shell_TrayWnd", null);
    }

    // =====================================================================================
    //  The world on screen: sun/moon, homes, snow + effects + treats.
    // =====================================================================================

    internal sealed class WorldView : IDisposable
    {
        private readonly Func<bool> onTop;
        private LayeredWindow sky;
        private string skyKey;
        private double lastSky = -10;
        private readonly Dictionary<Home, LayeredWindow> homeWins = new Dictionary<Home, LayeredWindow>();
        private readonly Dictionary<Home, string> homeKeys = new Dictionary<Home, string>();
        private readonly Dictionary<string, Frame> homeArt = new Dictionary<string, Frame>();
        private LayeredWindow fx;
        private bool fxShown;
        private double lastFx;
        private readonly List<double[]> flakes = new List<double[]>();   // x, y, speed, size, phase
        private bool hidden;

        public Func<bool> BatterySaver = () => false;

        public WorldView(Func<bool> onTop) { this.onTop = onTop; }

        /// <summary>True while snow or effects are moving (the engine then keeps ticking fast).</summary>
        public bool Busy(World w) => w.Flakes || w.Raining || flakes.Count > 0 || w.Effects.Count > 0 || w.Treats.Exists(t => !t.Landed);

        public void Hide()
        {
            hidden = true;
            sky?.HideWindow(); skyKey = null;
            foreach (LayeredWindow h in homeWins.Values) h.HideWindow();
            homeKeys.Clear();
            fx?.HideWindow(); fxShown = false;
        }

        public void ReassertZOrder()
        {
            foreach (LayeredWindow h in homeWins.Values) h.ReassertZOrder();
            if (sky != null) DesktopZ.BehindApps(sky.Handle);
        }

        public void SetOnTop(bool v)
        {
            foreach (LayeredWindow h in homeWins.Values) h.SetOnTop(v);
            fx?.SetOnTop(v);
            homeKeys.Clear();
        }

        public LayeredWindow HomeWin(Home h) => homeWins.TryGetValue(h, out LayeredWindow w) ? w : null;
        public LayeredWindow Fx => fxShown ? fx : null;
        public LayeredWindow Sky => skyKey != null ? sky : null;
        /// <summary>She dragged the doggie bed by this many screen pixels / let go of it.</summary>
        public Action<Home, double> BedDragged;
        public Action<Home> BedDropped;
        /// <summary>She clicked her cottage (null: there's nothing in it yet, so it isn't clickable).</summary>
        public Action CottageClicked;

        private LayeredWindow MakeHome(Home h)
        {
            bool bed = h.Kind.Kind == "dog_bed";
            bool door = h.Kind.Kind == "cottage" && CottageClicked != null;
            var win = new LayeredWindow(!bed && !door) { Text = h.Kind.Name };
            if (door) { win.Cursor = System.Windows.Forms.Cursors.Hand; win.MouseClick += (s, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) CottageClicked?.Invoke(); }; }
            if (!bed) return win;
            int last = 0; bool down = false;
            win.MouseDown += (s, e) => { down = true; last = System.Windows.Forms.Cursor.Position.X; };
            win.MouseMove += (s, e) => { if (!down) return; int x = System.Windows.Forms.Cursor.Position.X; BedDragged?.Invoke(h, x - last); last = x; };
            win.MouseUp += (s, e) => { if (down) BedDropped?.Invoke(h); down = false; };
            return win;
        }

        public void Render(World w, PetContext ctx, Rectangle primary, double dpi, double now, double dt)
        {
            hidden = false;
            RenderSky(w, ctx, primary, dpi, now);
            RenderHomes(w, ctx, primary, dpi);
            RenderFx(w, ctx, primary, dpi, now, dt);
        }

        // ---- sun and moon ----

        private void RenderSky(World w, PetContext ctx, Rectangle primary, double dpi, double now)
        {
            if (!w.DayNightOn)
            {
                if (skyKey != null) { sky?.HideWindow(); skyKey = null; }
                return;
            }
            if (now - lastSky < 0.5 && skyKey != null) return;
            lastSky = now;
            if (sky == null)
            {
                sky = new LayeredWindow(true) { Text = w.MoonUp ? "Moon" : "Sun" };
                sky.SetOnTop(false);
            }
            SkyArt.Position(w, ctx.Screen, ctx.FloorY, out double x, out double y);
            int s = Math.Max(1, (int)Math.Round(3 * dpi));
            int cx = (int)Math.Round(primary.X + x * dpi), cy = (int)Math.Round(primary.Bottom - y * dpi);
            int phase = (int)(now * 2) % 6;
            string key = (w.MoonUp ? "m" : "s") + (w.Cloudy ? w.Outside.Kind : "") + phase + "|" + s;
            if (key != skyKey)
            {
                Frame f = SkyArt.Now(w, now);
                using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, s)) sky.SetContent(b, cx - b.Width / 2, cy - b.Height / 2);
                if (skyKey == null) DesktopZ.BehindApps(sky.Handle);
                skyKey = key;
            }
            else sky.MoveTo(cx - SkyArt.Size * s / 2, cy - SkyArt.Size * s / 2);
        }

        // ---- homes ----

        /// <summary>A home's picture; the sign has the time and weather written on it.</summary>
        public static Frame Picture(string kind, World w, DateTime t) => kind == "sign" ? SignArt.Draw(SpriteLibrary.LoadHome(kind), w, t) : SpriteLibrary.LoadHome(kind);

        private Frame HomeArt(string kind)
        {
            if (!homeArt.TryGetValue(kind, out Frame f)) { f = SpriteLibrary.LoadHome(kind); homeArt[kind] = f; }
            return f;
        }

        /// <summary>A home's picture with snow on its roof, and the season's lights or flowers along the top.</summary>
        public static Frame Decorated(Frame f, double snow, SeasonLook look, double t)
        {
            if (f == null) return null;
            int cap = snow > 0.6 ? 3 : snow > 0.25 ? 2 : snow > 0.05 ? 1 : 0;
            int pad = 3;
            int w = f.W, h = f.H + pad;
            var px = new uint[w * h];
            Array.Copy(f.Px, 0, px, pad * w, f.Px.Length);
            var tops = new int[w];
            for (int x = 0; x < w; x++)
            {
                tops[x] = -1;
                for (int y = pad; y < h; y++) if ((px[y * w + x] >> 24) > 200) { tops[x] = y; break; }
            }
            if (look.String.Length > 0)
            {
                // little lights along the top edge
                uint[] bulbs = look.String;
                for (int x = 2; x < w - 2; x += 5)
                    if (tops[x] >= 0 && tops[x] + 1 < h)
                    {
                        int i = (x / 5 + (look.Twinkle ? (int)(t * 2) % 60 : 0)) % bulbs.Length;
                        for (int k = 0; k < 4; k++) if ((tops[x] + 1 + k / 2) * w + x + k % 2 < px.Length && (px[(tops[x] + 1 + k / 2) * w + x + k % 2] >> 24) > 200) px[(tops[x] + 1 + k / 2) * w + x + k % 2] = bulbs[i];
                    }
            }
            for (int x = 0; x < w; x++)
            {
                if (tops[x] < 0 || cap == 0) continue;
                int c = cap + ((x * 7) % 5 == 0 ? 1 : 0);
                for (int k = 1; k <= c && tops[x] - k >= 0; k++) px[(tops[x] - k) * w + x] = k == c ? 0xFFDCEBFA : 0xFFFFFFFF;
            }
            return new Frame(w, h, px);
        }

        private void RenderHomes(World w, PetContext ctx, Rectangle primary, double dpi)
        {
            foreach (Home h in new List<Home>(homeWins.Keys))
                if (!w.Homes.Contains(h)) { homeWins[h].HideWindow(); homeWins[h].Dispose(); homeWins.Remove(h); homeKeys.Remove(h); }
            foreach (Home h in w.Homes)
            {
                if (h.Underwater || ctx.Shore != null && ctx.Shore.Flood >= 0.97)
                {
                    if (homeKeys.Remove(h)) homeWins[h].HideWindow();      // the club is drawn with the sea; the rest are behind it
                    continue;
                }
                if (!homeWins.TryGetValue(h, out LayeredWindow win))
                {
                    win = MakeHome(h);
                    win.SetOnTop(onTop());
                    homeWins[h] = win;
                }
                double s = Math.Max(1, h.Kind.Scale * dpi);
                int cap = w.SnowDepth > 0.6 ? 3 : w.SnowDepth > 0.25 ? 2 : w.SnowDepth > 0.05 ? 1 : 0;
                int blink = w.Look.Twinkle ? (int)(w.Now * 2) % Math.Max(1, w.Look.String.Length) : 0;
                int left = (int)Math.Round(primary.X + (h.X + (ctx.Shore?.Shift ?? 0)) * dpi - h.Kind.W * s / 2.0);      // slides by with the scenery
                double ground = ctx.FloorY + h.Lift + (ctx.Shore == null ? 0 : h.Kind.Kind == "cottage" || h.Kind.Kind == "birdhouse" ? Shore.CottageLane : Shore.HomeLane);
                int top = (int)Math.Round(primary.Bottom - ground * dpi) - (int)Math.Round((h.Kind.H + 3) * s);
                string look = (h.Kind.Kind == "sign" ? SignArt.Key(w, DateTime.Now) : "") + cap + "|" + w.Look.Key + blink + "|" + s + h.Flip, key = look + "|" + left + "," + top;
                if (homeKeys.TryGetValue(h, out string old))
                {
                    if (old == key) continue;
                    if (old.StartsWith(look + "|")) { win.MoveTo(left, top); homeKeys[h] = key; continue; }
                }
                Frame f = Decorated(h.Kind.Kind == "sign" ? SignArt.Draw(HomeArt("sign"), w, DateTime.Now) : HomeArt(h.Kind.Kind), w.SnowDepth, w.Look, w.Now);
                if (f == null) continue;
                if (h.Flip) f = Pix.Mirror(f);
                using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, s)) win.SetContent(b, left, top);
                homeKeys[h] = key;
            }
        }

        // ---- petals, leaves, hearts, colours, sparks, fireflies and fireworks ----

        private sealed class Mote { public double X, Y, VX, VY, Age, Life, Phase; public uint Color; public string Kind; }
        private readonly List<Mote> motes = new List<Mote>();
        private double nextBurst;

        private void Drift(World w, PetContext ctx, double top, double dt)
        {
            string kind = w.Look.Fall;
            uint[] colors = w.Look.FallColors;
            bool drifting = w.Drifting && (ctx.Shore == null || ctx.Shore.Place == WorldPlace.Beach);
            // The garden always has petals drifting down.
            if (!drifting && ctx.Shore != null && !w.Flakes && !w.Raining)
            {
                if (ctx.Shore.Place == WorldPlace.Garden) { drifting = true; kind = "petal"; colors = new uint[] { 0xFFFFCEDE, 0xFFFAAAC6, 0xFFFFF0F4 }; }
            }
            if (drifting && colors.Length > 0 && !(ctx.Shore != null && ctx.Shore.Flood > 0.3))
            {
                uint Pick() => colors[Rng.Source.Next(colors.Length)];
                double left = ctx.Screen.MinX, right = ctx.Screen.MaxX;
                if (kind == "firework")
                {
                    nextBurst -= dt;
                    if (nextBurst <= 0)
                    {
                        nextBurst = Rng.Range(1.2, 3.2);
                        double x = Rng.Range(left + 80, right - 80), y = ctx.FloorY + Rng.Range(190, 260), size = Rng.Range(55, 95);
                        uint a = Pick(), b = Pick();
                        for (int i = 0; i < 32; i++)
                        {
                            double turn = Math.PI * 2 * i / 16, v = size * (i < 16 ? 1 : 0.55);
                            motes.Add(new Mote { Kind = kind, X = x, Y = y, VX = Math.Cos(turn) * v, VY = Math.Sin(turn) * v, Life = Rng.Range(1.2, 1.7), Color = i < 16 ? a : b });
                        }
                    }
                }
                else if (motes.Count < (kind == "petal" ? 130 : 70) && Rng.Chance(dt * (kind == "firefly" ? 2.5 : kind == "spark" ? 9 : 7)))
                {
                    bool up = kind == "firefly" || kind == "spark";
                    motes.Add(new Mote { Kind = kind, X = Rng.Range(left, right), Y = up ? ctx.FloorY + Rng.Range(4, kind == "spark" ? 20 : 90) : top, VY = up ? Rng.Range(4, 10) * (kind == "spark" ? 5 : 1) : -Rng.Range(22, 44), Phase = Rng.Range(0, 6.28), Life = up ? Rng.Range(5, 11) : 60, Color = Pick() });
                }
            }
            for (int i = motes.Count - 1; i >= 0; i--)
            {
                Mote m = motes[i];
                m.Age += dt;
                if (m.Kind == "firework") { m.VX *= 1 - dt * 1.1; m.VY = m.VY * (1 - dt * 1.1) - 18 * dt; m.X += m.VX * dt; }
                else m.X += Math.Sin(m.Age * (m.Kind == "firefly" ? 0.8 : 1.5) + m.Phase) * 16 * dt;
                m.Y += m.VY * dt;
                if (m.Age > m.Life || m.Y > top || m.Y <= ctx.FloorY + 2) motes.RemoveAt(i);
            }
        }

        private static void DrawMote(Canvas cv, Mote m, int x, int y, int s)
        {
            uint Faded(double a) => (uint)(Math.Max(0, Math.Min(1, a)) * 255) << 24 | m.Color & 0xFFFFFF;
            bool turn = (int)(m.Age * 3 + m.Phase) % 2 == 0;
            switch (m.Kind)
            {
                case "petal": cv.Blend(x, y, turn ? 2 * s : s, turn ? s : 2 * s, Faded(0.95)); break;
                case "leaf": cv.Blend(x, y, 2 * s, 2 * s, Faded(1)); cv.Blend(turn ? x + 2 * s : x - s, y, s, s, Faded(1)); cv.Blend(x, y + 2 * s, s, s, Faded(0.7)); break;
                case "heart": cv.Blend(x, y, 2 * s, s, Faded(0.95)); cv.Blend(x + 3 * s, y, 2 * s, s, Faded(0.95)); cv.Blend(x, y + s, 5 * s, s, Faded(0.95)); cv.Blend(x + s, y + 2 * s, 3 * s, s, Faded(0.95)); cv.Blend(x + 2 * s, y + 3 * s, s, s, Faded(0.95)); break;
                case "powder": cv.Blend(x - s, y, 3 * s, 2 * s, Faded(0.45)); cv.Blend(x, y, s, s, Faded(0.95)); break;
                case "firefly":
                    double glow = Math.Max(0, Math.Sin(m.Age * 2.2 + m.Phase)) * Math.Min(1, m.Life - m.Age);
                    cv.Blend(x - s, y - s, 3 * s, 3 * s, Faded(glow * 0.3)); cv.Blend(x, y, s, s, Faded(glow)); break;
                default:      // a spark
                    int big = m.Kind == "firework" && m.Age < m.Life * 0.6 ? 2 * s : s;
                    cv.Blend(x, y, big, big, Faded(1.4 * (1 - m.Age / m.Life))); break;
            }
        }

        // ---- snow, hearts, confetti, treats ----

        private void RenderFx(World w, PetContext ctx, Rectangle primary, double dpi, double now, double dt)
        {
            // snowflakes live here (they're only decoration)
            double bandTop = ctx.FloorY + 300;
            foreach (Treat t in w.Treats) if (!t.Landed) bandTop = Math.Max(bandTop, Math.Min(ctx.Screen.MaxY, t.Y + 30));
            // Rain falls in the same list: size 0.
            if (w.Raining && flakes.Count < 160)
                for (double n = dt * 130; n > 0 && (n >= 1 || Rng.Chance(n)); n--)
                    flakes.Add(new[] { Rng.Range(ctx.Screen.MinX, ctx.Screen.MaxX), bandTop, Rng.Range(420, 560), 0, Rng.Range(0, 6.28) });
            if (w.Flakes && flakes.Count < 160)
            {
                int spawn = (int)(dt * 45) + (Rng.Chance(dt * 45 % 1) ? 1 : 0);
                for (int i = 0; i < spawn; i++)
                {
                    double x = Rng.Range(ctx.Screen.MinX, ctx.Screen.MaxX);
                    flakes.Add(new[] { x, bandTop, Rng.Range(28, 60), Rng.Chance(0.3) ? 2 : 1, Rng.Range(0, 6.28) });
                }
            }
            for (int i = flakes.Count - 1; i >= 0; i--)
            {
                double[] f = flakes[i];
                f[1] -= f[2] * dt;
                f[0] += f[3] == 0 ? -40 * dt : Math.Sin(now * 1.3 + f[4]) * 12 * dt;
                // Lands on the taskbar, or on a roof (an open window above the spot).
                if (f[1] <= ctx.FloorY + 2 + (ctx.Shore != null ? f[4] * 11 : 0) || w.Sheltered(f[0]) && f[1] < bandTop - 6) flakes.RemoveAt(i);
            }

            Drift(w, ctx, bandTop, dt);

            bool settled = w.SnowDepth > 0.01 && ctx.Shore == null;      // on the land it settles on the grass instead
            bool any = flakes.Count > 0 || motes.Count > 0 || w.Effects.Count > 0 || w.Treats.Count > 0 || settled;
            bool submerged = ctx.Shore != null && ctx.Shore.Flood > 0.3;
            if (submerged) any = w.Effects.Exists(e => e.Kind == "ink_splat" || e.Kind == "firefly");
            if (!any)
            {
                if (fxShown) { fx.HideWindow(); fxShown = false; }
                return;
            }
            if (now - lastFx < (BatterySaver() || !w.Snowing && w.Effects.Count == 0 && w.Treats.Count == 0 ? 1 / 12.0 : 1 / 20.0) && fxShown) return;
            lastFx = now;

            int s = Math.Max(1, (int)Math.Round(2 * dpi));
            int W = primary.Width;
            int floorPx = (int)Math.Round(ctx.FloorY * dpi);
            int H = (int)Math.Round((bandTop - ctx.FloorY) * dpi) + 4 * s;
            // Only as big as it needs to be: a heart over Zorro is a small picture, a snow shower is a wide one.
            int x0 = 0, drop = ctx.Shore == null ? 0 : (int)Math.Round((ctx.FloorY - ctx.Shore.SurfaceY + 10) * dpi);
            if (submerged) foreach (Effect e in w.Effects)
                if (e.Kind == "ink_splat" || e.Kind == "firefly")
                    drop = Math.Max(drop, (int)Math.Round((ctx.FloorY - e.Y + 20) * dpi));
            int cut = 0;
            if (!w.Flakes && !w.Raining && flakes.Count == 0 && motes.Count == 0 && !settled)
            {
                double l = double.MaxValue, r = double.MinValue, t = ctx.FloorY;
                foreach (Effect e in w.Effects) { int wide = e.Kind == "tussle" ? 70 : 8; l = Math.Min(l, e.X - wide); r = Math.Max(r, e.X + wide); t = Math.Max(t, e.Y + wide); }
                foreach (Treat e in w.Treats) { l = Math.Min(l, e.X); r = Math.Max(r, e.X); t = Math.Max(t, e.Y); }
                x0 = Math.Max(0, (int)((l - 24) * dpi));
                W = Math.Max(1, Math.Min(primary.Width, (int)((r + 24) * dpi)) - x0);
                if (!submerged)
                {
                    int tall = (int)Math.Round((t - ctx.FloorY + 40) * dpi) + 4 * s;
                    cut = Math.Max(0, H - tall); H = Math.Min(H, tall);
                }
            }
            var cv = new Canvas(W, H + drop);
            int Y(double ptY) => H - 4 * s - (int)Math.Round((ptY - ctx.FloorY) * dpi);
            int X(double ptX) => (int)Math.Round(ptX * dpi) - x0;

            // settled snow along the taskbar (not under windows or the icons)
            if (settled)
            {
                int depth = Math.Max(1, (int)Math.Round((1 + 3 * w.SnowDepth))) * s;
                for (int x = 0; x < W; x += s)
                {
                    double ptx = x / dpi;
                    if (w.Sheltered(ptx)) continue;
                    int bump = ((x / s) * 37 % 7 == 0) ? s : 0;
                    int d = depth + bump;
                    cv.Fill(x, H - 4 * s - d + s, s, d, 0xFFFFFFFF);
                    cv.Fill(x, H - 4 * s + s - 1, s, 1, 0xFFDCEBFA);
                }
            }
            foreach (double[] f in flakes)
            {
                if (f[3] == 0) { cv.Blend(X(f[0]), Y(f[1]) - 4 * s, Math.Max(1, s / 2), 4 * s, 0xB48CC8F5); continue; }
                int sz = (int)f[3] * s / 2 + s / 2;
                cv.Blend(X(f[0]), Y(f[1]), Math.Max(1, sz), Math.Max(1, sz), 0xE6FFFFFF);
            }
            foreach (Mote m in motes) DrawMote(cv, m, X(m.X), Y(m.Y), s);
            foreach (Treat t in w.Treats)
            {
                if (!Pix.Treats.TryGetValue(t.Food, out Frame tf)) continue;
                cv.Blit(tf, X(t.X) - tf.W * s / 2, Y(t.Y) - tf.H * s, s);
            }
            foreach (Effect e in w.Effects)
            {
                if (submerged && e.Kind != "ink_splat" && e.Kind != "firefly") continue;
                byte fade = (byte)Math.Max(0, Math.Min(255, 255 * (1 - Math.Max(0, e.Age - e.Life * 0.6) / (e.Life * 0.4))));
                if (e.Kind == "heart") cv.Blit(Pix.Heart, X(e.X) - Pix.Heart.W * s / 2, Y(e.Y), s, fade);
                else if (e.Kind == "water_heart") cv.Blit(Pix.WaterHeart, X(e.X) - Pix.WaterHeart.W * s / 2, Y(e.Y), s, fade);
                else if (e.Kind == "dust" || e.Kind == "z" || e.Kind == "drop" || e.Kind == "puddle" || e.Kind == "sparkle" || e.Kind == "ink_splat" || e.Kind == "firefly" || Family.Props.Contains(e.Kind))
                {
                    Frame f = SpriteLibrary.Prop(e.Kind == "coin" ? "coin_" + (int)(e.Age * 14) % 4 : e.Kind == "tussle" ? "tussle_" + (int)(e.Age * 11) % 4 : e.Kind);
                    if (e.Kind == "tussle") fade = 255;
                    if (f != null) cv.Blit(f, X(e.X) - f.W * s / 2, Y(e.Y) - f.H * s / 2, s, e.Kind == "puddle" ? (byte)(fade * 0.85) : fade);
                }
                else if (e.Kind == "confetti")
                {
                    uint c = Pix.ConfettiColors[e.Hue % Pix.ConfettiColors.Length];
                    bool tall = ((int)(e.Age * 6) + e.Hue) % 2 == 0;
                    cv.Fill(X(e.X), Y(e.Y), tall ? s : s * 2, tall ? s * 2 : s, c);
                }
            }
            if (fx == null)
            {
                fx = new LayeredWindow(true) { Text = "Snow" };
                fx.SetOnTop(onTop());
            }
            using (Bitmap b = cv.ToBitmap()) fx.SetContent(b, primary.X + x0, primary.Bottom - floorPx - H + 4 * s);
            fxShown = true;
        }

        public void Dispose()
        {
            sky?.HideWindow(); sky?.Dispose();
            foreach (LayeredWindow h in homeWins.Values) { h.HideWindow(); h.Dispose(); }
            homeWins.Clear();
            fx?.HideWindow(); fx?.Dispose();
        }
    }
}
