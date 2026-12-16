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
            new[] { "home", "Go inside", "Cozy time in her cottage" },
        };

        private static readonly HashSet<string> Small = new HashSet<string> { "zorro", "mochi", "quacky", "sprout", "pebble", "sheldon", "noodle", "bandit" };
        private static readonly HashSet<string> Slow = new HashSet<string> { "sheldon", "noodle", "tater", "atlas" };

        public static bool Can(string what, DesktopPet her, DesktopPet them, PetContext ctx)
        {
            if (her == null || them == null || them == her || them.Done || them.Info.IsPerson) return false;      // what she does with Manav is in Manav.cs
            string id = them.Info.Id;
            if (what == "ride") return id == "bubbles" && them.Errand == null && !(ctx.Shore != null && ctx.Shore.Flood > 0);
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
        public static bool LivesThere(string id) => id == Id || id == Manav.Id;

        /// <summary>In through her front door for a while. Null when her cottage isn't there (no land, or homes are off).</summary>
        public static Visit GoInside(PetContext ctx, double secs)
        {
            Home c = ctx.Shore == null ? null : ctx.World.Cottage;
            return c == null ? null : new Visit { Kind = "home", Priority = 2, AtHome = true, Inside = true, X = c.X, Lane = Shore.CottageLane - 2, Duration = secs };
        }

        /// <summary>Starts something with whoever she likes best that's around (the dogs first). False if nobody is.</summary>
        public static bool Start(string what, DesktopPet her, PetContext ctx, IList<DesktopPet> pets, DesktopPet them = null)
        {
            if (her == null || Shore.InWater(her) || her.Errand is Adore a && a.Together && them == null) return false;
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
            var want = new[] { "squish", "squish", "squish", "pet", "pet", "carry", "carry", "dance", "treat", "race", "fetch", "fetch" }.Where(w => Can(w, her, them, ctx)).ToArray();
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
