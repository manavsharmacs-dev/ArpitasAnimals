using System;
using System.Collections.Generic;

namespace ArpitaCore
{
    /// <summary>One picture: 0xAARRGGBB pixels, row 0 = top, facing RIGHT.</summary>
    public sealed class Frame
    {
        public readonly int W, H;
        public readonly uint[] Px;
        public Frame(int w, int h, uint[] px)
        {
            if (w <= 0 || h <= 0 || px == null || px.Length != w * h) throw new ArgumentException("bad frame size");
            W = w; H = h; Px = px;
        }

        /// <summary>Bounding box of the non-transparent pixels (x, y, w, h), or null if empty.</summary>
        public int[] OpaqueBounds()
        {
            int minX = W, minY = H, maxX = -1, maxY = -1;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if ((Px[y * W + x] >> 24) != 0)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            return maxX < 0 ? null : new[] { minX, minY, maxX - minX + 1, maxY - minY + 1 };
        }
    }

    /// <summary>An animation: frames shown one after another.</summary>
    public sealed class Clip
    {
        public readonly Frame[] Frames;
        public readonly double SecondsPerFrame;
        public Clip(Frame[] frames, double secondsPerFrame)
        {
            if (frames == null || frames.Length == 0) throw new ArgumentException("clip needs frames");
            Frames = frames;
            SecondsPerFrame = Math.Max(0.02, secondsPerFrame);
        }

        public int IndexAt(double t) => (int)(Math.Max(0, t) / SecondsPerFrame) % Frames.Length;
        public Frame At(double t) => Frames[IndexAt(t)];
    }

    /// <summary>All of one animal's animations. Standard names: idle, walk, run, sleep;
    /// optional: sit, fly, wag. Missing ones fall back to idle/walk.</summary>
    public sealed class SpriteSet
    {
        private readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();


        /// <summary>A skin: the same frames with exact colours swapped (ARGB → ARGB). Geometry, anchors
        /// and timings are identical, so switching skins never changes position or animation.</summary>
        public SpriteSet Recolored(IDictionary<uint, uint> map)
        {
            var set = new SpriteSet { GroundRow = GroundRow, AnchorX = AnchorX };
            var done = new Dictionary<Frame, Frame>();
            foreach (var kv in clips)
            {
                var frames = new Frame[kv.Value.Frames.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    Frame f = kv.Value.Frames[i];
                    if (!done.TryGetValue(f, out Frame g))
                    {
                        var px = (uint[])f.Px.Clone();
                        for (int p = 0; p < px.Length; p++)
                            if ((px[p] >> 24) != 0 && map.TryGetValue(px[p] | 0xFF000000u, out uint to)) px[p] = to;
                        g = new Frame(f.W, f.H, px);
                        done[f] = g;
                    }
                    frames[i] = g;
                }
                set.Add(kv.Key, new Clip(frames, kv.Value.SecondsPerFrame));
            }
            return set;
        }

        /// <summary>Row (from the top) of the frame where the feet touch the ground.</summary>
        public int GroundRow;
        /// <summary>Column of the animal's centre (feet) when facing right; NaN = middle of the frame.</summary>
        public double AnchorX = double.NaN;

        /// <summary>Anchor column for a frame, accounting for facing direction.</summary>
        public double Anchor(Frame f, bool facingRight)
        {
            double a = double.IsNaN(AnchorX) ? f.W / 2.0 : AnchorX;
            return facingRight ? a : f.W - a;
        }

        public SpriteSet Add(string name, Clip clip) { clips[name] = clip; return this; }
        public bool Has(string name) => clips.ContainsKey(name);

        public Clip Get(string name)
        {
            if (clips.TryGetValue(name, out Clip c)) return c;
            if (name == "run" && clips.TryGetValue("walk", out c)) return c;
            if (name == "fly" && clips.TryGetValue("run", out c)) return c;
            if (name == "fly" && clips.TryGetValue("walk", out c)) return c;
            if (clips.TryGetValue("idle", out c)) return c;
            foreach (Clip any in clips.Values) return any;
            throw new InvalidOperationException("sprite set is empty");
        }

    }
}
