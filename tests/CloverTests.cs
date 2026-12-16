using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    public static class CloverTests
    {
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

        private static SpriteSet FakeArt(CompanionSpec spec)
        {
            var set = new SpriteSet { GroundRow = 48, AnchorX = 29.5 };
            foreach (var a in spec.Animations)
            {
                var frames = Enumerable.Range(0, a.Value.Frames).Select(i =>
                {
                    var px = new uint[60 * 50];
                    for (int y = 24; y < 44; y++) for (int x = 10; x < 50; x++) px[y * 60 + x] = 0xFFF4F1EA;
                    px[0] = 0xFF000000u | (uint)i;
                    return new Frame(60, 50, px);
                }).ToArray();
                set.Add(a.Key, new Clip(frames, a.Value.FrameMs / 1000.0));
            }
            return set;
        }

        private static GraphPet Make(string id, double x)
        {
            CompanionSpec spec = Registry.Find(id);
            return new GraphPet(Roster.Find(id), FakeArt(spec), () => 1.0, x, spec);
        }

        private static double Run(List<DesktopPet> pets, double from, double seconds, Action<double> each = null)
        {
            double t = from;
            for (; t < from + seconds; t += 1.0 / 30)
            {
                var ctx = new PetContext { Screen = new RectD(0, 0, 1366, 768), FloorY = 40, Cursor = new Vec(683, 400), Now = t, Pets = pets };
                foreach (DesktopPet p in pets.ToArray()) p.Update(1.0 / 30, ctx);
                each?.Invoke(t);
            }
            return t;
        }

        private static int PngWidth(byte[] b) => (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];

        [Test]
        public static void CloverIsASwimmingCowWithFourLooks()
        {
            CompanionSpec spec = Registry.Find("clover");
            Assert.True(spec.Implemented);
            Assert.True(spec.Controllers.Contains("aquatic"));
            Assert.Equal("Default,Highland,Strawberry,Chocolate", string.Join(",", spec.Skins.Select(Registry.SkinLabel)));
            PetInfo info = Roster.Find("clover");
            Assert.Equal("Arpa", info.Name);
            Assert.True(info.HasTag("cow") && info.HasTag("aquatic"));
            List<PanelItem> items = Panels.For(info);
            Assert.True(items.Any(i => i.Key == "leap") && items.Any(i => i.Key == "moo") && items.Any(i => i.Key == Panels.SkinSetting));
        }

        [Test]
        public static void RenamedAnimalsKeepTheirIds()
        {
            // Display names changed (Twix, Arpa, Manny); ids stay so saved settings and art keep working.
            Assert.Equal("Twix", Roster.Find("mochi").Name);
            Assert.Equal("Arpa", Roster.Find("clover").Name);
            Assert.Equal("Manny", Roster.Find("bubbles").Name);
        }

        [Test]
        public static void ArtCoversEveryAnimationAtNativeSize()
        {
            CompanionSpec spec = Registry.Find("clover");
            string dir = ArtDir();
            var meta = Json.Obj(Json.Parse(File.ReadAllText(Path.Combine(dir, "clover.json"))));
            var anims = Json.Obj(Json.Get(meta, "anims"));
            foreach (var a in spec.Animations)
            {
                Assert.True(anims.ContainsKey(a.Key), "no art for " + a.Key);
                Assert.Equal(60 * a.Value.Frames, PngWidth(File.ReadAllBytes(Path.Combine(dir, "clover", a.Key + ".png"))), a.Key);
            }
            var pals = Json.Obj(Json.Get(meta, "palettes"));
            foreach (string skin in spec.Skins) Assert.True(pals.ContainsKey(skin), "palette " + skin);
        }

        [Test]
        public static void CloverJoinsBubblesLeapAndBubblesJoinsHers()
        {
            var clover = Make("clover", 600);
            var bubbles = Make("bubbles", 700);
            var pets = new List<DesktopPet> { clover, bubbles };
            double t = Run(pets, 0, 1);
            bubbles.Trigger("swim"); clover.Trigger("swim");
            bubbles.Trigger("leap");
            t = Run(pets, t, 0.1);
            Assert.Equal("leap", clover.State, "Clover leaps with Bubbles");

            t = Run(pets, t, 6);                 // both land and settle
            bubbles.Trigger("swim"); clover.Trigger("swim");
            t = Run(pets, t, 3.5);               // past the cooldown
            bubbles.Trigger("swim"); clover.Trigger("swim");
            clover.Trigger("leap");
            Run(pets, t, 0.1);
            Assert.Equal("leap", bubbles.State, "Bubbles leaps with Clover");
        }

        [Test]
        public static void SheIgnoresFarAwayFriendsAndStaysNearBubbles()
        {
            var clover = Make("clover", 100);
            var bubbles = Make("bubbles", 1200);
            var pets = new List<DesktopPet> { clover, bubbles };
            double t = Run(pets, 0, 1);
            clover.Trigger("swim");
            bubbles.Trigger("leap");
            Run(pets, t, 0.1);
            Assert.True(clover.State != "leap", "too far away to join");

            // Over a few minutes she drifts over to hang out near Bubbles
            double closest = double.MaxValue;
            Run(pets, t, 240, _ => closest = Math.Min(closest, Math.Abs(clover.Pos.X - bubbles.Pos.X)));
            Assert.True(closest < 250, "swam over to Bubbles: " + closest);
        }

        [Test]
        public static void UfoBeamsHerUpThenDropsHerBackInTheWater()
        {
            var arpa = Make("clover", 600);
            var pets = new List<DesktopPet> { arpa };
            double t = Run(pets, 0, 1);
            double water = arpa.Pos.Y;
            arpa.Trigger("ufo");
            t = Run(pets, t, 0.2);
            Assert.True(arpa.Ufo != null, "a saucer shows up");
            double highest = 0; bool beamed = false, dropped = false, splashed = false;
            Run(pets, t, 25, _ =>
            {
                highest = Math.Max(highest, arpa.Pos.Y - water);
                if (arpa.Ufo != null && arpa.Ufo.Beam) beamed = true;
                if (arpa.State == "drop") dropped = true;
                if (dropped && arpa.State == "splash") splashed = true;
                Assert.True(arpa.Pos.Y <= 768, "stays on screen: " + arpa.Pos.Y);
                if (arpa.Ufo != null && arpa.Ufo.Beam) Assert.True(arpa.Ufo.Y > arpa.Pos.Y, "saucer above her");
            });
            Assert.True(beamed, "tractor beam switched on");
            Assert.True(highest > 80, "floated up: " + highest);
            Assert.True(dropped && splashed, "dropped back in with a splash");
            Assert.True(arpa.Ufo == null, "saucer flew away");
            Assert.Near(water, arpa.Pos.Y, 12);
        }

        [Test]
        public static void UfoOnTheIslandFromTheLandAndFromUnderwater()
        {
            foreach (bool below in new[] { false, true })
                foreach (bool dive in new[] { false, true })
                {
                    string at = (below ? "asked underwater" : "asked on land") + (dive ? ", diving halfway" : "");
                    var s = new ShoreTests.Sim("clover", "arpita", "bubbles"); var arpa = (GraphPet)s.Pets[0];
                    if (below) { s.Shore.SetUnderwater(true); s.Run(8); s.Shore.SetUnderwater(false); }
                    s.World.UfoWanted = true;
                    double high = -1e9, water = 0; bool beam = false;
                    for (int i = 0; i < 300 && arpa.Ufo == null; i++) s.Run(0.1);
                    Assert.True(arpa.Ufo != null, at + ": it comes"); water = arpa.Pos.Y;
                    if (dive) { s.Run(5); s.Shore.SetUnderwater(true); }
                    s.Run(22, () => { high = Math.Max(high, arpa.Pos.Y - water); beam |= arpa.Ufo != null && arpa.Ufo.Beam; });
                    Assert.True(beam && (dive || high > 80), at + ": beamed up " + high);
                    Assert.True(arpa.Ufo == null, at + ": and it flies off again");
                    Assert.True(Shore.InWater(arpa), at + ": back in the water"); if (dive) Assert.True(arpa.Errand is Swim, at + ": then down she goes");
                    else Assert.Near(water, arpa.Pos.Y, 30);
                }
        }

        [Test]
        public static void ClickingHerMidAbductionDoesNotSnapHerDown()
        {
            var arpa = Make("clover", 600);
            var pets = new List<DesktopPet> { arpa };
            double t = Run(pets, 0, 1);
            arpa.Trigger("ufo");
            t = Run(pets, t, 5);
            arpa.Hop();   // a click
            Assert.Equal("ufo", arpa.State);
        }

        [Test]
        public static void UfoModeSwitchControlsWhetherItHappensOnItsOwn()
        {
            int Abductions(string mode, double minutes)
            {
                var arpa = Make("clover", 600);
                arpa.Setting = (k, d) => k == "ufo_mode" ? mode : d;
                var pets = new List<DesktopPet> { arpa };
                int n = 0; string last = "";
                Run(pets, 0, minutes * 60, _ => { if (arpa.State == "ufo" && last != "ufo") n++; last = arpa.State; });
                return n;
            }
            Assert.Equal(0, Abductions("off", 40), "never when UFO mode is off");
            Assert.True(Abductions("on", 40) >= 1, "happens now and then when it's on");

            List<PanelItem> items = Panels.For(Roster.Find("clover"));
            Assert.True(items.Any(i => i.Kind == PanelItemKind.Toggle && i.Key == "ufo_mode" && i.Default == "on"), "UFO mode switch");
            Assert.True(items.Any(i => i.Key == "ufo" && i.Label == "Beam me up"), "Beam me up button");
        }

        [Test]
        public static void StaysOnScreenAndInTheWater()
        {
            var clover = Make("clover", 300);
            var pets = new List<DesktopPet> { clover };
            Run(pets, 0, 600, _ =>
            {
                Assert.True(clover.Pos.X >= 0 && clover.Pos.X <= 1366, "x " + clover.Pos.X);
                Assert.True(clover.Pos.Y >= 30 && clover.Pos.Y < 260, "y " + clover.Pos.Y);
                Assert.False(double.IsNaN(clover.Pos.X) || double.IsNaN(clover.Pos.Y));
            });
        }
    }
}
