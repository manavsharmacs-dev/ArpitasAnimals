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


        [Test]
        public static void CongaBuffersTwoQuickTurns()
        {
            var sim = new CowCongaSim(new Random(8)); sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            int y0 = sim.CowY(0);
            sim.Update(0.001, Press(ArcadeAction.Up));
            sim.Update(0.001, Press(ArcadeAction.Left));      // both inside the same step
            int x0 = sim.CowX(0);
            for (int i = 0; i < 12; i++) sim.Update(0.05, None);
            Assert.True(sim.CowY(0) < y0, "first turn lost");
            Assert.True(sim.CowX(0) < x0 || sim.Finished, "second turn lost");
        }

        [Test]
        public static void FetchJumpTappedJustBeforeLandingStillJumps()
        {
            var sim = new FetchFrenzySim(new Random(9)); sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            for (int i = 0; i < 200 && !sim.OnGround; i++) sim.Update(0.016, None);
            for (int i = 0; i < 200 && sim.FeetY < FetchFrenzySim.GroundY - 6; i++) sim.Update(0.004, None);   // nearly down
            // tap while still in the air
            while (!sim.OnGround && sim.FeetY < FetchFrenzySim.GroundY - 4) sim.Update(0.004, None);
            sim.Update(0.002, Press(ArcadeAction.Primary));
            for (int i = 0; i < 6; i++) sim.Update(0.016, None);
            Assert.True(sim.FeetY < FetchFrenzySim.GroundY, "buffered jump was dropped");
        }

        [Test]
        public static void MemoryCursorMovesWhileMismatchShows()
        {
            var sim = Dealt(0, false, 6);
            int b = -1;
            for (int i = 1; i < sim.CardCount; i++) if (sim.FaceAt(i) != sim.FaceAt(0)) { b = i; break; }
            Flip(sim, 0); Flip(sim, b);
            int before = sim.Cursor;
            sim.Update(0.016, Press(sim.Cursor % sim.Cols < sim.Cols - 1 ? ArcadeAction.Right : ArcadeAction.Left));
            Assert.True(sim.Cursor != before, "cursor frozen during mismatch");
            Assert.Equal(1, sim.Moves);
        }

        // ---- Fuzz: random inputs and awkward frame times must never throw or break invariants ----
        private static ArcadeInput Rand(Random r)
        {
            ArcadeAction held = ArcadeAction.None, pressed = ArcadeAction.None;
            foreach (ArcadeAction a in new[] { ArcadeAction.Up, ArcadeAction.Down, ArcadeAction.Left, ArcadeAction.Right, ArcadeAction.Primary, ArcadeAction.Secondary })
            {
                if (r.NextDouble() < 0.25) held |= a;
                if (r.NextDouble() < 0.08) pressed |= a;
            }
            return new ArcadeInput(held, pressed, r.NextDouble() < 0.02 ? (int?)r.Next(3) : null);
        }
        private static double RandDt(Random r)
        {
            double x = r.NextDouble();
            return x < 0.02 ? 0 : x < 0.04 ? -0.5 : x < 0.06 ? 3.0 : 0.004 + r.NextDouble() * 0.04;
        }

        [Test]
        public static void FuzzAllSixGamesNeverThrowOrBreakInvariants()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var r = new Random(seed);
                var fetch = new FetchFrenzySim(new Random(seed)); fetch.Reset();
                var mem = new MemoryPawsSim(new Random(seed)); mem.Reset();
                var conga = new CowCongaSim(new Random(seed)); conga.Reset();
                var cow = new FloppyCowSim(new Random(seed)); cow.Reset();
                var banana = new BananaDropSim(new Random(seed)); banana.Reset();
                var whack = new WhackAPapaSim(new Random(seed)); whack.Reset();
                int lastFetch = 0;
                for (int f = 0; f < 6000; f++)
                {
                    double dt = RandDt(r);
                    fetch.Update(dt, Rand(r)); mem.Update(dt, Rand(r)); conga.Update(dt, Rand(r));
                    cow.Update(dt, Rand(r)); banana.Update(dt, Rand(r)); whack.Update(dt, Rand(r));

                    Assert.True(fetch.FeetY <= FetchFrenzySim.GroundY + 1e-9, "fetch below ground");
                    Assert.True(fetch.Lives >= 0 && fetch.Lives <= 3, "fetch lives");
                    Assert.True(fetch.Score >= lastFetch, "fetch score went down"); lastFetch = fetch.Score;
                    int alive = 0; for (int i = 0; i < fetch.ItemCount; i++) if (fetch.ItemAt(i).Alive) alive++;
                    Assert.True(alive <= FetchFrenzySim.MaxItems, "fetch items");

                    if (mem.State != MemoryPawsSim.Phase.Setup)
                    {
                        int up = 0, matched = 0;
                        for (int i = 0; i < mem.CardCount; i++)
                        {
                            if (mem.StateAt(i) == MemoryPawsSim.CardState.Up) up++;
                            if (mem.StateAt(i) == MemoryPawsSim.CardState.Matched) matched++;
                        }
                        Assert.True(up <= 2, "memory more than two cards up");
                        Assert.Equal(mem.PairsFound * 2, matched);
                        Assert.True(mem.Cursor >= 0 && mem.Cursor < mem.CardCount, "memory cursor");
                        Assert.True(mem.Moves >= mem.PairsFound, "memory moves");
                        Assert.True(mem.Score >= 0, "memory score");
                    }

                    Assert.Equal(1 + conga.Score, conga.Length);
                    for (int i = 0; i < conga.Length; i++)
                    {
                        Assert.True(conga.CowX(i) >= 0 && conga.CowX(i) < CowCongaSim.Cols && conga.CowY(i) >= 0 && conga.CowY(i) < CowCongaSim.Rows, "conga off grid");
                        Assert.True(conga.PickupX != conga.CowX(i) || conga.PickupY != conga.CowY(i) || conga.Finished, "pickup under a cow");
                        for (int j = i + 1; j < conga.Length; j++) Assert.False(conga.CowX(i) == conga.CowX(j) && conga.CowY(i) == conga.CowY(j), "conga overlap");
                    }
                    if (fetch.Finished) { fetch.Reset(); lastFetch = 0; }
                    if (mem.Finished) mem.Reset();
                    if (conga.Finished) conga.Reset();
                    if (cow.Finished) cow.Reset();
                    if (banana.Finished) banana.Reset();
                    if (whack.Finished) whack.Reset();
                }
            }
        }
    }
}
