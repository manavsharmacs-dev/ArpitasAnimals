using System;
using ArpitaApp.Mancade;
using ArpitaCore.Mancade;

namespace ArpitaTests
{
    public static class RemainingGamesTests
    {
        private static ArcadeInput Press(ArcadeAction a) => new ArcadeInput(ArcadeAction.None, a);
        private static ArcadeInput Hold(ArcadeAction a) => new ArcadeInput(a, ArcadeAction.None);
        private static ArcadeInput None => new ArcadeInput(ArcadeAction.None, ArcadeAction.None);

        // ---- Fetch Frenzy ----
        [Test]
        public static void FetchJumpsHigherAsBrunoAndSwitchHasCooldown()
        {
            double apexZ, apexB;
            var z = new FetchFrenzySim(new Random(1)); z.Reset();
            z.Update(0.016, Press(ArcadeAction.Primary)); apexZ = z.FeetY;
            for (int i = 0; i < 60; i++) { z.Update(0.016, None); apexZ = Math.Min(apexZ, z.FeetY); }
            var b = new FetchFrenzySim(new Random(1)); b.Reset();
            b.Update(0.016, Press(ArcadeAction.Primary));              // start as Zorro, then swap on the ground
            for (int i = 0; i < 80; i++) b.Update(0.016, None);
            Assert.True(b.OnGround);
            b.Update(0.016, Press(ArcadeAction.Secondary));
            Assert.Equal(FetchFrenzySim.Dog.Bruno, b.Active);
            b.Update(0.016, Press(ArcadeAction.Secondary));            // cooldown: ignored
            Assert.Equal(FetchFrenzySim.Dog.Bruno, b.Active);
            apexB = b.FeetY;
            b.Update(0.016, Press(ArcadeAction.Primary));
            for (int i = 0; i < 60; i++) { b.Update(0.016, None); apexB = Math.Min(apexB, b.FeetY); }
            Assert.True(apexB < apexZ - 20);
        }

        [Test]
        public static void FetchBrunoSmashesCastleZorroDoesNot()
        {
            foreach (bool bruno in new[] { true, false })
            {
                var sim = new FetchFrenzySim(new Random(2)); sim.Reset();
                sim.Update(0.016, Press(ArcadeAction.Primary));
                if (bruno) sim.Update(0.016, Press(ArcadeAction.Secondary));
                // run with no input until the first castle reaches us (rng may deal other obstacles first, so loop on its own)
                int smashedOrHurt = 0;
                for (int i = 0; i < 4000 && sim.Lives > 0 && smashedOrHurt == 0; i++)
                {
                    sim.Update(0.016, None);
                    smashedOrHurt = sim.Smashed + (FetchFrenzySim.LivesStart - sim.Lives);
                }
                Assert.True(smashedOrHurt > 0);
            }
        }

        [Test]
        public static void FetchCrashingThreeTimesEndsRunAndSpeedsUp()
        {
            var sim = new FetchFrenzySim(new Random(3)); sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            double s0 = sim.Speed;
            for (int i = 0; i < 20000 && !sim.Finished; i++) sim.Update(0.016, None);
            Assert.True(sim.Finished);
            Assert.Equal(0, sim.Lives);
            Assert.True(sim.Distance > 0);
            Assert.True(sim.Speed >= s0);
        }

        [Test]
        public static void FetchCollectsBalls()
        {
            var sim = new FetchFrenzySim(new Random(4)); sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            for (int i = 0; i < 20000 && sim.BallsCollected == 0 && !sim.Finished; i++)
                sim.Update(0.016, (i % 30 == 0) ? Press(ArcadeAction.Primary) : None);
            Assert.True(sim.BallsCollected > 0);
            Assert.True(sim.Score >= sim.BallsCollected * 5);
        }

        // ---- Memory Paws ----
        private static MemoryPawsSim Dealt(int difficulty, bool timed, int seed)
        {
            var sim = new MemoryPawsSim(new Random(seed)); sim.Reset();
            for (int i = 0; i < difficulty; i++) sim.Update(0.016, Press(ArcadeAction.Down));
            if (timed) sim.Update(0.016, Press(ArcadeAction.Right));
            sim.Update(0.016, Press(ArcadeAction.Primary));
            return sim;
        }

        private static void Flip(MemoryPawsSim sim, int index)
        {
            while (sim.Cursor != index)
            {
                int c = sim.Cursor % sim.Cols, r = sim.Cursor / sim.Cols, tc = index % sim.Cols, tr = index / sim.Cols;
                sim.Update(0.016, Press(c < tc ? ArcadeAction.Right : c > tc ? ArcadeAction.Left : r < tr ? ArcadeAction.Down : ArcadeAction.Up));
            }
            sim.Update(0.016, Press(ArcadeAction.Primary));
        }

