using System;
using ArpitaApp.Mancade;
using ArpitaCore.Mancade;

namespace ArpitaTests
{
    public static class FloppyCowTests
    {
        private static ArcadeInput Press(ArcadeAction a) => new ArcadeInput(ArcadeAction.None, a);
        private static ArcadeInput None => new ArcadeInput(ArcadeAction.None, ArcadeAction.None);

        [Test]
        public static void CatalogIdStaysFlappyQuackyForSavedScores()
        {
            Assert.Equal("flappy-quacky", FloppyCowSim.GameId);
        }

        [Test]
        public static void PrimaryStartsAndFlaps()
        {
            var sim = new FloppyCowSim(new Random(1));
            sim.Reset();
            Assert.Equal(FloppyCowSim.Phase.Ready, sim.State);
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(FloppyCowSim.Phase.Playing, sim.State);
            Assert.Near(FloppyCowSim.FlapVelocity, sim.Vy, 1e-9);
            Assert.True(sim.PairCount >= 2);
        }

        [Test]
        public static void NewInstanceClearsScore()
        {
            var sim = new FloppyCowSim(new Random(2));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugSetPlaying(180, 0, new FloppyCowSim.ReedPair { Id = 9, X = 100, GapCenterY = 180, GapHeight = 140, Scored = false });
            for (int i = 0; i < 5; i++) sim.Update(0.016, None);
            sim.Reset();
            Assert.Equal(0, sim.Score);
            Assert.Equal(FloppyCowSim.Phase.Ready, sim.State);
            Assert.Equal(0, sim.PairCount);
        }

        [Test]
        public static void PassingPairScoresOnce()
        {
            var sim = new FloppyCowSim(new Random(3));
            sim.Reset();
            sim.DebugSetPlaying(180, 0, new FloppyCowSim.ReedPair
            {
                Id = 1, X = FloppyCowSim.SpawnX - FloppyCowSim.ReedW, GapCenterY = 180, GapHeight = 200, Scored = false
            });
            sim.Update(0.016, None);
            Assert.Equal(1, sim.Score);
            Assert.True(sim.PairAt(0).Scored);
            sim.Update(0.016, None);
            Assert.Equal(1, sim.Score);
        }

        [Test]
        public static void ReedOverlapFinishes()
        {
            var sim = new FloppyCowSim(new Random(4));
            sim.Reset();
            sim.DebugSetPlaying(20, 0, new FloppyCowSim.ReedPair
            {
                Id = 1, X = FloppyCowSim.SpawnX - 10, GapCenterY = 300, GapHeight = 95, Scored = false
            });
            sim.Update(0.016, None);
            Assert.True(sim.Finished);
        }

        [Test]
        public static void GapClearanceDoesNotFinish()
        {
            var sim = new FloppyCowSim(new Random(5));
            sim.Reset();
            sim.DebugSetPlaying(180, 0, new FloppyCowSim.ReedPair
            {
                Id = 1, X = FloppyCowSim.SpawnX - 10, GapCenterY = 180, GapHeight = 200, Scored = false
            });
            sim.Update(0.016, None);
            Assert.False(sim.Finished);
        }

        [Test]
        public static void SeededSpawnsRespectFairnessCaps()
        {
            var sim = new FloppyCowSim(new Random(42));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            for (int i = 0; i < 400; i++)
            {
                sim.Update(0.05, (i % 18 == 0) ? Press(ArcadeAction.Primary) : None);
                if (sim.Finished) break;
            }
            for (int i = 0; i < sim.PairCount; i++)
            {
                Assert.True(sim.PairAt(i).GapHeight + 1e-6 >= FloppyCowSim.GapFloor);
                if (i > 0)
                    Assert.True(Math.Abs(sim.PairAt(i).GapCenterY - sim.PairAt(i - 1).GapCenterY) <= FloppyCowSim.MaxGapDelta + 1e-6);
            }
        }

        [Test]
        public static void DtSpikeIsClamped()
        {
            var spike = new FloppyCowSim(new Random(7));
            var step = new FloppyCowSim(new Random(7));
            spike.Reset(); step.Reset();
            spike.Update(0.016, Press(ArcadeAction.Primary));
            step.Update(0.016, Press(ArcadeAction.Primary));
            double y0 = spike.CowY;
            spike.Update(0.2, None); // must clamp to MaxDt, not integrate full 0.2s
            step.Update(MancadeMath.MaxDt, None);
            Assert.Near(step.CowY, spike.CowY, 1e-6);
            Assert.True(Math.Abs(spike.CowY - y0) < Math.Abs(FloppyCowSim.FlapVelocity) * 0.15);
        }
    }
}
