using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaTests
{
    /// <summary>The shared world: day and night, snow and shelter, homes, treats, parties, best
    /// friends and the mischief between the animals.</summary>
    public static class WorldTests
    {
        // ---------- helpers ----------

        private static SpriteSet Fake(IEnumerable<string> clips, int top = 24)
        {
            var set = new SpriteSet { GroundRow = 48, AnchorX = 29.5 };
            foreach (string c in clips.Distinct())
            {
                var px = new uint[60 * 50];
                for (int y = top; y < 49; y++) for (int x = 12; x < 48; x++) px[y * 60 + x] = 0xFFF4F1EA;
                set.Add(c, new Clip(new[] { new Frame(60, 50, px) }, 0.15));
            }
            return set;
        }

        private static readonly string[] DogClips = { "idle", "walk", "run", "sit", "lie", "sleep", "bark", "wag" };

        private static DesktopPet Make(string id, double x)
        {
            PetInfo info = Roster.Find(id);
            CompanionSpec spec = Registry.Find(id);
            if (spec?.Graph != null)
                return new GraphPet(info, Fake(spec.Animations.Keys.Concat(new[] { "idle" })), () => 1.0, x, spec);
            if (id == "olly") return new StandInPet(info, Art.Olly(), () => 1.0, x);
            if (id == "quacky") return new StandInPet(info, Art.Quacky(), () => 1.0, x);
            return new StandInPet(info, Fake(DogClips), () => 1.0, x);
        }

        private sealed class Sim
        {
            public readonly World World = new World { DayNightOn = true, HomesOn = true };
            public readonly Director Director = new Director();
            public readonly List<DesktopPet> Pets = new List<DesktopPet>();
            public double T;

            public Sim(params string[] ids)
            {
                double x = 150;
                foreach (string id in ids) { Pets.Add(Make(id, x)); x += 160; }
                // Nothing random unless a test turns it on.
                Director.NightBedtimeRate = Director.DayVisitRate = Director.DogNapRate = Director.GillyRideRate = 0;
                Director.QuackyRideRate = Director.SprayRate = Director.TwixScareRate = Director.TaterSoakRate = 0;
                Run(1);   // land
            }

            public PetContext Ctx() => new PetContext { Screen = new RectD(0, 0, 1366, 768), FloorY = 40, Cursor = new Vec(683, 400), Now = T, Pets = Pets, World = World };

            public DesktopPet this[string id] => Pets.First(p => p.Info.Id == id);

            public void Run(double seconds, Action each = null)
            {
                double end = T + seconds;
                while (T < end)
                {
                    const double dt = 1.0 / 30;
                    PetContext ctx = Ctx();
                    Director.Update(dt, ctx, Pets);
                    foreach (DesktopPet p in Pets.ToArray()) p.Tick(dt, ctx);
                    T += dt;
                    each?.Invoke();
                }
            }
        }

        private static string ArtDir()
        {
            string d = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && d != null; i++, d = Path.GetDirectoryName(d))
            {
                string p = Path.Combine(d, "src", "App", "Art");
                if (Directory.Exists(p)) return p;
            }
            throw new DirectoryNotFoundException("src/App/Art");
        }

        // ---------- day and night ----------

        [Test]
        public static void DayAndNightTakeTurnsEveryTwentyMinutes()
        {
            var w = new World();
            w.Clock = 0; Assert.True(!w.IsNight, "sunrise");
            w.Clock = 19 * 60; Assert.True(!w.IsNight, "late afternoon");
            w.Clock = 20 * 60 + 1; Assert.True(w.IsNight, "after 20 minutes it's night");
            w.Clock = 39 * 60; Assert.True(w.IsNight);
            Assert.Near(0, World.ClockAt(new DateTime(2026, 1, 1)), 0.001);
            Assert.Near(25 * 60, World.ClockAt(new DateTime(2026, 1, 1, 1, 5, 0)), 0.5, "carries on from the real clock");
            w.Clock = 10 * 60; w.SkyPosition(out double across, out double up);
            Assert.Near(0.5, across, 0.001); Assert.Near(1, up, 0.001, "noon: the sun is at the top of its arc");
            w.DayNightOn = false; w.Clock = 30 * 60;
            Assert.True(!w.IsNight, "switched off: always day");
        }

        [Test]
        public static void AtNightTheyGoHomeToSleepAndAtlasWakesUp()
        {
            var sim = new Sim("zorro", "mochi", "sheldon");
            sim.World.Clock = World.HalfCycle + 60;
            sim.Director.NightBedtimeRate = 1.0;
            sim.Run(20);
            foreach (string id in new[] { "zorro", "mochi", "sheldon" })
            {
                DesktopPet p = sim[id];
                Assert.True(p.Errand is Visit v && v.Kind == "home", id + " went home");
                Home h = sim.World.HomeOf(id);
                Assert.Near(h.SlotX(HomeKinds.SlotFor(id)), p.Pos.X, 4, id + " is at its home");
                Assert.Equal(PetActivity.Sleeping, p.Activity, id + " is asleep");
            }
            Assert.Equal("sleep", sim["zorro"].CurrentClip);
            // Twix sleeps on top of her cat tree
            Assert.Near(40 + HomeKinds.Find("cat_tree").PerchY * HomeKinds.Find("cat_tree").Scale, sim["mochi"].Pos.Y, 1, "on the top platform");
        }

        [Test]
        public static void ClickingAnAnimalWakesItAndItCarriesOn()
        {
            var sim = new Sim("bruno");
            sim["bruno"].Give(Director.HomeVisit(sim["bruno"], sim.Ctx(), night: true));
            sim.Run(10);
            Assert.True(sim["bruno"].Errand != null);
            Assert.True(sim["bruno"].Errand.EndsOnClick);
            sim["bruno"].EndErrand();
            sim.Run(2);
            Assert.True(sim["bruno"].Errand == null, "back to his own business");
        }

        // ---------- homes ----------

        [Test]
        public static void EachAnimalHasAHomeAndSharedHomesAreShared()
        {
            var sim = new Sim("zorro", "bruno", "mochi", "bubbles", "clover");
            var kinds = sim.World.Homes.Select(h => h.Kind.Kind).OrderBy(k => k).ToList();
            Assert.Equal("cat_tree,club,dog_bed", string.Join(",", kinds), "one doggie bed for both dogs, one club for the swimmers");
            Assert.Equal("Club Arpita", HomeKinds.Find("club").Name);
            foreach (Home a in sim.World.Homes)
                foreach (Home b in sim.World.Homes)
                    if (a != b) Assert.True(Math.Abs(a.X - b.X) >= (a.WidthPt + b.WidthPt) / 2, a.Kind.Kind + " and " + b.Kind.Kind + " don't overlap");
            foreach (Home h in sim.World.Homes) Assert.True(h.X - h.WidthPt / 2 >= 0 && h.X + h.WidthPt / 2 <= 1366, "on screen");
            Assert.True(HomeKinds.KindFor("atlas") == null, "Atlas perches on windows instead");
            foreach (PetInfo p in Roster.All) if (p.Id != "atlas" && p.Id != Arpita.Id) Assert.True(HomeKinds.KindFor(p.Id) != null, p.Id + " has a home");

            sim.World.HomesOn = false;
            sim.Run(0.1);
            Assert.Equal(0, sim.World.Homes.Count, "switched off");
        }

        [Test]
        public static void HomeArtMatchesTheHomeSizes()
        {
            foreach (HomeKind k in HomeKinds.All)
            {
                string path = Path.Combine(ArtDir(), "homes", k.Kind + ".png");
                Assert.True(File.Exists(path), "art for " + k.Kind);
                byte[] b = File.ReadAllBytes(path);
                int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19], h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                Assert.Equal(k.W, w, k.Kind + " width");
                Assert.Equal(k.H, h, k.Kind + " height");
            }
        }

        // ---------- snow ----------

        [Test]
        public static void ChristmasIsDecemberAndItSnowsInShowers()
        {
            Assert.True(World.IsChristmas("auto", new DateTime(2026, 12, 14)));
            Assert.True(!World.IsChristmas("auto", new DateTime(2026, 7, 4)));
            Assert.True(!World.IsChristmas("off", new DateTime(2026, 12, 25)));
            Assert.True(World.IsChristmas("on", new DateTime(2026, 7, 4)));
            int snowy = 0;
            for (int m = 0; m < 90; m++) if (World.SnowingAt(new DateTime(2026, 12, 14, 18, 0, 0).AddMinutes(m), true)) snowy++;
            Assert.True(snowy > 30 && snowy < 70, "showers on and off: " + snowy);
            Assert.True(!World.SnowingAt(new DateTime(2026, 12, 14), false), "never outside Christmas");
        }

        [Test]
        public static void WhenItSnowsTheyShelterPebblePlaysAndTwixHatesIt()
        {
            var sim = new Sim("bruno", "mochi", "pebble", "tater", "sprout");
            sim.World.HomesOn = false;
            sim.Run(0.1);
            // a window over the middle of the screen, and a taskbar icon at the left
            sim.World.Shelters.Add(new Span { Kind = "window", X1 = 500, X2 = 900 });
            sim.World.Shelters.Add(new Span { Kind = "icon", X1 = 20, X2 = 60 });
            sim.World.Snowing = true;
            bool twixHissed = false;
            sim.Run(14, () => { if (sim["mochi"].CurrentClip == "startled") twixHissed = true; });
            Assert.True(twixHissed, "Twix puffs up at the snow");
            foreach (string id in new[] { "bruno", "mochi", "sprout" })
            {
                DesktopPet p = sim[id];
                Assert.True(p.Errand?.Kind == "shelter", id + " is sheltering");
                Assert.True(sim.World.Sheltered(p.Pos.X) || Math.Abs(p.Pos.X - 40) < 120, id + " is under a roof (" + p.Pos.X + ")");
            }
            Assert.True(sim["pebble"].Errand is SnowPlay, "Pebble plays in it");
            Assert.True(sim["tater"].Errand?.Kind == "shelter" && sim["tater"].CurrentClip == "soak", "Tater soaks in a warm spring");
            Assert.True(sim.World.SnowDepth > 0, "snow settles");

            sim.World.Snowing = false;
            sim.Run(4);
            foreach (DesktopPet p in sim.Pets) Assert.True(p.Errand == null, p.Info.Id + " comes out when it stops");
        }

        [Test]
        public static void InTheSnowTheyPreferTheirOwnHome()
        {
            var sim = new Sim("zorro", "bruno", "mochi");
            sim.World.Snowing = true;
            sim.Run(15);
            Home bed = sim.World.HomeOf("zorro");
            Assert.True(Math.Abs(sim["zorro"].Pos.X - bed.X) < bed.WidthPt, "Zorro in the doggie bed");
            Home tree = sim.World.HomeOf("mochi");
            Assert.Near(tree.SlotX(0), sim["mochi"].Pos.X, 4, "Twix up her cat tree");
        }

        // ---------- treats ----------

        [Test]
        public static void ATreatFallsAndTheOneWhoLovesItMostEatsIt()
        {
            var sim = new Sim("zorro", "mochi", "olly");
            double near = sim["olly"].Pos.X + 30;
            Treat fish = sim.World.DropTreat("fish", near, 400);
            sim.Run(0.3);
            Assert.True(!fish.Landed, "still falling");
            bool hearts = false;
            sim.Run(12, () => { if (sim.World.Effects.Any(e => e.Kind == "heart")) hearts = true; });
            Assert.True(fish.Eaten, "eaten");
            Assert.Equal(0, sim.World.Treats.Count, "gone");
            Assert.True(hearts, "hearts for a favourite treat");
            Assert.Near(fish.X, sim["mochi"].Pos.X, sim["mochi"].WidthPt, "Twix came for her fish, even though Olly was closer");
        }

        [Test]
        public static void SomeoneEatsATreatEvenIfItsNobodysFavourite()
        {
            var sim = new Sim("bruno", "sheldon");
            Treat banana = sim.World.DropTreat("banana", 600, 300);
            sim.Run(20);
            Assert.True(banana.Eaten);
        }

        // ---------- party ----------

        [Test]
        public static void PartyLinesEveryoneUpAndMarchesAcross()
        {
            var sim = new Sim("bruno", "mochi", "bubbles", "sheldon", "clover");
            sim.World.PartyRequested = true;
            bool leapt = false, confetti = false;
            double maxLeader = 0;
            sim.Run(3, () => { });
            Assert.True(sim.Pets.All(p => p.Errand is Parade), "everyone's in the parade");
            Assert.True(!sim.Pets.First().Errand.EndsOnClick);
            sim.Run(30, () =>
            {
                if (sim["bubbles"].CurrentClip == "leap" || sim["clover"].CurrentClip == "leap") leapt = true;
                if (sim.World.Effects.Any(e => e.Kind == "confetti")) confetti = true;
                maxLeader = Math.Max(maxLeader, sim.Pets.Max(p => p.Pos.X));
            });
            Assert.True(leapt, "the swimmers leap as they march");
            Assert.True(confetti, "confetti");
            Assert.True(maxLeader > 1100, "marched across the screen: " + maxLeader);
            Assert.True(sim.Pets.All(p => p.Errand == null), "and then it's over");
            Assert.True(!sim.World.PartyOn);
        }

        // ---------- best friends ----------

        [Test]
        public static void TheDogsNapTogetherInTheirBed()
        {
            var sim = new Sim("zorro", "bruno");
            sim.Director.DogNapRate = 50;
            sim.Run(15);
            Assert.True(sim["zorro"].Errand?.Kind == "nap" && sim["bruno"].Errand?.Kind == "nap");
            Assert.Equal("sleep", sim["zorro"].CurrentClip);
            Assert.Equal("sleep", sim["bruno"].CurrentClip);
            Assert.True(Math.Abs(sim["zorro"].Pos.X - sim["bruno"].Pos.X) < 90, "curled up together");
        }

        [Test]
        public static void GillyRidesOnSheldonsShell()
        {
            var sim = new Sim("gilly", "sheldon");
            sim.Director.GillyRideRate = 50;
            bool rode = false;
            sim.Run(15, () =>
            {
                if (sim["gilly"].Errand is Ride r && r.Riding)
                {
                    rode = true;
                    Assert.True(Math.Abs(sim["gilly"].Pos.X - sim["sheldon"].Pos.X) < 40, "on top of him");
                    // (swimmers' art sits higher in its frame: compare where she's drawn, not her raw position)
                    double drawnAt = sim["gilly"].Pos.Y + (sim["gilly"].RestY(sim.Ctx()) - 40);
                    Assert.True(drawnAt > sim["sheldon"].Pos.Y + 10, "up on his shell");
                }
            });
            Assert.True(rode);
        }

        [Test]
        public static void QuackyRidesOnArpaWhileSheFloats()
        {
            var sim = new Sim("quacky", "clover");
            var arpa = (GraphPet)sim["clover"];
            sim.Director.QuackyRideRate = 50;
            arpa.Trigger("float");
            bool rode = false;
            sim.Run(6, () => { if (arpa.State != "float" && arpa.Errand == null && !(sim["quacky"].Errand is Ride)) arpa.Trigger("float"); if (sim["quacky"].Errand is Ride r && r.Riding) rode = true; });
            Assert.True(rode, "Quacky hopped on");
        }

        // ---------- mischief ----------

        [Test]
        public static void ManavSpraysWaterHeartsAndFriendsReact()
        {
            var sim = new Sim("bubbles", "clover");
            sim.Director.SprayRate = 50;
            bool sprayed = false, mooed = false;
            sim.Run(20, () =>
            {
                if (sim.World.Effects.Any(e => e.Kind == "water_heart")) sprayed = true;
                if (sim["clover"].CurrentClip == "moo") mooed = true;
            });
            Assert.True(sprayed, "water hearts from his blowhole");
            Assert.True(mooed, "Manny the cow moos about it");
            Assert.True(Reactions.Sprayed(Make("mochi", 100), null) is Flee, "Twix is furious and storms off");
            Assert.True(Reactions.Sprayed(Make("tater", 100), null) is React, "Tater doesn't care");
        }

        [Test]
        public static void TwixSwipesAtADogAndTheDogRuns()
        {
            var sim = new Sim("mochi", "zorro");
            sim.Director.TwixScareRate = 50;
            bool swiped = false, ran = false;
            sim.Run(15, () =>
            {
                if (sim["mochi"].CurrentClip == "swipe") swiped = true;
                if (sim["zorro"].Errand is Flee) ran = true;
            });
            Assert.True(swiped && ran);
        }

        [Test]
        public static void ZorroChasesEveryoneAndTheyEscapeTheirOwnWay()
        {
            string[] prey = { "mochi", "bandit", "pebble", "sprout", "sheldon", "tater", "noodle", "bubbles", "clover", "olly" };
            PetInfo zorro = Roster.Find("zorro");
            foreach (string id in prey)
                Assert.True(Roster.Find(id).Tags.Any(t => zorro.Chases.Contains(t)), "Zorro chases " + id);
            Assert.True(!Roster.Find("bruno").Chases.Contains("cat"), "Bruno's too lazy for that");
            Assert.True(!Roster.Find("atlas").Tags.Any(t => zorro.Chases.Contains(t)), "Atlas is left alone");

            var z = Make("zorro", 0);
            Assert.Equal("hide", ((Flee)Reactions.Chased(Make("sheldon", 0), z)).Style);
            Assert.Equal("shrug", ((Flee)Reactions.Chased(Make("tater", 0), z)).Style);
            Assert.Equal("hop", ((Flee)Reactions.Chased(Make("sprout", 0), z)).Style);
            Assert.Equal("slide", ((Flee)Reactions.Chased(Make("pebble", 0), z)).Style);
            Assert.Equal("dive", ((Flee)Reactions.Chased(Make("bubbles", 0), z)).Style);

            // In action: Zorro charges Sheldon, who pops into his shell.
            var sim = new Sim("zorro", "sheldon");
            bool hid = false;
            sim.Run(60, () => { if (sim["sheldon"].Errand is Flee f && f.Style == "hide" && sim["sheldon"].CurrentClip == "hidden") hid = true; });
            Assert.True(hid, "Sheldon hid in his shell from Zorro");
        }

        [Test]
        public static void TaterSoaksInHisHotSpring()
        {
            var sim = new Sim("tater");
            sim.Director.TaterSoakRate = 50;
            sim.Run(12);
            Home spring = sim.World.HomeOf("tater");
            Assert.Equal("hot_spring", spring.Kind.Kind);
            Assert.True(sim["tater"].Errand?.Kind == "soak");
            Assert.Equal("soak", sim["tater"].CurrentClip);
            Assert.Near(spring.X, sim["tater"].Pos.X, 4, "in the spring");
        }

        [Test]
        public static void ErrandsKeepEveryoneOnScreen()
        {
            var sim = new Sim("zorro", "bruno", "mochi", "bubbles", "clover");
            var d = sim.Director;
            d.NightBedtimeRate = 0.05; d.DogNapRate = 0.05; d.SprayRate = 0.2; d.TwixScareRate = 0.2;
            sim.World.Snowing = true;
            sim.World.DropTreat("bone", 1360, 700);
            sim.World.DropTreat("fish", 2, 700);
            sim.Run(90, () =>
            {
                if ((int)(sim.T * 30) % 900 == 0) sim.World.Snowing = !sim.World.Snowing;
                foreach (DesktopPet p in sim.Pets)
                {
                    Assert.True(p.Pos.X >= 0 && p.Pos.X <= 1366, p.Info.Id + " x " + p.Pos.X);
                    Assert.True(p.Pos.Y >= 30 && p.Pos.Y < 768, p.Info.Id + " y " + p.Pos.Y);
                }
            });
        }
    }
}