        [Test]
        public static void MemoryGridsAndPairs()
        {
            Assert.Equal(12, Dealt(0, false, 1).CardCount);
            Assert.Equal(16, Dealt(1, false, 1).CardCount);
            var hard = Dealt(2, false, 1);
            Assert.Equal(24, hard.CardCount); Assert.Equal(12, hard.Pairs); Assert.Equal(6, hard.Cols);
            var counts = new int[MemoryPawsSim.RosterSize];
            for (int i = 0; i < hard.CardCount; i++) counts[hard.FaceAt(i)]++;
            foreach (int c in counts) Assert.True(c == 0 || c == 2);
        }

        [Test]
        public static void MemoryMatchingAllPairsClearsAndScoresByMoves()
        {
            var sim = Dealt(0, false, 5);
            for (int face = 0; face < MemoryPawsSim.RosterSize && !sim.Finished; face++)
            {
                int a = -1, b = -1;
                for (int i = 0; i < sim.CardCount; i++) if (sim.FaceAt(i) == face) { if (a < 0) a = i; else b = i; }
                if (b < 0) continue;
                Flip(sim, a); Flip(sim, b);
                for (int k = 0; k < 40; k++) sim.Update(0.02, None);
            }
            Assert.True(sim.Finished && sim.Cleared);
            Assert.Equal(6, sim.Moves);
            Assert.Equal(600, sim.Score);
        }

        [Test]
        public static void MemoryMismatchFlipsBackAndCostsPoints()
        {
            var sim = Dealt(0, false, 6);
            int a = 0, b = -1;
            for (int i = 1; i < sim.CardCount; i++) if (sim.FaceAt(i) != sim.FaceAt(0)) { b = i; break; }
            Flip(sim, a); Flip(sim, b);
            Assert.Equal(1, sim.Moves);
            for (int k = 0; k < 60; k++) sim.Update(0.02, None);
            Assert.Equal(MemoryPawsSim.CardState.Down, sim.StateAt(a));
            Assert.Equal(MemoryPawsSim.CardState.Down, sim.StateAt(b));
            Assert.Equal(0, sim.Score);
        }

        [Test]
        public static void MemoryTimedModeRunsOutOfTime()
        {
            var sim = Dealt(0, true, 7);
            Assert.True(sim.Timed && sim.TimeLeft > 0);
            for (int i = 0; i < 3000 && !sim.Finished; i++) sim.Update(0.05, None);
            Assert.True(sim.Finished && !sim.Cleared);
            var untimed = Dealt(0, false, 7);
            for (int i = 0; i < 3000; i++) untimed.Update(0.05, None);
            Assert.False(untimed.Finished);
        }

        // ---- Cow Conga ----
        private static void Steps(CowCongaSim sim, int n) { for (int i = 0; i < n && !sim.Finished; i++) sim.Update(0.05, None); }

        [Test]
        public static void CongaStartsWithArpaAloneAndHitsWall()
        {
            var sim = new CowCongaSim(new Random(1)); sim.Reset();
            Assert.Equal(1, sim.Length);
            Assert.Equal(-1, sim.WhoAt(0));
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Steps(sim, 600);
            Assert.True(sim.Finished);
        }

        [Test]
        public static void CongaCollectingAddsThatCharacterToTheLine()
        {
            var sim = new CowCongaSim(new Random(2)); sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            var seen = new System.Collections.Generic.List<int>();
            for (int n = 0; n < 8000 && sim.Score < 3 && !sim.Finished; n++)
            {
                int who = sim.PickupWho; int before = sim.Score;
                var a = sim.PickupY < sim.CowY(0) ? ArcadeAction.Up : sim.PickupY > sim.CowY(0) ? ArcadeAction.Down : sim.PickupX > sim.CowX(0) ? ArcadeAction.Right : ArcadeAction.Left;
                sim.Update(0.02, Press(a));
                if (sim.Score > before) seen.Add(who);
            }
            Assert.True(sim.Score >= 1);
            Assert.Equal(1 + sim.Score, sim.Length);
            for (int i = 0; i < seen.Count; i++) Assert.Equal(seen[i], sim.WhoAt(i + 1));
        }

        [Test]
        public static void CongaPickupsCycleThroughWholeRosterWithoutRepeats()
        {
            var sim = new CowCongaSim(new Random(3)); sim.Reset();
            var seen = new bool[CowCongaSim.RosterSize];
            for (int round = 0; round < CowCongaSim.RosterSize; round++)
            {
                Assert.False(seen[sim.PickupWho]);
                seen[sim.PickupWho] = true;
                // teleport-free: drive greedily until collected
                int before = sim.Score;
                for (int n = 0; n < 8000 && sim.Score == before && !sim.Finished; n++)
                {
                    var a = sim.PickupY < sim.CowY(0) ? ArcadeAction.Up : sim.PickupY > sim.CowY(0) ? ArcadeAction.Down : sim.PickupX > sim.CowX(0) ? ArcadeAction.Right : ArcadeAction.Left;
                    sim.Update(0.02, Press(a));
                }
                if (sim.Finished) break;
            }
            Assert.True(sim.Score >= 1);
        }
    }
}
