using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Ocean World: water fills the front of the scene, with the land raised up behind it (the homes
    /// sit up there). The view can sink underwater to the seabed and Club Arpita. Every animal knows
    /// what water is and what it can do in it:
    ///  - Swimmers (Manav, Arpa, Gilly) live in the water: surface, dive, leap, hang out at Club Arpita.
    ///  - Divers (Pebble, Sheldon, Sprout, Pudding) jump in off the land and swim underwater.
    ///  - Paddlers (Zorro, Bruno, Quacky, Tater) jump in and paddle at the surface, head up.
    ///  - Land-only animals (Olly, Twix, Bandit, Noodle) stay up on the land and peer down at the
    ///    water (Twix hisses at it, Bandit washes his snack); Atlas flies out over the sea and back.
    /// Homes sit on the right ground: land homes up on the land, Club Arpita on the seabed.
    /// Units: logical canvas pixels, y DOWN (it's drawn straight into the app window).
    /// </summary>
    public sealed class OceanTerrain
    {
        public double Left = 0, Right = 1280;
        /// <summary>Top of the raised land at the back (where land animals stand).</summary>
        public double LandY = 396;
        /// <summary>The water's surface, below and in front of the land.</summary>
        public double SurfaceY = 470;
        /// <summary>The seabed, far below (seen when the view sinks underwater).</summary>
        public double SeabedY = 1010;

        /// <summary>Where a land animal's feet rest.</summary>
        public double GroundY(double x) => LandY;
    }

    public enum SwimKind { None, Paddle, Dive, Aquatic, Flier }

    public static class OceanAbilities
    {
        public static SwimKind For(string id)
        {
            switch (id)
            {
                case "bubbles": case "clover": case "gilly": return SwimKind.Aquatic;
                case "pebble": case "sheldon": case "sprout": case "pudding": return SwimKind.Dive;
                case "zorro": case "bruno": case "quacky": case "tater": return SwimKind.Paddle;
                case "atlas": return SwimKind.Flier;
                default: return SwimKind.None;   // olly, mochi (Twix), bandit, noodle
            }
        }

        /// <summary>Can leap clean out of the water.</summary>
        public static bool Leaps(string id) => id == "bubbles" || id == "clover";
    }

    public enum OceanPlace { Land, Surface, Under, Air }

    /// <summary>One animal in Ocean World.</summary>
    public sealed class OceanActor
    {
        public readonly PetInfo Info;
        public readonly SpriteSet Sprites;
        public readonly SwimKind Kind;
        /// <summary>Feet (bottom-centre), canvas pixels, y down.</summary>
        public double X, Y;
        public bool FacingRight = true;
        public string Clip = "idle";
        public double ClipTime;
        public OceanPlace Place;
        /// <summary>What it's doing right now ("wander", "swim", "dive", "home", "edge", "leap", "fly"...).</summary>
        public string Doing = "idle";
        public double Scale => Info.DesktopScale;

        internal double timer, tx, ty, waterTime, t;
        internal int step;
        internal double fromY;

        public OceanActor(PetInfo info, SpriteSet sprites)
        {
            Info = info;
            Sprites = sprites;
            Kind = OceanAbilities.For(info.Id);
        }

        public Frame Frame => Sprites.Get(Clip).At(ClipTime);

        /// <summary>Height of its body (idle pose), in canvas pixels.</summary>
        public double BodyH
        {
            get
            {
                int[] b = Sprites.Get("idle").Frames[0].OpaqueBounds();
                return b == null ? 40 : b[3] * Scale;
            }
        }

        public double Width => Sprites.Get("idle").Frames[0].W * Scale * 0.5;

        public void Show(params string[] clips)
        {
            foreach (string c in clips)
                if (c != null && Sprites.Has(c)) { if (Clip != c) { Clip = c; ClipTime = 0; } return; }
            if (Clip != "idle") { Clip = "idle"; ClipTime = 0; }
        }

        public string First(params string[] clips)
        {
            foreach (string c in clips) if (Sprites.Has(c)) return c;
            return "idle";
        }
    }

    /// <summary>A home placed in Ocean World.</summary>
    public sealed class OceanHome
    {
        public HomeKind Kind;
        /// <summary>Centre of its base, and the ground it stands on (canvas pixels, y down).</summary>
        public double X, BaseY;
        public double Scale = 2;
        public double Width => Kind.W * Scale;
        public double Height => Kind.H * Scale;
        public double SlotX(int i) => X + Kind.Slots[((i % Kind.Slots.Length) + Kind.Slots.Length) % Kind.Slots.Length] * Scale;
        public double PerchY => BaseY - Kind.PerchY * Scale;
        public bool Underwater;
    }

    /// <summary>A little bubble or splash drop (drawn by the app).</summary>
    public sealed class OceanBubble
    {
        public double X, Y, Vx, Vy, Age, Life;
        public bool Splash;
    }

    public sealed class OceanScene
    {
        public readonly OceanTerrain Terrain = new OceanTerrain();
        public readonly List<OceanActor> Actors = new List<OceanActor>();
        public readonly List<OceanHome> Homes = new List<OceanHome>();
        public readonly List<OceanBubble> Bubbles = new List<OceanBubble>();
        public double Time;
        private readonly Random rng;

        public OceanScene(int seed = 0) { rng = seed == 0 ? new Random() : new Random(seed); }

        private double R(double a, double b) => a + rng.NextDouble() * (b - a);
        private bool Chance(double p) => rng.NextDouble() < p;

        // ================= Setting up =================

        /// <summary>Puts these animals on the beach (swimmers in the sea) and builds their homes.</summary>
        public void Populate(IList<OceanActor> actors)
        {
            Actors.Clear();
            Actors.AddRange(actors);
            LayoutHomes();
            double landX = 90;
            double seaX = 200;
            foreach (OceanActor a in Actors)
            {
                if (a.Kind == SwimKind.Aquatic)
                {
                    a.X = Math.Min(Terrain.Right - 60, seaX);
                    seaX += 260;
                    Surface(a);
                }
                else
                {
                    a.X = Math.Min(Terrain.Right - 60, landX);
                    landX += 170;
                    a.Place = OceanPlace.Land;
                    a.Y = Terrain.GroundY(a.X);
                }
                a.FacingRight = Chance(0.5);
                a.timer = R(0.5, 2.5);
            }
        }

        private void LayoutHomes()
        {
            Homes.Clear();
            var kinds = new List<string>();
            foreach (OceanActor a in Actors)
            {
                string k = HomeKinds.KindFor(a.Info.Id);
                if (k != null && !kinds.Contains(k)) kinds.Add(k);
            }
            // Club Arpita sits on the seabed, out in the deep water.
            if (kinds.Remove("club"))
                Homes.Add(new OceanHome { Kind = HomeKinds.Find("club"), X = (Terrain.Left + Terrain.Right) / 2 + 120, BaseY = Terrain.SeabedY, Underwater = true });

            // Land homes side by side up on the land, spread across it.
            string[] order = { "hammock", "cat_tree", "dog_bed", "nest", "trash_can", "igloo", "sunny_rock", "lily_pond", "hot_spring" };
            var land = new List<HomeKind>();
            foreach (string k in order) if (kinds.Contains(k)) land.Add(HomeKinds.Find(k));
            if (land.Count == 0) return;
            double room = Terrain.Right - Terrain.Left - 40;
            double widths = 0;
            foreach (HomeKind k in land) widths += k.W * 2;
            double scale = widths + 14 * land.Count > room ? Math.Max(1, 2 * (room - 14 * land.Count) / widths) : 2;
            double gap = Math.Min(90, (room - widths * scale / 2) / Math.Max(1, land.Count));
            double x = Terrain.Left + 20 + gap / 2;
            foreach (HomeKind k in land)
            {
                double w = k.W * scale;
                Homes.Add(new OceanHome { Kind = k, X = x + w / 2, BaseY = Terrain.LandY, Scale = scale });
                x += w + gap;
            }
        }

        public OceanHome HomeOf(string id)
        {
            string kind = HomeKinds.KindFor(id);
            foreach (OceanHome h in Homes) if (h.Kind.Kind == kind) return h;
            return null;
        }

        // ================= Where things go =================

        /// <summary>Feet height for floating at the surface: head and back above the water, the rest below.</summary>
        public double SurfaceFeetY(OceanActor a)
        {
            if (a.Clip == "soak") return Terrain.SurfaceY + 10;    // Tater's soak pose already sits low
            double sink = a.Kind == SwimKind.Aquatic ? 0.35 : 0.42;
            return Terrain.SurfaceY + a.BodyH * sink;
        }

        private double DeepY(OceanActor a) => R(Terrain.SurfaceY + a.BodyH + 30, Terrain.SeabedY - 12);

        private double AnyX(OceanActor a) => R(Terrain.Left + 50, Terrain.Right - 50);

        private void Surface(OceanActor a)
        {
            a.Place = OceanPlace.Surface;
            a.Y = SurfaceFeetY(a);
        }

        // ================= The tick =================

        public void Update(double dt)
        {
            Time += dt;
            foreach (OceanActor a in Actors)
            {
                a.ClipTime += dt;
                a.t += dt;
                if (a.Place != OceanPlace.Land) a.waterTime += dt;
                Step(a, dt);
                a.X = MathUtil.Clamp(a.X, Terrain.Left + 20, Terrain.Right - 20);
                // Swimmers blow the odd bubble while underwater.
                if (a.Place == OceanPlace.Under && Chance(dt * 1.5))
                    Bubbles.Add(new OceanBubble { X = a.X + (a.FacingRight ? 1 : -1) * a.Width * 0.35, Y = a.Y - a.BodyH * 0.7, Vx = R(-4, 4), Vy = -R(30, 50), Life = 6 });
            }
            for (int i = Bubbles.Count - 1; i >= 0; i--)
            {
                OceanBubble b = Bubbles[i];
                b.Age += dt;
                if (b.Splash) b.Vy += 380 * dt;
                b.X += b.Vx * dt + (b.Splash ? 0 : Math.Sin(b.Age * 4 + b.X) * 6 * dt);
                b.Y += b.Vy * dt;
                if (b.Age > b.Life || (!b.Splash && b.Y < Terrain.SurfaceY) || (b.Splash && b.Y > Terrain.SurfaceY + 4 && b.Age > 0.15)) Bubbles.RemoveAt(i);
            }
        }

        private void Splash(double x)
        {
            for (int i = 0; i < 7; i++)
                Bubbles.Add(new OceanBubble { X = x + R(-10, 10), Y = Terrain.SurfaceY - 2, Vx = R(-40, 40), Vy = -R(90, 170), Life = 1, Splash = true });
        }

        private void Step(OceanActor a, double dt)
        {
            a.timer -= dt;
            switch (a.Doing)
            {
                case "walk": case "to_edge": case "to_home": case "to_water": Travel(a, dt); return;
                case "jump_in": case "hop_out": Jump(a, dt); return;
                case "to_shore": Swim(a, dt); return;
                case "swim": case "dive": case "to_club": Swim(a, dt); return;
                case "leap": Leap(a, dt); return;
                case "fly": Fly(a, dt); return;
            }
            // Staying put (idle, resting at home, floating, at the water's edge): stay in the right place.
            if (a.Place == OceanPlace.Land && a.Doing != "home") a.Y = Drop(a, dt);
            if (a.Place == OceanPlace.Surface)
            {
                a.Y = SurfaceFeetY(a) + Math.Sin(Time * 2 + a.X) * 1.5;
            }
            if (a.timer <= 0) Think(a);
        }

        // ---- choosing what to do next ----

        private void Think(OceanActor a)
        {
            if (a.Place == OceanPlace.Land) ThinkLand(a);
            else ThinkWater(a);
        }

        private void ThinkLand(OceanActor a)
        {
            double r = rng.NextDouble();
            OceanHome home = HomeOf(a.Info.Id);
            bool swims = a.Kind == SwimKind.Paddle || a.Kind == SwimKind.Dive;
            if (swims && r < 0.38)
            {
                // Off for a swim: trot to a spot on the edge and jump in.
                a.Doing = "to_water";
                a.tx = AnyX(a);
                a.waterTime = 0;
                return;
            }
            if (a.Kind == SwimKind.Flier && r < 0.3)
            {
                a.Doing = "fly";
                a.tx = AnyX(a);
                a.fromY = a.Y;
                a.step = 0;
                a.t = 0;
                return;
            }
            if (a.Kind == SwimKind.None && r < 0.25)
            {
                a.Doing = "to_edge";
                a.tx = AnyX(a);
                return;
            }
            if (home != null && r < 0.6)
            {
                a.Doing = "to_home";
                a.tx = home.SlotX(HomeKinds.SlotFor(a.Info.Id));
                return;
            }
            if (r < 0.82)
            {
                a.Doing = "walk";
                a.tx = AnyX(a);
                return;
            }
            a.Doing = "idle";
            a.Show("sit", "loaf", "idle");
            a.timer = R(2.5, 6);
        }

        private void ThinkWater(OceanActor a)
        {
            double r = rng.NextDouble();
            bool canDive = a.Kind == SwimKind.Dive || a.Kind == SwimKind.Aquatic;
            if (a.Kind != SwimKind.Aquatic && a.waterTime > R(18, 40))
            {
                // Had enough: swim up under the land and hop back out.
                a.Doing = "to_shore";
                a.tx = AnyX(a);
                a.ty = double.NaN;
                return;
            }
            if (a.Kind == SwimKind.Aquatic && r < 0.18 && HomeOf(a.Info.Id) is OceanHome club)
            {
                a.Doing = "to_club";
                a.tx = club.SlotX(HomeKinds.SlotFor(a.Info.Id));
                a.ty = club.BaseY - 8;
                return;
            }
            if (OceanAbilities.Leaps(a.Info.Id) && r < 0.32)
            {
                // Up to the surface first if under, then leap.
                a.Doing = "leap";
                a.step = a.Place == OceanPlace.Under ? 0 : 1;
                a.t = 0;
                a.fromY = a.Y;
                a.tx = MathUtil.Clamp(a.X + (a.FacingRight ? 1 : -1) * R(90, 160), Terrain.Left + 40, Terrain.Right - 40);
                return;
            }
            if (canDive && r < 0.62)
            {
                a.Doing = "dive";
                a.tx = AnyX(a);
                a.ty = DeepY(a);
                return;
            }
            if (r < 0.85)
            {
                a.Doing = "swim";
                a.tx = AnyX(a);
                a.ty = double.NaN;   // at the surface
                return;
            }
            a.Doing = "float";
            a.Show("float", "soak", "rest", "sit", "idle");
            if (a.Place == OceanPlace.Under) { a.Doing = "swim"; a.tx = a.X; a.ty = double.NaN; return; }
            a.timer = R(3, 7);
        }

        // ---- moving ----

        private bool MoveX(OceanActor a, double target, double speed, double dt)
        {
            double d = target - a.X;
            if (Math.Abs(d) < 2) return true;
            a.FacingRight = d > 0;
            a.X += Math.Sign(d) * Math.Min(Math.Abs(d), speed * dt);
            return Math.Abs(target - a.X) < 2;
        }

        /// <summary>Back down to the ground (hopping down off a perch rather than snapping).</summary>
        private double Drop(OceanActor a, double dt)
        {
            double ground = Terrain.GroundY(a.X);
            return a.Y < ground ? Math.Min(ground, a.Y + 260 * dt) : ground;
        }

        private string WalkClip(OceanActor a) => a.First("walk", "waddle", "scurry", "slither", "scoot", "run", "hop");

        private string SwimClip(OceanActor a, bool under)
        {
            switch (a.Info.Id)
            {
                case "tater": return under ? "waddle" : "soak";
                case "pebble": return "belly_slide";
                case "pudding": return under ? "scoot" : "float";
                case "quacky": return "sit";
                case "sheldon": return "walk";
                case "sprout": return "hop";
                case "zorro": case "bruno": return "run";
                default: return a.First("swim", "walk");
            }
        }

        /// <summary>Walking about up on the land (to home, to a spot, to the edge, or to where it'll jump in).</summary>
        private void Travel(OceanActor a, double dt)
        {
            double speed = Math.Max(a.Info.WalkSpeed * 1.3, 42);
            a.Show(a.Y < Terrain.GroundY(a.X) - 2 ? a.First("hop", "fly", "walk") : WalkClip(a));
            bool there = MoveX(a, a.tx, a.Doing == "to_water" ? speed * 1.4 : speed, dt);
            a.Y = Drop(a, dt);
            if (!there) return;
            if (a.Doing == "to_water")
            {
                // Leap off the edge and into the water.
                a.Doing = "jump_in";
                a.t = 0;
                a.fromY = a.Y;
                a.tx = a.X + (a.FacingRight ? 1 : -1) * 40;
            }
            else if (a.Doing == "to_home" && HomeOf(a.Info.Id) is OceanHome home)
            {
                a.Doing = "home";
                a.Y = home.PerchY;
                a.Show(Chance(0.35) ? home.Kind.NightClips : home.Kind.DayClips);
                a.timer = R(8, 18);
            }
            else if (a.Doing == "to_edge")
            {
                // Peering down at the water: everyone has an opinion about it.
                a.Doing = "edge";
                a.Show(a.Info.Id == "mochi" ? "startled" : a.Info.Id == "bandit" ? "rummage" : a.Info.Id == "noodle" ? "tongue_flick" : "curious", "sit", "idle");
                a.timer = a.Info.Id == "bandit" ? 4 : 2.2;
            }
            else { a.Doing = "idle"; a.Show("idle"); a.timer = R(1.5, 4); }
        }

        /// <summary>Jumping in off the land (arc down with a splash), or hopping back out onto it.</summary>
        private void Jump(OceanActor a, double dt)
        {
            bool inward = a.Doing == "jump_in";
            double dur = inward ? 0.75 : 0.7;
            if (a.t < dt * 1.5 && !inward) Splash(a.X);
            double k = Math.Min(1, a.t / dur);
            double toY = inward ? SurfaceFeetY(a) : Terrain.LandY;
            double peak = inward ? 26 : 30 + (a.fromY - Terrain.LandY) * 0.15;
            MoveX(a, a.tx, 70, dt);
            a.Y = a.fromY + (toY - a.fromY) * k - 4 * k * (1 - k) * peak;
            a.Place = OceanPlace.Air;
            a.Show(a.First("hop", "jump", "leap", "fly", "run", "walk"));
            if (k < 1) return;
            if (inward)
            {
                Splash(a.X);
                a.Place = OceanPlace.Surface;
                a.Show(SwimClip(a, false));
                a.Doing = "float";
                a.timer = R(0.6, 1.5);
            }
            else
            {
                a.Place = OceanPlace.Land;
                a.Y = Terrain.LandY;
                a.Doing = "idle";
                a.Show("idle");
                a.timer = R(1, 3);
            }
        }

        /// <summary>Swimming along the surface, diving, or heading down to Club Arpita.</summary>
        private void Swim(OceanActor a, double dt)
        {
            bool down = a.Doing == "dive" || a.Doing == "to_club";
            double speed = a.Kind == SwimKind.Aquatic ? Math.Max(a.Info.WalkSpeed * 1.8, 55) : Math.Max(a.Info.WalkSpeed, 32);
            if (a.Info.Id == "pebble") speed *= 2.2;   // penguins fly underwater
            bool thereX = MoveX(a, MathUtil.Clamp(a.tx, Terrain.Left + 30, Terrain.Right - 30), speed, dt);
            double wantY = down ? a.ty : SurfaceFeetY(a);
            wantY = Math.Min(wantY, Terrain.SeabedY - 2);    // never into the sand
            double dy = wantY - a.Y;
            a.Y += Math.Sign(dy) * Math.Min(Math.Abs(dy), speed * 0.8 * dt);
            bool under = a.Kind != SwimKind.Paddle && a.Y > SurfaceFeetY(a) + 8;   // paddlers keep their heads up
            if (under && a.Place == OceanPlace.Surface) { a.Place = OceanPlace.Under; }
            else if (!under && a.Place == OceanPlace.Under) { a.Place = OceanPlace.Surface; }
            a.Show(a.Doing == "dive" && Math.Abs(dy) > 12 && a.Sprites.Has("dive") && dy > 0 ? "dive" : SwimClip(a, under));
            if (!down) a.Y += Math.Sin(Time * 2.4 + a.X * 0.05) * 0.4;
            if (thereX && Math.Abs(wantY - a.Y) < 3)
            {
                if (a.Doing == "to_shore")
                {
                    a.Doing = "hop_out";
                    a.t = 0;
                    a.fromY = a.Y;
                    a.tx = a.X;
                    return;
                }
                if (a.Doing == "to_club")
                {
                    a.Doing = "club";
                    a.Show("float", "rest", "sleep", "idle");
                    a.timer = R(6, 14);
                }
                else { a.Doing = a.Place == OceanPlace.Under ? "hover" : "float"; a.Show(a.Place == OceanPlace.Under ? SwimClip(a, true) : "float", "rest", "idle"); a.timer = R(1.5, 4); }
            }
        }

        /// <summary>Manav and Arpa: up to the surface, then a leap clean out of the water.</summary>
        private void Leap(OceanActor a, double dt)
        {
            if (a.step == 0)
            {
                a.Show("swim");
                double up = SurfaceFeetY(a) - a.Y;
                a.Y += Math.Sign(up) * Math.Min(Math.Abs(up), 120 * dt);
                if (Math.Abs(up) < 3) { a.step = 1; a.t = 0; a.fromY = a.Y; a.Place = OceanPlace.Surface; }
                return;
            }
            const double dur = 1.0;
            if (a.t < 0.02) Splash(a.X);
            a.Place = OceanPlace.Air;
            a.Show("leap", "flip", "swim");
            double k = Math.Min(1, a.t / dur);
            MoveX(a, a.tx, 150, dt);
            a.Y = a.fromY - 4 * k * (1 - k) * (a.BodyH + 70);
            if (k >= 1)
            {
                Splash(a.X);
                a.Place = OceanPlace.Surface;
                a.Y = SurfaceFeetY(a);
                a.Doing = "float";
                a.Show("splash", "float", "swim");
                a.timer = 0.8;
            }
        }

        /// <summary>Atlas: out over the sea and back to the beach.</summary>
        private void Fly(OceanActor a, double dt)
        {
            a.Place = OceanPlace.Air;
            a.Show("fly");
            double cruise = Terrain.LandY - 150;
            if (a.step == 0)
            {
                bool there = MoveX(a, a.tx, 150, dt);
                // swoop low over the water on the way out
                a.Y += ((Math.Abs(a.tx - a.X) < 200 ? Terrain.SurfaceY - 40 : cruise) - a.Y) * Math.Min(1, dt * 2);
                if (there) { a.step = 1; a.tx = AnyX(a); }
            }
            else
            {
                bool there = MoveX(a, a.tx, 150, dt);
                double land = Terrain.GroundY(a.X);
                double remaining = Math.Abs(a.tx - a.X);
                a.Y = remaining < 120 ? land - (land - cruise) * (remaining / 120) : cruise;
                if (there)
                {
                    a.Place = OceanPlace.Land;
                    a.Y = Terrain.GroundY(a.X);
                    a.Doing = "idle";
                    a.Show("land", "idle");
                    a.timer = R(1.5, 3);
                }
            }
        }
    }
}
