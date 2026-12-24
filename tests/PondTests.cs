using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    /// <summary>Everything at the bottom of the koi pond.</summary>
    public static class PondTests
    {
        private static ShoreTests.Sim Down(params string[] ids)
        {
            string d = AppDomain.CurrentDomain.BaseDirectory; while (d != null && !Directory.Exists(Path.Combine(d, "src/App/Art"))) d = Path.GetDirectoryName(d);
            Family.Load(File.ReadAllText(Path.Combine(d, "src/App/Art/family.json"))); Wonders.Load(File.ReadAllText(Path.Combine(d, "src/App/Art/wonders.json"))); Personality.Load(File.ReadAllText(Path.Combine(d, "src/App/Art/personality.json")));
            var s = new ShoreTests.Sim(ids); s.Shore.SetPlace(WorldPlace.Garden); s.Run(1); s.Shore.SetUnderwater(true); s.Run(14); return s;
        }
        private static void Till(ShoreTests.Sim s, Func<bool> ok, double secs, string what) { for (double end = s.T + secs; s.T < end && !ok();) s.Run(0.1); Assert.True(ok(), what); }
        private static readonly string[] Six = { "pond_feed", "pond_shrine", "pond_dragon", "pond_turtle", "pond_race", "pond_tea" };

        [Test]
        public static void EachOfThemStartsHappensAndEnds()
        {
            foreach (string[] who in new[] { new[] { "arpita" }, new[] { "arpita", "manny" }, new[] { "arpita", "manny", "diya", "tierra", "mama", "papa", "arpit", "pebble" } })
                foreach (string what in Six)
                {
                    var s = Down(who); Pond p = s.World.Wonders.Pond; string at = what + " with " + who.Length;
                    p.Click(what, s.Ctx(), s.Pets); Assert.True(p.Now == what, at + " starts"); Assert.True(p.Cast.Exists(a => a.Who.Info.Id == "arpita"), at + ": she's in it");
                    Till(s, () => p.T >= 0, 20, at + " gets going");
                    Assert.True(p.Cast.TrueForAll(a => a.There), at + ": everybody made it to their place");
                    var last = p.Cast.ToDictionary(a => a.Who, a => a.Who.Pos); bool jumped = false, off = false;
                    for (int i = 0; i < 2000 && p.Now == what; i++)
                    {
                        s.Run(1.0 / 30);
                        foreach (var a in p.Cast) { if (last.TryGetValue(a.Who, out Vec v) && Math.Abs(v.X - a.Who.Pos.X) + Math.Abs(v.Y - a.Who.Pos.Y) > 60 && v.X > -100 && v.X < 1466) jumped = true; last[a.Who] = a.Who.Pos; if (double.IsNaN(a.Who.Pos.X + a.Who.Pos.Y)) off = true; if (a.Who.Pos.Y > 700) off = true; }
                    }
                    Assert.False(jumped, at + ": nobody jumps"); Assert.False(off, at + ": nobody ends up out of the water"); Assert.True(p.Now != what, at + " ends");
                    s.Run(3); Assert.True(s.Pets.Where(q => q.Info.IsPerson).All(q => q.Pos.X > 20 && q.Pos.X < 1346), at + ": everybody is back on the screen");
                    Assert.True(s.Pets.All(q => !(q.Errand is Swim w) || w.Guide == null || p.Now != null), at + ": everybody is let go");
                }
        }

        [Test]
        public static void ComingUpOrChangingHerMindEndsItCleanly()
        {
            foreach (string what in Six)
                foreach (double after in new[] { 1.0, 12, 18 })
                {
                    var s = Down("arpita", "manny", "sprout"); Pond p = s.World.Wonders.Pond; p.Click(what, s.Ctx(), s.Pets); s.Run(after);
                    s.Shore.SetUnderwater(false); s.Run(0.3); Assert.True(p.Now == null && p.Cast.Count == 0, what + " stops on the way up"); s.Run(20);
                    Assert.True(s.Pets.All(q => !(q.Errand is Swim w) || w.Guide == null && w.Depth > -60), what + ": they come up too");
                    Assert.True(s.Pets.All(q => q.Pos.X > 0 && q.Pos.X < 1366), what + ": on the screen");
                }
            var t = Down("arpita", "manny"); Pond o = t.World.Wonders.Pond;
            o.Click("pond_tea", t.Ctx(), t.Pets); t.Run(8); o.Click("pond_race", t.Ctx(), t.Pets); Assert.Equal("pond_race", o.Now); Till(t, () => o.Winner >= 0, 60, "somebody wins");
        }

        [Test]
        public static void PearlsAndLanternsAreKept()
        {
            var s = Down("arpita"); Pond p = s.World.Wonders.Pond; int saves = 0; p.Changed = () => saves++;
            p.Click("pond_pearl1", s.Ctx(), s.Pets); Assert.Equal(0, p.Pearls); Till(s, () => p.Pearls == 1, 16, "she dives down to it"); Assert.True(s.World.Wonders.Sprites.Exists(x => x.Art == "pearl"), "it floats up");
            s.Run(8); p.Click("pond_pearl1", s.Ctx(), s.Pets); s.Run(16); Assert.Equal(1, p.Pearls);
            for (int i = 0; i < 40; i++) { p.Click("pond_pearl", s.Ctx(), s.Pets); s.Run(70); }
            Assert.True(p.Pearls > 14 && p.Pinks > 0, "a pink one turns up before long: " + p.Saved);
            for (int i = 0; i < 7; i++) p.Click("pond_lamp" + i, s.Ctx(), s.Pets); Assert.Equal(Pond.AllLamps, p.Lamps); p.Click("pond_lamp", s.Ctx(), s.Pets); Assert.Equal(Pond.AllLamps, p.Lamps); p.Click("pond_lamp3", s.Ctx(), s.Pets); Assert.Equal(119, p.Lamps);
            var again = new Pond { Saved = p.Saved }; Assert.True(again.Pearls == p.Pearls && again.Pinks == p.Pinks && again.Lamps == 119 && saves > 40, "saved"); again.Saved = "junk"; again.Saved = null; again.Saved = "-3|x|1|9999"; Assert.True(again.Pearls == 0 && again.Lamps <= 127, "whatever is in the file");
        }

        [Test]
        public static void ThePondIsOnlyInThePond()
        {
            var s = Down("arpita"); Assert.Equal(8, Wonders.HereToDo().Count); Assert.Equal("In the pond", Wonders.HereName); Assert.True(Wonders.HereToDo().All(x => Wonders.Is(x[0])), "every button does something");
            Assert.True(s.World.Wonders.Sprites.Select(x => x.Id).Distinct().Count() == s.World.Wonders.Sprites.Count, "one of each");
            s.Shore.SetUnderwater(false); s.Run(8); Assert.False(s.World.Wonders.Sprites.Exists(x => x.Id.StartsWith("p_")), "nothing left on the land"); Assert.Equal("In the garden", Wonders.HereName);
            s.World.Wonders.Click("pond_tea", s.Ctx(), s.Pets, s.Pets[0]); Assert.True(s.World.Wonders.Pond.Now == null, "not from the land");
            s = Down("sprout"); s.World.Wonders.Pond.Click("pond_feed", s.Ctx(), s.Pets); s.Run(20); s.World.Wonders.Pond.Click("pond_pearl0", s.Ctx(), s.Pets); Assert.Equal(1, s.World.Wonders.Pond.Pearls);
            s = Down("arpita", "manny", "pebble"); s.Run(400); Assert.True(s.Pets.All(q => !double.IsNaN(q.Pos.X + q.Pos.Y)), "a long swim");
        }
    }
}
