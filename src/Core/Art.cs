using System;
using System.Collections.Generic;
using OllyCore;
using QuackyArt;

namespace ArpitaCore
{
    /// <summary>Builds sprite sets for the animals whose art is drawn in code
    /// (Olly and Quacky). Zorro and Bruno's PNG sheets are loaded by the Windows app.</summary>
    public static class Art
    {
        // ---------- Olly (from his own renderer) ----------

        public static SpriteSet Olly()
        {
            var set = new SpriteSet { GroundRow = 50 };
            Frame open = OllyPose(0, false, false, Mouth.Smile);
            Frame blink = OllyPose(0, false, true, Mouth.Smile);
            set.Add("idle", new Clip(new[] { open, open, open, open, open, blink }, 0.4));
            set.Add("sit", new Clip(new[] { open, open, open, blink }, 0.5));
            var walk = new Frame[4];
            for (int i = 0; i < 4; i++) walk[i] = OllyPose(i * Math.PI / 2, true, false, Mouth.Smile);
            set.Add("walk", new Clip(walk, 0.15));
            set.Add("run", new Clip(walk, 0.08));
            Frame sleep = OllyPose(0, false, true, Mouth.Flat);
            set.Add("sleep", new Clip(new[] { sleep }, 1.0));
            return set;
        }

        /// <summary>Olly standing on the ground (same pose maths as his physics' grounded pose).</summary>
        private static Frame OllyPose(double walkPhase, bool walking, bool blink, Mouth mouth)
        {
            var tips = new Vec[4];
            foreach (Limb l in LimbInfo.All)
            {
                double side = LimbInfo.Side(l);
                double ph = walkPhase + (side > 0 ? Math.PI : 0);
                Vec off;
                if (LimbInfo.IsHand(l)) off = new Vec(side * 3 + (walking ? -Math.Sin(ph) * 3 : 0), -17);
                else off = walking ? new Vec(side * 1 + Math.Sin(ph) * 2.5, -8 + Math.Max(0, Math.Cos(ph)) * 2) : new Vec(side * 1, -8);
                tips[(int)l] = LimbInfo.JointPx(l) + off;
            }
            uint[] px = OllySprite.Render(tips, new SpriteFace { Blink = blink, Mouth = mouth });
            return new Frame(OllySprite.Size, OllySprite.Size, px);
        }

        // ---------- Quacky (from his pixel-art text frames) ----------

        public static SpriteSet Quacky()
        {
            var set = new SpriteSet { GroundRow = 15 };
            set.Add("idle", DuckClip(DuckAnimation.Idle, 1));
            set.Add("walk", DuckClip(DuckAnimation.Walk, 1));
            set.Add("run", DuckClip(DuckAnimation.Walk, 0.5));
            set.Add("fly", DuckClip(DuckAnimation.Fly, 1));
            set.Add("sleep", DuckClip(DuckAnimation.Sleep, 1));
            set.Add("talk", DuckClip(DuckAnimation.Talk, 1));
            return set;
        }

        private static Clip DuckClip(DuckAnimation a, double speed)
        {
            PixelSprites.Clip c = PixelSprites.Clips[a];
            var frames = new Frame[c.Frames.Length];
            for (int i = 0; i < frames.Length; i++) frames[i] = FromText(c.Frames[i], PixelSprites.Palette);
            return new Clip(frames, c.SecondsPerFrame * speed);
        }

        public static Frame FromText(string[] rows, Dictionary<char, uint> palette)
        {
            int w = 0;
            foreach (string r in rows) w = Math.Max(w, r.Length);
            var px = new uint[w * rows.Length];
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    px[y * w + x] = palette.TryGetValue(rows[y][x], out uint c) ? c : 0;
            return new Frame(w, rows.Length, px);
        }

        // ---------- Helpers ----------

        /// <summary>Mirror a frame horizontally (animals face right in the art).</summary>
        public static Frame Mirror(Frame f)
        {
            var px = new uint[f.Px.Length];
            for (int y = 0; y < f.H; y++)
                for (int x = 0; x < f.W; x++)
                    px[y * f.W + x] = f.Px[y * f.W + (f.W - 1 - x)];
            return new Frame(f.W, f.H, px);
        }

        /// <summary>Cuts a horizontal strip of equal cells (PNG sprite sheets) into frames.</summary>
        public static Frame[] Cells(Frame strip, int cellW, int cellH, int count)
        {
            var frames = new List<Frame>();
            for (int i = 0; i < count && (i + 1) * cellW <= strip.W; i++)
            {
                var px = new uint[cellW * cellH];
                for (int y = 0; y < cellH && y < strip.H; y++)
                    Array.Copy(strip.Px, y * strip.W + i * cellW, px, y * cellW, cellW);
                frames.Add(new Frame(cellW, cellH, px));
            }
            return frames.ToArray();
        }
    }
}
