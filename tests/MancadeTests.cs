using ArpitaApp.Mancade;

namespace ArpitaTests
{
    public static class MancadeTests
    {
        [Test]
        public static void InputEdgesSurviveUntilConsumed()
        {
            var input = new ArcadeInputState();
            input.SetHeld(ArcadeAction.Primary);
            input.SetHeld(ArcadeAction.Primary);
            input.SetHeld(ArcadeAction.None);
            var first = input.Consume();
            Assert.Equal(ArcadeAction.Primary, first.Pressed);
            Assert.Equal(ArcadeAction.None, first.Held);
            Assert.Equal(ArcadeAction.None, input.Consume().Pressed);
            input.SetHeld(ArcadeAction.Left);
            input.Clear();
            Assert.Equal(ArcadeAction.None, input.Consume().Held);
        }

        [Test]
        public static void LaneClicksAreConsumedOnceAndClearedOnPause()
        {
            var input = new ArcadeInputState();
            input.PressLane(0);
            var click = input.Consume();
            Assert.Equal<int?>(0, click.PrimaryLane);
            Assert.Equal(ArcadeAction.Primary, click.Pressed);
            Assert.Equal(ArcadeAction.None, click.Held);
            Assert.Equal<int?>(null, input.Consume().PrimaryLane);
            input.PressLane(2);
            input.Clear();
            click = input.Consume();
            Assert.Equal<int?>(null, click.PrimaryLane);
            Assert.Equal(ArcadeAction.None, click.Pressed);
        }

        [Test]
        public static void ScoresRecoverAndKeepOnlyBest()
        {
            var scores = ArcadeScores.Read("{broken");
            Assert.Equal(0, scores.Best("flappy-quacky"));
            Assert.False(scores.Record("../bad", 4));
            Assert.False(scores.Record("flappy-quacky", -2));
            Assert.True(scores.Record("flappy-quacky", 12));
            Assert.False(scores.Record("flappy-quacky", 8));
            var loaded = ArcadeScores.Read(scores.Write());
            Assert.Equal(12, loaded.Best("flappy-quacky"));
            Assert.Equal(0, ArcadeScores.Read("{\"flappy-quacky\":1.5}").Best("flappy-quacky"));
        }
    }
}
