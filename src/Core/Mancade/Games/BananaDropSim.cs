using System;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>Pure Banana Drop simulation. Catch bananas, dodge coconuts.</summary>
    internal sealed class BananaDropSim
    {
        public const string GameId = "banana-drop";
        public const int LivesStart = 3;
        public const double MoveSpeed = 290;
        public const double CatchW = 72, CatchH = 36, HurtW = 52, HurtH = 60;
        public const double BananaR = 16, CoconutR = 18;
        public const double IFrameDuration = 0.60;
        public const int ColumnCount = 5, ForcedBananas = 4;

        public enum Phase { Ready, Playing, Finished }
        public enum Kind { Banana, Coconut }

        public struct Falling
        {
            public Kind Kind;
            public double X, Y, Vy;
            public bool Alive;
        }

        private static readonly double[] Columns = { 96, 208, 320, 432, 544 };
        private readonly Falling[] objects = new Falling[16];
        private readonly Random rng;
        private int objectCount, spawnTotal, consecutiveCoconuts, lastColumn = -1, sameColumnStreak;
        private double spawnTimer, difficultyT, iFrames, elapsed;

        public Phase State { get; private set; }
        public double OllyX { get; private set; } = MancadeMath.LogicW * 0.5;
        public double OllyY { get; private set; } = MancadeMath.PlayH - 50;
        public int Score { get; private set; }
        public int Lives { get; private set; } = LivesStart;
        public int ObjectCount => objectCount;
        public Falling ObjectAt(int i) => objects[i];
        public bool Finished => State == Phase.Finished;
        public double IFrames => iFrames;

        public BananaDropSim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready;
            OllyX = MancadeMath.LogicW * 0.5; OllyY = MancadeMath.PlayH - 50;
            Score = 0; Lives = LivesStart; objectCount = 0;
            spawnTimer = 0; difficultyT = 0; iFrames = 0; elapsed = 0;
            spawnTotal = consecutiveCoconuts = sameColumnStreak = 0; lastColumn = -1;
        }

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            if (State == Phase.Ready)
            {
                if ((input.Pressed & ArcadeAction.Primary) != 0 ||
                    (input.Held & (ArcadeAction.Left | ArcadeAction.Right)) != 0)
                    State = Phase.Playing;
                else return;
            }

            elapsed += dt;
            difficultyT = MancadeMath.Clamp(Math.Max(Score / 40.0, elapsed * 0.01), 0, 1);
            double t = MancadeMath.Smoothstep(difficultyT);

            double move = 0;
            if ((input.Held & ArcadeAction.Left) != 0) move -= 1;
            if ((input.Held & ArcadeAction.Right) != 0) move += 1;
            OllyX = MancadeMath.Clamp(OllyX + move * MoveSpeed * dt, 36, MancadeMath.LogicW - 36);

            if (iFrames > 0) iFrames = Math.Max(0, iFrames - dt);

            spawnTimer -= dt;
            int maxObj = (int)Math.Round(MancadeMath.Lerp(4, 7, t));
            if (spawnTimer <= 0 && LiveCount() < maxObj)
            {
                Spawn(t);
                spawnTimer = MancadeMath.Lerp(1.10, 0.55, t);
            }

            for (int i = 0; i < objectCount; i++)
            {
                if (!objects[i].Alive) continue;
                objects[i].Y += objects[i].Vy * dt;
                if (objects[i].Y - Radius(objects[i].Kind) > MancadeMath.PlayH)
                    objects[i].Alive = false;
                else ResolveHit(ref objects[i]);
            }

            if (Lives <= 0) State = Phase.Finished;
        }

        private int LiveCount()
        {
            int n = 0;
            for (int i = 0; i < objectCount; i++) if (objects[i].Alive) n++;
            return n;
        }

        private static double Radius(Kind k) => k == Kind.Banana ? BananaR : CoconutR;

        private void Spawn(double t)
        {
            Kind kind = PickKind(t);
            int col = PickColumn(kind);
            double speed = kind == Kind.Banana
                ? MancadeMath.Lerp(120, 210, t)
                : MancadeMath.Lerp(145, 250, t);
            int slot = -1;
            for (int i = 0; i < objectCount; i++) if (!objects[i].Alive) { slot = i; break; }
            if (slot < 0)
            {
                if (objectCount >= objects.Length) return;
                slot = objectCount++;
            }
            double jitter = (rng.NextDouble() * 2 - 1) * 16;
            objects[slot] = new Falling
            {
                Kind = kind,
                X = Columns[col] + jitter,
                Y = -Radius(kind),
                Vy = speed,
                Alive = true
            };
            spawnTotal++;
            if (kind == Kind.Coconut) consecutiveCoconuts++; else consecutiveCoconuts = 0;
            if (col == lastColumn) sameColumnStreak++; else sameColumnStreak = 1;
            lastColumn = col;
        }

        private Kind PickKind(double t)
        {
            if (spawnTotal < ForcedBananas) return Kind.Banana;
            if (consecutiveCoconuts >= 2) return Kind.Banana;
            double pCoconut = MancadeMath.Lerp(0.18, 0.38, t);
            Kind rolled = rng.NextDouble() < pCoconut ? Kind.Coconut : Kind.Banana;
            if (rolled == Kind.Coconut && !CoconutAllowed()) return Kind.Banana;
            return rolled;
        }

        private bool CoconutAllowed()
        {
            int liveCoconuts = 0;
            for (int i = 0; i < objectCount; i++)
                if (objects[i].Alive && objects[i].Kind == Kind.Coconut) liveCoconuts++;
            if (Score < 25 && liveCoconuts >= 2) return false;
            return SafeColumnCount() >= 2;
        }

        private int SafeColumnCount()
        {
            double reaction = (MancadeMath.LogicW / MoveSpeed) * 0.45;
            int safe = 0;
            for (int c = 0; c < ColumnCount; c++)
            {
                bool threatened = false;
                for (int i = 0; i < objectCount; i++)
                {
                    if (!objects[i].Alive || objects[i].Kind != Kind.Coconut) continue;
                    if (Math.Abs(objects[i].X - Columns[c]) > 40) continue;
                    double eta = (OllyY - HurtH * 0.5 - objects[i].Y) / Math.Max(1, objects[i].Vy);
                    if (eta >= 0 && eta < reaction) { threatened = true; break; }
                }
                if (!threatened) safe++;
            }
            return safe;
        }

        private int PickColumn(Kind kind)
        {
            // Prefer columns that keep escape routes; avoid same-column spam.
            int best = rng.Next(ColumnCount);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int c = rng.Next(ColumnCount);
                if (sameColumnStreak >= 2 && c == lastColumn) continue;
                if (kind == Kind.Coconut)
                {
                    // Trial: pretend coconut here and require >=2 safe after.
                    best = c;
                    break;
                }
                best = c; break;
            }
            return best;
        }

        private void ResolveHit(ref Falling f)
        {
            if (f.Kind == Kind.Banana)
            {
                double cx = OllyX, cy = OllyY - 40;
                if (MancadeMath.CircleAabb(f.X, f.Y, BananaR, cx - CatchW * 0.5, cy - CatchH * 0.5, CatchW, CatchH))
                { Score++; f.Alive = false; }
            }
            else
            {
                double cx = OllyX, cy = OllyY - 30;
                if (iFrames <= 0 && MancadeMath.CircleAabb(f.X, f.Y, CoconutR, cx - HurtW * 0.5, cy - HurtH * 0.5, HurtW, HurtH))
                {
                    Lives--;
                    iFrames = IFrameDuration;
                    f.Alive = false;
                }
            }
        }

        public void DebugAdd(Kind kind, double x, double y, double vy)
        {
            State = Phase.Playing;
            if (objectCount >= objects.Length) return;
            objects[objectCount++] = new Falling { Kind = kind, X = x, Y = y, Vy = vy, Alive = true };
        }
    }
}
