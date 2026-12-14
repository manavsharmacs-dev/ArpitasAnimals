using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    public static class SproutTests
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
            var set = new SpriteSet { GroundRow = 48, AnchorX = 30.5 };
            foreach (var a in spec.Animations)
            {
                var frames = Enumerable.Range(0, a.Value.Frames).Select(i =>
                {
                    var px = new uint[60 * 50];
                    for (int y = 29; y < 48; y++) for (int x = 12; x < 48; x++) px[y * 60 + x] = 0xFF8FCB78;
                    px[0] = 0xFF000000u | (uint)i;
                    return new Frame(60, 50, px);
                }).ToArray();
                set.Add(a.Key, new Clip(frames, a.Value.FrameMs / 1000.0));
            }
            return set;
        }

        private static PetContext World(List<DesktopPet> pets, double now) => new PetContext
        {
            Screen = new RectD(0, 0, 1366, 768), FloorY = 40, Cursor = new Vec(683, 400), Now = now, Pets = pets,
        };

        private static double Run(List<DesktopPet> pets, double from, double seconds, Action<double> each = null)
        {
            double t = from;
            for (; t < from + seconds; t += 1.0 / 30)
            {
                var ctx = World(pets, t);
                foreach (DesktopPet p in pets.ToArray()) p.Update(1.0 / 30, ctx);
                each?.Invoke(t);
            }
            return t;
        }

        private static int PngWidth(byte[] b) => (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
        private static int PngHeight(byte[] b) => (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];

        [Test]
        public static void ArtCoversEveryRegistryAnimationAndSkin()
        {
            CompanionSpec spec = Registry.Find("sprout");
            string dir = ArtDir();
            var meta = Json.Obj(Json.Parse(File.ReadAllText(Path.Combine(dir, "sprout.json"))));
            var anims = Json.Obj(Json.Get(meta, "anims"));
            foreach (var a in spec.Animations)
            {
                Assert.True(anims.ContainsKey(a.Key), "no art for " + a.Key);
                Assert.Equal(a.Value.Frames, (int)Json.Num(Json.Get(Json.Obj(anims[a.Key]), "frames")).Value, a.Key);
                byte[] png = File.ReadAllBytes(Path.Combine(dir, "sprout", a.Key + ".png"));
                Assert.Equal(60 * a.Value.Frames, PngWidth(png), a.Key + " strip width");
                Assert.Equal(50, PngHeight(png), a.Key + " strip height");
            }
            var palettes = Json.Obj(Json.Get(meta, "palettes"));
            foreach (string skin in spec.Skins) Assert.True(palettes.ContainsKey(skin), "no palette for " + skin);
        }

        [Test]
        public static void HopsWithAnArcStaysOnScreenAndLeaves()
        {
            CompanionSpec spec = Registry.Find("sprout");
            var sprout = new GraphPet(Roster.Find("sprout"), FakeArt(spec), () => 1.0, 600, spec);
            var pets = new List<DesktopPet> { sprout };
            Run(pets, 0, 1);
            Assert.True(sprout.Trigger("hop"));
            bool sawHop = false, sawLand = false, sawArc = false;
            double t = Run(pets, 1, 2, _ =>
            {
                sawHop |= sprout.State == "hop";
                sawLand |= sprout.State == "land";
                sawArc |= sprout.State == "hop" && sprout.Pos.Y > 40.1;
                Assert.True(sprout.Pos.X >= 0 && sprout.Pos.X <= 1366, "x=" + sprout.Pos.X);
                Assert.True(sprout.Pos.Y >= 40 && sprout.Pos.Y < 100, "y=" + sprout.Pos.Y);
            });
            Assert.True(sawHop, "hop state was not observed");
            Assert.True(sawLand, "hop did not lead to landing");
            Assert.True(sawArc, "hop did not leave the taskbar");
            sprout.Leave(World(pets, t));
            Run(pets, t, 60);
            Assert.True(sprout.Done, "Sprout did not leave");
        }
    }
}
