using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>What a pet can see of the world each tick. Units: points, y up,
    /// origin bottom-left of the primary screen.</summary>
    public sealed class PetContext
    {
        public RectD Screen;
        /// <summary>Top of the taskbar (or bottom of the screen): where animals stand.</summary>
        public double FloorY;
        public Vec Cursor;
        public double Now;
        /// <summary>All animals out right now (including the one being updated).</summary>
        public IReadOnlyList<DesktopPet> Pets = new DesktopPet[0];
        /// <summary>Window tops a flier can perch on (only gathered while one is out).</summary>
        public IReadOnlyList<Surface> Perches = new Surface[0];
        /// <summary>Day/night, snow, homes, treats and parties (shared by everyone).</summary>
        public World World = new World();
        /// <summary>The land and water on the desktop, or null when the animals live on the taskbar.</summary>
        public Shore Shore;
        /// <summary>FloorY already includes this animal's own spot on the land (see Shore.For).</summary>
        public bool Laned;
    }

    public enum PetActivity { Arriving, Idle, Walking, Sitting, Sleeping, Chasing, Fleeing, Coming, Leaving, Flying, Studying }

    /// <summary>The visible top edge of an app window, where a flier can perch (points, y up).
    /// One window can give several pieces when other windows cover parts of its edge.</summary>
    public sealed class Surface
    {
        public long Id;          // the window
        public double Left;      // the window's left edge (to ride along when it moves)
        public double X1, X2;    // the uncovered stretch of the edge
        public double Y;
    }

    /// <summary>
    /// An animal out on the desktop. The platform owns the list of these, ticks them, and
    /// draws CurrentFrame at Pos. Each animal's full behaviour (Olly's rope, Quacky's flying…)
    /// plugs in as a subclass in the next phase; StandInPet is the simple shared version.
    /// </summary>
    public abstract class DesktopPet
    {
        public readonly PetInfo Info;
        /// <summary>Its artwork in the current skin. Swapping it keeps position, state and animation.</summary>
        public SpriteSet Sprites;
        private readonly Func<double> size;

        /// <summary>Bottom-centre of the animal (where its feet are), in points.</summary>
        public Vec Pos;
        public bool FacingRight = true;
        /// <summary>Set when the animal has finished leaving; the platform then removes it.</summary>
        public bool Done { get; protected set; }
        /// <summary>Gone, without walking off (the bus has him).</summary>
        public void Vanish() => Done = true;
        /// <summary>Seconds since it was brought out.</summary>
        public double OutFor;

        /// <summary>On the land: how far back it stands from the front of the beach (points), and where it's heading.</summary>
        public double Lane, LaneTarget;
        internal bool HasLane;
        /// <summary>Where it's drawn, from where it is. When something puts it somewhere else at once it glides there, so nobody ever jumps on screen.</summary>
        public Vec Slip { get; private set; }
        private Vec seen; private bool wasSeen;
        public void Settle(double dt, bool visible)
        {
            double dx = Pos.X - seen.X, dy = Pos.Y - seen.Y, far = Math.Sqrt(dx * dx + dy * dy), k = Math.Exp(-dt * 11);
            Slip = !visible || !wasSeen || far > 700 ? new Vec(0, 0) : far > Math.Max(20, 1300 * dt) ? new Vec(Slip.X - dx, Slip.Y - dy) : new Vec(Math.Abs(Slip.X) < 0.5 ? 0 : Slip.X * k, Math.Abs(Slip.Y) < 0.5 ? 0 : Slip.Y * k);
            seen = Pos; wasSeen = visible;
        }
        /// <summary>Living on the land and water (not on the plain taskbar).</summary>
        public bool InWorld { get; private set; }
        /// <summary>Nose up (+) or down (-) while swimming, in radians.</summary>
        public double Pitch;

        protected string ClipName = "idle";
        protected double ClipTime;

        protected DesktopPet(PetInfo info, SpriteSet sprites, Func<double> sizeMultiplier)
        {
            Info = info;
            Sprites = sprites;
            size = sizeMultiplier ?? (() => 1.0);
        }

        /// <summary>Screen points per sprite pixel right now.</summary>
        public double Scale => Info.DesktopScale * size();

        public Frame CurrentFrame => Sprites.Get(ClipName).At(ClipTime);
        public string CurrentClip => ClipName;

        /// <summary>Width of the animal on screen, in points.</summary>
        public double WidthPt => CurrentFrame.W * Scale;
        public double HeightPt => CurrentFrame.H * Scale;

        /// <summary>True while moving: the platform then ticks at full speed;
        /// otherwise it drops to a slow, battery-friendly rate.</summary>
        public abstract bool WantsFastTicks { get; }
        /// <summary>What it's doing (an errand, if it's on one, else its own behaviour).</summary>
        public PetActivity Activity => Errand != null ? Errand.Activity : OwnActivity;
        protected abstract PetActivity OwnActivity { get; }

        /// <summary>The animal's own behaviour, one step.</summary>
        public abstract void Update(double dt, PetContext ctx);

        // ================= Errands =================
        // Shared jobs that take over any animal for a while (going home, sheltering from snow,
        // eating a treat, marching in a parade...). While one runs, the animal's own behaviour waits.

        /// <summary>The errand it's on right now, or null.</summary>
        public Errand Errand { get; private set; }

        /// <summary>Starts an errand (ignored while arriving or leaving). Returns true if it started.</summary>
        public bool Give(Errand e)
        {
            if (Done || OwnActivity == PetActivity.Leaving || OwnActivity == PetActivity.Arriving || Busy || Errand is IRideHome) return false;      // their ride home has them now
            Errand = e;
            e.Begin(this);
            return true;
        }

        /// <summary>Stops the current errand; the animal goes back to its own behaviour.</summary>
        public void EndErrand()
        {
            if (Errand == null) return;
            Errand = null;
            Pitch = 0;
            Settle();
        }

        /// <summary>One step: the errand if there is one, else the animal's own behaviour.</summary>
        public void Tick(double dt, PetContext ctx)
        {
            if (SpeechLine != null && (speechLeft -= dt) <= 0) SpeechLine = null;
            OutFor += dt;
            InWorld = ctx.Shore != null;
            if (ctx.Shore != null) ctx = ctx.Shore.For(this, ctx);
            if (Errand != null && (Done || OwnActivity == PetActivity.Leaving)) { Errand = null; Pitch = 0; }
            if (Errand != null)
            {
                ClipTime += dt;
                Errand now = Errand;
                if (!now.Step(this, dt, ctx) && Errand == now) { EndErrand(); now.End(this, ctx); }
                return;
            }
            Update(dt, ctx);
        }

        /// <summary>After an errand: go back to a calm, normal state.</summary>
        protected virtual void Settle() { }

        /// <summary>Where its feet rest when standing still (swimmers float a bit higher, in their water).</summary>
        public virtual double RestY(PetContext ctx) => ctx.Shore != null && !ctx.Laned ? ctx.FloorY + Lane : ctx.FloorY;

        /// <summary>Lives in the water (swims instead of walking).</summary>
        public virtual bool Swims => false;

        /// <summary>Plays the first of these clips that it has (errands use this; every animal names things differently).</summary>
        public string Show(params string[] clips)
        {
            foreach (string c in clips) if (c != null && Sprites.Has(c)) { Play(c); return c; }
            Play("idle");
            return "idle";
        }

        public bool HasClip(string c) => Sprites.Has(c);
        /// <summary>Hold an interaction pose after the normal movement tick.</summary>
        public void Pose(string clip, double dt) { Show(clip); ClipTime += dt; }
        public int FrameCount => Sprites.Get(ClipName).Frames.Length;
        /// <summary>Holds one frame of the clip that's playing.</summary>
        public void ShowFrame(int i) => ClipTime = (i + 0.5) * Sprites.Get(ClipName).SecondsPerFrame;

        /// <summary>Where a friend can sit on its back: height of the top of its body above its feet,
        /// near the middle of it (a turtle's shell, a floating cow's back), in points.</summary>
        public double BackHeightPt()
        {
            Frame f = CurrentFrame;
            int[] b = f.OpaqueBounds();
            if (b == null) return 0;
            int cx = b[0] + b[2] / 2, top = f.H;
            for (int x = Math.Max(0, cx - 3); x <= Math.Min(f.W - 1, cx + 3); x++)
                for (int y = 0; y < f.H; y++)
                    if ((f.Px[y * f.W + x] >> 24) != 0) { if (y < top) top = y; break; }
            if (top >= f.H) top = b[1];
            return (Sprites.GroundRow + 1 - top) * Scale;
        }

        /// <summary>Offset from its feet to the middle of its body, along x (points), facing included.</summary>
        public double BodyCenterOffsetPt()
        {
            Frame f = CurrentFrame;
            int[] b = f.OpaqueBounds();
            if (b == null) return 0;
            double a = double.IsNaN(Sprites.AnchorX) ? f.W / 2.0 : Sprites.AnchorX;
            double d = (b[0] + b[2] / 2.0 - a) * Scale;
            return FacingRight ? d : -d;
        }

        /// <summary>Moves toward x along the ground; true once there.</summary>
        public bool MoveTo(double x, double speed, double dt, PetContext ctx, double near = 2)
        {
            double half = WidthPt / 2;
            x = MathUtil.Clamp(x, ctx.Screen.MinX + half, Math.Max(ctx.Screen.MinX + half, ctx.Screen.MaxX - half));
            double d = x - Pos.X;
            if (Math.Abs(d) <= near) return true;
            FacingRight = d > 0;
            Pos = new Vec(Pos.X + Math.Sign(d) * Math.Min(Math.Abs(d), speed * dt), Pos.Y);
            return Math.Abs(x - Pos.X) <= near;
        }

        /// <summary>Its walking clip (or swimming, for swimmers).</summary>
        public string MoveClip(bool fast) => Swims ? "swim"
            : FirstClip(fast ? new[] { "run", "scurry", "waddle", "slither", "scoot", "walk", "hop" } : new[] { "walk", "waddle", "scurry", "slither", "scoot", "run", "hop" });

        public string FirstClip(params string[] clips)
        {
            foreach (string c in clips) if (Sprites.Has(c)) return c;
            return "idle";
        }

        /// <summary>Busy with her or with a friend (being carried, on the leash, fetching): gets no errands.</summary>
        public virtual bool Busy => false;
        /// <summary>Who it's chasing, if anyone.</summary>
        public virtual DesktopPet ChaseTarget => null;

        // ---------- Speech ----------
        public string SpeechLine { get; private set; }
        /// <summary>A little heading over the line ("Cat fact!"), if any.</summary>
        public string SpeechHead { get; private set; }
        public int SpeechCount { get; private set; }
        private double speechLeft;
        /// <summary>Says something in a little bubble over its head.</summary>
        public void Say(string line, double seconds = 1.6, string head = null)
        {
            if (string.IsNullOrEmpty(line)) return;
            SpeechLine = line; SpeechHead = head; speechLeft = seconds; SpeechCount++;
        }
        public void Hush() { SpeechLine = null; }

        // Commands from the control panel / clicks
        public abstract void CallTo(double x);
        public abstract void Hop();
        /// <summary>Walk off the nearest edge of the screen, then Done.</summary>
        public abstract void Leave(PetContext ctx);

        protected void Play(string clip)
        {
            if (ClipName == clip) return;
            ClipName = clip;
            ClipTime = 0;
        }

        /// <summary>Helpers for animals reacting to each other.</summary>
        public static DesktopPet NearestWithTag(DesktopPet self, IReadOnlyList<DesktopPet> pets, string[] tags, double maxDistance)
        {
            DesktopPet best = null;
            double bestD = maxDistance;
            if (tags == null || tags.Length == 0) return null;
            foreach (DesktopPet p in pets)
            {
                if (p == self || p.Done || p.Activity == PetActivity.Leaving) continue;
                bool match = false;
                foreach (string t in tags) if (p.Info.HasTag(t)) { match = true; break; }
                if (!match) continue;
                double d = Math.Abs(p.Pos.X - self.Pos.X);
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }
    }

    /// <summary>
    /// Simple shared behaviour for every animal until their own behaviour is plugged in:
    /// wanders along the taskbar, sits, naps, comes when called, and reacts to the
    /// others (dogs chase the duck; the duck flaps away).
    /// </summary>
    public sealed class StandInPet : DesktopPet
    {
        private PetActivity activity = PetActivity.Arriving;
        private double timer;
        private double targetX;
        private DesktopPet chaseTarget;
        private double hopT = -1;
        private double arriveT;
        private double chaseRest;
        private const double HopSeconds = 0.4;

        public StandInPet(PetInfo info, SpriteSet sprites, Func<double> size, double startX) : base(info, sprites, size)
        {
            Pos = new Vec(startX, 0);
            timer = Rng.Range(0.5, 1.5);
            FacingRight = Rng.Bool();
        }

        protected override PetActivity OwnActivity => activity;

        protected override void Settle()
        {
            if (activity != PetActivity.Leaving) { activity = PetActivity.Idle; timer = Rng.Range(1, 3); chaseTarget = null; }
            Play("idle");
        }

        public override bool WantsFastTicks =>
            hopT >= 0 || activity == PetActivity.Arriving || activity == PetActivity.Walking ||
            activity == PetActivity.Chasing || activity == PetActivity.Fleeing ||
            activity == PetActivity.Coming || activity == PetActivity.Leaving;

        private double Energy => Info.Stats[0] / 5.0;
        private double Sleepy => Info.Stats[4] / 5.0;

        public override void CallTo(double x)
        {
            if (activity == PetActivity.Leaving) return;
            targetX = x;
            activity = PetActivity.Coming;
            timer = Math.Abs(x - Pos.X) / Math.Max(1, Info.RunSpeed) + 2;   // enough time to get there from anywhere
        }

        public override void Hop()
        {
            if (activity == PetActivity.Leaving) return;
            if (hopT < 0) hopT = 0;
            if (activity == PetActivity.Sleeping) { activity = PetActivity.Idle; timer = 1; }
        }

        public override void Leave(PetContext ctx)
        {
            activity = PetActivity.Leaving;
            double left = Pos.X - ctx.Screen.MinX, right = ctx.Screen.MaxX - Pos.X;
            targetX = left < right ? ctx.Screen.MinX - WidthPt : ctx.Screen.MaxX + WidthPt;
        }

        public override void Update(double dt, PetContext ctx)
        {
            if (Done) return;
            ClipTime += dt;
            timer -= dt;
            double half = WidthPt / 2;
            double minX = ctx.Screen.MinX + half, maxX = ctx.Screen.MaxX - half;

            // Little hop (from a click or the panel)
            double hopY = 0;
            if (hopT >= 0)
            {
                hopT += dt;
                double k = hopT / HopSeconds;
                if (k >= 1) hopT = -1;
                else hopY = 4 * k * (1 - k) * 22 * Scale / 2;
            }

            switch (activity)
            {
                case PetActivity.Arriving:
                    // Drops in from just above the taskbar.
                    arriveT += dt;
                    Play("idle");
                    double fall = Math.Max(0, 1 - arriveT / 0.35);
                    hopY = 60 * fall * fall;
                    if (arriveT >= 0.35) { activity = PetActivity.Idle; timer = Rng.Range(1, 2.5); }
                    break;

                case PetActivity.Idle:
                case PetActivity.Sitting:
                    Play(activity == PetActivity.Sitting && Sprites.Has("sit") ? "sit" : "idle");
                    if (ReactToOthers(ctx, dt)) break;
                    if (timer <= 0) ChooseNext(ctx, minX, maxX);
                    break;

                case PetActivity.Sleeping:
                    Play("sleep");
                    if (timer <= 0) { activity = PetActivity.Idle; timer = Rng.Range(1, 3); }
                    break;

                case PetActivity.Walking:
                    Play("walk");
                    if (ReactToOthers(ctx, dt)) break;
                    if (MoveToward(targetX, Info.WalkSpeed, dt) || timer <= 0) { activity = PetActivity.Idle; timer = Rng.Range(1.5, 4); }
                    break;

                case PetActivity.Coming:
                    Play("run");
                    if (MoveToward(MathUtil.Clamp(targetX, minX, maxX), Info.RunSpeed, dt) || timer <= 0)
                    {
                        activity = Sprites.Has("sit") ? PetActivity.Sitting : PetActivity.Idle;
                        timer = Rng.Range(3, 5);
                        FacingRight = ctx.Cursor.X >= Pos.X;
                    }
                    break;

                case PetActivity.Chasing:
                    Play("run");
                    if (chaseTarget == null || chaseTarget.Done || timer <= 0)
                    {
                        activity = PetActivity.Idle; timer = Rng.Range(2, 4); chaseTarget = null;
                        break;
                    }
                    if (MoveToward(chaseTarget.Pos.X, Info.RunSpeed, dt, 12)) { activity = PetActivity.Idle; timer = Rng.Range(2, 4); chaseTarget = null; }
                    break;

                case PetActivity.Fleeing:
                    Play(Sprites.Has("fly") ? "fly" : "run");
                    if (MoveToward(targetX, Info.RunSpeed, dt) || timer <= 0) { activity = PetActivity.Idle; timer = Rng.Range(1, 2); }
                    break;

                case PetActivity.Leaving:
                    Play("run");
                    if (MoveToward(targetX, Info.RunSpeed * 1.2, dt)) Done = true;
                    break;
            }

            if (activity != PetActivity.Leaving) Pos = new Vec(MathUtil.Clamp(Pos.X, minX, Math.Max(minX, maxX)), Pos.Y);
            Pos = new Vec(Pos.X, ctx.FloorY + hopY);
        }

        /// <summary>Returns true when it reached x (within `near` points).</summary>
        private bool MoveToward(double x, double speed, double dt, double near = 2)
        {
            double d = x - Pos.X;
            if (Math.Abs(d) <= near) return true;
            FacingRight = d > 0;
            double step = Math.Min(Math.Abs(d), speed * dt);
            Pos = new Vec(Pos.X + Math.Sign(d) * step, Pos.Y);
            return Math.Abs(x - Pos.X) <= near;
        }

        private void ChooseNext(PetContext ctx, double minX, double maxX)
        {
            double roll = Rng.Source.NextDouble();
            if (roll < 0.15 + 0.35 * Sleepy && Sprites.Has("sleep"))
            {
                activity = PetActivity.Sleeping;
                timer = Rng.Range(8, 20) * (0.5 + Sleepy);
            }
            else if (roll < 0.75)
            {
                activity = PetActivity.Walking;
                double span = 150 + 350 * Energy;
                targetX = MathUtil.Clamp(Pos.X + Rng.Range(-span, span), minX, Math.Max(minX, maxX));
                timer = 12;
            }
            else
            {
                activity = Sprites.Has("sit") ? PetActivity.Sitting : PetActivity.Idle;
                timer = Rng.Range(2, 6);
            }
        }

        /// <summary>Interactions between animals: run from predators, chase prey.</summary>
        private bool ReactToOthers(PetContext ctx, double dt)
        {
            // Something chasing me nearby? Run the other way.
            foreach (DesktopPet p in ctx.Pets)
            {
                if (p == this || !(p is StandInPet s) || s.activity != PetActivity.Chasing || s.chaseTarget != this) continue;
                if (Math.Abs(p.Pos.X - Pos.X) < 260)
                {
                    activity = PetActivity.Fleeing;
                    double away = Pos.X >= p.Pos.X ? 1 : -1;
                    double half = WidthPt / 2;
                    targetX = MathUtil.Clamp(Pos.X + away * 320, ctx.Screen.MinX + half, ctx.Screen.MaxX - half);
                    if (Math.Abs(targetX - Pos.X) < 40) targetX = MathUtil.Clamp(Pos.X - away * 320, ctx.Screen.MinX + half, ctx.Screen.MaxX - half);
                    timer = 3;
                    return true;
                }
            }
            // Spot something to chase? Energetic animals do it more often.
            // (A rate per second, so it doesn't depend on how fast the platform is ticking.)
            chaseRest -= dt;
            if (Info.Chases.Length > 0 && chaseRest <= 0 && Rng.Chance((0.03 + 0.12 * Energy) * dt))
            {
                DesktopPet prey = NearestWithTag(this, ctx.Pets, Info.Chases, 500);
                if (prey != null)
                {
                    activity = PetActivity.Chasing;
                    chaseTarget = prey;
                    timer = 2.5 + 2 * Energy;
                    chaseRest = Info.Chases.Length > 2 ? Rng.Range(14, 30) : 0;   // Zorro catches his breath between chases
                    return true;
                }
            }
            return false;
        }

        public override DesktopPet ChaseTarget => chaseTarget;
    }

    // ================= Scheduling =================

    /// <summary>How often the platform wakes up. Fast only while something moves.</summary>
    public static class Scheduler
    {
        public const int FastMs = 16, BatteryFastMs = 33, IdleMs = 125, PausedMs = 1000;

        public static int IntervalMs(bool anyOut, bool anyFast, bool paused, bool batterySaver)
        {
            if (paused || !anyOut) return PausedMs;
            if (anyFast) return batterySaver ? BatteryFastMs : FastMs;
            return IdleMs;
        }
    }
}
