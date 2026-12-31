using System;
using ArpitaApp.Mancade;
using ArpitaCore.Mancade;

namespace ArpitaTests
{
    public static class BananaDropTests
    {
        private static ArcadeInput Press(ArcadeAction a) => new ArcadeInput(ArcadeAction.None, a);
        private static ArcadeInput Hold(ArcadeAction a) => new ArcadeInput(a, ArcadeAction.None);
        private static ArcadeInput None => new ArcadeInput(ArcadeAction.None, ArcadeAction.None);

        [Test]
        public static void StartAndReset()
        {
            var sim = new BananaDropSim(new Random(1));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            Assert.Equal(BananaDropSim.Phase.Playing, sim.State);
            Assert.Equal(3, sim.Lives);
            sim.Reset();
            Assert.Equal(0, sim.Score);
            Assert.Equal(BananaDropSim.Phase.Ready, sim.State);
            Assert.Equal(0, sim.ObjectCount);
        }

        [Test]
        public static void HoldLeftMovesAndClamps()
        {
            var sim = new BananaDropSim(new Random(2));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            double x0 = sim.OllyX;
            sim.Update(0.05, Hold(ArcadeAction.Left));
            Assert.True(sim.OllyX < x0);
            for (int i = 0; i < 80; i++) sim.Update(0.05, Hold(ArcadeAction.Left));
            Assert.Near(36, sim.OllyX, 1e-6);
        }

        [Test]
        public static void OppositeHoldsCancel()
        {
            var sim = new BananaDropSim(new Random(3));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            double x0 = sim.OllyX;
            sim.Update(0.05, new ArcadeInput(ArcadeAction.Left | ArcadeAction.Right, ArcadeAction.None));
            Assert.Near(x0, sim.OllyX, 1e-9);
        }

        [Test]
        public static void BananaCatchScores()
        {
            var sim = new BananaDropSim(new Random(4));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            // Freeze spawns by catching immediately on a zero-speed banana overlapping the catch box.
            sim.DebugAdd(BananaDropSim.Kind.Banana, sim.OllyX, sim.OllyY - 40, 0);
            int before = sim.Score;
            sim.Update(0.016, None);
            Assert.Equal(before + 1, sim.Score);
        }

        [Test]
        public static void CoconutDamagesWithIFrames()
        {
            var sim = new BananaDropSim(new Random(5));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugAdd(BananaDropSim.Kind.Coconut, sim.OllyX, sim.OllyY - 30, 0);
            sim.Update(0.016, None);
            Assert.Equal(2, sim.Lives);
            Assert.True(sim.IFrames > 0);
            sim.DebugAdd(BananaDropSim.Kind.Coconut, sim.OllyX, sim.OllyY - 30, 0);
            sim.Update(0.016, None);
            Assert.Equal(2, sim.Lives);
        }

        [Test]
        public static void OpeningSpawnsAreBananas()
        {
            var sim = new BananaDropSim(new Random(6));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            for (int i = 0; i < 20; i++) sim.Update(0.2, None);
            int seen = 0;
            for (int i = 0; i < sim.ObjectCount; i++)
            {
                var o = sim.ObjectAt(i);
                if (!o.Alive) continue;
                if (seen < BananaDropSim.ForcedBananas)
                    Assert.Equal(BananaDropSim.Kind.Banana, o.Kind);
                seen++;
            }
        }

        [Test]
        public static void LivesZeroFinishes()
        {
            var sim = new BananaDropSim(new Random(7));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            for (int hit = 0; hit < 3; hit++)
            {
                // Wait out i-frames between hits.
                for (int i = 0; i < 40; i++) sim.Update(0.05, None);
                sim.DebugAdd(BananaDropSim.Kind.Coconut, sim.OllyX, sim.OllyY - 30, 0);
                sim.Update(0.016, None);
            }
            Assert.True(sim.Finished);
            Assert.True(sim.Lives <= 0);
        }

        [Test]
        public static void BananaGroundMissDoesNotCostLife()
        {
            var sim = new BananaDropSim(new Random(8));
            sim.Reset();
            sim.Update(0.016, Press(ArcadeAction.Primary));
            sim.DebugAdd(BananaDropSim.Kind.Banana, 80, MancadeMath.PlayH + 10, 50);
            sim.Update(0.05, None);
            Assert.Equal(3, sim.Lives);
            Assert.Equal(0, sim.Score);
        }
    }
}
