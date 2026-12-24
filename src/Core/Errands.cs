using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// A job that takes over an animal for a while: going home, hiding from the snow, eating a
    /// treat, marching in a parade, riding on a friend, running from Zorro... While it runs, the
    /// animal's own behaviour waits; afterwards it carries on from where the errand left it.
    /// </summary>
    public abstract class Errand
    {
        public string Kind;
        /// <summary>A new errand only replaces a current one with a lower priority.</summary>
        public int Priority = 1;
        /// <summary>Clicking the animal ends it (wakes it up, gets it off its perch...).</summary>
        public bool EndsOnClick = true;
        /// <summary>Seconds since it began.</summary>
        public double T;

        public virtual PetActivity Activity => PetActivity.Walking;
        public virtual void Begin(DesktopPet p) { }
        /// <summary>She clicked the animal (only for errands a click doesn't end).</summary>
        public virtual void Clicked(DesktopPet p, PetContext ctx) { }
        /// <summary>One step; false when it's finished.</summary>
        public abstract bool Step(DesktopPet p, double dt, PetContext ctx);
        /// <summary>It finished by itself (not when something else cut it short).</summary>
        public virtual void End(DesktopPet p, PetContext ctx) { }
        /// <summary>Out of sight for now (in a cloud of dust).</summary>
        public virtual bool Hides => false;

        protected static void Stand(DesktopPet p, PetContext ctx, double lift = 0) => p.Pos = new Vec(p.Pos.X, p.RestY(ctx) + lift);

        /// <summary>A smooth hop height: 0 → peak → 0 as k goes 0 → 1.</summary>
        protected static double Arc(double k, double peak) => 4 * k * (1 - k) * peak;
    }

    /// <summary>Go somewhere (fast or at a stroll), hop up to a perch if it has one, and stay a while
    /// doing something (sleeping in the doggie bed, loafing on the cat tree, hiding from the snow).</summary>
    public class Visit : Errand
    {
        public double X;
        /// <summary>Height above its resting height once it's there (the top of the cat tree).</summary>
        public double Perch;
        public bool Fast;
        /// <summary>What it does while there (first clip it has).</summary>
        public string[] Clips = { "idle" };
        /// <summary>After this many seconds there, switch to these (e.g. lie down, then fall asleep).</summary>
        public double ThenAfter = -1;
        public string[] ThenClips;
        public double Duration = 20;
        /// <summary>Optional: stay until this says it's time to go (e.g. the snow has stopped).</summary>
        public Func<PetContext, bool> Until;
        /// <summary>Optional: a reaction before setting off (Twix hissing at the snow), and for how long.</summary>
        public string[] Intro;
        public double IntroSecs = 0.8;
        public bool FaceRight, Face;
        /// <summary>Going to its home (so it lines up with it on the land).</summary>
        public bool AtHome;
        /// <summary>How far back on the land its home stands.</summary>
        public double Lane = Shore.HomeLane;
        /// <summary>It goes in through the door, so there's nothing to see until it comes out again (Arpita's cottage).</summary>
        public bool Inside;
        public bool Indoors { get; private set; }

        private bool arrived, leavingPerch;
        public bool Arrived => arrived;
        private double held, lift, hopT;

        public override PetActivity Activity
        {
            get
            {
                if (!arrived) return Fast ? PetActivity.Coming : PetActivity.Walking;
                string[] c = ThenAfter >= 0 && held >= ThenAfter ? ThenClips : Clips;
                return c != null && c.Length > 0 && (c[0] == "sleep" || c[0] == "soak") ? PetActivity.Sleeping : PetActivity.Sitting;
            }
        }

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (Intro != null && T < IntroSecs)
            {
                p.Show(Intro);
                Stand(p, ctx);
                return true;
            }
            if (!arrived)
            {
                p.Show(p.MoveClip(Fast));
                double speed = Fast ? Math.Max(p.Info.RunSpeed, 90) : Math.Max(p.Info.WalkSpeed * 1.4, 46);
                if (p.MoveTo(X, speed, dt, ctx)) { arrived = true; hopT = Perch > 0 ? 0 : -1; if (Face) p.FacingRight = FaceRight; }
                Stand(p, ctx);
                return true;
            }

            // Hop up onto the perch (and back down when it's time to go).
            if (hopT >= 0)
            {
                hopT += dt;
                double k = Math.Min(1, hopT / 0.45);
                lift = leavingPerch ? Perch * (1 - k) + Arc(k, 10) : Perch * k + Arc(k, 16);
                p.Show(p.FirstClip("hop", "jump", "fly", "walk", "idle"));
                Stand(p, ctx, lift);
                if (k >= 1) { hopT = -1; if (leavingPerch) return false; }
                return true;
            }

            if (Inside && !Indoors)
            {
                // Up to the door first.
                if (Math.Abs(p.Lane - Lane) > 2 && T < 60) { p.Show(p.MoveClip(Fast)); Stand(p, ctx); return true; }
                Indoors = true; p.Hush();
            }
            held += dt;
            p.Show(ThenAfter >= 0 && held >= ThenAfter && ThenClips != null ? ThenClips : Clips);
            Stand(p, ctx, lift);
            bool done = Until != null ? Until(ctx) : held >= Duration;
            if (done)
            {
                if (Perch > 0 && lift > 0) { leavingPerch = true; hopT = 0; return true; }
                return false;
            }
            return true;
        }
    }

    /// <summary>Run over to a treat and eat it (faster, with hearts, if it's their favourite).</summary>
    public sealed class Eat : Errand
    {
        public readonly Treat Treat;
        public readonly bool Loves;
        private double eating = -1;

        public Eat(Treat t, bool loves) { Treat = t; Loves = loves; Kind = "eat"; Priority = 5; }

        public override PetActivity Activity => eating >= 0 ? PetActivity.Sitting : PetActivity.Coming;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (Treat.Eaten || (Treat.ClaimedBy != null && Treat.ClaimedBy != p)) return false;
            if (eating < 0)
            {
                // Stop with its mouth over the treat.
                double side = p.Pos.X <= Treat.X ? -1 : 1;
                double x = Treat.X + side * p.WidthPt * 0.22;
                p.Show(p.MoveClip(true));
                double speed = Math.Max(p.Info.RunSpeed, 80) * (Loves ? 1.15 : 0.85);
                bool there = p.MoveTo(x, speed, dt, ctx, 4);
                Stand(p, ctx);
                if (there && Treat.Landed)
                {
                    eating = 0;
                    p.FacingRight = Treat.X >= p.Pos.X;
                }
                return T < 40;
            }
            eating += dt;
            p.Show("nibble", "snack", "eat", "tongue_flick", "happy", "wag", "idle");
            Stand(p, ctx);
            if (eating >= 2.2)
            {
                Treat.Eaten = true;
                ctx.World.Voice.Ate(p);
                ctx.World.Hearts(p.Pos.X, p.Pos.Y + p.HeightPt * 0.6, Loves ? 6 : 2);
                return false;
            }
            return true;
        }
    }

    /// <summary>Plays a little sequence of reactions in place ("moo", "clap", "retract → hidden → emerge").</summary>
    public sealed class React : Errand
    {
        private readonly string[] clips;
        private readonly double each;
        private readonly double hop;

        public React(string[] clips, double eachSecs = 1.0, double hop = 0, string kind = "react")
        {
            this.clips = clips; each = eachSecs; this.hop = hop; Kind = kind; Priority = 4;
        }

        public override PetActivity Activity => PetActivity.Idle;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            int i = (int)(T / each);
            if (i >= clips.Length) return false;
            p.Show(clips[i]);
            Stand(p, ctx, hop > 0 && T < 0.45 ? Arc(T / 0.45, hop) : 0);
            return true;
        }
    }

    /// <summary>Gets away from another animal, each in its own style: running, hopping, belly-sliding,
    /// diving under the water, hiding in a shell, or — for Tater — not caring at all.</summary>
    public sealed class Flee : Errand
    {
        public readonly DesktopPet From;
        public readonly string Style;
        private double targetX = double.NaN;
        private readonly string[] intro;

        public Flee(DesktopPet from, string style, string[] intro = null)
        {
            From = from; Style = style; this.intro = intro; Kind = "flee"; Priority = 6;
        }

        public override PetActivity Activity => Style == "hide" || Style == "coil" || Style == "shrug" ? PetActivity.Idle : PetActivity.Fleeing;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            double t = T;
            if (intro != null)
            {
                if (t < 0.6) { p.Show(intro); Stand(p, ctx, Style == "yelp" ? Arc(t / 0.6, 14) : 0); if (From != null) p.FacingRight = From.Pos.X > p.Pos.X; return true; }
                t -= 0.6;
            }
            switch (Style)
            {
                case "hide":   // Sheldon: into his shell until the coast is clear
                    p.Show(t < 0.6 ? "retract" : t < 3.6 ? "hidden" : "emerge");
                    Stand(p, ctx);
                    return t < 4.2;
                case "coil":
                    p.Show("coil", "idle");
                    Stand(p, ctx);
                    return t < 2.6;
                case "shrug":
                    p.Show("curious", "idle");
                    Stand(p, ctx);
                    return t < 1.4;
            }

            if (double.IsNaN(targetX))
            {
                double away = From == null ? (Rng.Bool() ? 1 : -1) : (p.Pos.X >= From.Pos.X ? 1 : -1);
                double half = p.WidthPt / 2;
                double min = ctx.Screen.MinX + half, max = ctx.Screen.MaxX - half;
                targetX = MathUtil.Clamp(p.Pos.X + away * 300, min, max);
                if (Math.Abs(targetX - p.Pos.X) < 60) targetX = MathUtil.Clamp(p.Pos.X - away * 300, min, max);
            }
            double speed = Math.Max(p.Info.RunSpeed * 1.15, 110);
            double lift = 0;
            switch (Style)
            {
                case "hop":
                    p.Show("hop", "run");
                    lift = Arc((t % 0.5) / 0.5, 18);
                    break;
                case "slide":
                    p.Show("belly_slide", "slide", "run");
                    speed *= 1.3;
                    break;
                case "dive":
                    p.Show(t < 0.6 ? "dive" : "swim");
                    lift = t < 0.6 ? -8 * Math.Sin(Math.PI * t / 0.6) : 0;
                    break;
                case "fly":
                    p.Show("fly", "run");
                    lift = Arc(Math.Min(1, t / 1.6), 70);
                    break;
                default:
                    p.Show(p.MoveClip(true));
                    break;
            }
            bool there = p.MoveTo(targetX, speed, dt, ctx);
            Stand(p, ctx, lift);
            return !(there && (Style != "fly" || t >= 1.6)) && t < 6;
        }
    }

    /// <summary>Manny swims over to a friend, pops up and blows a spray of water hearts at them.</summary>
    public sealed class Spray : Errand
    {
        public readonly DesktopPet Target;
        private bool arrived, reacted;
        private double sprayT, puff;

        public Spray(DesktopPet target) { Target = target; Kind = "spray"; Priority = 4; }

        public override PetActivity Activity => arrived ? PetActivity.Idle : PetActivity.Walking;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (Target == null || Target.Done || T > 25) return false;
            if (!arrived)
            {
                double side = p.Pos.X <= Target.Pos.X ? -1 : 1;
                p.Show("swim");
                arrived = p.MoveTo(Target.Pos.X + side * (Target.WidthPt / 2 + p.WidthPt * 0.45 + 30), Math.Max(p.Info.WalkSpeed * 2, 70), dt, ctx, 6);
                Stand(p, ctx, Math.Sin(ctx.Now * 4) * 2);
                if (arrived) p.FacingRight = Target.Pos.X > p.Pos.X;
                return true;
            }
            sprayT += dt;
            p.FacingRight = Target.Pos.X > p.Pos.X;
            p.Show(sprayT < 0.5 ? "surface" : "happy");
            Stand(p, ctx, sprayT < 0.5 ? 6 * sprayT / 0.5 : 6);
            if (sprayT >= 0.5 && sprayT < 1.8)
            {
                puff -= dt;
                if (puff <= 0)
                {
                    // From his blowhole: the top of his head, a little behind the front.
                    double bx = p.Pos.X + (p.FacingRight ? 0.12 : -0.12) * p.WidthPt;
                    ctx.World.Spray(bx, p.Pos.Y + p.HeightPt * 0.55, Target.Pos.X);
                    puff = 0.11;
                }
            }
            if (!reacted && sprayT >= 1.3)
            {
                reacted = true;
                Errand r = Reactions.Sprayed(Target, p);
                if (r != null && (Target.Errand == null || Target.Errand.Priority < r.Priority)) Target.Give(r);
            }
            return sprayT < 2.6;
        }
    }

    /// <summary>Twix stalks up to a dog, puffs up and hisses, and swipes — the dog yelps and runs.</summary>
    public sealed class Scare : Errand
    {
        public readonly DesktopPet Dog;
        private double at = -1;
        private bool swiped;

        public Scare(DesktopPet dog) { Dog = dog; Kind = "scare"; Priority = 4; }

        public override PetActivity Activity => at < 0 ? PetActivity.Walking : PetActivity.Idle;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (Dog == null || Dog.Done || T > 20) return false;
            if (at < 0)
            {
                double side = p.Pos.X <= Dog.Pos.X ? -1 : 1;
                p.Show("walk");
                bool there = p.MoveTo(Dog.Pos.X + side * (Dog.WidthPt * 0.42 + p.WidthPt * 0.3), Math.Max(p.Info.WalkSpeed * 1.5, 60), dt, ctx, 5);
                Stand(p, ctx);
                if (there) at = 0;
                return true;
            }
            at += dt;
            p.FacingRight = Dog.Pos.X > p.Pos.X;
            if (at < 0.8) p.Show("startled");          // puffed up and hissing
            else if (at < 1.4)
            {
                p.Show("swipe", "pounce");
                if (!swiped)
                {
                    swiped = true;
                    var run = new Flee(p, "yelp", new[] { "bark", "idle" });
                    if (Dog.Errand == null || Dog.Errand.Priority < run.Priority) Dog.Give(run);
                }
            }
            else p.Show("sit", "idle");
            Stand(p, ctx);
            return at < 2.6;
        }
    }

    /// <summary>Climbs (or flies) onto a friend's back and rides along: Gilly on Sheldon's shell,
    /// Quacky on Arpa while she floats.</summary>
    public sealed class Ride : Errand
    {
        public readonly DesktopPet Mount;
        private readonly Func<bool> stillOk;
        private readonly double duration;
        private readonly string[] clips;
        private readonly bool flies;
        private Vec from;
        private double onT = -1, offT = -1;

        public Ride(DesktopPet mount, double duration, string[] clips, bool flies, Func<bool> stillOk = null)
        {
            Mount = mount; this.duration = duration; this.clips = clips; this.flies = flies; this.stillOk = stillOk;
            Kind = "ride"; Priority = 3;
        }

        public bool Riding => onT >= 0.6 && offT < 0;
        /// <summary>On its friend, or on the way up.</summary>
        public bool Boarding => onT >= 0 && offT < 0;
        public override PetActivity Activity => Riding ? PetActivity.Sitting : PetActivity.Walking;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            bool ok = Mount != null && !Mount.Done && Mount.Activity != PetActivity.Leaving && (stillOk == null || stillOk()) && T < duration
                && !(ctx.Shore != null && ctx.Shore.Underwater);
            Vec seat = Mount == null ? p.Pos
                : new Vec(Mount.Pos.X + Mount.BodyCenterOffsetPt(), Mount.Pos.Y + Mount.BackHeightPt() - 3 * Mount.Scale - (p.Swims ? 34 : 0));

            if (onT < 0)
            {
                if (!ok) return false;
                // Get close first (walk/swim/fly over).
                double gap = Math.Abs(p.Pos.X - Mount.Pos.X);
                if (gap > 60 && !flies)
                {
                    p.Show(p.MoveClip(false));
                    p.MoveTo(Mount.Pos.X, Math.Max(p.Info.WalkSpeed * 1.6, 50), dt, ctx, 40);
                    Stand(p, ctx);
                    return T < 25;
                }
                onT = 0;
                from = p.Pos;
            }
            if (offT < 0 && !ok) { offT = 0; from = p.Pos; }

            if (offT >= 0)
            {
                // Hop off beside them.
                offT += dt;
                double k = Math.Min(1, offT / 0.5);
                double gx = from.X + (p.FacingRight ? 1 : -1) * 40;
                p.Show(flies ? "fly" : p.FirstClip("hop", "jump", "idle"));
                p.Pos = new Vec(from.X + (gx - from.X) * k, from.Y + (p.RestY(ctx) - from.Y) * k + Arc(k, 14));
                return k < 1;
            }

            if (onT < (flies ? 1.4 : 0.6))
            {
                onT += dt;
                double k = Math.Min(1, onT / (flies ? 1.4 : 0.6));
                p.Show(flies ? "fly" : p.FirstClip("hop", "jump", "idle"));
                p.FacingRight = seat.X >= from.X;
                p.Pos = new Vec(from.X + (seat.X - from.X) * k, from.Y + (seat.Y - from.Y) * k + Arc(k, flies ? 60 : 16));
                return true;
            }
            onT += dt;
            p.Show(clips);
            p.FacingRight = Mount.FacingRight;
            p.Pos = seat;
            return true;
        }
    }

    /// <summary>Pebble loves the snow: rolls in it, belly-slides and flaps happily until it stops.</summary>
    public sealed class SnowPlay : Errand
    {
        private double targetX = double.NaN;
        public SnowPlay() { Kind = "snow_play"; Priority = 3; }

        public override PetActivity Activity => PetActivity.Idle;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (!ctx.World.Snowing) return false;
            double c = T % 7;
            if (c < 3) { p.Show("snow_play", "happy"); targetX = double.NaN; }
            else if (c < 5.2)
            {
                if (double.IsNaN(targetX)) targetX = p.Pos.X + (Rng.Bool() ? 160 : -160);
                p.Show("belly_slide", "waddle");
                p.MoveTo(targetX, Math.Max(p.Info.RunSpeed * 1.4, 70), dt, ctx);
            }
            else p.Show("flap", "happy");
            Stand(p, ctx);
            return true;
        }
    }

    /// <summary>Everyone lines up and marches across the screen; the swimmers leap as they go.</summary>
    public sealed class Parade : Errand
    {
        public readonly ParadePlan Plan;
        public readonly int Index;
        private bool lined;
        private double cheer = -1;

        public Parade(ParadePlan plan, int index) { Plan = plan; Index = index; Kind = "parade"; Priority = 9; EndsOnClick = false; }

        public override PetActivity Activity => PetActivity.Walking;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (cheer >= 0)
            {
                cheer += dt;
                p.Show("happy", "wag", "flap", "clap", "idle");
                Stand(p, ctx, Arc(Math.Min(1, (cheer % 0.7) / 0.7), 10));
                return cheer < 2.2;
            }
            if (!Plan.Marching)
            {
                // Line up at the left, leader in front.
                double x = Plan.LineX(Index);
                p.Show(p.MoveClip(true));
                if (!lined && p.MoveTo(x, Math.Max(p.Info.RunSpeed, 120), dt, ctx, 3)) { lined = true; Plan.Arrived++; }
                if (lined) { p.FacingRight = true; p.Show("idle"); }
                Stand(p, ctx);
                if (Plan.Arrived >= Plan.Count || T > 9) Plan.StartMarch(ctx.World.Now);
                return true;
            }
            double mt = ctx.World.Now - Plan.MarchAt;
            double target = Plan.LineX(Index) + Plan.Speed * mt;
            p.FacingRight = true;
            double lift = 0;
            if (p.Swims)
            {
                // Leap every couple of seconds, each a little after the one ahead.
                double c = (mt + Index * 0.45) % 2.4;
                if (c < 0.9) { p.Show("leap", "flip", "swim"); lift = Arc(c / 0.9, 30); }
                else p.Show("swim");
            }
            else p.Show(p.MoveClip(false));
            p.Pos = new Vec(target, p.Pos.Y);
            Stand(p, ctx, lift);
            if (Plan.LeaderDone(ctx, mt)) cheer = 0;
            return true;
        }
    }

    public sealed class ParadePlan
    {
        public int Count;
        public double Left, Spacing = 95, Speed = 80;
        public int Arrived;
        public double MarchAt = double.NaN;
        public double Right;
        public bool Marching => !double.IsNaN(MarchAt);

        /// <summary>Index 0 leads (rightmost in the line).</summary>
        public double LineX(int i) => Left + (Count - 1 - i) * Spacing;
        public void StartMarch(double now) { if (!Marching) MarchAt = now; }
        public bool LeaderDone(PetContext ctx, double mt) => LineX(0) + Speed * mt >= Right;
    }

    /// <summary>How each animal reacts to things.</summary>
    public static class Reactions
    {
        /// <summary>Getting a face full of Manny's heart spray.</summary>
        public static Errand Sprayed(DesktopPet who, DesktopPet by)
        {
            switch (who.Info.Id)
            {
                case "mochi": return new Flee(by, "run", new[] { "startled" });          // furious!
                case "pudding": return new React(new[] { "clap", "happy" }, 1.1, 0, "sprayed");
                case "clover": return new React(new[] { "moo", "happy" }, 1.1, 0, "sprayed");
                case "tater": return new React(new[] { "idle", "nibble" }, 1.2, 0, "sprayed");      // doesn't care
                case "zorro": case "bruno": return new React(new[] { "bark", "wag" }, 1.0, 10, "sprayed");
                case "quacky": return new React(new[] { "fly", "idle" }, 0.9, 30, "sprayed");
                case "sheldon": return new React(new[] { "retract", "hidden", "hidden", "emerge" }, 0.9, 0, "sprayed");
                case "gilly": return new React(new[] { "happy", "bubble" }, 1.1, 0, "sprayed");
                case "sprout": return new React(new[] { "croak", "happy" }, 1.0, 14, "sprayed");
                case "pebble": return new React(new[] { "flap", "happy" }, 1.0, 8, "sprayed");
                case "bandit": return new React(new[] { "startled", "curious" }, 1.0, 10, "sprayed");
                case "noodle": return new React(new[] { "startled", "tongue_flick" }, 1.0, 0, "sprayed");
                case "atlas": return new React(new[] { "tilt", "happy" }, 1.0, 0, "sprayed");
                default: return new React(new[] { "happy", "idle" }, 1.0, 12, "sprayed");
            }
        }

        /// <summary>How each one gets away when Zorro comes charging.</summary>
        public static Errand Chased(DesktopPet who, DesktopPet by)
        {
            switch (who.Info.Id)
            {
                case "sheldon": return new Flee(by, "hide");
                case "noodle": return new Flee(by, "coil");
                case "tater": return new Flee(by, "shrug");
                case "sprout": return new Flee(by, "hop");
                case "pebble": return new Flee(by, "slide");
                case "bandit": return new Flee(by, "run", new[] { "startled" });
                case "mochi": return null;   // handled by the Director: she might swipe back
                default: return who.Swims ? new Flee(by, "dive") : new Flee(by, "run", new[] { "startled" });
            }
        }
    }
}
