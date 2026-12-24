using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    /// <summary>Long days in every world with a full house, watching for anything that looks broken.</summary>
    public static class GlitchTests
    {
        private static string ArtFile(string name)
        {
            string d = AppDomain.CurrentDomain.BaseDirectory;
            while (d != null && !File.Exists(Path.Combine(d, "src/App/Art", name))) d = Path.GetDirectoryName(d);
            return Path.Combine(d ?? ".", "src/App/Art", name);
        }
        private static string Doing(DesktopPet p) => p.Errand is GatherPart g ? "gather:" + g.Plan.What.Key : p.Errand?.GetType().Name ?? p.Activity.ToString();

        internal static Dictionary<string, int> Watch(WorldPlace place, string[] ids, double minutes, bool dives, bool dark)
        {
            Family.Load(File.ReadAllText(ArtFile("family.json"))); Wonders.Load(File.ReadAllText(ArtFile("wonders.json"))); Personality.Load(File.ReadAllText(ArtFile("personality.json")));
            var s = new ShoreTests.Sim(ids); s.World.Clock = dark ? 25 * 60 : 60; var bad = new Dictionary<string, int>();
            if (place != WorldPlace.Beach) { s.Shore.SetPlace(place); s.Run(1); }
            var was = new Dictionary<string, (Vec pos, double lane, bool hid, bool wet, string doing)>(); var since = new Dictionary<string, (object what, double at)>(); var air = new Dictionary<string, double>();
            void Bad(string what) { bad.TryGetValue(what, out int n); bad[what] = n + 1; }
            double nextDive = 90, nextTrip = 200;
            s.Run(minutes * 60, () =>
            {
                if (dives && s.T > nextDive) { s.Shore.SetUnderwater(!s.Shore.Underwater); nextDive = s.T + (s.Shore.Underwater ? 40 : 90); }
                if (dives && s.T > nextTrip && !s.Shore.Underwater && s.Shore.Flood <= 0) { nextTrip = s.T + 200; if (!s.Shore.Go(s.Shore.Place == WorldPlace.Beach ? (s.T % 2 < 1 ? 1 : -1) : s.Shore.Place == WorldPlace.Arctic ? 1 : -1, s.Pets)) nextTrip = s.T + 5; }
                bool land = s.Shore.Flood < 0.02 && !s.Shore.Travelling && Wonders.Here == s.Shore.Place;
                foreach (DesktopPet p in s.Pets)
                {
                    string id = p.Info.Id, kind = p.Info.IsPerson ? "person" : id, doing = Doing(p); bool hid = p.Errand?.Hides == true || p.Errand is Visit v && v.Indoors || s.World.Wonders.Pulling && p is DogPet, wet = Shore.InWater(p); p.Settle(1.0 / 30, !hid); Vec at = new Vec(p.Pos.X + p.Slip.X, p.Pos.Y + p.Slip.Y);
                    if (double.IsNaN(p.Pos.X + p.Pos.Y + p.Lane)) Bad(kind + " is nowhere, " + doing);
                    if (doing != "gather:sledding") if (p.Pos.X < -5 || p.Pos.X > 1371) if (land && !s.Shore.Travelling && !hid && !(p.Done || doing.Contains("Leav") || doing.Contains("Arriv") || doing.Contains("Goodbye"))) Bad(kind + " off the screen, " + doing);
                    if (was.TryGetValue(id, out var w) && land && !hid && !w.hid && !wet && !w.wet)
                    {
                        if (Math.Abs(at.X - w.pos.X) > 60 && doing != "gather:sledding") Bad(kind + " jumped sideways, " + w.doing + " > " + doing);
                        if (Math.Abs(at.Y - w.pos.Y) > 60) Bad(kind + " jumped up or down, " + w.doing + " > " + doing);
                        foreach (var x in s.World.Wonders.Sprites) if (x.Layer == "land" && x.Alpha >= 1 && x.Lane < Shore.MaxLane && (x.Id == "igloo" || x.Id == "bridge" || x.Id == "cocoa" || x.Id == "garden" || x.Id == "record" || x.Id.StartsWith("left_snowman")))
                        {
                            double half = x.Id == "igloo" ? 110 : x.Id == "bridge" ? 104 : x.Id == "cocoa" ? 68 : x.Id == "garden" ? 54 : 30, line = x.Id == "bridge" ? 28 : x.Lane;
                            if (Math.Abs(p.Pos.X - x.X) < half && (w.lane <= line) != (p.Lane <= line) && !doing.StartsWith("gather:bridge") && !w.doing.StartsWith("gather:bridge") && doing != "Chasing" && !(doing == "Adored" && s.Pets.Exists(o => o.Errand is Adore c && c.What == "carry"))) Bad(kind + " went through the " + x.Id + ", " + doing);
                        }
                    }
                    was[id] = (at, p.Lane, hid, wet, doing);
                    object now = (object)p.Errand ?? p.Activity;
                    if (!since.TryGetValue(id, out var k) || !Equals(k.what, now)) since[id] = (now, s.T);
                    else if (s.T - k.at > 180 && Math.Abs((s.T - k.at) % 60) < 0.02) Bad(kind + " stuck for minutes, " + doing);
                    bool high = land && !wet && !hid && p.Errand == null && !p.Swims && p.HasLane && p.Pos.Y - p.RestY(s.Ctx()) > 6;
                    air[id] = high && air.TryGetValue(id, out double a) ? a + 1.0 / 30 : high ? 0.01 : 0; if (Math.Abs(air[id] - 5) < 0.02) Bad(kind + " hangs in the air, " + doing);
                }
                foreach (var g in s.World.Wonders.Sprites.GroupBy(x => x.Id)) if (g.Count() > 1) Bad("two of " + g.Key);
                if (s.World.Effects.Count > 300) Bad("too many effects");
            });
            return bad;
        }

        [Test]
        public static void LongDaysHaveNoGlitches()
        {
            var people = new[] { "arpita", "manny", "arpit", "antra", "mama", "papa", "diya", "tierra" }; var all = new SortedDictionary<string, int>(); double min = double.TryParse(Environment.GetEnvironmentVariable("AA_MINUTES"), out double m) ? m : 6;
            foreach (WorldPlace w in new[] { WorldPlace.Beach, WorldPlace.Arctic, WorldPlace.Garden })
                foreach (bool dives in new[] { false, true })
                    foreach (string[] pets in new[] { new[] { "zorro", "bruno", "olly", "quacky", "sheldon" }, new[] { "mochi", "sprout", "clover", "pebble", "bandit" } })
                        foreach (var kv in Watch(w, people.Concat(pets).ToArray(), min, dives, dives)) { string k = w + (dives ? " (trips)" : "") + ": " + kv.Key; all.TryGetValue(k, out int n); all[k] = n + kv.Value; }
            Assert.True(all.Count == 0, "\n    " + string.Join("\n    ", all.OrderByDescending(x => x.Value).Take(45).Select(x => x.Value + "  " + x.Key)));
        }
    }
}
