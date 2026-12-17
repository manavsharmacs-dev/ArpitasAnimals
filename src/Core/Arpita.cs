using System;
using System.Collections.Generic;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Arpita and her animals. She's lively and laughs a lot, and she cannot cope with how cute they are, the dogs
    /// most of all: heart eyes, fists up, then she runs over and squishes them. Her words are in personality.json and
    /// her pictures come from tools/arpita_art.py. The Mac app has the same in mac/Sources/ArpitaLife.swift.
    /// </summary>
    public static class Arpita
    {
        public const string Id = "arpita";
        public static readonly string[] Outfits = { "default", "denim_tank", "slate_hoodie", "charcoal_hoodie", "gray_sweats", "lavender_hoodie", "traditional" };

        public static void AddToRoster()
        {
            if (Roster.Find(Id) != null) return;
            Roster.All.Add(new PetInfo
            {
                Id = Id, Name = "Arpita", Species = "Animal Lover", CallHint = "She comes over, laughing",
                Bio = "Always laughing. Gets heart eyes over every animal, her dogs most of all.",
                Accent = 0xFFF2D3D7, Stats = new[] { 5, 5, 2, 5, 1 }, Tags = new[] { "human", "friend" }, DesktopScale = 1, WalkSpeed = 40, RunSpeed = 110,
            });
        }

        /// <summary>Things she does with someone: key, button, hint.</summary>
        public static readonly string[][] Things =
        {
            new[] { "squish", "Cuteness attack!", "She can't take it" }, new[] { "pet", "Pet someone", "Good baby" },
            new[] { "carry", "Pick someone up", "The little ones" }, new[] { "dance", "Dance party", "Everybody move" },
            new[] { "treat", "Give a treat", "Snack time" }, new[] { "race", "Catch me if you can", "Run, baby, run" },
            new[] { "fetch", "Play fetch", "For the dogs" }, new[] { "ride", "Ride Manny", "Fastest dolphin around" },
            new[] { "deer", "Ride Teddy", "Over the meadow, hop hop hop" },
            new[] { "home", "Go inside", "Cozy time in her cottage" },
        };

        private static readonly HashSet<string> Small = new HashSet<string> { "zorro", "mochi", "quacky", "sprout", "pebble", "sheldon", "noodle", "bandit" };
        private static readonly HashSet<string> Slow = new HashSet<string> { "sheldon", "noodle", "tater", "atlas" };

        public static bool Can(string what, DesktopPet her, DesktopPet them, PetContext ctx)
        {
            if (her == null || them == null || them == her || them.Done || them.Info.IsPerson) return false;      // what she does with Manav is in Manav.cs
            string id = them.Info.Id;
            if (what == "ride") return id == "bubbles" && them.Errand == null && !(ctx.Shore != null && ctx.Shore.Flood > 0);
            if (what == "deer" && id != "teddy") return false;
            if (them.Swims || Shore.InWater(them) || them is AtlasPet && what != "pet" && what != "squish" || !Director.Free(them, ctx, 4)) return false;
            switch (what)
            {
                case "carry": return Small.Contains(id);
                case "fetch": return them is DogPet;
                case "race": return !Slow.Contains(id);
                default: return true;
            }
        }

        /// <summary>Who lives in the cottage.</summary>
        public static bool LivesThere(string id) => id == Id || id == Manav.Id || Family.Is(id);

        /// <summary>In through her front door for a while. Null when her cottage isn't there (no land, or homes are off).</summary>
        public static Visit GoInside(PetContext ctx, double secs)
        {
            Home c = ctx.Shore == null ? null : ctx.World.Cottage;
            return c == null ? null : new Visit { Kind = "home", Priority = 2, AtHome = true, Inside = true, X = c.X, Lane = Shore.CottageLane - 2, Duration = secs };
        }

        /// <summary>Starts something with whoever she likes best that's around (the dogs first). False if nobody is.</summary>
        public static bool Start(string what, DesktopPet her, PetContext ctx, IList<DesktopPet> pets, DesktopPet them = null)
        {
            if (her == null || Shore.InWater(her) || (her.Errand is Adore a && a.Together || her.Errand is DeerRide) && them == null) return false;
            if (what == "home")
            {
                if (her.Errand is Visit v && v.Indoors) { her.EndErrand(); return true; }      // and out again
                Visit go = GoInside(ctx, Rng.Range(20, 45));
                if (go == null) return false;
                her.EndErrand();
                return her.Give(go);
            }
            them = them ?? Favorite(pets.Where(p => Can(what, her, p, ctx)).ToList());
            if (them == null || !Can(what, her, them, ctx)) return false;
            her.EndErrand();
            if (what == "ride")
            {
                ctx.World.Voice.Speak(her, "ride");
                return her.Give(new Ride(them, 16, new[] { "ride" }, false, () => them.Errand == null));
            }
            if (what == "deer")
            {
                them.EndErrand();
                var ride = new DeerRide(them);
                return her.Give(ride) && them.Give(new Carrying(ride, her));
            }
            return her.Give(new Adore(what, them));
        }

        private static DesktopPet Favorite(List<DesktopPet> list)
        {
            double r = Rng.Range(0, 1) * list.Sum(p => p is DogPet ? 4.0 : 1);
            foreach (DesktopPet p in list) if ((r -= p is DogPet ? 4 : 1) <= 0) return p;
            return list.LastOrDefault();
        }

        private static double rest = 6;
        /// <summary>Every so often the cuteness gets to her all by itself.</summary>
        public static void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            DesktopPet her = pets.FirstOrDefault(p => p.Info.Id == Id && !p.Done);
            if (her == null) return;
            if (her.SpeechLine != null && her.Errand == null && (her.Activity == PetActivity.Idle || her.Activity == PetActivity.Sitting)) her.Show("laugh");
            if ((rest -= dt) > 0 || her.Errand != null || her.Activity == PetActivity.Arriving || ctx.World.PartyOn || ctx.Shore != null && ctx.Shore.Flood > 0) return;
            rest = 5;
            DesktopPet them = Favorite(pets.Where(p => Can("pet", her, p, ctx)).ToList());
            if (them == null) { if (Rng.Chance(0.1)) Start("ride", her, ctx, pets); return; }
            var want = new[] { "squish", "squish", "squish", "pet", "pet", "carry", "carry", "dance", "treat", "race", "fetch", "fetch", "deer", "deer", "deer" }.Where(w => Can(w, her, them, ctx)).ToArray();
            if (Start(want[Rng.Source.Next(want.Length)], her, ctx, pets, them)) rest = Rng.Range(16, 32);
        }
    }

    /// <summary>Arpita's side: overcome by cuteness, over she goes, and then whatever it is they do together.</summary>
    public sealed class Adore : Errand
    {
        public readonly string What;
        public readonly DesktopPet Them;
        private int stage;                  // 0: can't cope, 1: on her way, 2: together
        private double t, goal;
        private Adored with;
        public bool Together => stage == 2;

        public Adore(string what, DesktopPet them) { What = what; Them = them; Kind = "adore"; Priority = 4; stage = what == "squish" ? 0 : 1; }
        public override PetActivity Activity => stage == 1 ? PetActivity.Walking : PetActivity.Coming;

        private double Seconds => What == "squish" ? 5.5 : What == "pet" ? 4.5 : What == "carry" ? 10 : What == "dance" ? 7 : What == "treat" ? 4 : What == "race" ? 8 : 3;
        private static void Line(PetContext ctx, DesktopPet p, string kind, string or = null) { if (!ctx.World.Voice.Speak(p, kind) && or != null) ctx.World.Voice.Speak(p, or); }

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            if (T == 0 && What == "squish") Line(ctx, p, "love_" + Them.Info.Id, "love");
            T += dt; t += dt;
            bool gone = Them.Done || Them.Activity == PetActivity.Leaving || Shore.InWater(Them) || ctx.Shore != null && ctx.Shore.Flood > 0.02 || stage == 2 && with != null && Them.Errand != with;
            if (gone || t > (stage == 2 ? Seconds : stage == 1 ? 16 : 3)) { if (with != null && Them.Errand == with) Them.EndErrand(); return false; }
            bool right = Them.Pos.X > p.Pos.X;
            switch (stage)
            {
                case 0:
                    p.FacingRight = right; p.Show("love"); Stand(p, ctx);
                    if (Rng.Chance(dt * 5)) ctx.World.Hearts(p.Pos.X, p.Pos.Y + 80, 1);
                    if (t > 1.5) { stage = 1; t = 0; }
                    return true;
                case 1:
                    bool fast = What == "squish" || What == "race";
                    double x = What == "fetch" ? p.Pos.X : Them.Pos.X + (right ? -1 : 1) * (Them.WidthPt * 0.36 + (fast ? 12 : 24));
                    p.LaneTarget = Math.Max(0, Them.Lane - 1);
                    if (p.HasLane) p.Lane += MathUtil.Clamp(p.LaneTarget - p.Lane, -80 * dt, 80 * dt);
                    p.Show(fast ? "run" : "walk");
                    bool there = p.MoveTo(x, fast ? 150 : 80, dt, ctx, 4);
                    Stand(p, ctx);
                    if (there) { p.FacingRight = right; Begin2(p, ctx); }
                    return true;
            }
            double w = ctx.World.Now, beat = ctx.World.Lights.Music.BeatAt(w), hop = Math.Abs(Math.Sin(beat * Math.PI));
            switch (What)
            {
                case "squish":
                    bool calm = t > 4;
                    p.Show(calm ? "laugh" : "love"); Stand(p, ctx, calm ? 0 : Math.Abs(Math.Sin(t * 13)) * 4);
                    if (!calm && Rng.Chance(dt * 9)) ctx.World.Hearts(Them.Pos.X, Them.Pos.Y + Them.HeightPt * 0.5, 1);
                    break;
                case "pet": case "treat":
                    p.Show("pet"); Stand(p, ctx);
                    if (Rng.Chance(dt * 2.5)) ctx.World.Hearts(Them.Pos.X, Them.Pos.Y + Them.HeightPt * 0.5, 1);
                    break;
                case "carry":
                    if (Math.Abs(goal - p.Pos.X) > 3) { p.Show("carry"); p.MoveTo(goal, 42, dt, ctx); } else p.Show("pet");
                    Stand(p, ctx);
                    break;
                case "dance": p.Show("laugh"); Stand(p, ctx, hop * 9); p.FacingRight = (int)(beat / 2) % 2 == 0; break;
                case "race":
                    p.Show("run");
                    if (p.MoveTo(goal, 135, dt, ctx, 4)) goal = Far(p, ctx);
                    Stand(p, ctx);
                    break;
                default: p.Show(t < 0.8 ? "pet" : "laugh"); Stand(p, ctx); break;
            }
            return true;
        }

        private static double Far(DesktopPet p, PetContext ctx) => p.Pos.X < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? Math.Min(ctx.Screen.MaxX - 70, p.Pos.X + 420) : Math.Max(ctx.Screen.MinX + 70, p.Pos.X - 420);

        private void Begin2(DesktopPet p, PetContext ctx)
        {
            stage = 2; t = 0;
            Line(ctx, p, What == "squish" ? "love" : What == "treat" ? "treat_give" : What);
            if (What == "squish") ctx.World.Hearts(Them.Pos.X, Them.Pos.Y + Them.HeightPt * 0.5, 6);
            if (What == "fetch") { ctx.World.Pack.Throw("ball", new Vec(p.Pos.X, p.Pos.Y + 60)); return; }
            goal = What == "carry" ? MathUtil.Clamp(p.Pos.X + (Rng.Bool() ? 1 : -1) * Rng.Range(140, 260), ctx.Screen.MinX + 70, ctx.Screen.MaxX - 70) : Far(p, ctx);
            Them.EndErrand();
            with = new Adored(this, p);
            if (!Them.Give(with)) t = 99;
        }
    }

    /// <summary>Arpita on Teddy: over she goes, he bows so she can get on, and then they bound across the meadow. He does the steering (Carrying).</summary>
    public sealed class DeerRide : Errand
    {
        public enum Part { Coming, Bowing, GettingOn, Riding, GettingOff }
        public const double Seconds = 20;
        // Where she sits, in points from the spot he stands on ("saddle" in teddy.json), and how far her seat is above her feet.
        private const double SeatX = -1.5, SeatY = 51, Hips = 33.5;
        public readonly DesktopPet Deer;
        public Part Now { get; private set; }
        public bool WantsOff;
        private double t;
        private Vec from;
        public DeerRide(DesktopPet deer) { Deer = deer; Kind = "deer"; Priority = 4; }
        public override PetActivity Activity => Now == Part.Coming ? PetActivity.Walking : PetActivity.Coming;
        private void Go(Part p) { Now = p; t = 0; }

        private Vec Seat() { double dip = (Deer.Errand as Carrying)?.Dip ?? 0; return new Vec(Deer.Pos.X + (Deer.FacingRight ? 1 : -1) * SeatX, Deer.Pos.Y + SeatY - Hips - dip); }

        /// <summary>Right on his back. He calls this too as he moves, so the two never come apart.</summary>
        internal void Sit(DesktopPet p)
        {
            if (p.HasLane) p.Lane = p.LaneTarget = Math.Max(0, Deer.Lane - 1);
            p.Show("saddle"); p.FacingRight = Deer.FacingRight; p.Pos = Seat();
        }

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt; t += dt;
            bool gone = Deer.Done || Deer.Activity == PetActivity.Leaving || Shore.InWater(Deer) || ctx.Shore != null && ctx.Shore.Flood > 0.02 || !(Deer.Errand is Carrying c && c.Ride == this);
            if (gone && Now != Part.GettingOff)
            {
                if (Now < Part.GettingOn) return false;
                from = p.Pos; Go(Part.GettingOff);
            }
            switch (Now)
            {
                case Part.Coming:
                    if (t > 16) return false;
                    bool right = Deer.Pos.X > p.Pos.X;
                    if (p.HasLane) { p.LaneTarget = Math.Max(0, Deer.Lane - 1); p.Lane += MathUtil.Clamp(p.LaneTarget - p.Lane, -80 * dt, 80 * dt); }
                    p.Show("run");
                    bool there = p.MoveTo(Deer.Pos.X + (right ? -1 : 1) * 40, 130, dt, ctx, 4);
                    Stand(p, ctx);
                    if (there) { p.FacingRight = right; Go(Part.Bowing); }
                    return true;
                case Part.Bowing:
                    p.Show("laugh"); Stand(p, ctx); p.FacingRight = Deer.Pos.X > p.Pos.X;
                    if (t > 0.9) { from = p.Pos; Go(Part.GettingOn); }
                    return true;
                case Part.GettingOn:
                    double k = Math.Min(1, t / 0.55); Vec seat = Seat();
                    if (p.HasLane) p.Lane = p.LaneTarget = Math.Max(0, Deer.Lane - 1);
                    p.Show(k < 0.45 ? "laugh" : "saddle"); p.FacingRight = k < 0.45 ? Deer.Pos.X > from.X : Deer.FacingRight;
                    p.Pos = new Vec(from.X + (seat.X - from.X) * k, from.Y + (seat.Y - from.Y) * k + Arc(k, 26));
                    if (k >= 1) { Go(Part.Riding); ctx.World.Voice.Speak(p, "saddle"); ctx.World.Hearts(p.Pos.X, p.Pos.Y + 80, 5); }
                    return true;
                case Part.Riding:
                    Sit(p);
                    if (t > Seconds * 0.55 && t - dt <= Seconds * 0.55) ctx.World.Voice.Speak(p, "saddle");
                    if (t > Seconds) WantsOff = true;                       // he stops when his hooves are on the ground
                    if (WantsOff && Deer.Errand is Carrying his && his.Landed) { from = p.Pos; Go(Part.GettingOff); }
                    return true;
                default:
                    double q = Math.Min(1, t / 0.5), ground = p.RestY(ctx), side = from.X + (p.FacingRight ? -1 : 1) * 44;
                    p.Show(q < 0.5 ? "saddle" : "laugh");
                    p.Pos = new Vec(MathUtil.Clamp(from.X + (side - from.X) * q, ctx.Screen.MinX + 30, ctx.Screen.MaxX - 30), from.Y + (ground - from.Y) * q + Arc(q, 20));
                    if (q >= 1) ctx.World.Hearts(Deer.Pos.X, Deer.Pos.Y + 60, 3);
                    return q < 1;
            }
        }
    }

    /// <summary>Teddy's side: waits, bows, and then leaps about with her on his back. Every few leaps there's a big one.</summary>
    public sealed class Carrying : Errand
    {
        public readonly DeerRide Ride;
        private readonly DesktopPet her;
        private double air, rest, goal = double.NaN;
        private int leaps;
        public bool Landed { get; private set; } = true;
        /// <summary>How far his back goes down when he crouches.</summary>
        public double Dip { get; private set; }
        public Carrying(DeerRide ride, DesktopPet her) { Ride = ride; this.her = her; Kind = "carrying"; Priority = 4; }
        public override PetActivity Activity => PetActivity.Sitting;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (her.Errand != Ride || her.Done || Shore.InWater(p)) return false;
            Dip = 0;
            switch (Ride.Now)
            {
                case DeerRide.Part.Coming: p.FacingRight = her.Pos.X > p.Pos.X; p.Show("idle"); Stand(p, ctx); return true;
                case DeerRide.Part.Bowing: p.Show("greet"); Stand(p, ctx); return true;
                case DeerRide.Part.GettingOn: p.Show("idle"); Stand(p, ctx); rest = 0.4; return true;
                case DeerRide.Part.GettingOff: p.Show("happy"); Stand(p, ctx); return true;
            }
            if (p.HasLane && p.Lane < 1.5) p.Lane = p.LaneTarget = 1.5;       // room for her in front
            if (rest > 0)
            {
                rest -= dt; Landed = true; air = 0; p.Show("happy"); Stand(p, ctx); Ride.Sit(her); return true;
            }
            double lo = ctx.Screen.MinX + 90, hi = ctx.Screen.MaxX - 90;
            if (double.IsNaN(goal) || Math.Abs(goal - p.Pos.X) < 8) goal = p.Pos.X < (lo + hi) / 2 ? Rng.Range(Math.Max(lo, (lo + hi) / 2), hi) : Rng.Range(lo, Math.Min(hi, (lo + hi) / 2));
            bool big = leaps % 4 == 3; double len = 0.6, k = air / len;
            Landed = false; p.Show("hop"); p.FacingRight = goal > p.Pos.X;
            if (k > 0.12 && k < 0.86) p.Pos = new Vec(p.Pos.X + MathUtil.Clamp(goal - p.Pos.X, -(big ? 190 : 150) * dt, (big ? 190 : 150) * dt), p.Pos.Y);
            Stand(p, ctx, GraphPet.Bound(k, big ? 46 : 24));
            Dip = k < 1 / 6.0 ? 4.5 : k > 5 / 6.0 ? 3 : 0;
            air += dt;
            if (air >= len)
            {
                air -= len; leaps++; Landed = true;
                for (int i = 0; i < (big ? 4 : 2); i++)
                    ctx.World.Puff(ctx.World.IsNight ? "firefly" : big ? "heart" : "dust", p.Pos.X + Rng.Range(-30, 30), p.Pos.Y + Rng.Range(0, 6), Rng.Range(-26, 26), Rng.Range(14, 34), 0.9);
                if (Ride.WantsOff) { rest = 9; Dip = 0; Stand(p, ctx); }
                else if (leaps % 9 == 0) rest = 0.9;
            }
            Ride.Sit(her);
            return true;
        }
    }

    /// <summary>The animal's side: leaning in, wagging, being carried, dancing along.</summary>
    public sealed class Adored : Errand
    {
        private readonly Adore love;
        private readonly DesktopPet her;
        public Adored(Adore love, DesktopPet her) { this.love = love; this.her = her; Kind = "adored"; Priority = 4; }
        public override PetActivity Activity => PetActivity.Sitting;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (her.Errand != love) return false;
            bool right = her.Pos.X > p.Pos.X;
            switch (love.What)
            {
                case "carry":
                    p.Show("pet_up", "sit", "loaf", "happy", "idle");
                    p.Lane = p.LaneTarget = Math.Max(0, her.Lane - 1);
                    p.Pos = new Vec(her.Pos.X + (her.FacingRight ? 24 : -24), her.Pos.Y + 34);
                    p.FacingRight = !her.FacingRight;
                    break;
                case "dance":
                    double beat = ctx.World.Lights.Music.BeatAt(ctx.World.Now);
                    p.Show("wag", "happy", "pet_reaction", "curious", "idle");
                    Stand(p, ctx, (1 - Math.Abs(Math.Sin(beat * Math.PI))) * 9); p.FacingRight = (int)(beat / 2) % 2 != 0;
                    break;
                case "race":
                    p.Show(p.FirstClip("run", "scurry", "hop", "belly_slide", "scoot", "waddle", "walk", "idle"));
                    if (Math.Abs(her.Pos.X - p.Pos.X) > 50) p.MoveTo(her.Pos.X, 122, dt, ctx, 46);
                    Stand(p, ctx);
                    break;
                case "treat":
                    p.FacingRight = right; p.Show("nibble", "snack", "tongue_catch", "pet_fwd", "happy", "idle"); Stand(p, ctx);
                    break;
                default:
                    p.FacingRight = right;
                    p.Show(p.Info.Id == "zorro" && love.What == "squish" && T > 2.5 ? "belly" : "pet_up", "happy", "pet_reaction", "curious", "sit", "idle");
                    Stand(p, ctx, love.What == "squish" && T < 4 ? Math.Abs(Math.Sin(T * 17)) * 2 : 0);
                    break;
            }
            return true;
        }
    }
}
