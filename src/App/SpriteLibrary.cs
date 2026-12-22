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
            LoadPerson(Arpita.Id); LoadPerson(Manav.Id);
            foreach (string id in Family.Ids) LoadPerson(id);
            foreach (var kv in ExtraLooks())
            {
                if (!palettes.TryGetValue(kv.Key, out var mine)) palettes[kv.Key] = mine = new Dictionary<string, Dictionary<uint, uint>> { ["default"] = new Dictionary<uint, uint>() };
                foreach (var look in Json.Obj(kv.Value)) mine[look.Key] = ColorMap(look.Value);
            }
        }

        /// <summary>The registry (characters.json) is embedded in the exe. Load it before anything uses the roster.</summary>
        public static void LoadRegistry()
        {
            if (Registry.All.Count > 0) return;
            Registry.Load(ReadText("characters.json"));
            Registry.AddToRoster();
            Personality.Load(ReadText("Art.personality.json"));
            Seasons.Load(ReadText("Art.seasons.json"));
            Feeds.Load(ReadText("Art.feeds.json"));
            PetChat.Load(ReadText("Art.chat.json"));
            Weather.Load(ReadText("Art.weather.json"));
            Looks.Extra[Arpita.Id] = new List<string>(Arpita.Outfits);
            Looks.Extra[Manav.Id] = new List<string>(Manav.Outfits);
            foreach (var kv in Family.Outfits) Looks.Extra[kv.Key] = new List<string>(kv.Value);
            Family.Load(ReadText("Art.family.json"));
            Wonders.Load(ReadText("Art.wonders.json"));
            foreach (var kv in ExtraLooks()) Looks.Extra[kv.Key] = new List<string>(Json.Obj(kv.Value).Keys);
        }

        /// <summary>A person's outfits are pictures of their own (the same face in each: tools/arpita_art.py, manav_art.py), not colour swaps.</summary>
        private void LoadPerson(string id)
        {
            var meta = Json.Obj(Json.Parse(ReadText("Art." + id + ".json")));
            var looks = palettes[id] = new Dictionary<string, Dictionary<uint, uint>>();
            foreach (var o in Json.Obj(Json.Get(meta, "outfits")))
            {
                looks[o.Key] = new Dictionary<uint, uint>();
                outfits[id + "|" + o.Key] = Json.Str(o.Value) + "-";
            }
            sets[id] = Outfit(id, "default");
        }
        // Loaded when somebody first puts it on: there are a lot of them.
        private readonly Dictionary<string, string> outfits = new Dictionary<string, string>();
        private SpriteSet Outfit(string id, string look)
        {
            string key = id + "|" + look;
            if (skinned.TryGetValue(key, out SpriteSet set)) return set;
            if (!outfits.TryGetValue(key, out string prefix)) return null;
            set = LoadDog(id, null, prefix);
            set.Add("run", new Clip(set.Get("walk").Frames, 0.09));
            return skinned[key] = set;
        }

        // skins.json: the looks every animal has on top of the ones in its own json.
        private static Dictionary<string, object> ExtraLooks() => Json.Obj(Json.Parse(ReadText("Art.skins.json")));

        private static Dictionary<uint, uint> ColorMap(object o)
        {
            var map = new Dictionary<uint, uint>();
            var m = Json.Obj(o);
            if (m != null) foreach (var c in m) map[HexColor(c.Key)] = HexColor(Json.Str(c.Value));
            return map;
        }

        /// <summary>Its picture wearing a particular look, whatever it has on now.</summary>
        public void DrawPortraitAs(Graphics g, string id, string skin, RectangleF box, double time, int maxScale)
        {
            Func<string, string> now = SkinOf;
            SkinOf = _ => skin;
            try { DrawPortrait(g, id, box, time, maxScale); } finally { SkinOf = now; }
        }

        // These variants have their own drawings, including the heart antlers and wool stages.
        public SpriteSet Variant(string id, string variant)
        {
            if (string.IsNullOrEmpty(variant) || variant == "default") return Get(id);
            string skin = id == "boop" ? SkinOf(id) ?? "default" : "default";       // shorn or not, her wool keeps its colour; Inky hides in the colours of what's behind him
            string key = id + "|art|" + variant + "|" + skin;
            if (!skinned.TryGetValue(key, out SpriteSet set))
            {
                set = LoadDog(id, null, variant + "-");
                if (skin != "default" && palettes.TryGetValue(id, out var all) && all.TryGetValue(skin, out var map)) set = set.Recolored(map);
                skinned[key] = set;
            }
            return set;
        }

        public SpriteSet Get(string id)
        {
            if (!sets.TryGetValue(id, out SpriteSet s)) return sets["olly"];
            if (!palettes.TryGetValue(id, out var skins)) return s;
            string skin = SkinOf(id) ?? "default";
            if (!skins.ContainsKey(skin)) skin = "default";
            if (id == "teddy" && skin != "default") return Variant(id, skin);
            string key = id + "|" + skin;
            if (outfits.ContainsKey(key)) return Outfit(id, skin);
            if (!skinned.TryGetValue(key, out SpriteSet set))
            {
                set = skins.TryGetValue(skin, out var map) ? s.Recolored(map) : s;
                skinned[key] = set;
            }
            return set;
        }

        // ---------- Dogs and Atlas: PNG sheets embedded in the exe ----------

        private static SpriteSet LoadDog(string name, Dictionary<string, Dictionary<string, Dictionary<uint, uint>>> palettes = null, string prefix = "")
        {
            var meta = Json.Obj(Json.Parse(ReadText("Art." + name + ".json")));
            var pals = Json.Obj(Json.Get(meta, "palettes"));
            if (pals != null && palettes != null)
            {
                var skins = new Dictionary<string, Dictionary<uint, uint>>();
                foreach (var kv in pals)
                {
                    skins[kv.Key] = ColorMap(kv.Value);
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
            if (Json.Get(meta, "crowns") is System.Collections.IEnumerable crowns) foreach (object c in crowns) Hats.Crowns.Add(HexColor(Json.Str(c)));
            var anims = Json.Obj(Json.Get(meta, "anims"));
            foreach (string clip in anims.Keys)
            {
                var a = Json.Obj(Json.Get(anims, clip));
                if (a == null) continue;
                Frame strip = ReadPng("Art." + name + "." + prefix + clip + ".png");
                if (strip == null) continue;
                int count = Math.Max((int)(Json.Num(Json.Get(a, "frames")) ?? 1), strip.H == ch ? strip.W / cw : 1);          // (Papa's outfits take turns: a longer strip)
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

        internal static Frame ReadPng(string suffix)
        {
            try
            {
                using (Stream s = Resource(suffix))
                using (var bmp = new Bitmap(s)) return FromBitmap(bmp);
            }
            catch (FileNotFoundException) { return null; }
        }

        private static readonly Dictionary<string, Frame> props = new Dictionary<string, Frame>();
        /// <summary>One of the dogs' things: ball, stick, toy, poop_big, cloud_0, z, dust...</summary>
        public static Frame Prop(string name)
        {
            if (!props.TryGetValue(name, out Frame f)) props[name] = f = ReadPng("Art.dogprops." + name + ".png");
            return f;
        }

        // Swimming animals tilt up and down: the frame turned about the middle of the body, with room around it.
        public const int TurnPad = 12;
        private const double TurnStep = 0.12;
        private readonly Dictionary<Frame, Dictionary<int, Frame>> turned = new Dictionary<Frame, Dictionary<int, Frame>>();

        /// <summary>Nose up (+) or down (-), in small steps. Returns the same frame (no padding) when it's level.</summary>
        public Frame Turned(Frame f, double angle, int[] body)
        {
            int step = (int)Math.Round(angle / TurnStep);
            if (step == 0) return f;
            if (!turned.TryGetValue(f, out var byStep)) turned[f] = byStep = new Dictionary<int, Frame>();
            if (byStep.TryGetValue(step, out Frame done)) return done;
            int w = f.W + 2 * TurnPad, h = f.H + 2 * TurnPad;
            var px = new uint[w * h];
            double cx = body[0] + body[2] / 2.0, cy = body[1] + body[3] / 2.0, cos = Math.Cos(step * TurnStep), sin = Math.Sin(step * TurnStep);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double dx = x + 0.5 - TurnPad - cx, dy = y + 0.5 - TurnPad - cy;
                    int sx = (int)Math.Floor(cx + dx * cos - dy * sin), sy = (int)Math.Floor(cy + dx * sin + dy * cos);
                    if (sx >= 0 && sy >= 0 && sx < f.W && sy < f.H) px[y * w + x] = f.Px[sy * f.W + sx];
                }
            return byStep[step] = new Frame(w, h, px);
        }

        /// <summary>An animal's picture right now: dry and tilted if it's in the water, turned the way it faces, hat on at
        /// Christmas. ax and ground: where its feet are in the picture (pixels from the left and from the top).</summary>
        public Frame Pose(DesktopPet p, string hat, out double ax, out double ground)
        {
            Frame f = p.CurrentFrame;
            SpriteSet set = p.Sprites;
            ax = set.Anchor(f, p.FacingRight);
            ground = set.GroundRow + 1;
            if (p.InWorld && Shore.InWater(p))
            {
                int[] body = Dry.Body(set, p.CurrentClip);
                f = Dry.Of(f);
                Frame t = Turned(f, p.Pitch, body);
                if (!ReferenceEquals(t, f)) { f = t; ax += TurnPad; ground += TurnPad; }
            }
            f = Oriented(f, p.FacingRight);
            if (hat != "") { f = Hats.Wear(f, p, hat, out int pad); ground += pad; }
            return f;
        }

        /// <summary>A home's art (doggie bed, cat tree, Club Arpita...), or null if missing.</summary>
        private static Dictionary<string, object> wonderSizes;
        /// <summary>One frame of a little wonder (tools/wonders_art.py), see-through by quarters.</summary>
        public static Canvas Wonder(string art, int frame, bool flip, int quarters)
        {
            if (wonderSizes == null) wonderSizes = Json.Obj(Json.TryParse(ReadText("Art.wonders_sizes.json"))) ?? new Dictionary<string, object>();
            Frame f = ReadPng("Art.wonders." + art + ".png"); var size = Json.Arr(Json.Get(wonderSizes, art));
            if (f == null || size == null) return null;
            int w = (int)(Json.Num(size[0]) ?? 1), n = (int)(Json.Num(size[2]) ?? 1); frame = Math.Max(0, Math.Min(n - 1, frame));
            var c = new Canvas(w, f.H);
            for (int y = 0; y < f.H; y++) for (int x = 0; x < w; x++) { uint p = f.Px[y * f.W + frame * w + (flip ? w - 1 - x : x)]; c.Px[y * w + x] = quarters >= 4 ? p : (p & 0xFFFFFF) | ((p >> 24) * (uint)Math.Max(0, quarters) / 4) << 24; }
            return c;
        }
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
