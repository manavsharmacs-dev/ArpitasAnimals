using System;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>
    /// Pure Fetch Frenzy simulation: a beach endless runner. Bruno (big, high jump, smashes sandcastles) and Zorro
    /// (small, fast, ducks under driftwood arches) run side by side in one lane; switch dogs mid-run.
    /// </summary>
    internal sealed class FetchFrenzySim
    {
        public const string GameId = "fetch-frenzy";
        public const int LivesStart = 3, MaxItems = 24;
        public const double GroundY = 300, DogX = 150, Gravity = 1900;
        public const double BrunoJump = 780, ZorroJump = 640, ZorroSpeedMul = 1.15;
        public const double BrunoW = 44, BrunoH = 48, ZorroW = 28, ZorroH = 26;   // BrunoH > arch clearance (44) > ZorroH
        public const double ArchClear = 44, ArchBeam = 16, ArchW = 56, CrabW = 28, CrabH = 16, CastleW = 36, CastleH = 32, BallR = 12;
        public const double IFrameSeconds = 1.2, SwitchCooldown = 0.5;

        public enum Phase { Ready, Playing, Finished }
        public enum Dog { Zorro, Bruno }
        public enum Kind { Crab, Castle, Arch, Ball }

        public struct Item { public Kind Kind; public double X, Y; public bool Alive; }

        private readonly Item[] items = new Item[MaxItems];
        private readonly Random rng;
        private double nextSpawnAt, elapsed, vy, switchLeft, jumpBuffer;   // jumpBuffer: a tap just before landing still jumps

        public Phase State { get; private set; }
        public Dog Active { get; private set; } = Dog.Zorro;
        public double FeetY { get; private set; } = GroundY;
        public double Distance { get; private set; }
        public double RunTime { get; private set; }
        public double IFrames { get; private set; }
        public int Lives { get; private set; } = LivesStart;
        public int BallsCollected { get; private set; }
        public int Smashed { get; private set; }
        public bool OnGround => FeetY >= GroundY;
        public bool Finished => State == Phase.Finished;
        public int ItemCount => items.Length;
        public Item ItemAt(int i) => items[i];
        public double SwitchLeft => switchLeft;
        public int Score => (int)(Distance / 20) + BallsCollected * 5 + Smashed * 3;
        public double Speed => MancadeMath.Lerp(260, 520, MancadeMath.Smoothstep(elapsed / 150.0)) * (Active == Dog.Zorro ? ZorroSpeedMul : 1);

        public FetchFrenzySim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready; Active = Dog.Zorro; FeetY = GroundY; vy = 0; Distance = RunTime = elapsed = 0;
            IFrames = switchLeft = jumpBuffer = 0; Lives = LivesStart; BallsCollected = Smashed = 0; nextSpawnAt = 520;
            for (int i = 0; i < items.Length; i++) items[i] = default(Item);
        }

        public double HitW => Active == Dog.Bruno ? BrunoW : ZorroW;
        public double HitH => Active == Dog.Bruno ? BrunoH : ZorroH;

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            bool jump = (input.Pressed & (ArcadeAction.Primary | ArcadeAction.Up)) != 0;
            bool swap = (input.Pressed & (ArcadeAction.Secondary | ArcadeAction.Down)) != 0;
            if (State == Phase.Ready) { if (jump) State = Phase.Playing; else return; }
            elapsed += dt; RunTime += dt;
            if (IFrames > 0) IFrames = Math.Max(0, IFrames - dt);
            if (switchLeft > 0) switchLeft = Math.Max(0, switchLeft - dt);
            if (swap && switchLeft <= 0) { Active = Active == Dog.Zorro ? Dog.Bruno : Dog.Zorro; switchLeft = SwitchCooldown; }
            jumpBuffer = jump ? 0.12 : Math.Max(0, jumpBuffer - dt);
            if (jumpBuffer > 0 && OnGround) { vy = -(Active == Dog.Bruno ? BrunoJump : ZorroJump); jumpBuffer = 0; }

            if (!OnGround || vy < 0)
            {
                vy += Gravity * dt; FeetY += vy * dt;
                if (FeetY >= GroundY) { FeetY = GroundY; vy = 0; }
            }

            double move = Speed * dt; Distance += move;
            nextSpawnAt -= move;
            for (int i = 0; i < items.Length; i++) if (items[i].Alive) { items[i].X -= move; if (items[i].X < -120) items[i].Alive = false; }
            if (nextSpawnAt <= 0) SpawnGroup();
            Collide();
            if (Lives <= 0) State = Phase.Finished;
        }

        private void SpawnGroup()
        {
            double t = MancadeMath.Smoothstep(elapsed / 150.0);
            double x = MancadeMath.LogicW + 80;
            double roll = rng.NextDouble();
            Kind k = roll < 0.45 ? Kind.Crab : roll < 0.75 ? Kind.Castle : Kind.Arch;
            Add(k, x, 0);
            if (k != Kind.Arch) Add(Kind.Ball, x + 6, GroundY - 110);                       // a reward for jumping the obstacle
            else Add(Kind.Ball, x + 28, GroundY - 14);                                       // under the arch: low ball for Zorro
            double gap = Speed * MancadeMath.Lerp(1.05, 0.8, t) + 100 + rng.NextDouble() * 120;
            if (rng.NextDouble() < 0.6) for (int j = 1; j <= 3; j++) Add(Kind.Ball, x + gap * 0.5 + j * 34, GroundY - 14);   // a trail on the ground
            nextSpawnAt = gap;
        }

        private void Add(Kind kind, double x, double y)
        {
            for (int i = 0; i < items.Length; i++)
                if (!items[i].Alive) { items[i] = new Item { Kind = kind, X = x, Y = y, Alive = true }; return; }
        }

        private void Collide()
        {
            double dx = DogX - HitW / 2, dy = FeetY - HitH;
            for (int i = 0; i < items.Length; i++)
            {
                if (!items[i].Alive) continue;
                var it = items[i];
                switch (it.Kind)
                {
                    case Kind.Ball:
                        if (MancadeMath.CircleAabb(it.X, it.Y, BallR, dx, dy, HitW, HitH)) { items[i].Alive = false; BallsCollected++; }
                        break;
                    case Kind.Castle:
                        if (MancadeMath.Overlaps(dx, dy, HitW, HitH, it.X, GroundY - CastleH, CastleW, CastleH))
                        {
                            items[i].Alive = false;
                            if (Active == Dog.Bruno) Smashed++; else Hurt();
                        }
                        break;
                    case Kind.Crab:
                        if (MancadeMath.Overlaps(dx, dy, HitW, HitH, it.X, GroundY - CrabH, CrabW, CrabH)) { items[i].Alive = false; Hurt(); }
                        break;
                    case Kind.Arch:
                        if (MancadeMath.Overlaps(dx, dy, HitW, HitH, it.X, GroundY - ArchClear - ArchBeam, ArchW, ArchBeam)) { items[i].Alive = false; Hurt(); }
                        break;
                }
            }
        }

        private void Hurt() { if (IFrames > 0) return; Lives--; IFrames = IFrameSeconds; }
    }
}
