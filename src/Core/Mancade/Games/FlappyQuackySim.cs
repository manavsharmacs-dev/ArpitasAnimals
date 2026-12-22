using System;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>Pure Flappy Quacky simulation. Logical 640×360 playfield (host HUD below).</summary>
    internal sealed class FlappyQuackySim
    {
        public const string GameId = "flappy-quacky";
        public const double Gravity = 1200, FlapVelocity = -340, MaxFall = 520;
        public const double HitW = 36, HitH = 28;
        public const double ReedW = 60, GapFloor = 95, MaxGapDelta = 88;
        public const double SpacingDefault = 240, SpacingMin = 214;
        public const double SpawnX = 160, SpawnY = 180;

        public enum Phase { Ready, Playing, Finished }

        public struct ReedPair
        {
            public int Id;
            public double X, GapCenterY, GapHeight;
            public bool Scored;
        }

        private readonly ReedPair[] pairs = new ReedPair[12];
        private readonly Random rng;
        private int pairCount, nextId;
        private double spawnDist, tierBlend, readyT;
        private int tierFrom, tierTo;
        public Phase State { get; private set; }
        public double QuackyX { get; private set; } = SpawnX;
        public double QuackyY { get; private set; } = SpawnY;
        public double Vy { get; private set; }
        public int Score { get; private set; }
        public int PairCount => pairCount;
        public ReedPair PairAt(int i) => pairs[i];
        public bool Finished => State == Phase.Finished;

        public FlappyQuackySim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready;
            QuackyX = SpawnX; QuackyY = SpawnY; Vy = 0; Score = 0;
            pairCount = 0; nextId = 1; spawnDist = 0; readyT = 0;
            tierFrom = tierTo = 0; tierBlend = 1;
        }

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            if (State == Phase.Ready)
            {
                readyT += dt;
                QuackyY = SpawnY + Math.Sin(readyT * Math.PI * 2 * 1.2) * 8;
                if ((input.Pressed & ArcadeAction.Primary) != 0)
                {
                    State = Phase.Playing;
                    Flap();
                    SpawnPair();
                    SpawnPair();
                    spawnDist = 0;
                }
                return;
            }

            if ((input.Pressed & ArcadeAction.Primary) != 0) Flap();
            Vy = Math.Min(MaxFall, Vy + Gravity * dt);
            QuackyY += Vy * dt;

            if (tierBlend < 1) tierBlend = Math.Min(1, tierBlend + dt / 1.5);
            double speed = MancadeMath.Lerp(TierScroll(tierFrom), TierScroll(tierTo), MancadeMath.Smoothstep(tierBlend));
            double spacing = MancadeMath.Lerp(SpacingDefault, SpacingMin, DifficultyT());
            double move = speed * dt;
            spawnDist += move;
            for (int i = 0; i < pairCount; i++) pairs[i].X -= move;

            while (spawnDist >= spacing) { spawnDist -= spacing; SpawnPair(); }
            CompactPairs();
            ScorePasses();
            if (HitsAnything()) State = Phase.Finished;
        }

        private void Flap() { Vy = FlapVelocity; }

        private void SpawnPair()
        {
            if (pairCount >= pairs.Length) return;
            double spacing = MancadeMath.Lerp(SpacingDefault, SpacingMin, DifficultyT());
            double x = pairCount == 0
                ? MancadeMath.LogicW + 40
                : pairs[pairCount - 1].X + spacing;
            double gap = Math.Max(GapFloor, MancadeMath.Lerp(TierGap(tierFrom), TierGap(tierTo), MancadeMath.Smoothstep(tierBlend)));
            double center;
            if (pairCount == 0) center = MancadeMath.PlayH * 0.5;
            else if (pairCount == 1) center = pairs[0].GapCenterY + (rng.NextDouble() * 2 - 1) * 38;
            else
            {
                center = pairs[pairCount - 1].GapCenterY + (rng.NextDouble() * 2 - 1) * TierJitter(tierTo);
                center = MancadeMath.Clamp(center,
                    pairs[pairCount - 1].GapCenterY - MaxGapDelta,
                    pairs[pairCount - 1].GapCenterY + MaxGapDelta);
            }
            double half = gap * 0.5;
            center = MancadeMath.Clamp(center, half + 8, MancadeMath.PlayH - half - 8);
            pairs[pairCount++] = new ReedPair { Id = nextId++, X = x, GapCenterY = center, GapHeight = gap };
        }

        private void CompactPairs()
        {
            int w = 0;
            for (int i = 0; i < pairCount; i++)
                if (pairs[i].X + ReedW > -20) pairs[w++] = pairs[i];
            pairCount = w;
        }

        private void ScorePasses()
        {
            for (int i = 0; i < pairCount; i++)
            {
                if (pairs[i].Scored) continue;
                if (QuackyX >= pairs[i].X + ReedW * 0.5)
                {
                    pairs[i].Scored = true;
                    Score++;
                    int t = TierIndex(Score);
                    if (t != tierTo) { tierFrom = tierTo; tierTo = t; tierBlend = 0; }
                }
            }
        }

        private bool HitsAnything()
        {
            double hx = QuackyX - HitW * 0.5, hy = QuackyY - HitH * 0.5;
            if (hy < 0 || hy + HitH > MancadeMath.PlayH) return true;
            for (int i = 0; i < pairCount; i++)
            {
                double gapTop = pairs[i].GapCenterY - pairs[i].GapHeight * 0.5;
                double gapBot = pairs[i].GapCenterY + pairs[i].GapHeight * 0.5;
                double rx = pairs[i].X;
                if (MancadeMath.Overlaps(hx, hy, HitW, HitH, rx, 0, ReedW, gapTop)) return true;
                if (MancadeMath.Overlaps(hx, hy, HitW, HitH, rx, gapBot, ReedW, MancadeMath.PlayH - gapBot)) return true;
            }
            return false;
        }

        private double DifficultyT() => MancadeMath.Clamp(Score / 21.0, 0, 1);

        private static int TierIndex(int score)
        {
            if (score <= 2) return 0;
            if (score <= 6) return 1;
            if (score <= 12) return 2;
            if (score <= 20) return 3;
            return 4;
        }

        private static double TierScroll(int t)
        {
            switch (t) { case 0: return 120; case 1: return 140; case 2: return 160; case 3: return 180; default: return 200; }
        }

        private static double TierGap(int t)
        {
            switch (t) { case 0: return 138; case 1: return 125; case 2: return 112; case 3: return 102; default: return 95; }
        }

        private static double TierJitter(int t)
        {
            switch (t) { case 0: return 50; case 1: return 70; case 2: return 88; case 3: return 100; default: return 112; }
        }

        /// <summary>Test helper: force a playing state with known pair geometry.</summary>
        public void DebugSetPlaying(double y, double vy, ReedPair pair)
        {
            State = Phase.Playing; QuackyY = y; Vy = vy; Score = 0;
            pairs[0] = pair; pairCount = 1; nextId = pair.Id + 1;
        }
    }
}
