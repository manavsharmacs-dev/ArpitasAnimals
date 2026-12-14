using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using ArpitaCore;
using OllyCore;

namespace ArpitaApp
{
    /// <summary>Loads every animal's sprites once, and turns frames into bitmaps (cached).</summary>
    internal sealed class SpriteLibrary : IDisposable
    {
        private readonly Dictionary<string, SpriteSet> sets = new Dictionary<string, SpriteSet>();
        private readonly Dictionary<string, Bitmap> bitmaps = new Dictionary<string, Bitmap>();
        private readonly Dictionary<string, int[]> portraitBounds = new Dictionary<string, int[]>();
        private readonly Dictionary<Frame, Frame> mirrored = new Dictionary<Frame, Frame>();

        // Skins: colour maps per animal (from its sprite json) and the recoloured sets, built once on first use.
        private readonly Dictionary<string, Dictionary<string, Dictionary<uint, uint>>> palettes = new Dictionary<string, Dictionary<string, Dictionary<uint, uint>>>();
        private readonly Dictionary<string, SpriteSet> skinned = new Dictionary<string, SpriteSet>();

        /// <summary>Which skin each animal wears (the app points this at the saved settings).</summary>
        public Func<string, string> SkinOf = id => "default";

        public SpriteLibrary()
        {
            sets["olly"] = Art.Olly();
            sets["quacky"] = Art.Quacky();
            sets["zorro"] = LoadDog("zorro");
            sets["bruno"] = LoadDog("bruno");
            sets["atlas"] = LoadDog("atlas", palettes);
            // New companions from the registry: every implemented one has a sprite sheet like the dogs'.
            foreach (CompanionSpec spec in Registry.All.Values)
                if (spec.Implemented && !sets.ContainsKey(spec.Id))
                {
                    try { sets[spec.Id] = LoadDog(spec.Id, palettes); }
                    catch (Exception ex) { Log.Write("Couldn't load art for " + spec.Id + ": " + ex.Message); }
                }
        }

        /// <summary>The registry (characters.json) is embedded in the exe. Load it before anything uses the roster.</summary>
        public static void LoadRegistry()
        {
            if (Registry.All.Count > 0) return;
            Registry.Load(ReadText("characters.json"));
            Registry.AddToRoster();
        }

        public SpriteSet Get(string id)
        {
            if (!sets.TryGetValue(id, out SpriteSet s)) return sets["olly"];
            if (!palettes.TryGetValue(id, out var skins)) return s;
            string skin = SkinOf(id) ?? "default";
            if (!skins.ContainsKey(skin)) skin = "default";
            string key = id + "|" + skin;
            if (!skinned.TryGetValue(key, out SpriteSet set))
            {
                set = skins.TryGetValue(skin, out var map) ? s.Recolored(map) : s;
                skinned[key] = set;
            }
            return set;
        }

        // ---------- Dogs and Atlas: PNG sheets embedded in the exe ----------

        private static SpriteSet LoadDog(string name, Dictionary<string, Dictionary<string, Dictionary<uint, uint>>> palettes = null)
        {
            var meta = Json.Obj(Json.Parse(ReadText("Art." + name + ".json")));
            var pals = Json.Obj(Json.Get(meta, "palettes"));
            if (pals != null && palettes != null)
            {
                var skins = new Dictionary<string, Dictionary<uint, uint>>();
                foreach (var kv in pals)
                {
                    var map = new Dictionary<uint, uint>();
                    var m = Json.Obj(kv.Value);
                    if (m != null) foreach (var c in m) map[HexColor(c.Key)] = HexColor(Json.Str(c.Value));
                    skins[kv.Key] = map;
                }
                palettes[name] = skins;
            }
            int cw = (int)(Json.Num(Json.Get(meta, "cellW")) ?? 60);
            int ch = (int)(Json.Num(Json.Get(meta, "cellH")) ?? 50);
            var set = new SpriteSet
            {
                GroundRow = (int)(Json.Num(Json.Get(meta, "groundY")) ?? ch - 2),
                AnchorX = Json.Num(Json.Get(meta, "anchorX")) ?? cw / 2.0,
            };
            var anims = Json.Obj(Json.Get(meta, "anims"));
            foreach (string clip in anims.Keys)
            {
                var a = Json.Obj(Json.Get(anims, clip));
                if (a == null) continue;
                Frame strip = ReadPng("Art." + name + "." + clip + ".png");
                if (strip == null) continue;
                int count = (int)(Json.Num(Json.Get(a, "frames")) ?? 1);
                double spf = Json.Num(Json.Get(a, "seconds")) ?? 0.2;
                Frame[] frames = Art.Cells(strip, cw, ch, count);
                if (frames.Length > 0) set.Add(clip, new Clip(frames, spf));
            }
            return set;
        }

        private static uint HexColor(string hex) =>
            0xFF000000u | uint.Parse((hex ?? "000000").TrimStart('#'), System.Globalization.NumberStyles.HexNumber);

