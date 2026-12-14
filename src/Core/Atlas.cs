using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Atlas the owl. Calm and curious: he flies between the taskbar and the tops of her windows,
    /// reads his little book, naps, tilts his head at her cursor, drops in next to the other
    /// animals, and every so often shares a fun fact in a speech bubble.
    /// </summary>
    public sealed class AtlasPet : DesktopPet
    {
        private enum Mode { Ground, Perched, Flying, Landing }

        private readonly FunFacts facts;
        private readonly Func<string, string, string> setting;   // (key, default) → value

        private Mode mode = Mode.Flying;
        private PetActivity activity = PetActivity.Arriving;
        private string act = "idle";           // what he's doing while sitting somewhere
        private double actLeft;                // seconds left in this act
        private double nextBlink;
        private double now;

        // Perch
        private long perchId;
        private double perchOffset;            // x relative to the window's left edge

        // Flight
        private Vec flyFrom, flyTo;
        private double flyT, flyDur;
        private long flyToPerch;               // 0 = the taskbar
        private double flyToOffset;
        private bool leaving, arriving = true;

        // Hop
        private double hopT = -1;

        // Speech
        public string SpeechLead { get; private set; }
        public string SpeechText { get; private set; }
        /// <summary>Changes each time he says something new (the bubble redraws when it changes).</summary>
        public int SpeechId { get; private set; }
        private double speechUntil, nextFactAt = -1;
        /// <summary>Raised when he's said something; the app saves so it's never repeated.</summary>
        public event Action Spoke;

        public AtlasPet(PetInfo info, SpriteSet sprites, Func<double> size, double startX, double screenTop,
                        FunFacts facts, Func<string, string, string> setting) : base(info, sprites, size)
        {
            this.facts = facts;
            this.setting = setting ?? ((k, d) => d);
            // Arrives by gliding in from above the screen.
            Pos = new Vec(startX, screenTop + 40);
            FacingRight = Rng.Bool();
            BeginFlight(new Vec(startX + (FacingRight ? 1 : -1) * Rng.Range(60, 160), double.NaN), 0, 0);
        }

        protected override PetActivity OwnActivity => activity;
        public bool IsPerched => mode == Mode.Perched;
        public long PerchWindow => mode == Mode.Perched ? perchId : 0;
        public string CurrentAct => act;
        public bool IsSpeaking => SpeechText != null;
        /// <summary>True once he's finished his first glide in.</summary>
        public bool HasLanded => !arriving;

        public override bool WantsFastTicks =>
            mode == Mode.Flying || mode == Mode.Landing || hopT >= 0 || act == "walk";

        private bool Wants(string key, bool def) => setting(key, def ? "on" : "off") != "off";

        // ================= Commands =================

        public override void CallTo(double x)
        {
            if (leaving) return;
            BeginFlight(new Vec(x, double.NaN), 0, 0);
        }

        public override void Hop()
        {
            if (leaving || mode == Mode.Flying || mode == Mode.Landing) return;
            if (act == "sleep") Do("curious", 1.2);
            if (hopT < 0) hopT = 0;
        }

        public override void Leave(PetContext ctx)
        {
            leaving = true;
            activity = PetActivity.Leaving;
            ClearSpeech();
            double up = ctx.Screen.MaxY + 80;
            double x = Pos.X < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? ctx.Screen.MinX - 80 : ctx.Screen.MaxX + 80;
            flyFrom = Pos; flyTo = new Vec(x, up);
            flyT = 0; flyDur = 1.6; mode = Mode.Flying;
        }

        public void TellFact()
        {
            if (leaving) return;
            if (act == "sleep") act = "idle";
            Say(null);
        }

        public void StudyTime() { if (!leaving && mode != Mode.Flying) Do("study", Rng.Range(25, 45)); }
        public void NapTime() { if (!leaving && mode != Mode.Flying) { ClearSpeech(); Do("sleep", Rng.Range(40, 70)); } }

        public void DismissSpeech()
        {
            if (SpeechText == null) return;
            ClearSpeech();
            if (mode == Mode.Ground || mode == Mode.Perched) Do("happy", 1.0);
        }

        // ================= Speech =================

        private void Say(Fact f)
        {
            if (f == null)
            {
                if (facts == null) return;
                f = facts.Next();
            }
            SpeechLead = f.LeadIn;
            SpeechText = f.Text;
            SpeechId++;
            speechUntil = now + MathUtil.Clamp(6 + f.Text.Length * 0.06, 8, 20);
            if (mode == Mode.Ground || mode == Mode.Perched) Do("talk", 1.6);
            Spoke?.Invoke();
        }

        private void ClearSpeech() { SpeechLead = SpeechText = null; }

        /// <summary>His very first hello (only once, ever).</summary>
        public void Greet()
        {
            Say(new Fact
            {
                LeadIn = "Hi Arpita! I'm Atlas.",
                Text = "I've read a lot of books, so I'll share a fun fact now and then. Click me to make me hop!",
            });
            speechUntil = now + 14;
        }

        private double FactInterval()
        {
            switch (setting(Panels.FactsSetting, "Sometimes").ToLowerInvariant())
            {
                case "off": return double.PositiveInfinity;
                case "rarely": return Rng.Range(35, 70) * 60;
                case "often": return Rng.Range(4, 9) * 60;
                default: return Rng.Range(12, 25) * 60;
            }
        }

        // ================= The loop =================

        public override void Update(double dt, PetContext ctx)
        {
            if (Done) return;
            now = ctx.Now;
            ClipTime += dt;
            if (nextFactAt < 0) nextFactAt = now + Rng.Range(60, 120);   // first one a minute or two after arriving
            if (SpeechText != null && now > speechUntil) ClearSpeech();

            switch (mode)
            {
                case Mode.Flying: Fly(dt, ctx); return;
                case Mode.Landing:
                    Play("land");
                    actLeft -= dt;
                    StickToSpot(ctx);
                    if (actLeft <= 0) { mode = flyToPerch != 0 ? Mode.Perched : Mode.Ground; activity = PetActivity.Idle; Do("idle", Rng.Range(1.5, 3)); }
                    return;
            }

            if (!StickToSpot(ctx)) return;      // his window went away: he took off

            // Little hop
            double hopY = 0;
            if (hopT >= 0)
            {
                hopT += dt;
                double k = hopT / 0.45;
                if (k >= 1) { hopT = -1; if (act == "idle") Do("happy", 0.8); }
                else hopY = 4 * k * (1 - k) * 12 * Scale / 2;
            }

            // Fun facts, on his own schedule (not while asleep, and not mid-sentence)
            if (now >= nextFactAt && SpeechText == null)
            {
                if (double.IsInfinity(FactInterval())) nextFactAt = now + 30;   // fun facts are off: check again later
                else if (act != "sleep" && act != "walk")
                {
                    nextFactAt = now + FactInterval();
                    Say(null);
                }
                else nextFactAt = now + 30;
            }

            actLeft -= dt;
            switch (act)
            {
                case "idle":
                    Play(now >= nextBlink && now < nextBlink + 0.36 ? "blink" : "idle");
                    if (now > nextBlink + 0.36) nextBlink = now + Rng.Range(2.5, 6);
                    LookAtCursor(ctx, dt);
                    break;
                case "walk":
                    Play("walk");
                    double target = flyToOffset;   // walk target x
                    double d = target - Pos.X;
                    if (Math.Abs(d) < 2 || actLeft <= 0) { Do("idle", Rng.Range(2, 4)); break; }
                    FacingRight = d > 0;
                    Pos = new Vec(Pos.X + Math.Sign(d) * Math.Min(Math.Abs(d), Info.WalkSpeed * dt), Pos.Y);
                    break;
                case "tilt": Play("tilt"); break;
                case "talk": Play("talk"); if (actLeft <= 0) Do("happy", 1.0); break;
                default: Play(act); break;
            }

            if (actLeft <= 0 && act != "walk" && act != "talk")
            {
                ChooseNext(ctx);
                if (mode == Mode.Flying) return;   // took off: the flight sets his status
            }

            activity = act == "sleep" ? PetActivity.Sleeping : act == "study" ? PetActivity.Studying
                     : act == "walk" ? PetActivity.Walking : PetActivity.Idle;
            Pos = new Vec(Pos.X, Pos.Y + hopY);
        }

        private void Do(string what, double seconds)
        {
            act = what;
            actLeft = seconds;
            ClipTime = 0;
        }

        /// <summary>Keeps him on his spot (the taskbar, or riding along on his window). False if he had to take off.</summary>
        private bool StickToSpot(PetContext ctx)
        {
            double half = WidthPt / 2;
            if (mode == Mode.Perched || (mode == Mode.Landing && flyToPerch != 0))
            {
                long id = mode == Mode.Perched ? perchId : flyToPerch;
                double off = mode == Mode.Perched ? perchOffset : flyToOffset;
                Surface s = FindSurface(ctx, id, off);
                if (s == null || !Wants(Panels.PerchSetting, true))
                {
                    // Window closed, minimised, covered, or perching switched off: fly down to the taskbar.
                    mode = Mode.Ground;
                    BeginFlight(new Vec(Pos.X, double.NaN), 0, 0);
                    return false;
                }
                Pos = new Vec(s.Left + off, s.Y);
                return true;
            }
            Pos = new Vec(MathUtil.Clamp(Pos.X, ctx.Screen.MinX + half, Math.Max(ctx.Screen.MinX + half, ctx.Screen.MaxX - half)), ctx.FloorY);
            return true;
        }

        private static Surface FindSurface(PetContext ctx, long id, double offset)
        {
            foreach (Surface s in ctx.Perches)
            {
                if (s.Id != id) continue;
                double x = s.Left + offset;
                if (x >= s.X1 + 8 && x <= s.X2 - 8) return s;
            }
            return null;
        }

        private void LookAtCursor(PetContext ctx, double dt)
        {
            // Curious about her cursor when it comes close: tilts his head at it.
            Vec c = ctx.Cursor;
            if (Math.Abs(c.X - Pos.X) < 150 && Math.Abs(c.Y - (Pos.Y + HeightPt / 2)) < 150 && Rng.Chance(0.6 * dt))
            {
                FacingRight = c.X >= Pos.X;
                Do("tilt", 1.6);
            }
        }

        private void ChooseNext(PetContext ctx)
        {
            double r = Rng.Source.NextDouble();
            double sleepy = Info.Stats[4] / 5.0;
            // An owl: wide awake at night, dozy in the daytime (when the sun and moon are on).
            World w = ctx.World;
            if (w != null && w.DayNightOn) sleepy = w.IsNight ? 0.05 : 0.9;
            if (r < 0.28) Do("study", Rng.Range(10, 28));
            else if (r < 0.28 + 0.14 * sleepy * 2) Do("sleep", Rng.Range(18, 45));
            else if (r < 0.62) Do("idle", Rng.Range(3, 8));
            else if (r < 0.70) Do("curious", 1.2);
            else if (r < 0.78 && mode == Mode.Ground)
            {
                double half = WidthPt / 2;
                flyToOffset = MathUtil.Clamp(Pos.X + Rng.Range(-160, 160), ctx.Screen.MinX + half, ctx.Screen.MaxX - half);
                Do("walk", 8);
            }
            else ChooseFlight(ctx);
        }

        /// <summary>Somewhere new: a window top, next to a friend, or a fresh spot on the taskbar.</summary>
        private void ChooseFlight(PetContext ctx)
        {
            if (Wants(Panels.PerchSetting, true) && ctx.Perches.Count > 0 && Rng.Chance(0.6))
            {
                var wide = new List<Surface>();
                foreach (Surface s in ctx.Perches) if (s.X2 - s.X1 >= 90 && !(mode == Mode.Perched && s.Id == perchId)) wide.Add(s);
                if (wide.Count > 0)
                {
                    Surface s = wide[Rng.Source.Next(wide.Count)];
                    double x = Rng.Range(s.X1 + 30, s.X2 - 30);
                    BeginFlight(new Vec(x, s.Y), s.Id, x - s.Left);
                    return;
                }
            }
            // Join a friend on the taskbar
            var friends = new List<DesktopPet>();
            foreach (DesktopPet p in ctx.Pets) if (p != this && !p.Done && p.Activity != PetActivity.Leaving) friends.Add(p);
            if (friends.Count > 0 && Rng.Chance(0.5))
            {
                DesktopPet f = friends[Rng.Source.Next(friends.Count)];
                double side = f.Pos.X < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? 1 : -1;
                BeginFlight(new Vec(f.Pos.X + side * (f.WidthPt / 2 + 34), double.NaN), 0, 0);
                return;
            }
            BeginFlight(new Vec(Rng.Range(ctx.Screen.MinX + 60, ctx.Screen.MaxX - 60), double.NaN), 0, 0);
        }

        /// <summary>Fly to `to` (y = NaN means the taskbar, resolved each frame).</summary>
        private void BeginFlight(Vec to, long perch, double offset)
        {
            flyFrom = Pos;
            flyTo = to;
            flyToPerch = perch;
            flyToOffset = offset;
            flyT = 0;
            double dist = Math.Max(60, Math.Abs(to.X - Pos.X) + (double.IsNaN(to.Y) ? 200 : Math.Abs(to.Y - Pos.Y)));
            flyDur = MathUtil.Clamp(dist / Info.RunSpeed, 0.8, 4.5);
            mode = Mode.Flying;
            activity = arriving ? PetActivity.Arriving : PetActivity.Flying;
            hopT = -1;
            if (act == "sleep" || act == "study") act = "idle";
        }

        private void Fly(double dt, PetContext ctx)
        {
            Play("fly");
            double half = WidthPt / 2;
            Vec to = flyTo;
            if (!leaving)
            {
                to = new Vec(MathUtil.Clamp(to.X, ctx.Screen.MinX + half, ctx.Screen.MaxX - half), to.Y);
                if (flyToPerch != 0)
                {
                    Surface s = FindSurface(ctx, flyToPerch, flyToOffset);
                    if (s == null) { flyToPerch = 0; to = new Vec(to.X, double.NaN); flyTo = to; }
                    else to = new Vec(s.Left + flyToOffset, s.Y);
                }
                if (double.IsNaN(to.Y)) to = new Vec(to.X, ctx.FloorY);
            }
            flyT += dt / flyDur;
            double k = Math.Min(1, flyT);
            double e = k * k * (3 - 2 * k);
            double arc = Math.Sin(Math.PI * k) * Math.Min(90, 30 + Math.Abs(to.X - flyFrom.X) * 0.15);
            Vec p = MathUtil.Lerp(flyFrom, to, e);
            FacingRight = to.X >= flyFrom.X;
            Pos = new Vec(p.X, p.Y + arc);
            if (k < 1) return;

            if (leaving) { Done = true; return; }
            arriving = false;
            Pos = to;
            if (flyToPerch != 0) { perchId = flyToPerch; perchOffset = flyToOffset; }
            else perchId = 0;
            mode = Mode.Landing;
            ClipTime = 0;
            actLeft = Sprites.Get("land").Frames.Length * Sprites.Get("land").SecondsPerFrame;
        }
    }
}
