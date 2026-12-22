using System;
using ArpitaApp.Mancade;
using ArpitaCore.Mancade;

namespace ArpitaTests
{
    public static class WhackAPapaTests
    {
        private static ArcadeInput Press(ArcadeAction a) => new ArcadeInput(ArcadeAction.None, a);
        private static ArcadeInput None => new ArcadeInput(ArcadeAction.None, ArcadeAction.None);

        [Test]
        public static void StartFocusAndReset()
        {
            var sim = new WhackAPapaSim(new Random(1));
            sim.Reset();
            Assert.Equal(1, sim.FocusLane);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(WhackAPapaSim.Phase.Playing, sim.State);
            sim.Reset();
            Assert.Equal(0, sim.Score);
            Assert.Equal(WhackAPapaSim.Phase.Ready, sim.State);
        }

        [Test]
        public static void BonkPapaScores()
        {
            var sim = new WhackAPapaSim(new Random(2));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugSetLane(1, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.1, 0.9);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(2, sim.Score);
            Assert.Equal(1, sim.PapaHits);
            Assert.Equal(WhackAPapaSim.LanePhase.Bonked, sim.LaneAt(1).Phase);
        }

        [Test]
        public static void BonkMamaPenalizesFlooredAtZero()
        {
            var sim = new WhackAPapaSim(new Random(3));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugSetLane(1, WhackAPapaSim.Who.Mama, WhackAPapaSim.LanePhase.Active, 0.1, 1.0);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(0, sim.Score);
            Assert.Equal(1, sim.MamaHits);
        }

        [Test]
        public static void DoubleBonkCountsOnce()
        {
            var sim = new WhackAPapaSim(new Random(4));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugSetLane(1, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.1, 0.9);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(2, sim.Score);
            Assert.Equal(1, sim.PapaHits);
        }

        [Test]
        public static void PapaExpireAddsMissAndCanFinish()
        {
            var sim = new WhackAPapaSim(new Random(5));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            for (int m = 0; m < WhackAPapaSim.MissLimit; m++)
            {
                sim.DebugSetLane(0, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.89, 0.90);
                sim.Update(0.05, None); // expire into Falling + miss
                // finish Falling/Bonked cleanup
                for (int i = 0; i < 10; i++) sim.Update(0.05, None);
            }
            Assert.True(sim.PapaMisses >= WhackAPapaSim.MissLimit);
            Assert.True(sim.Finished);
        }

        [Test]
        public static void FocusClamps()
        {
            var sim = new WhackAPapaSim(new Random(6));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.Update(0.016, Press(ArcadeAction.Left));
            sim.Update(0.016, Press(ArcadeAction.Left));
            sim.Update(0.016, Press(ArcadeAction.Left));
            Assert.Equal(0, sim.FocusLane);
            sim.Update(0.016, Press(ArcadeAction.Right));
            sim.Update(0.016, Press(ArcadeAction.Right));
            sim.Update(0.016, Press(ArcadeAction.Right));
            sim.Update(0.016, Press(ArcadeAction.Right));
            Assert.Equal(2, sim.FocusLane);
        }

        [Test]
        public static void FirstSpawnsArePapaAndNeverTwoMamas()
        {
            var sim = new WhackAPapaSim(new Random(7));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            int papas = 0, mamas = 0, dualMamaFrames = 0;
            for (int i = 0; i < 500; i++)
            {
                sim.Update(0.05, None);
                int mamaNow = 0;
                for (int L = 0; L < WhackAPapaSim.LaneCount; L++)
                {
                    var lane = sim.LaneAt(L);
                    if (lane.Phase == WhackAPapaSim.LanePhase.Hidden) continue;
                    if (lane.Who == WhackAPapaSim.Who.Papa) papas++;
                    if (lane.Who == WhackAPapaSim.Who.Mama) { mamas++; mamaNow++; }
                }
                if (mamaNow > 1) dualMamaFrames++;
                if (sim.Finished) break;
            }
            Assert.Equal(0, dualMamaFrames);
            Assert.True(papas > 0);
        }

        [Test]
        public static void LatePapaBonus()
        {
            var sim = new WhackAPapaSim(new Random(8));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugSetLane(1, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.85, 0.90);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(3, sim.Score);
        }

        [Test]
        public static void EarlyRisingBonkMisses()
        {
            var sim = new WhackAPapaSim(new Random(9));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugSetLane(1, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Rising, 0.02, 0.9);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(0, sim.Score);
            Assert.Equal(WhackAPapaSim.LanePhase.Rising, sim.LaneAt(1).Phase);
        }

        [Test]
        public static void KeyboardPrimaryBonksFocusedLane()
        {
            var sim = new WhackAPapaSim(new Random(10));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.Update(0.016, Press(ArcadeAction.Left));
            Assert.Equal(0, sim.FocusLane);
            sim.DebugSetLane(0, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.1, 0.9);
            sim.DebugSetLane(1, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.1, 0.9);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(2, sim.Score);
            Assert.Equal(1, sim.PapaHits);
            Assert.Equal(WhackAPapaSim.LanePhase.Bonked, sim.LaneAt(0).Phase);
            Assert.Equal(WhackAPapaSim.LanePhase.Active, sim.LaneAt(1).Phase);
        }

        [Test]
        public static void PointerClickHitsOuterLaneEvenIfFocusIsCenter()
        {
            var sim = new WhackAPapaSim(new Random(11));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(1, sim.FocusLane);
            sim.DebugSetLane(0, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.1, 0.9);
            sim.DebugSetLane(1, WhackAPapaSim.Who.Papa, WhackAPapaSim.LanePhase.Active, 0.1, 0.9);
            sim.Update(0.016, new ArcadeInput(ArcadeAction.None, ArcadeAction.Primary, 0));
            Assert.Equal(0, sim.FocusLane);
            Assert.Equal(2, sim.Score);
            Assert.Equal(1, sim.PapaHits);
            Assert.Equal(WhackAPapaSim.LanePhase.Bonked, sim.LaneAt(0).Phase);
            Assert.Equal(WhackAPapaSim.LanePhase.Active, sim.LaneAt(1).Phase);

            sim.DebugSetLane(2, WhackAPapaSim.Who.Mama, WhackAPapaSim.LanePhase.Active, 0.1, 1.0);
            sim.Update(0.016, new ArcadeInput(ArcadeAction.None, ArcadeAction.Primary, 2));
            Assert.Equal(2, sim.FocusLane);
            Assert.Equal(0, sim.Score);
            Assert.Equal(1, sim.MamaHits);
            Assert.Equal(WhackAPapaSim.LanePhase.Bonked, sim.LaneAt(2).Phase);
        }
    }
}
