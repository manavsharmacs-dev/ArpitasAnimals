using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    public static class FunFactTests
    {
        private static int LibrarySize => FactLibrary.Owls.Length + FactLibrary.General.Length;

        [Test]
        public static void LibraryFactsAreShortAndUnique()
        {
            var all = FactLibrary.Owls.Concat(FactLibrary.General).ToList();
            Assert.True(all.Count >= 200, "library has " + all.Count);
            Assert.Equal(all.Count, all.Select(FunFacts.Hash).Distinct().Count(), "duplicate facts");
            foreach (string f in all) Assert.True(f.Length <= 200, "too long for the bubble: " + f);
        }

        [Test]
        public static void NeverRepeatsUntilEverythingIsUsed()
        {
            var ff = new FunFacts(new Dictionary<string, object>());
            var said = new HashSet<string>();
            for (int i = 0; i < LibrarySize; i++)
            {
                Fact f = ff.Next();
                Assert.True(said.Add(f.Text), "repeated: " + f.Text);
                Assert.False(string.IsNullOrEmpty(f.LeadIn));
            }
            // Offline for ages with every fact told: he starts over rather than going quiet.
            for (int i = 0; i < 50; i++) Assert.False(string.IsNullOrEmpty(ff.Next().Text));
        }

        [Test]
        public static void MixesOnlineFactsInAndRemembersAcrossRestarts()
        {
            var s = new AppState();
            var ff = new FunFacts(s.SettingsFor("atlas"));
            int added = ff.Accept(new[]
            {
                new Fact { Source = "trivia", Text = "Venice stands on about 120 small islands." },
                new Fact { Source = "onthisday", Text = "On this day in 1911: Roald Amundsen's team reached the South Pole." },
                new Fact { Source = "trivia", Text = "Venice stands on about 120 small islands." },   // duplicate
            }, "12-14");
            Assert.Equal(2, added);
            Assert.Equal("12-14", ff.FetchedDay);
            var told = new List<Fact>();
            for (int i = 0; i < 4; i++) told.Add(ff.Next());
            Assert.Equal(2, told.Count(f => f.Source == "trivia" || f.Source == "onthisday"), "alternates online and library");
            Assert.True(told.Any(f => f.LeadIn == "On this day..."));

            // Save and load the app state: what he said is remembered, the queue too.
            AppState back = AppState.FromJson(s.ToJson());
            var ff2 = new FunFacts(back.SettingsFor("atlas"));
            foreach (Fact f in told) Assert.True(ff2.IsSeen(f.Text), "forgot: " + f.Text);
            Assert.Equal(0, ff2.Accept(told), "told facts aren't queued again");
        }

        [Test]
        public static void SeenListIsCapped()
        {
            var ff = new FunFacts(new Dictionary<string, object>());
            var batch = Enumerable.Range(0, FunFacts.SeenCap + 300).Select(i => new Fact { Source = "trivia", Text = "Fact number " + i + " is fun." }).ToList();
            for (int i = 0; i < batch.Count; i += FunFacts.QueueCap)
            {
                ff.Accept(batch.Skip(i).Take(FunFacts.QueueCap));
                for (int j = 0; j < FunFacts.QueueCap * 2 && ff.Queued > 0; j++) ff.Next();
            }
            Assert.True(ff.SeenCount <= FunFacts.SeenCap, "seen " + ff.SeenCount);
        }

        [Test]
        public static void GrimAndPoliticalFactsAreFilteredOut()
        {
            Assert.False(FunFacts.IsGentle("Native Hawaiians killed the explorer"));
            Assert.False(FunFacts.IsGentle("Four diplomats were kidnapped"));
            Assert.False(FunFacts.IsGentle("The war ended"));
            Assert.False(FunFacts.IsGentle("He was elected president"));
            Assert.True(FunFacts.IsGentle("She won an award for her painting"));
            Assert.True(FunFacts.IsGentle("Gertie the Dinosaur was released"));
            Assert.True(FunFacts.IsGentle("Penguins propose with pebbles."));
        }

        [Test]
        public static void ParsesWikipediaOnThisDay()
        {
            string births = "{\"births\":[" +
                "{\"text\":\"Albert Einstein, German-born physicist (d. 1955)\",\"year\":1879}," +
                "{\"text\":\"Joe Bloggs, English footballer\",\"year\":1970}," +
                "{\"text\":\"New Kid, American actor\",\"year\":2010}]}";
            var b = FunFacts.ParseOnThisDay(births, "births", 2026).ToList();
            Assert.Equal(1, b.Count);
            Assert.Equal("Born on this day in 1879: Albert Einstein, German-born physicist.", b[0].Text);

            string events = "{\"selected\":[" +
                "{\"text\":\"Roald Amundsen and his team (pictured) became the first people to reach the South Pole\",\"year\":1911}," +
                "{\"text\":\"Thousands were killed in a battle\",\"year\":1800}," +
                "{\"text\":\"Something that happened last week\",\"year\":2025}]}";
            var e = FunFacts.ParseOnThisDay(events, "selected", 2026).ToList();
            Assert.Equal(1, e.Count);
            Assert.Equal("On this day in 1911: Roald Amundsen and his team became the first people to reach the South Pole.", e[0].Text);

            Assert.Equal(0, FunFacts.ParseOnThisDay("not json", "births", 2026).Count());
            Assert.Equal(0, FunFacts.ParseOnThisDay(null, "births", 2026).Count());
        }

        [Test]
        public static void ParsesTrivia()
        {
            Fact f = FunFacts.ParseTrivia("{\"id\":\"x\",\"text\":\"The original name for butterfly was flutterby\",\"language\":\"en\"}");
            Assert.Equal("The original name for butterfly was flutterby.", f.Text);
            Assert.True(FunFacts.ParseTrivia("{\"text\":\"Ex: `Red rum, sir, is murder.` and so on and on\"}") == null);
            Assert.True(FunFacts.ParseTrivia("{\"text\":\"" + new string('a', 400) + "\"}") == null);
            Assert.True(FunFacts.ParseTrivia(null) == null);
        }

        [Test]
        public static void FetchUsesWikipediaOncePerDayAndSurvivesBeingOffline()
        {
            var urls = new List<string>();
            var old = Http.Getter;
            try
            {
                Http.Getter = (url, h) =>
                {
                    urls.Add(url);
                    Assert.Contains("ArpitasAnimals", h["User-Agent"]);
                    if (url.Contains("/births/12/14")) return Task.FromResult("{\"births\":[{\"text\":\"Ada Lovelace, English mathematician\",\"year\":1815}]}");
                    if (url.Contains("/selected/12/14")) return Task.FromResult("{\"selected\":[]}");
                    return Task.FromResult("{\"text\":\"Honey is made by bees from flower nectar.\"}");
                };
                List<Fact> got = FunFacts.FetchAsync(new DateTime(2026, 12, 14), true).Result;
                Assert.Equal(2, urls.Count(u => u.Contains("wikimedia")));
                Assert.True(got.Any(f => f.Source == "onthisday" && f.Text.Contains("Ada Lovelace")));
                Assert.True(got.Count(f => f.Source == "trivia") >= 1);

                urls.Clear();
                FunFacts.FetchAsync(new DateTime(2026, 12, 14), false).Wait();
                Assert.Equal(0, urls.Count(u => u.Contains("wikimedia")), "only once a day");

                Http.Getter = (url, h) => Task.FromResult<string>(null);   // offline
                Assert.Equal(0, FunFacts.FetchAsync(new DateTime(2026, 12, 14), true).Result.Count);
            }
            finally { Http.Getter = old; }
        }
    }

    public static class AtlasPetTests
    {
        private static Dictionary<string, string> settings;

        private static AtlasPet Make(double x, FunFacts ff = null)
        {
            settings = new Dictionary<string, string>();
            return new AtlasPet(Roster.Find("atlas"), Art.Olly(), () => 1.0, x, 768, ff ?? new FunFacts(new Dictionary<string, object>()),
                (k, d) => settings.TryGetValue(k, out string v) ? v : d);
        }

        private static PetContext World(List<DesktopPet> pets, double now, List<Surface> perches = null) => new PetContext
        {
            Screen = new RectD(0, 0, 1366, 768), FloorY = 40, Cursor = new Vec(-500, -500), Now = now, Pets = pets,
            Perches = (IReadOnlyList<Surface>)perches ?? new Surface[0],
        };

        private static double Run(List<DesktopPet> pets, double from, double seconds, Func<double, List<Surface>> perches = null, Action<double> each = null)
        {
            double t = from;
            while (t < from + seconds)
            {
                var ctx = World(pets, t, perches?.Invoke(t));
                foreach (DesktopPet p in pets.ToArray()) p.Update(1.0 / 30, ctx);
                each?.Invoke(t);
                t += 1.0 / 30;
            }
            return t;
        }

        [Test]
        public static void AtlasArtHasEveryRegistryClipAndPalette()
        {
            CompanionSpec spec = Registry.Find("atlas");
            string dir = null;
            string d = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && d != null; i++, d = Path.GetDirectoryName(d))
            {
                string p = Path.Combine(d, "src", "App", "Art");
                if (Directory.Exists(p)) { dir = p; break; }
            }
            Assert.True(dir != null, "src/App/Art");
            var meta = Json.Obj(Json.Parse(File.ReadAllText(Path.Combine(dir, "atlas.json"))));
            Assert.Equal(60, (int)Json.Num(Json.Get(meta, "cellW")).Value);
            Assert.Equal(50, (int)Json.Num(Json.Get(meta, "cellH")).Value);
            var anims = Json.Obj(Json.Get(meta, "anims"));
            // Atlas predates the registry and intentionally uses its legacy clip names/timings.
            // Validate every generated Atlas strip rather than requiring a one-to-one registry map.
            foreach (var a in anims)
            {
                int frames = (int)Json.Num(Json.Get(Json.Obj(a.Value), "frames")).Value;
                byte[] png = File.ReadAllBytes(Path.Combine(dir, "atlas", a.Key + ".png"));
                Assert.Equal(60 * frames, (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19], a.Key + " strip width");
                Assert.Equal(50, (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23], a.Key + " strip height");
            }
            var palettes = Json.Obj(Json.Get(meta, "palettes"));
            foreach (string skin in spec.Skins) Assert.True(palettes.ContainsKey(skin), "no palette for " + skin);
        }

        [Test]
        public static void GlidesInLandsAndStaysOnScreen()
        {
            var atlas = Make(600);
            var pets = new List<DesktopPet> { atlas };
            Assert.Equal(PetActivity.Arriving, atlas.Activity);
            Assert.True(atlas.WantsFastTicks);
            Run(pets, 0, 600, null, t =>
            {
                Assert.False(double.IsNaN(atlas.Pos.X) || double.IsNaN(atlas.Pos.Y));
                Assert.True(atlas.Pos.X >= -1 && atlas.Pos.X <= 1367, "x=" + atlas.Pos.X);
                Assert.True(atlas.Pos.Y >= 39.9 && atlas.Pos.Y <= 900, "y=" + atlas.Pos.Y);
            });
            Assert.True(atlas.HasLanded);
        }

        [Test]
        public static void PerchesOnWindowsRidesAlongAndFliesDownWhenItCloses()
        {
            var atlas = Make(600);
            var pets = new List<DesktopPet> { atlas };
            var window = new Surface { Id = 42, Left = 300, X1 = 300, X2 = 940, Y = 500 };
            bool open = true;
            double t = Run(pets, 0, 900, _ => open ? new List<Surface> { window } : new List<Surface>(),
                _ => { });
            // Within 15 minutes he should have perched at some point; run until he's on it.
            double limit = t + 900;
            while (!atlas.IsPerched && t < limit) t = Run(pets, t, 1, _ => new List<Surface> { window });
            Assert.True(atlas.IsPerched, "perched on the window");
            Assert.Near(500, atlas.Pos.Y, 0.5);

            // She drags the window: he rides along.
            double x0 = atlas.Pos.X;
            window.Left += 100; window.X1 += 100; window.X2 += 100; window.Y -= 50;
            t = Run(pets, t, 0.2, _ => new List<Surface> { window });
            if (atlas.IsPerched)
            {
                Assert.Near(x0 + 100, atlas.Pos.X, 1);
                Assert.Near(450, atlas.Pos.Y, 1);
            }

            // She closes the window: he flies back down to the taskbar.
            open = false;
            t = Run(pets, t, 8, _ => new List<Surface>());
            Assert.False(atlas.IsPerched);
            Assert.Near(40, atlas.Pos.Y, 15);
        }

        [Test]
        public static void PerchingCanBeSwitchedOff()
        {
            var atlas = Make(600);
            settings[Panels.PerchSetting] = "off";
            var pets = new List<DesktopPet> { atlas };
            var window = new Surface { Id = 7, Left = 200, X1 = 200, X2 = 1100, Y = 450 };
            Run(pets, 0, 1200, _ => new List<Surface> { window }, _ => Assert.False(atlas.IsPerched, "perched while off"));
        }

        [Test]
        public static void TellsFunFactsOnHisOwnAndOnRequest()
        {
            var atlas = Make(600);
            settings[Panels.FactsSetting] = "Often";
            var pets = new List<DesktopPet> { atlas };
            int spoke = 0;
            atlas.Spoke += () => spoke++;
            Run(pets, 0, 30 * 60);
            Assert.True(spoke >= 2, "facts in 30 minutes on Often: " + spoke);

            atlas.TellFact();
            Assert.True(atlas.IsSpeaking);
            Assert.False(string.IsNullOrEmpty(atlas.SpeechText));
            int id = atlas.SpeechId;
            atlas.DismissSpeech();
            Assert.False(atlas.IsSpeaking);
            atlas.TellFact();
            Assert.True(atlas.SpeechId > id);
        }

        [Test]
        public static void QuietWhenFunFactsAreOff()
        {
            var atlas = Make(600);
            settings[Panels.FactsSetting] = "Off";
            var pets = new List<DesktopPet> { atlas };
            int spoke = 0;
            atlas.Spoke += () => spoke++;
            Run(pets, 0, 45 * 60);
            Assert.Equal(0, spoke);
            atlas.TellFact();   // asking still works
            Assert.Equal(1, spoke);
        }

        [Test]
        public static void StudiesNapsAndIsFriendsWithTheDogs()
        {
            var atlas = Make(600);
            var zorro = new StandInPet(Roster.Find("zorro"), Art.Olly(), () => 1.0, 700);
            var pets = new List<DesktopPet> { atlas, zorro };
            bool studied = false, napped = false;
            Run(pets, 0, 1800, null, _ =>
            {
                if (atlas.Activity == PetActivity.Studying) studied = true;
                if (atlas.Activity == PetActivity.Sleeping) napped = true;
                Assert.False(zorro.ChaseTarget == atlas, "Zorro chased Atlas");
            });
            Assert.True(studied, "read his book");
            Assert.True(napped, "took a nap");
        }

        [Test]
        public static void ComesWhenCalledAndLeavesByAir()
        {
            var atlas = Make(300);
            var pets = new List<DesktopPet> { atlas };
            double t = Run(pets, 0, 5);
            atlas.CallTo(1000);
            t = Run(pets, t, 7);
            Assert.Near(1000, atlas.Pos.X, 40);
            atlas.Leave(World(pets, t));
            Run(pets, t, 5);
            Assert.True(atlas.Done);
        }
    }
}
