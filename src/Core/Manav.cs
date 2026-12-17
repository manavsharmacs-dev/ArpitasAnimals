using System;
using System.Collections.Generic;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Manav (id "manny"), head over heels for Arpita: he tells her so every minute or so and she answers, and the two
    /// of them hug, dance and go for walks on the land. His words are in personality.json and his pictures come from
    /// tools/manav_art.py. The Mac app has the same in mac/Sources/CoupleLife.swift.
    /// </summary>
    public static class Manav
    {
        public const string Id = "manny";
        public static readonly string[] Outfits = { "default", "casual", "blue_zip", "black_zip" };
        /// <summary>What they do together: key, button, hint.</summary>
        public static readonly string[][] Together =
        {
            new[] { "hug", "Share a hug", "With Arpita" }, new[] { "couple_dance", "Dance together", "Two left feet" }, new[] { "stroll", "Take a walk together", "Along the grass" },
        };
        public static readonly string[][] Things = new[] { new[] { "sweet", "Say something sweet", "He means every word" } }.Concat(Together).Concat(new[] { new[] { "home", "Go inside", "Into the cottage" } }).ToArray();

        public static void AddToRoster()
        {
            if (Roster.Find(Id) != null) return;
            Roster.All.Add(new PetInfo
            {
                Id = Id, Name = "Manav", Species = "Arpita's boyfriend", CallHint = "He walks over",
                Bio = "Head over heels for Arpita, and he tells her all the time.",
                Accent = 0xFF67A7B8, Stats = new[] { 4, 5, 2, 4, 2 }, Tags = new[] { "human", "friend" }, DesktopScale = 1, WalkSpeed = 38, RunSpeed = 100,
            });
        }

        private static DesktopPet Find(IList<DesktopPet> pets, string id) => pets.FirstOrDefault(p => p.Info.Id == id && !p.Done);
        private static bool Here(DesktopPet p) => p != null && !(p.Errand is Visit v && v.Indoors) && p.Activity != PetActivity.Leaving && p.Activity != PetActivity.Arriving && p.Activity != PetActivity.Sleeping;

        /// <summary>Can the two of them do something together right now? (Both on the land, and not busy with something bigger.)</summary>
        public static bool Can(PetContext ctx, IList<DesktopPet> pets)
        {
            DesktopPet her = Find(pets, Arpita.Id), him = Find(pets, Id);
            if (!Here(her) || !Here(him) || ctx.World.PartyOn || ctx.Shore != null && (ctx.Shore.Flood > 0.02 || ctx.Shore.Underwater)) return false;
            return !Shore.InWater(her) && !Shore.InWater(him) && Director.Free(her, ctx, 5) && Director.Free(him, ctx, 5);
        }

        /// <summary>Starts a hug, a dance or a walk. False if they can't right now.</summary>
        public static bool Start(string what, PetContext ctx, IList<DesktopPet> pets)
        {
            if (!Can(ctx, pets)) return false;
            DesktopPet her = Find(pets, Arpita.Id), him = Find(pets, Id);
            her.EndErrand(); him.EndErrand();
            var plan = new CouplePlan(what, her, him, ctx);
            if (!her.Give(plan.Hers)) return false;
            if (him.Give(plan.His)) return true;
            her.EndErrand();
            return false;
        }

        /// <summary>One of his buttons. Says why when it can't happen.</summary>
        public static void Do(string action, DesktopPet him, PetContext ctx, IList<DesktopPet> pets)
        {
            if (action == "sweet") { him.Hush(); SaySweet(ctx, pets, true); return; }
            if (action == "home")
            {
                if (him.Errand is Visit v && v.Indoors) { him.EndErrand(); return; }
                Visit go = Shore.InWater(him) ? null : Arpita.GoInside(ctx, Rng.Range(20, 45));
                if (go == null) { him.Say(Shore.InWater(him) ? "Let me dry off first!" : "The cottage isn't out right now!", 2.5); return; }
                him.EndErrand(); him.Give(go);
                return;
            }
            if (Start(action, ctx, pets)) return;
            bool sea = Shore.InWater(him) || ctx.Shore != null && ctx.Shore.Flood > 0;
            him.Say(sea ? "When we're back on land!" : Find(pets, Arpita.Id) == null ? "Where's Arpita?" : "In a minute, she's busy!", 2.5);
        }

        private static double rest = 18, sweetRest = 14, reply = -1;

        /// <summary>He tells her he loves her; she answers when he's finished.</summary>
        public static bool SaySweet(PetContext ctx, IList<DesktopPet> pets, bool asked = false)
        {
            DesktopPet him = Find(pets, Id), her = Find(pets, Arpita.Id);
            if (!Here(him) || him.SpeechLine != null || !asked && him.Errand is GatherPart || !ctx.World.Voice.Speak(him, "sweet")) return false;
            sweetRest = Rng.Range(45, 100); reply = Here(her) ? 0.4 : -1;
            if (!Shore.InWater(him)) ctx.World.Hearts(him.Pos.X, him.Pos.Y + him.HeightPt * 0.8, 4);
            if (Here(her) && him.Errand == null && (him.Activity == PetActivity.Idle || him.Activity == PetActivity.Sitting)) him.FacingRight = her.Pos.X > him.Pos.X;
            return true;
        }

        public static void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            DesktopPet him = Find(pets, Id), her = Find(pets, Arpita.Id);
            if (him == null) { reply = -1; return; }
            if (him.SpeechLine != null && him.Errand == null && (him.Activity == PetActivity.Idle || him.Activity == PetActivity.Sitting)) him.Show("love");
            if (her == null) { reply = -1; return; }
            if (reply > 0 && him.SpeechLine == null && (reply -= dt) <= 0 && Here(her) && her.SpeechLine == null) ctx.World.Voice.Speak(her, "sweet_reply");
            if (ctx.World.PartyOn) return;
            bool turning = ctx.Shore != null && ctx.Shore.Flood > 0 && ctx.Shore.Flood < 1;
            if ((sweetRest -= dt) <= 0 && (turning || her.SpeechLine != null || !Here(her) || ctx.World.Voice.Busy || !SaySweet(ctx, pets))) sweetRest = 6;
            if ((rest -= dt) > 0) return;
            rest = 5;
            if (her.Errand == null && him.Errand == null && !ctx.World.Snowing && Start(Together[Rng.Source.Next(Together.Length)][0], ctx, pets)) rest = Rng.Range(45, 80);
        }
    }

    /// <summary>The two of them doing something together: each has a half of it, and when one half ends so does the other.</summary>
    public sealed class CouplePlan
    {
        public readonly string What;
        public readonly DesktopPet Her, Him;
        public readonly CoupleHalf Hers, His;
        /// <summary>They've reached each other.</summary>
        public bool Together { get; private set; }
        internal readonly double Center, Lane, Gap;
        internal readonly bool HerLeft;
        internal double T;
        internal bool HerReady, HimReady;
        internal double Seconds => What == "hug" ? 5 : What == "stroll" ? 10 : 8;

        public CouplePlan(string what, DesktopPet her, DesktopPet him, PetContext ctx)
        {
            What = what; Her = her; Him = him;
            // Side by side, or close enough for his arm to go around her.
            Gap = (what == "hug" ? 14.5 : what == "stroll" ? 22 : 31) * (her.Scale + him.Scale) / 2;
            Center = MathUtil.Clamp((her.Pos.X + him.Pos.X) / 2, ctx.Screen.MinX + 70 + Gap, Math.Max(ctx.Screen.MinX + 70 + Gap, ctx.Screen.MaxX - 70 - Gap));
            Lane = MathUtil.Clamp((her.Lane + him.Lane) / 2, 2, Shore.MaxLane);
            HerLeft = her.Pos.X <= him.Pos.X;
            Hers = new CoupleHalf(this, true); His = new CoupleHalf(this, false);
        }

        internal void Meet(PetContext ctx)
        {
            if (Together || !HerReady || !HimReady) return;
            Together = true; T = 0;
            if (Him.SpeechLine == null) ctx.World.Voice.Speak(Him, What == "couple_dance" ? "dance" : What);
        }
    }

    public sealed class CoupleHalf : Errand
    {
        public readonly CouplePlan Plan;
        private readonly bool hers;
        internal CoupleHalf(CouplePlan plan, bool hers) { Plan = plan; this.hers = hers; Kind = "couple"; Priority = 4; }
        public override PetActivity Activity => Plan.Together && Plan.What != "stroll" ? PetActivity.Sitting : PetActivity.Coming;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            DesktopPet other = hers ? Plan.Him : Plan.Her;
            if (other.Done || T > 0.1 && other.Errand != (hers ? Plan.His : Plan.Hers) || ctx.Shore != null && ctx.Shore.Flood > 0.02) return false;
            if (hers) Plan.T += dt;                       // one clock for both
            if (Plan.T > (Plan.Together ? Plan.Seconds : 30)) return false;
            bool left = hers == Plan.HerLeft;
            // He's just in front of her for a hug, so his arm shows around her.
            double lane = Plan.Lane - (!hers && Plan.What == "hug" ? 1 : 0);
            if (p.HasLane) { p.LaneTarget = lane; p.Lane += MathUtil.Clamp(lane - p.Lane, -50 * dt, 50 * dt); }
            if (!Plan.Together)
            {
                p.Show("walk");
                bool there = p.MoveTo(Plan.Center + (left ? -Plan.Gap : Plan.Gap), 75, dt, ctx, 2);
                if (there) { p.Show("idle"); p.FacingRight = left; }
                if (hers) Plan.HerReady = there; else Plan.HimReady = there;
                Stand(p, ctx);
                Plan.Meet(ctx);
                return true;
            }
            switch (Plan.What)
            {
                case "hug":
                    p.FacingRight = left; p.Show(hers ? "laugh" : "hug", "idle"); Stand(p, ctx);
                    if (hers && Rng.Chance(dt * 3)) ctx.World.Hearts((p.Pos.X + other.Pos.X) / 2, p.Pos.Y + 92 * p.Scale, 1);
                    break;
                case "stroll":
                    double go = Plan.Center < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? 1 : -1, x = p.Pos.X + go * 36 * dt;
                    if (x < ctx.Screen.MinX + 45 || x > ctx.Screen.MaxX - 45) return false;
                    p.FacingRight = go > 0; p.Show("walk"); p.Pos = new Vec(x, p.Pos.Y); Stand(p, ctx);
                    break;
                default:
                    double beat = ctx.World.Lights.Music.BeatAt(ctx.World.Now), hop = Math.Abs(Math.Sin(beat * Math.PI));
                    p.Show("laugh"); Stand(p, ctx, (hers ? hop : 1 - hop) * 8);
                    p.FacingRight = (int)Math.Floor(beat / 2) % 2 == 0 == hers;
                    break;
            }
            return true;
        }
    }
}
