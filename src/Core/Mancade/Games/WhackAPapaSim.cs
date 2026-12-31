using System;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>Pure Whack-a-Papa simulation. Three lanes; bonk Papa, avoid Mama.</summary>
    internal sealed class WhackAPapaSim
    {
        public const string GameId = "whack-a-papa";
        public const int LaneCount = 3;
        public const double RoundDuration = 60;
        public const int MissLimit = 8;
        public const double RisingDuration = 0.12, FallingDuration = 0.12, BonkedDuration = 0.25;
        public const double RiseBonkThreshold = 0.5;
        public const double MamaActiveMul = 1.15;
        public const int ForcedPapa = 3;

        public enum Phase { Ready, Playing, Finished }
        public enum LanePhase { Hidden, Rising, Active, Falling, Bonked }
        public enum Who { None, Papa, Mama }

        public struct Lane
        {
            public Who Who;
            public LanePhase Phase;
            public double PhaseT, ActiveDuration;
            public bool Scored;
        }

        private readonly Lane[] lanes = new Lane[LaneCount];
        private readonly Random rng;
        private double elapsed, spawnCooldown;
        private int spawnTotal, lastMamaLane = -1;
        private double lastMamaTime = -999;

        public Phase State { get; private set; }
        public int FocusLane { get; private set; } = 1;
        public int Score { get; private set; }
        public int PapaHits { get; private set; }
        public int MamaHits { get; private set; }
        public int PapaMisses { get; private set; }
        public double Elapsed => elapsed;
        public Lane LaneAt(int i) => lanes[i];
        public bool Finished => State == Phase.Finished;

        public WhackAPapaSim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready;
            FocusLane = 1; Score = 0; PapaHits = MamaHits = PapaMisses = 0;
            elapsed = 0; spawnCooldown = 0; spawnTotal = 0;
            lastMamaLane = -1; lastMamaTime = -999;
            for (int i = 0; i < LaneCount; i++) lanes[i] = default;
        }

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));

            if (State == Phase.Ready)
            {
                if ((input.Pressed & ArcadeAction.Primary) != 0) State = Phase.Playing;
                else return;
            }

            if ((input.Pressed & ArcadeAction.Left) != 0) FocusLane = Math.Max(0, FocusLane - 1);
            if ((input.Pressed & ArcadeAction.Right) != 0) FocusLane = Math.Min(LaneCount - 1, FocusLane + 1);
            if ((input.Pressed & ArcadeAction.Up) != 0) FocusLane = Math.Max(0, FocusLane - 1);
            if ((input.Pressed & ArcadeAction.Down) != 0) FocusLane = Math.Min(LaneCount - 1, FocusLane + 1);
            if ((input.Pressed & ArcadeAction.Primary) != 0)
            {
                if (input.PrimaryLane is int lane && lane >= 0 && lane < LaneCount) FocusLane = lane;
                BonkLane(FocusLane);
            }

            elapsed += dt;
            double t = DifficultyT();
            AdvanceLanes(dt);
            spawnCooldown -= dt;
            int maxSim = t < 0.55 ? 1 : 2;
            if (spawnCooldown <= 0 && FreeLaneCount() > 0 && ActiveCount() < maxSim)
            {
                TrySpawn(t);
                spawnCooldown = MancadeMath.Lerp(0.85, 0.35, MancadeMath.Smoothstep(t));
            }

            if (elapsed >= RoundDuration || PapaMisses >= MissLimit)
                State = Phase.Finished;
        }

        public void BonkLane(int lane)
        {
            if (lane < 0 || lane >= LaneCount) return;
            if (State != Phase.Playing) return;
            ref Lane L = ref lanes[lane];
            if (L.Scored) return;
            bool hittable = L.Phase == LanePhase.Active
                || (L.Phase == LanePhase.Rising && L.PhaseT / RisingDuration >= RiseBonkThreshold);
            if (!hittable || L.Who == Who.None) return;

            L.Scored = true;
            if (L.Who == Who.Papa)
            {
                double left = L.Phase == LanePhase.Active ? (L.ActiveDuration - L.PhaseT) / L.ActiveDuration : 1;
                Score += left < 0.30 ? 3 : 2;
                PapaHits++;
            }
            else
            {
                Score = Math.Max(0, Score - 3);
                MamaHits++;
            }
            L.Phase = LanePhase.Bonked;
            L.PhaseT = 0;
        }

        private double DifficultyT()
        {
            double a = MancadeMath.Clamp(elapsed / RoundDuration, 0, 1);
            double b = MancadeMath.Clamp(PapaHits / 30.0, 0, 1) * 0.5;
            return Math.Max(a, b);
        }

        private void AdvanceLanes(double dt)
        {
            for (int i = 0; i < LaneCount; i++)
            {
                ref Lane L = ref lanes[i];
                if (L.Phase == LanePhase.Hidden) continue;
                L.PhaseT += dt;
                switch (L.Phase)
                {
                    case LanePhase.Rising:
                        if (L.PhaseT >= RisingDuration) { L.Phase = LanePhase.Active; L.PhaseT = 0; }
                        break;
                    case LanePhase.Active:
                        if (L.PhaseT >= L.ActiveDuration)
                        {
                            if (L.Who == Who.Papa && !L.Scored) PapaMisses++;
                            L.Phase = LanePhase.Falling; L.PhaseT = 0;
                        }
                        break;
                    case LanePhase.Falling:
                        if (L.PhaseT >= FallingDuration) L = default;
                        break;
                    case LanePhase.Bonked:
                        if (L.PhaseT >= BonkedDuration) L = default;
                        break;
                }
            }
        }

        private int FreeLaneCount()
        {
            int n = 0;
            for (int i = 0; i < LaneCount; i++) if (lanes[i].Phase == LanePhase.Hidden) n++;
            return n;
        }

        private int ActiveCount()
        {
            int n = 0;
            for (int i = 0; i < LaneCount; i++)
                if (lanes[i].Phase != LanePhase.Hidden) n++;
            return n;
        }

        private int MamaCount()
        {
            int n = 0;
            for (int i = 0; i < LaneCount; i++)
                if (lanes[i].Phase != LanePhase.Hidden && lanes[i].Who == Who.Mama) n++;
            return n;
        }

        private void TrySpawn(double t)
        {
            Who who;
            if (spawnTotal < ForcedPapa) who = Who.Papa;
            else if (MamaCount() > 0) who = Who.Papa;
            else if (ActiveCount() >= 2) who = Who.Papa;
            else
            {
                double pMama = MancadeMath.Lerp(0.18, 0.30, MancadeMath.Smoothstep(t));
                who = rng.NextDouble() < pMama ? Who.Mama : Who.Papa;
                if (who == Who.Mama && lastMamaLane >= 0 && elapsed - lastMamaTime < 1.0)
                    who = Who.Papa;
            }

            int lane = PickFreeLane(who);
            if (lane < 0) return;

            double active = MancadeMath.Lerp(0.90, 0.45, MancadeMath.Smoothstep(t));
            if (who == Who.Mama) active *= MamaActiveMul;

            lanes[lane] = new Lane
            {
                Who = who,
                Phase = LanePhase.Rising,
                PhaseT = 0,
                ActiveDuration = active,
                Scored = false
            };
            spawnTotal++;
            if (who == Who.Mama) { lastMamaLane = lane; lastMamaTime = elapsed; }
        }

        private int PickFreeLane(Who who)
        {
            int[] free = new int[LaneCount];
            int n = 0;
            for (int i = 0; i < LaneCount; i++)
                if (lanes[i].Phase == LanePhase.Hidden) free[n++] = i;
            if (n == 0) return -1;
            if (who == Who.Mama && lastMamaLane >= 0 && elapsed - lastMamaTime < 1.0)
            {
                // Prefer a different lane if available.
                for (int i = 0; i < n; i++) if (free[i] != lastMamaLane) return free[i];
            }
            return free[rng.Next(n)];
        }

        public void DebugSetLane(int i, Who who, LanePhase phase, double phaseT, double active, bool scored = false)
        {
            State = Phase.Playing;
            lanes[i] = new Lane { Who = who, Phase = phase, PhaseT = phaseT, ActiveDuration = active, Scored = scored };
        }
    }
}