        private static Stream Resource(string suffix)
        {
            Assembly asm = typeof(SpriteLibrary).Assembly;
            foreach (string n in asm.GetManifestResourceNames())
                if (n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return asm.GetManifestResourceStream(n);
            throw new FileNotFoundException("Missing embedded art: " + suffix);
        }

        private static string ReadText(string suffix)
        {
            using (var r = new StreamReader(Resource(suffix))) return r.ReadToEnd();
        }

        private static Frame ReadPng(string suffix)
        {
            try
            {
                using (Stream s = Resource(suffix))
                using (var bmp = new Bitmap(s)) return FromBitmap(bmp);
            }
            catch (FileNotFoundException) { return null; }
        }

        /// <summary>A home's art (doggie bed, cat tree, Club Arpita...), or null if missing.</summary>
        public static Frame LoadHome(string kind) => ReadPng("Art.homes." + kind + ".png");

        public static Frame FromBitmap(Bitmap src)
        {
            using (var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp)) g.DrawImageUnscaled(src, 0, 0);
                var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    var px = new uint[bmp.Width * bmp.Height];
                    var row = new int[bmp.Width];
                    for (int y = 0; y < bmp.Height; y++)
                    {
                        Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, bmp.Width);
                        for (int x = 0; x < bmp.Width; x++) px[y * bmp.Width + x] = unchecked((uint)row[x]);
                    }
                    return new Frame(bmp.Width, bmp.Height, px);
                }
                finally { bmp.UnlockBits(data); }
            }
        }

        // ---------- Bitmaps ----------

        public Frame Oriented(Frame f, bool facingRight)
        {
            if (facingRight) return f;
            if (!mirrored.TryGetValue(f, out Frame m)) { m = Art.Mirror(f); mirrored[f] = m; }
            return m;
        }

        /// <summary>1:1 bitmap of a frame (cached). Draw it scaled with nearest-neighbour.</summary>
        public Bitmap Raw(Frame f)
        {
            string key = "raw:" + RuntimeHelpers(f);
            if (bitmaps.TryGetValue(key, out Bitmap b)) return b;
            b = ToBitmap(f.Px, f.W, f.H, 1);
            bitmaps[key] = b;
            return b;
        }

        private static string RuntimeHelpers(Frame f) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(f).ToString();

        /// <summary>Nearest-neighbour scaled bitmap (not cached; the caller owns it).</summary>
        public static Bitmap ToBitmap(uint[] px, int w, int h, double scale)
        {
            int outW = Math.Max(1, (int)Math.Round(w * scale));
            int outH = Math.Max(1, (int)Math.Round(h * scale));
            var bmp = new Bitmap(outW, outH, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, outW, outH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                var row = new int[outW];
                var srcX = new int[outW];
                for (int x = 0; x < outW; x++) srcX[x] = Math.Min(w - 1, (int)(x / scale));
                for (int y = 0; y < outH; y++)
                {
                    int sy = Math.Min(h - 1, (int)(y / scale));
                    for (int x = 0; x < outW; x++) row[x] = unchecked((int)px[sy * w + srcX[x]]);
                    Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, outW);
                }
            }
            finally { bmp.UnlockBits(data); }
            return bmp;
        }

        /// <summary>The union of the opaque area of an animal's idle frames, for framing portraits.</summary>
        public int[] PortraitBounds(string id)
        {
            if (portraitBounds.TryGetValue(id, out int[] b)) return b;
            Clip idle = Get(id).Get("idle");
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            foreach (Frame f in idle.Frames)
            {
                int[] o = f.OpaqueBounds();
                if (o == null) continue;
                minX = Math.Min(minX, o[0]); minY = Math.Min(minY, o[1]);
                maxX = Math.Max(maxX, o[0] + o[2]); maxY = Math.Max(maxY, o[1] + o[3]);
            }
            b = maxX < 0 ? new[] { 0, 0, idle.Frames[0].W, idle.Frames[0].H } : new[] { minX, minY, maxX - minX, maxY - minY };
            portraitBounds[id] = b;
            return b;
        }

        /// <summary>Draws an animal's idle animation fitted into `box` (integer pixel scale,
        /// bottom-aligned, centred). `maxScale` caps how big it gets.</summary>
        public void DrawPortrait(Graphics g, string id, RectangleF box, double time, int maxScale = 99, string clip = "idle", bool facingRight = true)
        {
            Frame f = Oriented(Get(id).Get(clip).At(time), facingRight);
            int[] b = PortraitBounds(id);
            int bx = facingRight ? b[0] : f.W - b[0] - b[2];
            // Whole-number scaling keeps pixel art crisp; small boxes use the exact fit instead
            // so big sprites (Olly, Bruno) still fill their card.
            double fit = Math.Min(box.Width / b[2], box.Height / b[3]);
            float scale = (float)(fit >= 2 ? Math.Min(maxScale, Math.Floor(fit)) : Math.Min(maxScale, fit));
            float w = b[2] * scale, h = b[3] * scale;
            float x = box.X + (box.Width - w) / 2, y = box.Bottom - h;
            var src = new RectangleF(bx, b[1], b[2], b[3]);
            g.DrawImage(Raw(f), new RectangleF((float)Math.Round(x), (float)Math.Round(y), w, h), src, GraphicsUnit.Pixel);
        }

        public void Dispose()
        {
            foreach (Bitmap b in bitmaps.Values) b.Dispose();
            bitmaps.Clear();
        }
    }
}
