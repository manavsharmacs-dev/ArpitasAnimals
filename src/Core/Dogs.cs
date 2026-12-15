using System;
using System.Collections.Generic;
using System.Globalization;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>One slider of a dog's personality (0..1).</summary>
    public sealed class Trait
    {
        public string Key, Title, Lo, Hi;
        public double Zorro, Bruno;
        public double Default(string id) => id == "bruno" ? Bruno : Zorro;
    }

    /// <summary>The dogs' personality sliders, with Zorro and Bruno's real personalities as the starting point.
    /// (From Manny's original Zorro & Bruno app.)</summary>
    public static class DogTraits
    {
        private static Trait T(string key, string title, string lo, string hi, double z, double b) =>
            new Trait { Key = key, Title = title, Lo = lo, Hi = hi, Zorro = z, Bruno = b };

        public static readonly Trait[] All =
        {
            T("energy", "Energy", "Couch potato", "Hyper", 0.92, 0.2),
            T("speed", "Speed", "Slowpoke", "Zippy", 0.85, 0.4),
            T("playful", "Playfulness", "Serious", "Silly", 0.95, 0.45),
            T("mischief", "Mischief", "Angel", "Troublemaker", 0.85, 0.1),
            T("chase", "Chases cursor", "Never", "Obsessed", 0.75, 0.2),
            T("affection", "Neediness", "Independent", "Velcro dog", 0.7, 0.95),
            T("sleepy", "Sleepiness", "Wide awake", "Sleepyhead", 0.25, 0.85),
            T("wag", "Tail wagging", "Chill", "Never stops", 0.95, 0.5),
            T("bark", "Barking", "Quiet", "Chatty", 0.45, 0.65),
            T("drool", "Drool", "Dry", "Waterfall", 0.05, 0.7),
            T("poop", "Potty breaks", "Never", "Often", 0.25, 0.45),
        };

        public const string Prefix = "trait.";
        public static string Write(double v) => MathUtil.Clamp(v, 0, 1).ToString("0.###", CultureInfo.InvariantCulture);
        public static double Read(string s, double fallback) =>
            double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? MathUtil.Clamp(v, 0, 1) : fallback;
    }

    /// <summary>A ball, a stick or Bruno's rope toy. Pos is its centre; Y is height above the ground it's on.</summary>
    public sealed class Toy
    {
        public string Kind;                 // "ball", "stick", "toy"
        public int W, H;                    // art pixels
        public const double Scale = 1.6;
        public double X, Y, Vx, Vy, Angle, Spin;
        public double Lane = 20;
        public bool Held, Grounded, Hidden;
        public DogPet Carrier;
        public double ThrownAt = -100, Origin;
        public bool Free => !Held && Carrier == null;
        public double HalfH => H * Scale / 2;

        public void Step(double dt, double minX, double maxX)
        {
            if (!Free || Hidden) { Grounded = false; return; }
            Vy -= 1500 * dt;
            X += Vx * dt; Y += Vy * dt; Angle += Spin * dt;
            Grounded = false;
            if (Y <= HalfH)
            {
                Y = HalfH;
                if (Math.Abs(Vy) > 120) { Vy = -Vy * 0.45; Vx *= 0.75; Spin *= 0.6; }
                else
                {
                    Vy = 0;
                    Vx *= Math.Pow(0.02, dt);              // rolls to a stop
                    if (Math.Abs(Vx) < 3) Vx = 0;
                    Spin = Kind == "ball" ? -Vx / HalfH : Spin * Math.Pow(0.01, dt);
                    if (Kind != "ball") Angle *= Math.Pow(0.001, dt);
                    Grounded = true;
                }
            }
            double hw = W * Scale / 2;
            if (X < minX + hw) { X = minX + hw; Vx = Math.Abs(Vx) * 0.6; }
            if (X > maxX - hw) { X = maxX - hw; Vx = -Math.Abs(Vx) * 0.6; }
        }
        public bool Moving => Held || Carrier != null || !Hidden && !(Grounded && Vx == 0);
    }

    public sealed class Poop { public double X, Lane, Born; public bool Big; public int W => Big ? 14 : 9; public int H => Big ? 12 : 8; }

    /// <summary>The cartoon fight cloud. Both dogs disappear into it until it ends.</summary>
    public sealed class FightCloud
    {
        public double X, Vx, Lane, Until, NextTurn, JitterX, JitterY;
        public DogPet A, B;
        public Toy Prize;
    }

    /// <summary>What the dogs share: toys, poops and the play-fight cloud, and everything that takes two dogs.</summary>
    public sealed class Pack
    {
        public readonly List<Toy> Toys = new List<Toy>();
        public readonly List<Poop> Poops = new List<Poop>();
        public FightCloud Fight;
        public readonly List<DogPet> Dogs = new List<DogPet>();
        public double Now, MinX, MaxX = 1366;
        /// <summary>The ground at lane 0 (screen points).</summary>
        public double Ground;
        public World World;
        public bool Shore;
        /// <summary>On the leash, a dog may tug the mouse pointer along while she isn't moving it.</summary>
        public bool LeashTugs = true;
        /// <summary>Where the pointer should be pulled to this tick (null = leave it alone).</summary>
        public Vec? Tug;
        public bool MouseBusy;
        private Vec lastCursor;
        private double lastUserMove = -10;
        private Vec? lastTug;
        public bool UserActive => Now - lastUserMove < 0.5;

        public DogPet Other(DogPet d) { foreach (DogPet o in Dogs) if (o != d && !o.Done && o.Activity != PetActivity.Leaving) return o; return null; }
        public bool Busy => Fight != null || Toys.Exists(t => t.Moving) || Dogs.Exists(d => d.Leashed);

        public void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            World = ctx.World; Now = ctx.Now; Ground = ctx.FloorY; Shore = ctx.Shore != null;
            MinX = ctx.Screen.MinX; MaxX = ctx.Screen.MaxX;
            Tug = null;
            Dogs.Clear();
            foreach (DesktopPet p in pets) if (p is DogPet d && !d.Done) { Dogs.Add(d); d.Pack = this; }
            if (ctx.Cursor.DistanceTo(lastCursor) > 0.5 && !(lastTug.HasValue && ctx.Cursor.DistanceTo(lastTug.Value) < 2)) lastUserMove = Now;
            lastCursor = ctx.Cursor;
            lastTug = null;
            foreach (Toy t in Toys)
            {
                if (t.Carrier != null && (t.Carrier.Done || t.Carrier.Carrying != t || t.Carrier.Activity == PetActivity.Leaving)) { t.Carrier.Carrying = null; t.Carrier = null; }
                if (t.Carrier != null)
                {
                    Vec m = t.Carrier.Mouth;
                    t.X = m.X; t.Y = m.Y - Ground - t.Carrier.Lane; t.Lane = t.Carrier.Lane; t.Vx = t.Vy = t.Angle = 0;
                }
                else t.Step(dt, MinX, MaxX);
            }
            StepFight(dt);
            if (Dogs.Count == 0) { Fight = null; Poops.Clear(); Toys.Clear(); }
            if (Poops.Count > 12) Poops.RemoveRange(0, Poops.Count - 12);
        }

        public void TugPointer(Vec to) { Tug = to; lastTug = to; }

        // ---------- Toys ----------

        public Toy Find(string kind) => Toys.Find(t => t.Kind == kind);

        private Toy Make(string kind, double x, double y)
        {
            var t = new Toy { Kind = kind, X = x, Y = y, W = kind == "ball" ? 9 : kind == "stick" ? 17 : 20, H = kind == "ball" ? 9 : kind == "stick" ? 5 : 8 };
            if (Sizes.TryGetValue(kind, out int[] s)) { t.W = s[0]; t.H = s[1]; }
            Toys.Add(t);
            return t;
        }
        /// <summary>Art size of each toy (set by the app from the pictures).</summary>
        public static readonly Dictionary<string, int[]> Sizes = new Dictionary<string, int[]>();

        private static void TakeBack(Toy t) { if (t.Carrier != null) { t.Carrier.Carrying = null; t.Carrier = null; } t.Hidden = false; t.Held = false; }

        /// <summary>Bruno's rope toy, dropped next to him.</summary>
        public void GiveToy()
        {
            DogPet d = Dogs.Find(x => x.Info.Id == "bruno") ?? (Dogs.Count > 0 ? Dogs[0] : null);
            if (d == null) return;
            Toy t = Find("toy") ?? Make("toy", 0, 0);
            TakeBack(t);
            t.X = d.Pos.X + d.Dir * d.Front * 1.4; t.Y = 60; t.Vx = t.Vy = 0; t.Lane = d.Lane;
        }

        /// <summary>From the menu: the ball or stick appears at the pointer and flies across the screen.</summary>
        public void Throw(string kind, Vec cursor)
        {
            Toy t = Find(kind) ?? Make(kind, cursor.X, 120);
            TakeBack(t);
            t.X = MathUtil.Clamp(cursor.X, MinX + 20, MaxX - 20);
            t.Y = MathUtil.Clamp(cursor.Y - Ground, 120, 500);
            t.Lane = 22;
            Throw(t, (t.X < (MinX + MaxX) / 2 ? 1 : -1) * Rng.Range(400, 720), Rng.Range(280, 520), t.X);
        }

        public void Throw(Toy t, double vx, double vy, double origin)
        {
            t.Held = false; t.Vx = vx; t.Vy = vy; t.Spin = -vx * 0.02; t.ThrownAt = Now;
            t.Origin = MathUtil.Clamp(origin, MinX + 60, MaxX - 60);
            if (Math.Sqrt(vx * vx + vy * vy) < 220) return;         // a gentle drop isn't a throw
            foreach (DogPet d in Dogs) if (CanFetch(d) && (Rng.Chance(0.55 + 0.45 * d.Trait("playful")) || d.Mode == DogMode.Present)) d.StartFetch(t);
        }

        private bool CanFetch(DogPet d)
        {
            if (d.InBed || d.Leashed || Fight != null || d.Errand != null && d.Errand.Priority >= 6) return false;
            switch (d.Mode)
            {
                case DogMode.Held: case DogMode.Fighting: case DogMode.Falling: case DogMode.Squat: case DogMode.Arriving: case DogMode.Leaving: return false;
                case DogMode.Sleep: return Rng.Chance(0.2 + d.Trait("playful") * 0.4);
                default: return true;
            }
        }

        public void TryPickup(DogPet d, Toy t)
        {
            if (!t.Free) return;
            DogPet o = Other(d);
            if (o != null && o.Mode == DogMode.Fetch && o.Fetching == t && Math.Abs(o.Pos.X - d.Pos.X) < 45
                && Rng.Chance(0.3 + 0.35 * Math.Max(d.Trait("mischief"), o.Trait("mischief"))))
            {
                StartFight(d, o, Rng.Range(2, 3.5), t);
                return;
            }
            t.Carrier = d; d.Carrying = t; d.Fetching = null;
            d.CarryBack(t.Origin);
            d.Say(d.IsZorro ? "GOT IT!" : "*proud*");
            if (o != null && o.Mode == DogMode.Fetch && o.Fetching == t) LostFetch(o, d);
        }

        public void LostFetch(DogPet o, DogPet winner)
        {
            o.Fetching = null;
            if (winner.Carrying != null && Rng.Chance(o.Trait("mischief") * 0.6))
            {
                o.StartSteal(winner.Carrying, 8);
                o.Say(o.IsZorro ? "gimme!" : "hey…");
            }
            else
            {
                o.Say(o.IsZorro ? "next time!" : "…you win.");
                o.Begin(DogMode.Sulk, Rng.Range(2, 4), "sit");
            }
        }

        public Toy Stealable(DogPet d)
        {
            DogPet o = Other(d);
            Toy t = Find("toy");
            if (o == null || t == null || t.Held || t.Hidden || !(CanPlay(o) || o.Carrying == t)) return null;
            return t.Carrier == o || t.Carrier == null && Math.Abs(t.X - o.Pos.X) < 140 ? t : null;
        }

        public void Steal(DogPet thief, Toy t)
        {
            if (t.Held) return;
            DogPet victim = t.Carrier;
            if (victim != null) victim.Carrying = null;
            t.Carrier = thief; thief.Carrying = t; thief.Stealing = null;
            DogPet v = victim ?? Other(thief);
            thief.Playmate = v;
            thief.Run(DogMode.PlayFlee, thief.RandomSpot(220), Rng.Range(4, 7));
            thief.Say(thief.IsZorro ? "hehehe" : "mine now");
            if (v == null || v.Mode == DogMode.Fighting || v.InBed || v.Leashed || v.Errand != null) return;
            if (Rng.Chance(0.4 + v.Trait("playful") * 0.5))
            {
                v.Playmate = thief;
                v.Begin(DogMode.PlayChase, Rng.Range(4, 7), "run");
                v.Say(v.IsZorro ? "HEY!" : "…HEY.");
            }
            else if (victim != null) { v.Say("*sigh*"); v.Begin(DogMode.Sulk, 4, "lie"); }
        }

        public void Drop(DogPet d, bool gently = false)
        {
            Toy t = d.Carrying;
            if (t == null) return;
            t.Carrier = null; d.Carrying = null;
            t.Vx = d.Dir * (gently ? 30 : 90); t.Vy = gently ? 40 : 120;
        }

        /// <summary>She clicked a toy: the dog gives it up ("throw it!!"), or it bounces.</summary>
        public void Click(Toy t)
        {
            if (t.Carrier != null)
            {
                DogPet c = t.Carrier;
                Drop(c, true);
                c.Say(c.IsZorro ? "throw it!!" : "throw it?");
                c.Begin(DogMode.Present, 8, "sit");
            }
            else { t.Vx = Rng.Range(-80, 80); t.Vy = 420; t.Spin = Rng.Range(-8, 8); }
        }

        public void Grab(Toy t)
        {
            if (t.Carrier != null)
            {
                DogPet c = t.Carrier;
                c.Carrying = null; t.Carrier = null;
                c.Say(c.IsZorro ? "hey!!" : "…oh.");
                c.Begin(DogMode.Present, 6, "sit");
            }
            t.Held = true; t.Vx = t.Vy = 0;
        }

        // ---------- Playing together ----------

        public bool CanPlay(DogPet d)
        {
            if (Fight != null || d.InBed || d.Leashed || d.Errand != null) return false;
            switch (d.Mode)
            {
                case DogMode.Idle: case DogMode.Wander: case DogMode.Sit: case DogMode.Lie: case DogMode.Sleep: case DogMode.Pant: case DogMode.Present: case DogMode.Sulk: return true;
                default: return false;
            }
        }

        public void ResolvePlay(DogPet a)
        {
            DogPet b = a.Playmate;
            if (b == null || !CanPlay(b)) { a.Playmate = null; a.Idle(); return; }
            a.Playmate = null;
            bool resting = b.Mode == DogMode.Sleep || b.Mode == DogMode.Lie;
            if (resting && Rng.Chance(1 - b.Trait("playful") * 0.8))
            {
                b.Say(b.Mode == DogMode.Sleep ? "zzz…" : "*huff*");
                a.Say("…fine.");
                a.Zoomies();
                return;
            }
            if (Rng.Chance(0.3 + b.Trait("playful") * 0.6))
            {
                if (Rng.Chance(0.55)) { StartFight(a, b, Rng.Range(3, 6)); return; }
                b.Playmate = a; b.Begin(DogMode.PlayChase, Rng.Range(4, 8), "run");
                a.Playmate = b; a.Run(DogMode.PlayFlee, a.RandomSpot(200), Rng.Range(4, 8));
                b.Say(b.IsZorro ? "Get back here!" : "*lumbers after you*");
            }
            else { b.Say(b.IsZorro ? "nah" : "*sigh*"); a.Zoomies(); }
        }

        public void Caught(DogPet chaser, DogPet runner)
        {
            if (Rng.Chance(0.5) || runner.Carrying == null) { StartFight(chaser, runner, Rng.Range(2.5, 4.5)); return; }
            Toy t = runner.Carrying;
            t.Carrier = chaser; chaser.Carrying = t; runner.Carrying = null;
            chaser.Say(chaser.IsZorro ? "MINE!" : "mine.");
            chaser.Begin(DogMode.Idle, 3, "wag");
            runner.Playmate = null;
            runner.Begin(DogMode.Bow, 1.4, "bow");
        }

        public void StartFight(DogPet a, DogPet b, double seconds, Toy prize = null)
        {
            if (Fight != null) return;
            foreach (DogPet d in new[] { a, b })
            {
                if (d.Carrying != null) { prize = d.Carrying; prize.Carrier = null; d.Carrying = null; }
                d.Leashed = false; d.InBed = false; d.Fetching = null; d.Playmate = null;
                d.EndErrand();
                d.Land();
                d.Begin(DogMode.Fighting, 999);
            }
            if (prize != null) prize.Hidden = true;
            Fight = new FightCloud { X = (a.Pos.X + b.Pos.X) / 2, Lane = (a.Lane + b.Lane) / 2, A = a, B = b, Until = Now + seconds, Prize = prize };
        }

        /// <summary>Menu: Zorro runs over and starts it, obviously.</summary>
        public void PlayFight(DogPet asked)
        {
            DogPet o = Other(asked);
            if (Fight != null) return;
            if (o == null) { asked.Say(asked.IsZorro ? "where's Bruno?" : "…where's Zorro?"); return; }
            DogPet z = asked.IsZorro ? asked : o, b = z == asked ? o : asked;
            foreach (DogPet d in new[] { z, b }) { d.Leashed = false; if (d.InBed) d.LetOut(); d.EndErrand(); if (d.Mode != DogMode.Idle) d.Idle(); }
            if (Math.Abs(z.Pos.X - b.Pos.X) > 200) { z.Playmate = b; z.Begin(DogMode.Approach, 12, "run"); }
            else StartFight(z, b, Rng.Range(3, 6));
        }

        private void StepFight(double dt)
        {
            FightCloud f = Fight;
            if (f == null) return;
            if (f.A.Done || f.B.Done || f.A.Mode != DogMode.Fighting || f.B.Mode != DogMode.Fighting) { EndFight(); return; }
            if (Now > f.NextTurn)
            {
                f.Vx = Rng.Range(-90, 90);
                f.NextTurn = Now + Rng.Range(0.3, 0.8);
                DogPet talker = Rng.Bool() ? f.A : f.B;
                if (Rng.Bool()) talker.Say(talker.IsZorro ? Rng.Pick(new[] { "Rawr!", "Grr!", "Yip!" }) : Rng.Pick(new[] { "GRRR", "Boof!", "*chomp*" }), 0.7);
            }
            f.X = MathUtil.Clamp(f.X + f.Vx * dt, MinX + 80, MaxX - 80);
            f.JitterX = Rng.Range(-2, 2); f.JitterY = Rng.Range(0, 3);
            if (Rng.Chance(dt * 8)) World?.Puff("dust", f.X + Rng.Range(-30, 30), Ground + f.Lane + 3, Rng.Range(-30, 30), Rng.Range(10, 30), 0.45);
            if (f.Prize != null) { f.Prize.X = f.X; f.Prize.Y = 40; f.Prize.Lane = f.Lane; }
            if (Now > f.Until) EndFight();
        }

        /// <summary>Breaks it up (she clicked the cloud, or they're done).</summary>
        public void EndFight()
        {
            FightCloud f = Fight;
            if (f == null) return;
            Fight = null;
            DogPet winner = Rng.Bool() ? f.A : f.B;
            f.A.Fling(f.X - 28, f.Lane, -1);
            f.B.Fling(f.X + 28, f.Lane, 1);
            if (f.Prize == null) return;
            f.Prize.Hidden = false;
            if (winner.Done) return;
            f.Prize.Carrier = winner; winner.Carrying = f.Prize;
            winner.Say(winner.IsZorro ? "victory!" : "*wins*", 1.4);
        }

        // ---------- Potty ----------

        public void AddPoop(DogPet d)
        {
            Poops.Add(new Poop { X = MathUtil.Clamp(d.Pos.X - d.Dir * d.Rear * 0.85, MinX + 10, MaxX - 10), Lane = d.Lane, Big = !d.IsZorro, Born = Now });
            if (Rng.Chance(0.4)) d.Say(d.IsZorro ? "oops" : "*no shame*", 1.3);
        }

        public void Scoop(Poop p)
        {
            Poops.Remove(p);
            for (int i = 0; i < 5; i++) World?.Puff("sparkle", p.X, Ground + p.Lane + 10, Rng.Range(-60, 60), Rng.Range(30, 90), 0.7);
        }
        public void ScoopAll() { foreach (Poop p in new List<Poop>(Poops)) Scoop(p); }
    }

    public enum DogMode
    {
        Arriving, Idle, Wander, Sit, Lie, Sleep, Pant, Sulk, Zoomies, ChaseCursor, ChaseFriend, Petted, BellyRub, Scratch, BarkForPets, Squat,
        Approach, Bow, PlayChase, PlayFlee, Steal, Fetch, CarryBack, Present, Held, Falling, Fighting, GoBed, Bed, Leash, Skid, Leaving,
    }

    /// <summary>
    /// Zorro and Bruno, with everything from their own app: zoomies, play fights, fetch, stealing the rope
    /// toy, belly rubs and scratches, being picked up, their bed, the leash, barking until they're petted,
    /// drool and potty breaks — all shaped by their personality sliders.
    /// A port of ZorroBruno's Dog.swift; the Mac app has the same in mac/Sources/Dogs.swift.
    /// </summary>
    public sealed class DogPet : DesktopPet
    {
        public Pack Pack = new Pack();
        private readonly Func<string, string, string> setting;
        public DogMode Mode { get; private set; } = DogMode.Arriving;
        private double began, until, now, targetX, reactDelay, rate = 1;
        private int counter;
        private double height, vy, airVx;           // above the ground
        private double lastPetted, nextPoop = double.MaxValue, nextDrool, nextFx, nextChatter, lastPounce, chaseRest;
        private bool pooped, started;
        private Vec heldOffset;
        private Vec cursor;
        private double? leashTo;
        private double leashPause;
        private string leashRest = "sit";
        public bool Leashed, InBed;
        public Toy Carrying, Fetching, Stealing;
        public DogPet Playmate;
        private DesktopPet friend;

        public DogPet(PetInfo info, SpriteSet sprites, Func<double> size, double startX, Func<string, string, string> setting) : base(info, sprites, size)
        {
            this.setting = setting ?? ((k, d) => d);
            Pos = new Vec(startX, 0);
            FacingRight = Rng.Bool();
            chaseRest = Rng.Range(5, 15);
        }

        public bool IsZorro => Info.Id == "zorro";
        public double Dir => FacingRight ? 1 : -1;
        public double Trait(string key)
        {
            Trait t = Array.Find(DogTraits.All, x => x.Key == key);
            return DogTraits.Read(setting(DogTraits.Prefix + key, ""), t.Default(Info.Id));
        }

        // ---------- Size, speed, geometry ----------
        private double K => Scale / Info.DesktopScale;
        private double SpeedMul => (0.65 + 0.7 * Trait("speed")) * Math.Sqrt(K);
        private double WalkSpeed => (IsZorro ? 52 : 40) * SpeedMul;
        private double RunSpeed => (IsZorro ? 190 : 138) * SpeedMul;
        /// <summary>From its middle to its nose, and to its tail.</summary>
        public double Front => (IsZorro ? 16.5 : 24.5) * Scale;
        public double Rear => (IsZorro ? 11.5 : 21.5) * Scale;
        private double BodyH => (IsZorro ? 23 : 39) * Scale;
        private double Head => Pos.Y + BodyH;
        /// <summary>Where a carried toy goes, and where the leash clips on (screen points).</summary>
        public Vec Mouth => At(IsZorro ? 14 : 23, ClipName == "carry_run" || ClipName == "run" ? (IsZorro ? 13 : 24) : IsZorro ? 14.5 : 30);
        public Vec Collar => At(IsZorro ? 7 : 12, IsZorro ? 13 : 27);
        private Vec At(double ahead, double up) => new Vec(Pos.X + Dir * ahead * Scale, Pos.Y + up * Scale);

        public bool Hidden => Mode == DogMode.Fighting;
        public override DesktopPet ChaseTarget => Mode == DogMode.ChaseFriend ? friend : null;

        protected override PetActivity OwnActivity
        {
            get
            {
                switch (Mode)
                {
                    case DogMode.Arriving: return PetActivity.Arriving;
                    case DogMode.Leaving: return PetActivity.Leaving;
                    case DogMode.ChaseFriend: return PetActivity.Chasing;
                    case DogMode.PlayFlee: return PetActivity.Fleeing;
                    case DogMode.Sleep: return PetActivity.Sleeping;
                    case DogMode.Bed: return ClipName == "sleep" ? PetActivity.Sleeping : PetActivity.Sitting;
                    case DogMode.Sit: case DogMode.Lie: case DogMode.Sulk: case DogMode.Present: return PetActivity.Sitting;
                    case DogMode.Wander: case DogMode.BarkForPets: case DogMode.CarryBack: case DogMode.GoBed: return PetActivity.Walking;
                    case DogMode.Zoomies: case DogMode.ChaseCursor: case DogMode.Approach: case DogMode.PlayChase: case DogMode.Steal: case DogMode.Fetch: return PetActivity.Coming;
                    default: return PetActivity.Idle;
                }
            }
        }

        /// <summary>In the middle of something with her or the other dog: nobody else gives it errands.</summary>
        public override bool Busy
        {
            get
            {
                if (Leashed || InBed) return true;
                switch (Mode)
                {
                    case DogMode.Idle: case DogMode.Wander: case DogMode.Sit: case DogMode.Lie: case DogMode.Sleep: case DogMode.Pant: case DogMode.Sulk: case DogMode.ChaseFriend: case DogMode.Zoomies:
                    case DogMode.ChaseCursor: case DogMode.BarkForPets: case DogMode.Present: return false;
                    default: return true;
                }
            }
        }

        public override bool WantsFastTicks
        {
            get
            {
                if (height > 0) return true;
                switch (Mode)
                {
                    case DogMode.Idle: case DogMode.Sit: case DogMode.Lie: case DogMode.Sleep: case DogMode.Pant: case DogMode.Sulk: case DogMode.Present: case DogMode.Bow: case DogMode.Bed: return false;
                    default: return true;
                }
            }
        }

        // ---------- Modes ----------

        public void Begin(DogMode m, double seconds, string clip = null, double rate = 1)
        {
            Mode = m; began = now; until = now + seconds;
            if (clip != null) { Play(clip); this.rate = rate; }
        }
        private void Anim(string clip, double r = 1) { Play(clip); rate = r; }
        private bool TimeUp => now >= until;

        public void Land() { height = 0; vy = 0; airVx = 0; }
        public void Run(DogMode m, double x, double seconds) { targetX = x; Begin(m, seconds, Carrying != null ? "carry_run" : "run"); }

        private string Bark => IsZorro ? Rng.Pick(new[] { "Arf!", "Arf arf!", "Yip!", "Woof!" }) : Rng.Pick(new[] { "WOOF.", "Woof!", "Boof.", "WOOF!" });

        public double RandomSpot(double far)
        {
            double lo = Pack.MinX + Rear + 10, hi = Pack.MaxX - Rear - 10;
            for (int i = 0; i < 8; i++) { double t = Rng.Range(lo, hi); if (Math.Abs(t - Pos.X) >= far) return t; }
            return Pos.X < (lo + hi) / 2 ? hi : lo;
        }

        /// <summary>Heads for x; true on arrival.</summary>
        private bool Go(double x, double speed, double dt, bool run)
        {
            x = MathUtil.Clamp(x, Pack.MinX + Rear + 6, Pack.MaxX - Rear - 6);
            double d = x - Pos.X;
            if (Math.Abs(d) < 3) return true;
            FacingRight = d > 0;
            Pos = new Vec(Pos.X + Math.Sign(d) * Math.Min(Math.Abs(d), speed * dt), Pos.Y);
            if (run) Anim(Carrying != null ? "carry_run" : "run", MathUtil.Clamp(speed / (IsZorro ? 150 : 260), 0.55, 1.8));
            else Anim("walk", MathUtil.Clamp(speed / (IsZorro ? 42 : 88), 0.4, 2.2));
            return Math.Abs(x - Pos.X) < 3;
        }
        private void Face(double x) { if (Math.Abs(x - Pos.X) > 4) FacingRight = x > Pos.X; }

        public void Idle()
        {
            bool wag = Rng.Chance(Trait("wag") * 0.8);
            Begin(DogMode.Idle, Rng.Range(2, 6) * (1.7 - Trait("energy")), wag ? "wag" : "idle", wag ? 0.6 + Trait("wag") : 1);
        }
        private void Wander() { targetX = RandomSpot(80); Begin(DogMode.Wander, 30, "walk"); }
        public void Zoomies()
        {
            if (Leashed || InBed) return;
            counter = Rng.Int(3, 6);
            targetX = RandomSpot(250);
            Begin(DogMode.Zoomies, 25, "run");
            if (Rng.Bool()) Say(IsZorro ? "ZOOMIES!" : "*rare zoomies*");
        }
        public void StartFetch(Toy t)
        {
            EndErrand();
            Fetching = t;
            reactDelay = (IsZorro ? Rng.Range(0, 0.25) : Rng.Range(0.25, 0.8)) + (Mode == DogMode.Sleep ? 0.6 : 0);
            Begin(DogMode.Fetch, 20, "bark");
            if (Rng.Chance(0.6)) Say(IsZorro ? "!!!" : "!");
        }
        public void StartSteal(Toy t, double secs) { Stealing = t; Begin(DogMode.Steal, secs, "run"); }
        public void CarryBack(double x) { targetX = x; Begin(DogMode.CarryBack, 20, "walk"); }

        private void Hearts(int n) => Pack.World?.Hearts(Pos.X, Head, n, 0.4);

        // ---------- What she does ----------

        /// <summary>One click: he leans into her hand.</summary>
        public void Pet()
        {
            lastPetted = now;
            Hearts(2);
            switch (Mode)
            {
                case DogMode.Held: case DogMode.Fighting: case DogMode.Falling: case DogMode.Leaving: case DogMode.Arriving: return;
                case DogMode.Sleep: case DogMode.Bed: Say("♥ zzz", 1.2); return;      // sleepy happy; stays put
                case DogMode.BarkForPets: Say(IsZorro ? "♥!" : "finally ♥", 1.8); break;
            }
            EndErrand();
            Begin(DogMode.Petted, 2.4, "pet_up");
        }

        /// <summary>Double-click: Zorro rolls over for belly rubs, Bruno does the happy leg-kick.</summary>
        public void BellyRub()
        {
            if (Mode == DogMode.Held || Mode == DogMode.Fighting || Mode == DogMode.Falling || Mode == DogMode.Bed || Mode == DogMode.Leaving) { Pet(); return; }
            EndErrand();
            lastPetted = now;
            if (IsZorro) { Begin(DogMode.BellyRub, 4.5, "belly"); Say("♥ belly rubs ♥"); }
            else { Begin(DogMode.Scratch, 4.5, "scratch"); Say("♥ right there ♥"); }
        }

        public void PickUp(Vec at)
        {
            if (Mode == DogMode.Fighting || Mode == DogMode.Leaving) return;
            EndErrand();
            InBed = false;
            heldOffset = new Vec(Pos.X - at.X, Pos.Y - at.Y - 10);
            vy = 0; airVx = 0;
            Begin(DogMode.Held, 9999, "walk", 2.4);
            if (Rng.Bool()) Say(IsZorro ? "Wheee!" : "…hm?");
        }
        public bool IsHeld => Mode == DogMode.Held;
        /// <summary>Party time: stops playing (unless she's holding him, or he's on the leash or in bed).</summary>
        public void ReadyForParty() { if (Mode == DogMode.Fighting) Pack.EndFight(); else if (Busy && !Leashed && !InBed && Mode != DogMode.Held && Mode != DogMode.Leaving && Mode != DogMode.Arriving) { Pack.Drop(this); Idle(); } }
        public void LetGo() { vy = 0; airVx = 0; Begin(DogMode.Falling, 5, "walk", 2.4); }
        public void Fling(double x, double lane, double dir)
        {
            Pos = new Vec(x, Pos.Y); Lane = lane; height = 1; vy = 300; airVx = dir * 160; FacingRight = dir < 0;
            Begin(DogMode.Falling, 5, "walk", 2.4);
            height = 1; vy = 300; airVx = dir * 160;
        }

        public void PutInBed()
        {
            Leashed = false;
            EndErrand();
            Pack.Drop(this);
            InBed = true;
            Land();
            Begin(DogMode.Bed, 9999, "lie");
            Say(IsZorro ? "but… zoomies…" : "♥ bed ♥");
        }
        public void LetOut()
        {
            if (!InBed && Mode != DogMode.Bed) return;
            InBed = false;
            Pos = new Vec(Pos.X + (IsZorro ? -30 : 30), Pos.Y);
            Begin(DogMode.Idle, 1.5, "wag", 1.2);
        }

        public void ToggleLeash()
        {
            if (Leashed) { Leashed = false; if (Mode == DogMode.Leash || Mode == DogMode.Skid) Idle(); return; }
            if (Mode == DogMode.Leaving || Mode == DogMode.Fighting) return;
            EndErrand();
            if (InBed) LetOut();
            Pack.Drop(this);
            Leashed = true;
            leashTo = null;
            Begin(DogMode.Leash, 9999, "wag");
            Say(IsZorro ? "WALK?! WALK!!" : "walkies… ok");
        }

        public void Potty()
        {
            if (Busy && Mode != DogMode.Leash) return;
            EndErrand();
            pooped = false;
            Begin(DogMode.Squat, 2.2, "squat");
        }

        public override void Hop() => Pet();
        public override void CallTo(double x)
        {
            if (Mode == DogMode.Leaving || Mode == DogMode.Held || Mode == DogMode.Fighting) return;
            if (InBed) LetOut();
            EndErrand();
            targetX = x; counter = 0;
            Begin(DogMode.BarkForPets, 12, "run");
        }
        public override void Leave(PetContext ctx)
        {
            Leashed = false; InBed = false;
            Pack.Drop(this);
            if (Pack.Fight != null && (Pack.Fight.A == this || Pack.Fight.B == this)) Pack.EndFight();
            targetX = Pos.X < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? ctx.Screen.MinX - WidthPt : ctx.Screen.MaxX + WidthPt;
            Begin(DogMode.Leaving, 30, "run");
        }
        protected override void Settle() { if (Mode != DogMode.Leaving) { Land(); Idle(); } }

        // ---------- What to do next ----------

        private void Decide()
        {
            if (InBed) { Begin(DogMode.Bed, 9999, "lie"); return; }
            if (Leashed) { Begin(DogMode.Leash, 9999, leashRest); leashTo = null; return; }
            double e = Trait("energy"), sl = Trait("sleepy");
            if ((Mode == DogMode.Lie || Mode == DogMode.Sit && sl > 0.6) && Rng.Chance(sl * 0.8)) { Begin(DogMode.Sleep, Rng.Range(20, 70) * (0.4 + sl), "sleep"); return; }
            var o = new List<KeyValuePair<double, Action>>();
            void Add(double w, Action a) => o.Add(new KeyValuePair<double, Action>(w, a));
            Add(1.0, Idle);
            Add(0.6 + e, Wander);
            Add(0.4 + (1 - e) * 0.8, () => Begin(DogMode.Sit, Rng.Range(4, 10) * (1.5 - e), "sit"));
            Add(sl * 0.9, () => Begin(DogMode.Lie, Rng.Range(6, 16) * (0.5 + sl), "lie"));
            Add(sl * 0.35, () => { if (!GoToBed()) Idle(); });
            Add(e * e * 0.7, Zoomies);
            Add(Trait("chase") * 0.55, () => Begin(DogMode.ChaseCursor, Rng.Range(4, 8) * (0.6 + Trait("chase")), "run"));
            DogPet other = Pack.Other(this);
            if (other != null && Pack.CanPlay(other)) Add(Trait("mischief") * 0.6, () => { Playmate = other; Begin(DogMode.Approach, 12, "run"); });
            Toy toy = Pack.Stealable(this);
            if (toy != null) Add(Trait("mischief") * 0.45, () => StartSteal(toy, 12));
            if (now - lastPetted > MathUtil.Lerp(300, 45, Trait("affection")))
                Add(Math.Pow(Trait("affection"), 3) * 1.1, () => { counter = 1; Begin(DogMode.BarkForPets, 25, "walk"); });
            double total = 0;
            foreach (var kv in o) total += kv.Key;
            double r = Rng.Source.NextDouble() * total;
            foreach (var kv in o) { r -= kv.Key; if (r <= 0) { kv.Value(); return; } }
            Idle();
        }

        /// <summary>Off to the doggie bed for a nap, if it's out.</summary>
        private bool GoToBed()
        {
            Home bed = Pack.World?.HomeOf(Info.Id);
            if (bed == null || Pack.World.PartyOn) return false;
            double nap = Rng.Range(40, 120) * (0.5 + Trait("sleepy"));
            return Give(new Visit { AtHome = true, Kind = "nap", Priority = 2, X = bed.SlotX(HomeKinds.SlotFor(Info.Id)), Perch = bed.PerchPt, Clips = new[] { "lie" }, ThenAfter = 4, ThenClips = new[] { "sleep" }, Duration = nap });
        }

        /// <summary>Chasing the other animals around (Zorro chases nearly everyone, then catches his breath).</summary>
        private bool SpotFriend(PetContext ctx, double dt)
        {
            chaseRest -= dt;
            if (Info.Chases.Length == 0 || chaseRest > 0 || Leashed || InBed || !Rng.Chance((0.03 + 0.12 * Trait("energy")) * dt)) return false;
            friend = NearestWithTag(this, ctx.Pets, Info.Chases, 500);
            if (friend == null) return false;
            chaseRest = Rng.Range(14, 30);
            Begin(DogMode.ChaseFriend, 2.5 + 2 * Trait("energy"), "run");
            return true;
        }

        // ---------- The loop ----------

        public override void Update(double dt, PetContext ctx)
        {
            if (Done) return;
            now = ctx.Now; cursor = ctx.Cursor;
            if (!started)
            {
                started = true; began = now; until = now + 0.35; lastPetted = now; height = 60; vy = -200;
                SchedulePoop(); nextDrool = now + Rng.Range(5, 15); nextChatter = now + 3;
            }
            ClipTime += dt * rate;
            double nose = Pos.X + Dir * Front * 0.7;
            switch (Mode)
            {
                case DogMode.Arriving: Play("idle"); if (height <= 0) Idle(); break;
                case DogMode.Idle: case DogMode.Sit: case DogMode.Lie: case DogMode.Pant: case DogMode.Sulk:
                    if (Mode == DogMode.Idle && SpotFriend(ctx, dt)) break;
                    if (TimeUp) Decide();
                    break;
                case DogMode.Wander:
                    if (SpotFriend(ctx, dt)) break;
                    if (Go(targetX, WalkSpeed, dt, false) || TimeUp) { if (Rng.Bool()) Idle(); else Decide(); }
                    break;
                case DogMode.Sleep: if (TimeUp) Idle(); break;
                case DogMode.Zoomies:
                    if (Go(targetX, RunSpeed * 1.3, dt, true))
                    {
                        if (--counter <= 0) Begin(DogMode.Pant, Rng.Range(2, 4), "wag", 1.5); else targetX = RandomSpot(250);
                    }
                    if (height <= 0 && Rng.Chance(dt * 0.5)) vy = 230;
                    if (TimeUp) Begin(DogMode.Pant, 3, "wag", 1.5);
                    break;
                case DogMode.ChaseFriend:
                    if (friend == null || friend.Done || TimeUp || Go(friend.Pos.X, RunSpeed, dt, true) || Math.Abs(friend.Pos.X - Pos.X) < 14)
                    { friend = null; Begin(DogMode.Pant, Rng.Range(2, 4), "wag", 1.4); }
                    break;
                case DogMode.ChaseCursor: ChaseCursor(dt); break;
                case DogMode.Petted:
                    Face(cursor.X);
                    Play(cursor.Y > Head - 6 ? "pet_up" : "pet_fwd"); rate = 1;
                    if (now > nextFx) { Pack.World?.Hearts(Pos.X + Dir * Front * 0.6, Head, 1, 0.4); nextFx = now + 0.35; }
                    if (TimeUp) Begin(DogMode.Idle, Rng.Range(1.5, 3), "wag", 0.8 + Trait("wag"));
                    break;
                case DogMode.BellyRub: case DogMode.Scratch:
                    if (now > nextFx) { Hearts(1); nextFx = now + 0.4; }
                    if (TimeUp) { if (Mode == DogMode.Scratch) Begin(DogMode.Sit, 3, "sit"); else Begin(DogMode.Idle, 2, "wag", 1.6); }
                    break;
                case DogMode.BarkForPets: BarkForPets(dt); break;
                case DogMode.Squat:
                    if (!pooped && now - began > 1.3) { pooped = true; Pack.AddPoop(this); SchedulePoop(); }
                    if (TimeUp) { targetX = Pos.X + Dir * 90; Begin(DogMode.Wander, 6, "walk"); if (Leashed) Decide(); }
                    break;
                case DogMode.Approach:
                    if (Playmate == null || !Pack.CanPlay(Playmate) || TimeUp) { Playmate = null; Idle(); break; }
                    if (Go(Playmate.Pos.X - Math.Sign(Playmate.Pos.X - Pos.X) * (Playmate.Front * 0.8 + 26), RunSpeed, dt, true))
                    {
                        Face(Playmate.Pos.X);
                        Begin(DogMode.Bow, 1.6, "bow");
                        Say(Rng.Pick(new[] { "Play?!", "Arf! Arf!", "Hey. Hey. HEY." }));
                    }
                    break;
                case DogMode.Bow:
                    if (Playmate != null) Face(Playmate.Pos.X);
                    if (TimeUp) { if (Playmate != null) Pack.ResolvePlay(this); else Begin(DogMode.Idle, 2, "wag", 1.4); }
                    break;
                case DogMode.PlayChase:
                    if (Playmate == null || Playmate.Done || !(Playmate.Mode == DogMode.PlayFlee || Playmate.Mode == DogMode.Steal || Playmate.Carrying != null) || TimeUp)
                    { Playmate = null; Begin(DogMode.Pant, Rng.Range(2, 4), "wag", 1.3); break; }
                    Go(Playmate.Pos.X, RunSpeed * 0.95, dt, true);
                    if (Math.Abs(Playmate.Pos.X - Pos.X) < 24 + Front * 0.5) Pack.Caught(this, Playmate);
                    break;
                case DogMode.PlayFlee:
                    if (Go(targetX, RunSpeed, dt, true))
                    {
                        targetX = RandomSpot(150);
                        if (Playmate != null && Math.Abs(targetX - Playmate.Pos.X) < Math.Abs(Pos.X - Playmate.Pos.X)) targetX = RandomSpot(200);
                    }
                    if (TimeUp) { Pack.Drop(this); Playmate = null; Begin(DogMode.Pant, Rng.Range(2, 4), "wag", 1.4); }
                    break;
                case DogMode.Steal:
                    if (Stealing == null || Stealing.Held || Stealing.Hidden || Stealing.Carrier == this || TimeUp) { Stealing = null; Idle(); break; }
                    Go(Stealing.X - Dir * Front * 0.7, RunSpeed, dt, true);
                    if (Math.Abs(Stealing.X - nose) < 16 && Stealing.Y < BodyH) Pack.Steal(this, Stealing);
                    break;
                case DogMode.Fetch:
                    if (Fetching == null || Fetching.Held || Fetching.Hidden) { Fetching = null; Begin(DogMode.Idle, 2, "wag"); break; }
                    if (Fetching.Carrier != null && Fetching.Carrier != this) { Pack.LostFetch(this, Fetching.Carrier); break; }
                    if (now - began < reactDelay) { Face(Fetching.X); break; }
                    LaneTarget = Fetching.Lane;
                    if (height <= 0) Go(Fetching.X + (Fetching.Grounded ? 0 : Fetching.Vx * 0.25) - Dir * Front * 0.7, RunSpeed * 1.05, dt, true);
                    if (Math.Abs(Fetching.X - nose) < 16 && Fetching.Y < BodyH * 0.75) Pack.TryPickup(this, Fetching);
                    else if (TimeUp) { Fetching = null; Idle(); }
                    break;
                case DogMode.CarryBack:
                    if (Carrying == null) { Idle(); break; }
                    bool far = Math.Abs(targetX - Pos.X) > 170;
                    if (Go(targetX, far ? RunSpeed * 0.85 : WalkSpeed * 1.3, dt, far))
                    {
                        Pack.Drop(this, true);
                        Face(cursor.X);
                        Begin(DogMode.Present, 12, "sit");
                        Say(IsZorro ? "Again! Again!" : "…again?");
                    }
                    else if (TimeUp) { Pack.Drop(this); Idle(); }
                    break;
                case DogMode.Present: Face(cursor.X); if (TimeUp) Idle(); break;
                case DogMode.Held:
                    Pos = new Vec(MathUtil.Clamp(cursor.X + heldOffset.X, ctx.Screen.MinX, ctx.Screen.MaxX), Pos.Y);
                    height = Math.Max(0, cursor.Y - ctx.FloorY + heldOffset.Y);
                    break;
                case DogMode.Falling: if (height <= 0 && vy <= 0 && now - began > 0.05) Landed(); break;
                case DogMode.Fighting:
                    if (Pack.Fight != null && (Pack.Fight.A == this || Pack.Fight.B == this)) { Pos = new Vec(Pack.Fight.X, Pos.Y); height = 0; } else Idle();
                    break;
                case DogMode.Bed:
                    Home bed = ctx.World.HomeOf(Info.Id);
                    if (bed != null)
                    {
                        Pos = new Vec(bed.SlotX(HomeKinds.SlotFor(Info.Id)), Pos.Y);
                        Lane = LaneTarget = Shore.HomeLane;
                        height = bed.PerchPt;
                    }
                    FacingRight = IsZorro;
                    if (now - began > 4) Play("sleep");
                    rate = 1;
                    break;
                case DogMode.Leash: case DogMode.Skid: LeashStep(dt); break;
                case DogMode.Leaving:
                    FacingRight = targetX > Pos.X;
                    Play("run"); rate = 1; height = 0;
                    double left = targetX - Pos.X;
                    Pos = new Vec(Pos.X + Math.Sign(left) * Math.Min(Math.Abs(left), RunSpeed * 1.2 * dt), ctx.FloorY);
                    if (Math.Abs(targetX - Pos.X) < 3) Done = true;
                    return;
            }
            Ambient();
            Physics(dt);
            Pos = new Vec(MathUtil.Clamp(Pos.X, ctx.Screen.MinX + Rear, ctx.Screen.MaxX - Rear), ctx.FloorY + height);
        }

        private void ChaseCursor(double dt)
        {
            double dx = cursor.X - Pos.X;
            if (Math.Abs(dx) > 18 + Front * 0.3) { if (height <= 0) Go(cursor.X, RunSpeed, dt, true); }
            else
            {
                Face(cursor.X);
                if (cursor.Y - Pos.Y < BodyH * 1.9 && height <= 0 && now - lastPounce > 0.9)
                {
                    vy = IsZorro ? 390 : 280; lastPounce = now; Anim("run", 0.3);      // pounce!
                }
                else if (height <= 0)
                {
                    Anim("bark");
                    if (now > nextChatter) { Say(Bark, 0.9); nextChatter = now + Rng.Range(1.2, 2.5); }
                }
            }
            if (TimeUp) { if (Rng.Bool()) Begin(DogMode.Bow, 1.2, "bow"); else Begin(DogMode.Pant, 2.5, "wag", 1.4); }
        }

        private void BarkForPets(double dt)
        {
            double gap = 30 + Front;
            bool called = counter == 0;      // "Come here!" runs over; otherwise he trots up and asks
            if (Math.Abs(cursor.X - Pos.X) > gap + 50) Go(cursor.X - Math.Sign(cursor.X - Pos.X) * gap, called ? RunSpeed : WalkSpeed * 1.4, dt, called);
            else
            {
                Face(cursor.X);
                if (called) { Begin(DogMode.Present, Rng.Range(4, 7), "sit"); return; }
                Anim("bark");
                if (now > nextChatter)
                {
                    Say(IsZorro ? "Arf! (pet me)" : Rng.Pick(new[] { "WOOF.", "Woof! Woof!", "BOOF. (scratches pls)", "Woof?" }), 1.1);
                    nextChatter = now + Rng.Range(1.2, 1.8);
                }
            }
            if (TimeUp) { Begin(DogMode.Sulk, Rng.Range(4, 8), "lie"); if (!called) Say("*sigh*"); }
        }

        /// <summary>How far the leash reaches.</summary>
        public double LeashLength => 190;

        private void LeashStep(double dt)
        {
            double L = LeashLength, dx = cursor.X - Pos.X;
            if (Pack.UserActive)
            {
                leashTo = null;
                if (Math.Abs(dx) > L)
                {
                    // She's pulling: he gets dragged along, paws braced.
                    Pos = new Vec(cursor.X - Math.Sign(dx) * L, Pos.Y);
                    FacingRight = dx > 0;
                    if (Mode != DogMode.Skid) Begin(DogMode.Skid, 0.4, "sit"); else until = now + 0.3;
                }
                else if (Mode == DogMode.Leash)
                {
                    if (Math.Abs(dx) > L * 0.55) { bool run = Math.Abs(dx) > L * 0.85; Go(cursor.X - Math.Sign(dx) * L * 0.3, run ? RunSpeed * 0.8 : WalkSpeed * 1.3, dt, run); }
                    else { Face(cursor.X); Anim("wag", 0.8 + Trait("wag")); }
                }
            }
            else if (Mode == DogMode.Leash)
            {
                // She's resting the mouse: he goes sniffing around and tugs the pointer along.
                if (leashTo == null && now > leashPause) leashTo = MathUtil.Clamp(Pos.X + Rng.Range(-320, 320), Pack.MinX + 60, Pack.MaxX - 60);
                if (leashTo != null)
                {
                    bool there = Go(leashTo.Value, WalkSpeed * (IsZorro ? 1.3 : 1), dt, false);
                    double n = cursor.X - Pos.X;
                    if (Math.Abs(n) > L)
                    {
                        if (Pack.LeashTugs && !Pack.MouseBusy) Pack.TugPointer(new Vec(Pos.X + Math.Sign(n) * L, cursor.Y));
                        else { Pos = new Vec(cursor.X - Math.Sign(n) * L, Pos.Y); leashTo = null; }
                    }
                    if (there) { leashTo = null; leashPause = now + Rng.Range(2, 6); leashRest = Rng.Pick(new[] { "sit", "idle", "wag" }); }
                }
                else Anim(leashRest, leashRest == "wag" ? 0.8 + Trait("wag") : 1);
            }
            if (Mode == DogMode.Skid && TimeUp) Begin(DogMode.Leash, 9999, "wag");
        }

        private void Physics(double dt)
        {
            if (Mode == DogMode.Held || Mode == DogMode.Fighting || Mode == DogMode.Bed || height <= 0 && vy <= 0) return;
            vy -= 1500 * dt;
            height += vy * dt;
            Pos = new Vec(Pos.X + airVx * dt, Pos.Y);
            airVx *= Math.Pow(0.4, dt);
            if (height > 0) return;
            Land();
            if (Mode == DogMode.Falling) Landed();
        }

        private void Landed()
        {
            Dust(3);
            if (Carrying != null && now - Carrying.ThrownAt < 40) CarryBack(Carrying.Origin);
            else if (Leashed) Begin(DogMode.Leash, 9999, "wag");
            else if (IsZorro && Rng.Chance(Trait("energy") * 0.5)) Zoomies();
            else Begin(DogMode.Idle, Rng.Range(1.5, 3), "wag", 1.2);
        }

        private void Dust(int n)
        {
            for (int i = 0; i < n; i++) Pack.World?.Puff("dust", Pos.X - Dir * Rear * 0.6 + Rng.Range(-6, 6), Pos.Y + 3, Rng.Range(-30, 30), Rng.Range(10, 30), 0.45);
        }

        private void SchedulePoop()
        {
            double p = Trait("poop");
            nextPoop = p < 0.02 ? double.MaxValue : now + MathUtil.Lerp(1500, 120, p) * Rng.Range(0.7, 1.3);
        }

        private void Ambient()
        {
            double drool = Trait("drool");
            if (drool > 0.02 && now > nextDrool)
            {
                bool still = Mode == DogMode.Idle || Mode == DogMode.Sit || Mode == DogMode.Petted || Mode == DogMode.Present || Mode == DogMode.BarkForPets || Mode == DogMode.Pant || Mode == DogMode.Leash || Mode == DogMode.Lie || Mode == DogMode.Scratch;
                if (still) { Vec m = Mouth; Pack.World?.Drool(m.X, m.Y, Pos.Y); }
                nextDrool = now + MathUtil.Lerp(25, 2.5, drool) * Rng.Range(0.6, 1.4);
            }
            if ((Mode == DogMode.Idle || Mode == DogMode.Sit || Mode == DogMode.Present || Mode == DogMode.Wander) && now > nextChatter)
            {
                if (Rng.Chance(Trait("bark") * 0.35)) Say(Bark, 1.0);
                nextChatter = now + Rng.Range(4, 10);
            }
            if (now > nextPoop && (Mode == DogMode.Idle || Mode == DogMode.Wander)) Potty();
            if (ClipName == "sleep" && now > nextFx) { Pack.World?.Puff("z", Pos.X + Dir * Front * 0.5, Pos.Y + BodyH * 0.55, 12, 26, 2.2); nextFx = now + 1.6; }
            if (height <= 0 && now > nextFx && (ClipName == "run" || ClipName == "carry_run" || Mode == DogMode.Skid)) { Dust(1); nextFx = now + (Mode == DogMode.Zoomies ? 0.1 : 0.2); }
        }
    }
}
