using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>Where each animal may go.</summary>
    public enum Habitat
    {
        /// <summary>Never goes in the water.</summary>
        Land,
        /// <summary>Lives on land, sometimes floats on the surface.</summary>
        Paddler,
        /// <summary>Lives on land, swims on and under the water.</summary>
        Diver,
        /// <summary>Never leaves the water.</summary>
        Swimmer,
    }

    /// <summary>
    /// The land and water on the desktop. Looking from the front: her desktop, then a strip of land where
    /// the animals live (with their homes), then a parallel strip of water in front of it, just above the
    /// taskbar. The go-down button makes that water rise until it floods the screen and we're underwater
    /// at the seabed, where Club Arpita is; the same button drains it again. The land stays behind the
    /// water the whole time, so nobody on it gets wet.
    ///
    /// Same rules as mac/Sources/OceanWorld.swift: change both together.
    /// Pure rules, no drawing. Units: points, y up, origin bottom-left of the screen, like the rest of Core.
    /// When PetContext.Shore is null the animals simply live on the taskbar, as before.
    /// </summary>
    public sealed class Shore
    {
        public static Habitat Of(string id)
        {
            switch (id)
            {
                case "bubbles": case "clover": case "gilly": return Habitat.Swimmer;
                case "pebble": case "sprout": case "pudding": case Arpita.Id: return Habitat.Diver;
                case "quacky": case "tater": return Habitat.Paddler;
                default: return Habitat.Land;
            }
        }

        /// <summary>We look down on the water a little: this much of its top shows between the beach and its front edge.</summary>
        public const double WaterTop = 30;
        /// <summary>How deep the land is for walking on (points, front of the beach to the back of the grass).</summary>
        public const double MaxLane = 62;
        /// <summary>Homes stand on this line; Arpita's house is further back.</summary>
        public const double HomeLane = 34, CottageLane = 58;
        /// <summary>Height of the seabed above the bottom of the sea.</summary>
        public const double Seabed = 112;
        public const double FloodSeconds = 1.9;

        public double Width { get; private set; } = 1366;
        public double Height { get; private set; } = 768;
        /// <summary>The bottom of the scene: the top of the taskbar.</summary>
        public double Bottom { get; private set; }
        public double SurfaceY => Math.Max(84, Bottom + 46);
        public double SeaDepth => Height - Bottom + 30;

        public bool Underwater { get; private set; }
        /// <summary>0 = looking at the land, 1 = fully underwater.</summary>
        public double Flood { get; private set; }
        public double FloodEased => Flood * Flood * (3 - 2 * Flood);
        /// <summary>0..1: how much the water is churning (while it rises or falls).</summary>
        public double Slosh => Math.Sin(Math.PI * Flood);
        /// <summary>Height of the water's front edge on screen.</summary>
        public double Waterline { get; private set; } = 84;
        /// <summary>The land is further away, so it rises more slowly as we sink and the water comes up in front of it.</summary>
        public double LandRise => FloodEased * Height * 0.12;
        /// <summary>Where the front of the beach is (feet height at lane 0).</summary>
        public double LandY => SurfaceY + WaterTop + 16 + LandRise;
        public double Time { get; private set; }

        /// <summary>True when the view is settled on the land and nobody is still swimming home (parties wait for this).</summary>
        public bool Calm(IEnumerable<DesktopPet> pets)
        {
            if (Flood > 0 || Underwater) return false;
            foreach (DesktopPet p in pets) if (p.Errand is Swim) return false;
            return true;
        }

        /// <summary>Set to call everyone out of the water (a party).</summary>
        public bool EveryoneOut;

        public void Resize(double width, double height, double bottom)
        {
            Width = width; Height = height; Bottom = bottom;
            if (Flood <= 0) Waterline = SurfaceY;
        }

        /// <summary>The go-down / come-up button.</summary>
        public void SetUnderwater(bool under) { Underwater = under; }

        // ================= Bubbles and splashes =================

        /// <summary>A bubble or a drop of spray. X on screen, Y relative to the surface (below is negative).</summary>
        public sealed class Bit { public double X, Y, Vx, Vy, Age, Life; public bool Drop; public int Size; }
        public readonly List<Bit> Bits = new List<Bit>();

        public void Splash(double x, int n = 9)
        {
            for (int i = 0; i < n && Bits.Count < 90; i++)
                Bits.Add(new Bit { X = x + Rng.Range(-16, 16), Y = 2, Vx = Rng.Range(-70, 70), Vy = Rng.Range(90, 190), Life = 1.2, Drop = true, Size = 2 });
        }

        public void Bubble(double x, double y, bool fast = false)
        {
            if (Bits.Count >= 90) return;
            Bits.Add(new Bit { X = x, Y = Math.Min(-6, y), Vy = Rng.Range(34, 62) * (fast ? 4 : 1), Life = 24, Size = Rng.Int(3, 6) });
        }

        private void MoveBits(double dt)
        {
            if (Flood > 0.9 && Rng.Chance(dt * 2.2)) Bubble(Rng.Range(20, Width - 20), -SeaDepth + 40);
            if (Flood > 0.001 && Flood < 0.999 && Rng.Chance(dt * 30)) Bubble(Rng.Range(0, Width), -Rng.Range(30, Math.Max(60, Waterline)), true);
            for (int i = Bits.Count - 1; i >= 0; i--)
            {
                Bit b = Bits[i];
                b.Age += dt;
                if (b.Drop) b.Vy -= 420 * dt;
                b.X += (b.Vx + (b.Drop ? 0 : Math.Sin(b.Age * 3 + b.Size) * 9)) * dt;
                b.Y += b.Vy * dt;
                if (b.Age > b.Life || (b.Drop ? b.Y < -2 && b.Age > 0.1 : b.Y > -4)) Bits.RemoveAt(i);
            }
        }

        // ================= The tick =================

        private readonly Dictionary<DesktopPet, double> untilSwim = new Dictionary<DesktopPet, double>();
        private readonly Dictionary<DesktopPet, PetActivity> lastActivity = new Dictionary<DesktopPet, PetActivity>();

        /// <summary>Moves the water and decides who goes for a swim. Call before the animals move.</summary>
        public void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            Time += dt;
            double step = dt / FloodSeconds;
            Flood = Underwater ? Math.Min(1, Flood + step) : Math.Max(0, Flood - step);
            Waterline = Math.Min(SeaDepth + Bottom, SurfaceY + FloodEased * (SeaDepth + Bottom - SurfaceY) + Math.Sin(Time * 5) * 7 * Slosh);
            MoveBits(dt);

            foreach (DesktopPet k in new List<DesktopPet>(untilSwim.Keys)) if (k.Done) { untilSwim.Remove(k); lastActivity.Remove(k); }
            foreach (DesktopPet p in pets)
            {
                if (p.Done) continue;
                Lane(p, dt);
                Habitat h = Of(p.Info.Id);
                if (h == Habitat.Land || p.Errand is Swim) continue;
                if (h != Habitat.Paddler && Underwater)
                {
                    // Everyone who can swim underwater comes along.
                    if (!(p is GraphPet g && g.Ufo != null)) p.Give(new Swim());
                    continue;
                }
                if (h == Habitat.Swimmer) continue;
                if (!untilSwim.TryGetValue(p, out double left)) left = p.Info.Id == Arpita.Id ? Rng.Range(90, 200) : Rng.Range(8, 30);      // she'd rather be with the animals
                left -= dt;
                if (left <= 0 && Flood <= 0 && !EveryoneOut && p.Errand == null && !ctx.World.PartyOn && !ctx.World.Snowing
                    && p.Activity != PetActivity.Sleeping && p.Activity != PetActivity.Fleeing && p.Give(new Swim()))
                    left = p.Info.Id == Arpita.Id ? Rng.Range(150, 300) : Rng.Range(40, 100);
                untilSwim[p] = left;
            }
            if (EveryoneOut && Calm(pets)) EveryoneOut = false;
        }

        /// <summary>Drifts an animal forward or back on the land as it moves about, so they don't all walk one line.</summary>
        private void Lane(DesktopPet p, double dt)
        {
            if (!p.HasLane) { p.HasLane = true; p.Lane = p.LaneTarget = Rng.Range(0, MaxLane); }
            PetActivity now = p.Activity;
            lastActivity.TryGetValue(p, out PetActivity before);
            lastActivity[p] = now;
            double speed = now == PetActivity.Walking ? 16 : 60;
            bool moving = now == PetActivity.Walking || now == PetActivity.Chasing || now == PetActivity.Fleeing || now == PetActivity.Coming;
            switch (p.Errand)
            {
                case Visit v: p.LaneTarget = v.AtHome ? v.Lane : p.LaneTarget; speed = 70; moving = true; break;
                case Eat _: p.LaneTarget = TreatLane; speed = 70; break;
                case Parade _: p.LaneTarget = 10; speed = 70; break;
                case Scare s when s.Dog != null: p.LaneTarget = s.Dog.Lane; speed = 40; break;
                case Ride r when r.Mount != null: p.LaneTarget = r.Mount.Lane; speed = 70; moving = true; break;
                case Swim sw: p.LaneTarget = 0; speed = 70; moving = sw.HeadingIn; break;
                default:
                    if (p is DogPet dog)
                    {
                        if (dog.Mode == DogMode.Bed || dog.Mode == DogMode.Held) return;
                        moving |= dog.Mode == DogMode.Leash;
                        DesktopPet with = dog.Playmate ?? (DesktopPet)dog.ChaseTarget;
                        if (with != null && !with.Swims) { p.LaneTarget = with.Lane; break; }
                        if (dog.Mode == DogMode.Fetch) break;
                    }
                    if (p.ChaseTarget != null && !p.ChaseTarget.Swims) p.LaneTarget = p.ChaseTarget.Lane;
                    else if (now == PetActivity.Walking && before != PetActivity.Walking) p.LaneTarget = Rng.Range(0, MaxLane);
                    break;
            }
            if (!moving) return;
            double d = p.LaneTarget - p.Lane;
            p.Lane = MathUtil.Clamp(p.Lane + Math.Sign(d) * Math.Min(Math.Abs(d), speed * dt), 0, MaxLane);
        }

        /// <summary>Treats land here on the beach.</summary>
        public const double TreatLane = 8;

        /// <summary>The same context, with the ground where this animal is standing (its lane).</summary>
        public PetContext For(DesktopPet p, PetContext c) => c.Laned ? c : new PetContext
        {
            Screen = c.Screen, FloorY = LandY + p.Lane, Cursor = c.Cursor, Now = c.Now, Pets = c.Pets, Perches = c.Perches, World = c.World, Shore = this, Laned = true,
        };

        /// <summary>Is this animal in the water right now (drawn in it, without painted-on ripples)?</summary>
        public static bool InWater(DesktopPet p)
        {
            if (p.Errand is Swim s) return s.Wet;
            if (p.Errand is Ride r && r.Mount != null && r.Boarding) return InWater(r.Mount);
            return p.Swims;
        }

        // ================= Floating =================

        /// <summary>How much of its body is below the surface when it floats.</summary>
        private static double Sunk(string id)
        {
            switch (id)
            {
                case "clover": return 0.14;      // her swimming art already stops at the waterline
                case "quacky": return 0.27;
                case "pudding": return 0.24;
                case "tater": return 0.34;
                default: return 0.45;
            }
        }

        /// <summary>Height of the middle of its body relative to the surface when floating in this clip.</summary>
        public static double FloatDepth(DesktopPet p, string clip) => Dry.Body(p.Sprites, clip)[3] * p.Scale * (0.5 - Sunk(p.Info.Id));

        /// <summary>From its feet up to the middle of its body, in points.</summary>
        public static double Middle(DesktopPet p, string clip)
        {
            int[] b = Dry.Body(p.Sprites, clip);
            return (p.Sprites.GroundRow + 1 - (b[1] + b[3] / 2.0)) * p.Scale;
        }

        /// <summary>Feet height of a swimmer resting at the surface.</summary>
        public double FloatY(DesktopPet p)
        {
            string clip = p.HasClip("swim") ? "swim" : "idle";
            return Waterline + FloatDepth(p, clip) - Middle(p, clip);
        }
    }

    /// <summary>
    /// In the water: jumping in off the beach, floating and swimming about, diving down with the view when
    /// the screen floods, and hopping back out. (Swimmers do their own thing at the surface, and use this
    /// to come down to the seabed and back up.)
    /// </summary>
    public sealed class Swim : Errand
    {
        private enum Step_ { ToShore, JumpIn, Water, HopOut }
        private Step_ step;
        private double t, vx, vy, tx, ty, depth, timer, inFor, homeAfter, react;
        private bool floating, started;
        private Vec from, to;

        public Swim() { Kind = "swim"; Priority = 10; EndsOnClick = false; }

        public override PetActivity Activity => step == Step_.Water && floating ? PetActivity.Idle : PetActivity.Walking;
        public bool HeadingIn => step == Step_.ToShore;
        /// <summary>In or over the water (drawn in front of the beach).</summary>
        public bool Wet => step != Step_.ToShore;
        public bool Submerged => step == Step_.Water;
        /// <summary>Middle of its body relative to the surface.</summary>
        public double Depth => depth;

        public void Call(double x) { tx = x; floating = false; timer = 12; }
        public override void Clicked(DesktopPet p, PetContext ctx)
        {
            react = 1.1;
            if (ctx.Shore != null && step == Step_.Water) for (int i = 0; i < 5; i++) ctx.Shore.Bubble(p.Pos.X + Rng.Range(-14, 14), depth + Rng.Range(0, 12));
        }

        private string ClipFor(DesktopPet p, bool under)
        {
            string id = p.Info.Id;
            if (react > 0 && id != "tater" && p.HasClip("happy") && !(under && (id == "clover" || id == "pebble" || id == "sprout"))) return "happy";
            bool moving = !floating || under;
            switch (id)
            {
                case "clover": return under ? "abducted" : moving ? "swim" : "float";   // "abducted": the whole cow, legs paddling
                case "gilly": return moving ? "swim" : "float";
                case "pebble": return moving ? "belly_slide" : "idle";
                case "sprout": return moving ? "hop" : "idle";
                case "pudding": return under ? "idle" : "float";                        // "float" is only the half above the water
                case "tater": return "soak";
                case "quacky": return "idle";
                default: return "swim";
            }
        }

        private void Pick(DesktopPet p, Shore s, bool deep)
        {
            floating = false;
            timer = Rng.Range(5, 11);
            tx = MathUtil.Clamp(p.Pos.X + Rng.Range(-420, 420), 70, s.Width - 70);
            if (Math.Abs(tx - p.Pos.X) < 90) tx = MathUtil.Clamp(p.Pos.X + (p.Pos.X < s.Width / 2 ? 200 : -200), 70, s.Width - 70);
            if (deep) ty = -Rng.Range(150, Math.Max(160, s.SeaDepth - Shore.Seabed - 40));
        }

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            Shore s = ctx.Shore;
            if (s == null) return false;
            T += dt; t += dt; react -= dt;
            Habitat h = Shore.Of(p.Info.Id);
            if (!started)
            {
                started = true;
                homeAfter = Rng.Range(16, 34);
                if (h == Habitat.Swimmer)
                {
                    step = Step_.Water;
                    depth = p.Pos.Y + Shore.Middle(p, p.CurrentClip) - s.Waterline;
                    Pick(p, s, true);
                }
            }
            bool deep = s.Underwater && h != Habitat.Paddler;
            switch (step)
            {
                case Step_.ToShore:
                    p.Show(p.MoveClip(deep));
                    Stand(p, ctx);
                    if (p.Lane > 1 && !(deep && T > 0.3) && T < 6) return true;
                    Jump(p, s, true);
                    return true;
                case Step_.JumpIn:
                case Step_.HopOut:
                    return Arcing(p, s, deep);
            }

            // ---- swimming ----
            inFor += dt; timer -= dt;
            bool under = depth < -Dry.Body(p.Sprites, "idle")[3] * p.Scale * 0.7;
            string clip = ClipFor(p, under || deep);
            p.Show(clip);
            // Pebble's slide starts by tipping over; while swimming, keep to the frames where he's flat.
            if (p.Info.Id == "pebble" && clip == "belly_slide") p.ShowFrame(1 + (int)(T / 0.09) % Math.Max(1, p.FrameCount - 1));
            double rest = Shore.FloatDepth(p, clip);
            if (!deep) ty = rest;
            double dx = tx - p.Pos.X, dy = ty - depth, dist = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
            double speed = Math.Max(p.Info.WalkSpeed * 1.5, 40) * (p.Info.Id == "pebble" ? 2.2 : p.Info.Id == "sprout" ? 1.5 : 1) * (deep ? 1.35 : 1);
            // Keep up with the view while it's sinking or rising.
            bool hurry = (!deep && dy > 40) || (deep && depth > -110);
            if (hurry) speed = deep ? 170 : 460;
            double want = floating && !hurry ? 0 : Math.Min(speed, dist * 1.4), k = Math.Min(1, dt * 3);
            vx += (dx / dist * want - vx) * k;
            vy += (dy / dist * want - vy) * k;
            double x = MathUtil.Clamp(p.Pos.X + vx * dt, 40, s.Width - 40);
            depth += vy * dt;
            depth = Math.Max(depth, s.Bottom + 6 + Shore.Middle(p, clip) - s.Waterline);      // the view rises: come up with it
            if (!deep && depth > rest - 6) { depth += (rest - depth) * Math.Min(1, dt * 6); vy *= 0.8; }
            if (Math.Abs(vx) > 5) p.FacingRight = vx > 0;
            double most = p.Info.Id == "clover" ? 0.2 : 0.6;
            double tilt = under || deep ? MathUtil.Clamp(Math.Atan2(vy, Math.Max(24, Math.Abs(vx))), -most, most) : 0;
            p.Pitch += (tilt - p.Pitch) * Math.Min(1, dt * 4);
            if (under && Rng.Chance(dt * 0.9)) s.Bubble(x, depth);
            double bob = Math.Sin(s.Time * 2.1 + p.Info.Id.Length) * 2;
            p.Pos = new Vec(x, s.Waterline + depth + bob - Shore.Middle(p, clip));

            if (h == Habitat.Swimmer && !s.Underwater && Math.Abs(depth - rest) < 4 && s.Flood <= 0) { p.Pitch = 0; return false; }
            if (h != Habitat.Swimmer && s.Flood <= 0 && !s.Underwater && Math.Abs(depth - rest) < 6
                && (s.EveryoneOut || ctx.World.Snowing && inFor > 2)) { Jump(p, s, false); return true; }
            if (timer <= 0 || (dist < 14 && !floating))
            {
                if (floating || deep) Pick(p, s, deep);
                else if (s.Flood <= 0 && h != Habitat.Swimmer && inFor > homeAfter) Jump(p, s, false);
                else { floating = true; timer = Rng.Range(2, 6); }
            }
            return true;
        }

        private void Jump(DesktopPet p, Shore s, bool inward)
        {
            t = 0;
            if (inward)
            {
                step = Step_.JumpIn;
                double y = p.Pos.Y + Shore.Middle(p, "idle") - s.Waterline;
                from = new Vec(p.Pos.X, y);
                to = new Vec(MathUtil.Clamp(p.Pos.X + (p.FacingRight ? 46 : -46), 50, s.Width - 50), Shore.FloatDepth(p, ClipFor(p, false)));
                p.FacingRight = to.X >= from.X;
            }
            else
            {
                step = Step_.HopOut;
                s.Splash(p.Pos.X, 5);
                from = new Vec(p.Pos.X, depth);
                to = new Vec(MathUtil.Clamp(p.Pos.X + (p.FacingRight ? 40 : -40), 50, s.Width - 50), s.LandY + Shore.Middle(p, "idle") - s.Waterline);
                p.Lane = 0; p.LaneTarget = 4;
            }
        }

        private bool Arcing(DesktopPet p, Shore s, bool deep)
        {
            bool inward = step == Step_.JumpIn;
            if (!inward && deep)
            {
                // The flood came while it was hopping out: turn round and drop back in.
                step = Step_.JumpIn; inward = true; t = 0;
                from = new Vec(p.Pos.X, depth);
                to = new Vec(p.Pos.X, Shore.FloatDepth(p, ClipFor(p, false)));
            }
            double k = Math.Min(1, t / 0.65);
            string id = p.Info.Id;
            p.Show(id == "pebble" && inward ? "belly_slide" : id == "sprout" ? "hop" : id == "quacky" ? "fly" : "idle");
            if (id == "pebble" && inward) p.ShowFrame(0);
            p.Pitch = id == "pudding" && inward ? -0.5 * k : 0;
            depth = from.Y + (to.Y - from.Y) * k + Arc(k, 44);
            p.Pos = new Vec(from.X + (to.X - from.X) * k, s.Waterline + depth - Shore.Middle(p, p.CurrentClip));
            if (k < 1) return true;
            if (!inward) { p.Pitch = 0; return false; }
            s.Splash(p.Pos.X);
            step = Step_.Water; inFor = 0; vx = 0; vy = -40;
            Pick(p, s, deep);
            return true;
        }
    }

    /// <summary>The animals' art without the ripples and spray painted around it for the plain taskbar:
    /// in the world there's real water.</summary>
    public static class Dry
    {
        private static readonly Dictionary<Frame, Frame> frames = new Dictionary<Frame, Frame>();
        private static readonly Dictionary<Frame, int[]> boxes = new Dictionary<Frame, int[]>();
        private static readonly Dictionary<Clip, int[]> bodies = new Dictionary<Clip, int[]>();

        /// <summary>x, y, width, height of the animal itself inside its frame, over a whole clip.</summary>
        public static int[] Body(SpriteSet set, string clip)
        {
            Clip c = set.Get(clip);
            if (bodies.TryGetValue(c, out int[] done)) return done;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            foreach (Frame f in c.Frames)
            {
                Of(f);
                int[] b = boxes[f];
                if (b == null) continue;
                x0 = Math.Min(x0, b[0]); y0 = Math.Min(y0, b[1]); x1 = Math.Max(x1, b[0] + b[2]); y1 = Math.Max(y1, b[1] + b[3]);
            }
            int[] box = x1 < 0 ? new[] { 0, 0, c.Frames[0].W, c.Frames[0].H } : new[] { x0, y0, x1 - x0, y1 - y0 };
            bodies[c] = box;
            return box;
        }

        public static Frame Of(Frame f)
        {
            if (frames.TryGetValue(f, out Frame done)) return done;
            int w = f.W, h = f.H, n = w * h;
            var px = (uint[])f.Px.Clone();
            // A painted waterline is a long flat run of blue touching the body: rub those rows out first.
            for (int y = h * 3 / 5; y < h; y++)
            {
                int blue = 0;
                for (int x = 0; x < w; x++) if (Water(px[y * w + x])) blue++;
                if (blue >= 24) for (int x = 0; x < w; x++) if (Water(px[y * w + x])) px[y * w + x] = 0;
            }
            // Keep the biggest connected piece: the animal.
            var group = new int[n];
            var best = new List<int>();
            int id = 0;
            for (int i = 0; i < n; i++)
            {
                if (group[i] != 0 || (px[i] >> 24) == 0) continue;
                id++;
                var members = new List<int> { i };
                group[i] = id;
                for (int m = 0; m < members.Count; m++)
                {
                    int cx = members[m] % w, cy = members[m] / w;
                    for (int yy = Math.Max(0, cy - 1); yy <= Math.Min(h - 1, cy + 1); yy++)
                        for (int xx = Math.Max(0, cx - 1); xx <= Math.Min(w - 1, cx + 1); xx++)
                        {
                            int q = yy * w + xx;
                            if (group[q] == 0 && (px[q] >> 24) != 0) { group[q] = id; members.Add(q); }
                        }
                }
                if (members.Count > best.Count) best = members;
            }
            int keep = best.Count > 0 ? group[best[0]] : -1;
            for (int i = 0; i < n; i++) if (group[i] != keep) px[i] = 0;
            var result = new Frame(w, h, px);
            frames[f] = result;
            boxes[f] = result.OpaqueBounds();
            return result;
        }

        private static bool Water(uint c)
        {
            int r = (int)((c >> 16) & 255), g = (int)((c >> 8) & 255), b = (int)(c & 255);
            return (c >> 24) != 0 && b >= 150 && g >= 130 && r <= 190 && b > r + 30;
        }
    }
}
