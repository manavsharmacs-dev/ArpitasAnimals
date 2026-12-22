using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    /// <summary>What the animals say, what they look up, and the looks they can wear.</summary>
    public static class VoiceTests
    {
        private static string Art(string file)
        {
            var d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            if (!Directory.Exists(Path.Combine(d.FullName, "src", "App", "Art"))) while (d != null && !Directory.Exists(Path.Combine(d.FullName, "src", "App", "Art"))) d = d.Parent;
            string root = d?.FullName ?? Directory.GetCurrentDirectory();
            return Path.Combine(root, "src", "App", "Art", file);
        }
        [Test]
        public static void QuackySaysEveryPrivateLineBeforeRepeatingOne()
        {
            LoadLines();
            string[] own = Enumerable.Range(1, 12).Select(i => "Private " + i).ToArray();
            Personality.SetOwn("quacky", own);
            string before = null;
            for (int round = 0; round < 20; round++)
            {
                var said = own.Select(_ => Personality.NextOwn("quacky")).ToArray();
                Assert.Equal(12, said.Distinct().Count());
                Assert.True(said[0] != before, "the same line twice in a row"); before = said[11];
            }
            Assert.True(Personality.NextOwn("olly") == null);
            Personality.SetOwn("quacky", null);
            Assert.True(Personality.NextOwn("quacky") == null);
        }

        private static void LoadLines() { Family.Together.Clear(); Personality.Load(File.ReadAllText(Art("personality.json"))); }

        [Test]
        public static void EveryAnimalHasAPersonality()
        {
            LoadLines();
            foreach (PetInfo p in Roster.All)
            {
                Assert.True(Personality.All.TryGetValue(p.Id, out Persona a), p.Id + " has no personality");
                Assert.True(Roster.Find(a.Friend) != null && a.Friend != p.Id, p.Id + "'s friend");
                foreach (string kind in new[] { "hello", "morning", "night", "snow", "treat" }) Assert.True(a.Lines.ContainsKey(kind) && a.Lines[kind].Length > 0, p.Id + " " + kind);
                foreach (var l in a.Lines) foreach (string line in l.Value) Assert.True(line.Length > 0 && line.Length <= 90, "too long: " + line);
            }
            Assert.True(Personality.Talks.Count >= 15, "conversations");
            foreach (string[][] t in Personality.Talks) foreach (string[] l in t) Assert.True(Roster.Find(l[0]) != null, "nobody called " + l[0]);
            Personality.All.Clear();
        }

        [Test]
        public static void FriendsTalkInTurnsAndNeverOverEachOther()
        {
            LoadLines();
            var sim = new ShoreTests.Sim("zorro", "bruno");
            sim.Run(20);
            bool began = false;
            for (int i = 0; i < 900 && !began; i++)
            {
                sim.Run(0.2);
                foreach (DesktopPet p in sim.Pets) p.Hush();
                began = !sim.World.Voice.Talking && sim.World.Voice.StartTalk(sim.Ctx(), sim.Pets);
            }
            Assert.True(began, "a conversation starts");
            foreach (DesktopPet p in sim.Pets) p.Hush();
            var voice = sim.World.Voice; int steps = 0;
            var ctx = sim.Ctx();
            var spoke = new List<string>(); string before = null;
            while (voice.Talking && steps++ < 60 * 60)
            {
                voice.Update(1 / 60.0, ctx, sim.Pets);
                foreach (DesktopPet p in sim.Pets) if (p.SpeechLine != null && p.SpeechLine != before) { spoke.Add(p.Info.Id); before = p.SpeechLine; foreach (DesktopPet o in sim.Pets) if (o != p) o.Hush(); }
            }
            Assert.True(spoke.Count >= 2 && spoke.Distinct().Count() == 2, "both spoke: " + string.Join(",", spoke));
            Personality.All.Clear();
        }

        [Test]
        public static void QuietAnimalsStayQuiet()
        {
            LoadLines();
            var sim = new ShoreTests.Sim("mochi", "pebble");
            sim.World.Voice.Setting = id => "Quiet";
            sim.World.Voice.RemarkEvery = 1; sim.World.Voice.TalkEvery = 1;
            sim.Run(60, () => Assert.True(sim.Pets.All(p => p.SpeechLine == null), "someone spoke"));
            sim.World.Voice.Setting = id => "Chatty";
            bool said = false;
            sim.Run(60, () => said |= sim.Pets.Any(p => p.SpeechLine != null));
            Assert.True(said, "now they talk");
            Personality.All.Clear();
        }

        [Test]
        public static void EveryoneHasSomethingOfTheirOwnToDo()
        {
            LoadLines();
            foreach (PetInfo p in Roster.All) if (p.Id != "zorro" && p.Id != "bruno" && !p.IsPerson) Assert.True(Personality.Tricks.ContainsKey(p.Id), p.Id + " has no trick");
            var sim = new ShoreTests.Sim("pebble", "sheldon", "quacky", "gilly");
            var v = sim.World.Voice;
            Assert.True(v.RunTrick(sim.Pets[0], "xmas", new DateTime(2026, 12, 15)) && sim.Pets[0].SpeechLine.StartsWith("10 more sleeps"), sim.Pets[0].SpeechLine);
            v.RunTrick(sim.Pets[0], "xmas", new DateTime(2026, 12, 26)); Assert.True(sim.Pets[0].SpeechLine.StartsWith("364 more"), sim.Pets[0].SpeechLine);
            var said = new HashSet<string>();
            v.RunTrick(sim.Pets[1], "breathe", DateTime.Now); sim.Run(62, () => { if (sim.Pets[1].SpeechLine != null) said.Add(sim.Pets[1].SpeechLine); });
            Assert.True(said.Contains("And all the way out...") && said.Contains("There. Better. No rush."), string.Join("|", said));
            bool rang = false;
            v.RunTrick(sim.Pets[2], "water", DateTime.Now);
            sim.Run(3602, () => rang |= sim.Pets[2].SpeechLine != null && sim.Pets[2].SpeechLine.StartsWith("Water break"));
            Assert.True(rang, "water reminder after an hour");
            Personality.All.Clear(); Personality.Tricks.Clear();
        }

        [Test]
        public static void ArpitaLovesHerAnimals()
        {
            LoadLines();
            foreach (string what in new[] { "squish", "pet", "carry", "dance", "treat", "race", "fetch" })
            {
                var sim = new ShoreTests.Sim("arpita", "zorro", "bruno", "mochi");
                DesktopPet her = sim.Pets[0];
                bool began = false, love = false, carried = false;
                for (int i = 0; i < 200 && !began; i++) { began = Arpita.Start(what, her, sim.Ctx(), sim.Pets); if (!began) sim.Run(0.5); }
                Assert.True(began, what + " starts");
                var adore = (Adore)her.Errand; bool together = false;
                sim.Run(30, () => { if (her.Errand != adore) return; together |= adore.Together; love |= her.CurrentClip == "love"; carried |= adore.Them.Errand is Adored && adore.Them.Pos.Y > her.Pos.Y + 20; });
                Assert.True(together, what + " gets there"); Assert.Equal(what == "squish", love, what + " heart eyes"); Assert.Equal(what == "carry", carried, what + " in her arms");
                sim.Run(1); Assert.True(her.Errand != adore && !(adore.Them.Errand is Adored a && her.Errand == null), what + " ends for both");
            }
            // Left alone she finds someone by herself, and spends most of it with the dogs.
            var s = new ShoreTests.Sim("arpita", "zorro", "bruno", "olly"); int dogs = 0, others = 0; Errand before = null;
            s.Run(900, () => { var a = s.Pets[0].Errand as Adore; if (a != null && a != before) { before = a; if (a.Them is DogPet) dogs++; else others++; } });
            Assert.True(dogs >= 5 && dogs > others, "dogs " + dogs + ", others " + others);
            Personality.All.Clear(); Personality.Tricks.Clear();
        }

        [Test]
        public static void ManavAndArpitaTogether()
        {
            LoadLines();
            var love = new HashSet<string>(Personality.All["manny"].Lines["sweet"]); var back = new HashSet<string>(Personality.All["arpita"].Lines["sweet_reply"]);
            foreach (string what in Manav.Together.Select(t => t[0]))
                foreach (string how in new[] { "ends", "dive", "party", "away", "called" })
                {
                    var sim = new ShoreTests.Sim("arpita", "manny", "zorro"); DesktopPet her = sim.Pets[0], him = sim.Pets[1]; string at = what + ", " + how;
                    bool began = false, met = false, right = false, line = false;
                    for (int i = 0; i < 400 && !began; i++) { began = Manav.Start(what, sim.Ctx(), sim.Pets); if (!began) sim.Run(0.5); }
                    Assert.True(began, at + " starts");
                    CouplePlan plan = ((CoupleHalf)him.Errand).Plan;
                    sim.Run(how == "ends" ? 45 : 8, () =>
                    {
                        if (him.Errand != plan.His || !plan.Together) return;
                        met = true; right |= him.CurrentClip == (what == "hug" ? "hug" : what == "stroll" ? "walk" : "laugh"); line |= him.SpeechLine != null;
                        if (what != "stroll") Assert.True(Math.Abs(him.Pos.X - her.Pos.X) < 70, at + " side by side"); if (what == "hug") Assert.True(him.FacingRight != her.FacingRight, at + " face to face");
                    });
                    if (how == "ends") Assert.True(met && right && line, at + " they get there, do it, and he says something: " + met + right + line);
                    else if (how == "dive") { sim.Shore.SetUnderwater(true); sim.Run(8); Assert.True(Shore.InWater(her) && Shore.InWater(him), at + " both in the water"); Assert.True(!Manav.Start(what, sim.Ctx(), sim.Pets), at + " not underwater"); }
                    else if (how == "party") { sim.World.PartyRequested = true; sim.Run(3); Assert.True(!(her.Errand is CoupleHalf) && !(him.Errand is CoupleHalf), at + " off to the party"); }
                    else if (how == "away") { sim.Pets.Remove(him); him.EndErrand(); sim.Run(1); }
                    else { him.EndErrand(); him.CallTo(900); sim.Run(0.1); Assert.Equal(PetActivity.Coming, him.Activity, at); }
                    if (how != "ends") Assert.True(!(her.Errand is CoupleHalf h && h.Plan == plan) && !(him.Errand is CoupleHalf k && k.Plan == plan), at + " ends for both");
                }
            // By himself he tells her now and then, and she answers; she never picks him up like the animals.
            var s = new ShoreTests.Sim("arpita", "manny", "bruno"); int said = 0, answered = 0, together = 0; string last = null, lastHer = null; bool was = false;
            s.Run(900, () =>
            {
                string a = s.Pets[1].SpeechLine, b = s.Pets[0].SpeechLine;
                if (a != last && a != null && love.Contains(a)) said++; if (b != lastHer && b != null && back.Contains(b)) answered++; last = a; lastHer = b;
                bool now = s.Pets[1].Errand is CoupleHalf; if (now && !was) together++; was = now;
                Assert.True(!(s.Pets[0].Errand is Adore x && x.Them.Info.IsPerson), "he's not a pet");
            });
            Assert.True(said >= 6 && said <= 25 && answered >= said / 3 && together >= 3, "said " + said + ", answered " + answered + ", together " + together);
            Personality.All.Clear(); Personality.Tricks.Clear();
        }

        [Test]
        public static void FeedsPickTheRightPartOfAReply()
        {
            Assert.Equal("Cats purr.", Feeds.Fill("{fact}", "{\"fact\":\"Cats  purr.\",\"length\":10}"));
            Assert.Equal("It's 29 degrees.", Feeds.Fill("It's {current.temperature_2m} degrees.", "{\"current\":{\"temperature_2m\":28.9}}"));
            Assert.Equal("Moon base", Feeds.Fill("{results.0.title}", "{\"results\":[{\"title\":\"Moon base\"}]}"));
            foreach (string bad in new[] { "", "oops", "{}", "{\"fact\":\"\"}", "{\"fact\":\"He died in the war.\"}", "{\"fact\":\"" + new string('a', 300) + "\"}" })
                Assert.True(Feeds.Fill("{fact}", bad) == null, "skipped: " + bad);
        }

        [Test]
        public static void FeedsAreKeptForOfflineAndAskedRarely()
        {
            Feeds.Load(File.ReadAllText(Art("feeds.json")));
            Assert.True(Feeds.All.Count >= 5 && Feeds.All.All(f => Roster.Find(f.Pet) != null), "feeds load");
            Assert.True(Feeds.All.Where(f => f.On).All(f => !f.Url.Contains("LAT")), "weather is off until a town is filled in");
            var store = new Dictionary<string, object>();
            var feeds = new Feeds(store);
            DateTime t = new DateTime(2026, 12, 25, 9, 0, 0, DateTimeKind.Utc);
            Feed due = feeds.Due(new[] { "mochi" }, t);
            Assert.Equal("catfact", due.Id);
            Assert.True(feeds.Due(new[] { "tater" }, t) == null, "nothing for Tater");
            feeds.Accept(due, new List<string>(), t);                       // offline
            Assert.True(feeds.Due(new[] { "mochi" }, t.AddMinutes(5)) == null && feeds.Due(new[] { "mochi" }, t.AddMinutes(31)) != null, "tries again in half an hour");
            feeds.Accept(due, new List<string> { "One.", "Two." }, t);
            Assert.True(feeds.Due(new[] { "mochi" }, t.AddHours(11)) == null && feeds.Due(new[] { "mochi" }, t.AddHours(13)) != null, "twice a day");
            // Saved and loaded again: still something to say, over and over.
            var again = new Feeds(Json.Obj(Json.Parse(Json.Serialize(store))));
            var said = new HashSet<string>(); for (int i = 0; i < 6; i++) said.Add(again.Take("mochi").Text);
            Assert.Equal(2, said.Count);
            Feeds.All.Clear();
        }

        [Test]
        public static void EveryAnimalHasFourMoreLooksThatChangeItsColors()
        {
            var extra = Json.Obj(Json.Parse(File.ReadAllText(Art("skins.json"))));
            foreach (var kv in extra) Looks.Extra[kv.Key] = Json.Obj(kv.Value).Keys.ToList();
            foreach (PetInfo p in Roster.All) if (!p.IsPerson) Assert.True(Looks.Of(p.Id).Count == 5 && Looks.Of(p.Id)[0] == "default", p.Id + " has " + string.Join(",", Looks.Of(p.Id)));
            foreach (var animal in extra)
                foreach (var look in Json.Obj(animal.Value))
                    Assert.True(Json.Obj(look.Value).Count(c => c.Key != Json.Str(c.Value)) >= 2, animal.Key + " " + look.Key + " changes nothing");
            var state = new AppState();
            state.SettingsFor("zorro")[Panels.SkinSetting] = "Golden";
            Assert.Equal("golden", Panels.SkinOf(state, "zorro"));
            Looks.Extra.Clear();
        }
    }
}
