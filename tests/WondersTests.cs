using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    public static class WondersTests
    {
        private static string ArtFile(string name)
        {
            string d = AppDomain.CurrentDomain.BaseDirectory;
            while (d != null && !File.Exists(Path.Combine(d, "src/App/Art", name))) d = Path.GetDirectoryName(d);
            return Path.Combine(d ?? ".", "src/App/Art", name);
        }
        private static ShoreTests.Sim In(WorldPlace place, bool dark, params string[] ids)
        {
            Family.Load(File.ReadAllText(ArtFile("family.json"))); Wonders.Load(File.ReadAllText(ArtFile("wonders.json"))); Personality.Load(File.ReadAllText(ArtFile("personality.json")));
            var s = new ShoreTests.Sim(ids); s.World.Clock = dark ? 25 * 60 : 60; s.World.Wonders.Clock = () => new DateTime(2026, 6, 1, 12, 0, 0);
            s.Run(6);
            if (place != WorldPlace.Beach) { Assert.True(s.Shore.Go(place == WorldPlace.Arctic ? -1 : 1, s.Pets), "off we go"); s.Run(6); Assert.True(s.Shore.Place == place, "there"); }
            return s;
        }
        private static WorldPlace Where(Family.Doing d) => d.Place == "arctic" ? WorldPlace.Arctic : d.Place == "garden" ? WorldPlace.Garden : WorldPlace.Beach;
        private static IEnumerable<Family.Doing> Ours() { Family.Load(File.ReadAllText(ArtFile("family.json"))); Wonders.Load(File.ReadAllText(ArtFile("wonders.json"))); return Family.Together.Where(d => d.At != null).ToList(); }

        [Test]
        public static void EveryWonderWorksForJustTheTwoOfThem()
        {
            Assert.True(Ours().Count() == 11, "all of them are in the file");
            foreach (Family.Doing d in Ours())
                foreach (bool dive in new[] { false, true })
                {
                    var s = In(Where(d), d.Night, "arpita", "manny", "zorro", "bruno");
                    Wonders w = s.World.Wonders; GatherPlan plan = null;
                    if (d.When == "puddles") w.Now("rainbow");
                    for (int i = 0; i < 200 && plan == null; i++) { if (d.When == "music") { if (i % 40 == 0) w.Click("record", s.Ctx(), s.Pets); } else w.Click(d.Key, s.Ctx(), s.Pets); plan = s.Pets.Select(p => p.Errand).OfType<GatherPart>().FirstOrDefault(g => g.Plan.What.Key == d.Key)?.Plan; if (plan == null) s.Run(0.5); }
                    Assert.True(plan != null, d.Key + " never starts");
                    bool pulled = false; int most = 0; double high = 0;
                    Action watch = () => { if (plan.Over) return; pulled |= w.Pulling; if (plan.Together) { most = Math.Max(most, w.Sprites.Count(x => x.Id.StartsWith("set_"))); high = Math.Max(high, plan.Parts.Max(p => p.Who.Pos.Y) - s.Shore.LandY); } foreach (GatherPart p in plan.Parts) Assert.True(d.Move == "sled" || p.Who.Pos.X > 0 && p.Who.Pos.X < 1366, d.Key + ": " + p.Who.Info.Id + " left the screen"); };
                    for (int i = 0; i < 400 && !plan.Together && !plan.Over; i++) s.Run(0.1, watch);
                    Assert.True(plan.Together, d.Key + ": they never get there");
                    if (dive) { s.Run(3, watch); s.Shore.SetUnderwater(true); s.Run(5); Assert.True((plan.Over || plan.Parts.TrueForAll(p => p.Who.Errand != p)) && !w.Pulling, d.Key + " goes on under water"); s.Shore.SetUnderwater(false); s.Run(6); Assert.False(w.Sprites.Exists(x => x.Id.StartsWith("set_")), d.Key + " left its things"); continue; }
                    s.Run(d.Seconds + 1, watch); Assert.True(plan.Over && plan.Finished, d.Key + " never ends");
                    Assert.Equal(d.Dogs, pulled, d.Key); Assert.Equal(d.Set.Count, most, d.Key);
                    if (d.Move == "balloon") Assert.True(high > 150, "up they go: " + high);
                    if (d.Move == "bridge") Assert.True(Math.Abs(high - 74 - 32) < 6, "on the deck: " + high);
                    if (d.Special == "castle") Assert.True(plan.Wrecked, "nothing got the sandcastle");
                    bool left = d.Set.Exists(q => q.Left != null); Assert.Equal(left, w.Sprites.Exists(x => x.Id.StartsWith("left_")), d.Key);
                    s.Run(4); foreach (GatherPart p in plan.Parts) Assert.True(p.Who.Errand != p && Math.Abs(p.Who.Pos.Y - p.Who.RestY(s.Ctx())) < 60, d.Key + ": " + p.Who.Info.Id + " is stuck in the air");
                }
        }

        [Test]
        public static void NobodyWalksOverTheIgloo()
        {
            var s = In(WorldPlace.Arctic, false, "arpita", "manny", "zorro", "sheldon", "clover"); Wonders.Thing g = Wonders.Things.Find(t => t.Key == "igloo"); int near = 0;
            for (int round = 0; round < 12; round++)
            {
                foreach (DesktopPet p in s.Pets) if (p.HasLane) p.LaneTarget = Shore.MaxLane;
                s.Run(10, () => { foreach (DesktopPet p in s.Pets) if (!Shore.InWater(p) && p.HasLane && Math.Abs(p.Pos.X - g.At * 1366) < g.Wide) { near++; Assert.True(p.Lane < g.Lane, p.Info.Id + " is on the igloo: " + p.Lane); } });
            }
            Assert.True(near > 0, "nobody went by");
            Assert.True(s.World.Wonders.Sprites.Exists(x => x.Id == "igloo" && x.Click == null), "the igloo is there");
        }

        [Test]
        public static void EverybodyHasButtonsForThisWorld()
        {
            var s = In(WorldPlace.Arctic, false, "arpita", "manny", "papa"); s.Run(1);
            var keys = Panels.InThisWorld().Select(i => i.Key).ToList();
            Assert.True(new[] { "skating", "sledding", "snowball", "snowman", "cocoa" }.All(keys.Contains) && !keys.Contains("bonfire") && !keys.Contains("balloon"), string.Join(",", keys));
            s.World.Wonders.Click("cocoa", s.Ctx(), s.Pets, s.Pets[1]); s.Run(1);
            s.World.Wonders.Click("skating", s.Ctx(), s.Pets, s.Pets[1]);      // changes her mind
            Assert.True((s.Pets[1].Errand as GatherPart)?.Plan.What.Key == "skating", "he goes skating");
           
        }

        [Test]
        public static void PapaKnocksTheSandcastleDown()
        {
            var s = In(WorldPlace.Beach, false, "arpita", "papa"); GatherPlan plan = null;
            for (int i = 0; i < 200 && plan == null; i++) { s.World.Wonders.Click("sandcastle", s.Ctx(), s.Pets); plan = (s.Pets[0].Errand as GatherPart)?.Plan; s.Run(0.5); }
            double near = 999; bool wave = false;
            s.Run(45, () => { if (plan.Over) return; wave |= s.World.Wonders.Sprites.Exists(x => x.Id == "surf"); if (plan.Together) near = Math.Min(near, Math.Abs(s.Pets[1].Pos.X - plan.Center)); });
            Assert.True(plan.Wrecked && near < 4 && !wave, "it was Papa: " + near);
        }

        [Test]
        public static void TheBonfireWaitsForTheDarkAndTheSledForTheDogs()
        {
            var s = In(WorldPlace.Beach, false, "arpita", "manny"); s.World.Wonders.Click("bonfire", s.Ctx(), s.Pets);
            Assert.False((s.Pets[0].Errand as GatherPart)?.Plan.What.Key == "bonfire", "a bonfire at noon"); Assert.True(s.Pets[0].SpeechLine != null, "she says why");
            s = In(WorldPlace.Arctic, false, "arpita", "manny"); s.World.Wonders.Click("sledding", s.Ctx(), s.Pets);
            Assert.False((s.Pets[0].Errand as GatherPart)?.Plan.What.Key == "sledding", "a sled with no dogs"); Assert.True(s.Pets[0].SpeechLine != null, "she asks for them");
        }

        [Test]
        public static void TheGardenGrowsOnceADayAndWaits()
        {
            var s = In(WorldPlace.Beach, false, "arpita"); Wonders w = s.World.Wonders; int saves = 0; w.Changed = () => saves++;
            DateTime day = new DateTime(2026, 6, 1, 9, 0, 0); w.Clock = () => day;
            w.Click("garden", s.Ctx(), s.Pets); w.Click("garden", s.Ctx(), s.Pets); Assert.True(w.Garden == 1 && saves == 1, "once a day");
            s.Run(1); Assert.True(w.Sprites.Exists(x => x.Id == "can"), "the watering can");
            day = day.AddDays(9); s.Run(1); Assert.Equal(1, w.Garden);
            for (int i = 0; i < 9; i++) { day = day.AddDays(1); w.Click("garden", s.Ctx(), s.Pets); }
            Assert.Equal(Wonders.Bloom, w.Garden);
        }

        [Test]
        public static void WhoeverHasToGetPastAThingWalksRoundIt()
        {
            // In front of the garden and the record player, with something to do behind them: nobody may get stuck there.
            foreach (string what in new[] { "bonfire", "sandcastle" })
                foreach (double at in new[] { 0.15, 0.335, 0.5, 0.67 })
                {
                    var s = In(WorldPlace.Beach, true, "arpita", "manny");
                    foreach (DesktopPet p in s.Pets) { p.EndErrand(); p.Pos = new Vec(at * 1366 + (p.Info.Id == "manny" ? 20 : -12), p.Pos.Y); p.Lane = p.LaneTarget = 0; }
                    s.Run(0.1); s.World.Wonders.Click(what, s.Ctx(), s.Pets); GatherPlan g = s.Pets.Select(p => p.Errand).OfType<GatherPart>().FirstOrDefault()?.Plan;
                    if (g == null) continue; s.Run(20); Assert.True(g.Together, what + " from " + at + ": they get there");
                }
        }

        [Test]
        public static void TheSkyAndTheSeaHaveTheirOwn()
        {
            var s = In(WorldPlace.Beach, true, "arpita"); Wonders w = s.World.Wonders;
            w.Now("star"); s.Run(1); Assert.True(w.StarOut, "a shooting star"); w.Click("star", s.Ctx(), s.Pets); Assert.False(w.StarOut, "wished on"); s.Run(0.2); Assert.True(w.Sprites.Exists(x => x.Id.StartsWith("bit")), "sparkles");
            w.Now("bottle"); s.Run(1); Assert.False(w.BottleOut, "no notes, no bottle"); w.Notes = () => new List<string> { "a test note" }; w.Now("bottle"); s.Run(1); Assert.True(w.BottleOut, "a bottle"); w.Click("bottle", s.Ctx(), s.Pets); Assert.True(!w.BottleOut && s.Pets[0].SpeechLine == "a test note", "she reads it");
            w.Fireworks(5); s.Run(3); Assert.True(w.Sprites.Exists(x => x.Art.StartsWith("firework")), "fireworks"); s.Run(8); Assert.False(w.Sprites.Exists(x => x.Art.StartsWith("firework")), "they end");
            w.Clock = () => new DateTime(2027, 1, 1, 0, 0, 5); s.Run(8); Assert.True(w.Sprites.Exists(x => x.Art.StartsWith("firework")), "New Year's");
            s = In(WorldPlace.Beach, false, "arpita"); w = s.World.Wonders;
            s.World.Outside = new Weather { Kind = "rain" }; s.Run(1); Assert.False(w.Puddles, "not while it rains"); s.World.Outside = new Weather { Kind = "clear" }; s.Run(8); Assert.True(w.Puddles && w.Sprites.Exists(x => x.Id == "rainbow"), "a rainbow after the rain");
            s = In(WorldPlace.Garden, true, "arpita"); Assert.Equal(7, s.World.Wonders.Sprites.Count(x => x.Art == "lantern"));
            s = In(WorldPlace.Arctic, false, "arpita"); w = s.World.Wonders; Assert.False(w.Sprites.Exists(x => x.Layer == "deep"), "not from the land");
            s.Shore.SetUnderwater(true); s.Run(5); Assert.True(w.Sprites.Count(x => x.Art.StartsWith("jelly")) == 6 && w.Sprites.Exists(x => x.Id == "ship"), "jellyfish and the ship");
            w.Click("chest", s.Ctx(), s.Pets); s.Run(0.5); Assert.True(w.ChestOpen, "treasure");
        }
    }
}
