using System;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    public static class TaterTests
    {
        [Test]
        public static void StripsAndSkinsMatchRegistry()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "src/App/Art/tater.json")))
                directory = directory.Parent;
            Assert.True(directory != null, "missing src/App/Art/tater.json");
            string root = Path.Combine(directory.FullName, "src/App/Art");
            var spec = Registry.Find("tater");
            var meta = Json.Obj(Json.Parse(File.ReadAllText(Path.Combine(root, "tater.json"))));
            var clips = Json.Obj(Json.Get(meta, "anims"));
            foreach (var entry in spec.Animations)
            {
                var clip = Json.Obj(clips[entry.Key]);
                Assert.Equal(entry.Value.Frames, (int)Json.Num(clip["frames"]).Value, entry.Key);
                Assert.Near(entry.Value.FrameMs / 1000.0, Json.Num(clip["seconds"]).Value, 0.00001, entry.Key);
                Assert.Equal(entry.Value.Loop, (bool)clip["loop"], entry.Key);
                var png = File.ReadAllBytes(Path.Combine(root, "tater", entry.Key + ".png"));
                Assert.Equal(60 * entry.Value.Frames, ReadInt32(png, 16), entry.Key);
                Assert.Equal(50, ReadInt32(png, 20), entry.Key);
            }
            var skins = Json.Obj(meta["palettes"]);
            foreach (string skin in spec.Skins) Assert.True(skins.ContainsKey(skin), skin);
        }

        private static int ReadInt32(byte[] bytes, int i) =>
            bytes[i] << 24 | bytes[i + 1] << 16 | bytes[i + 2] << 8 | bytes[i + 3];

        private const double Dt = 1.0 / 60;

        private static GraphPet Spawn(string id, out PetContext world)
        {
            var spec = Registry.Find(id);
            Assert.True(spec.Graph != null, id + " requires its integrated behavior graph");
            var sprites = new SpriteSet { GroundRow = 48, AnchorX = 30.5 };
            var cell = new Frame(60, 50, new uint[60 * 50]);
            foreach (var a in spec.Animations)
                sprites.Add(a.Key, new Clip(Enumerable.Repeat(cell, a.Value.Frames).ToArray(), a.Value.FrameMs / 1000.0));
            var pet = new GraphPet(Roster.Find(id), sprites, () => 1.0, 600, spec);
            world = new PetContext { Screen = new RectD(0, 0, 1366, 768), FloorY = 40,
                                     Cursor = new Vec(680, 400), Pets = new[] { (DesktopPet)pet } };
            Tick(pet, world, 30);
            return pet;
        }

        private static void Tick(GraphPet pet, PetContext world, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                world.Now += Dt;
                pet.Update(Dt, world);
            }
        }

        private static void Enter(GraphPet pet, string state)
        {
            Assert.True(pet.Trigger(state), state);
            Assert.Equal(state, pet.State);
            Assert.Equal(state, pet.CurrentClip);
        }

        [Test]
        public static void TaterRestsOnTheGroundAndFinishesNibbling()
        {
            var pet = Spawn("tater", out var world);
            double x = pet.Pos.X;
            foreach (string pose in new[] { "lounge", "social_perch", "nibble" })
            {
                Enter(pet, pose);
                Tick(pet, world, 24);
                Assert.Equal(pose, pet.State);
                Assert.Near(x, pet.Pos.X, 0.001, pose);
                Assert.Near(world.FloorY, pet.Pos.Y, 0.001, pose);
            }
            Tick(pet, world, 32);
            Assert.Equal("idle", pet.State, "nibble should finish after one strip");
        }

        [Test]
        public static void PuddingScootsFloatsAndBalancesTheBall()
        {
            var saved = Rng.Source;
            try
            {
                Rng.Source = new Random(19);
                var pet = Spawn("pudding", out var world);
                Enter(pet, "scoot");
                double x = pet.Pos.X;
                Tick(pet, world, 12);
                Assert.Near(world.FloorY, pet.Pos.Y, 0.001, "scoot should stay grounded");
                Assert.True(Math.Abs(pet.Pos.X - x) > 0.01, "scoot must travel");
                Enter(pet, "float");
                Tick(pet, world, 24);
                Assert.Equal("float", pet.State);
                Assert.True(pet.Pos.Y > world.FloorY, "float should be above the floor");
                Enter(pet, "balance_ball");
                Tick(pet, world, 24);
                Assert.Equal("balance_ball", pet.CurrentClip);
                Tick(pet, world, 28);
                Assert.Equal("clap", pet.State, "balance_ball should lead to clap");
            }
            finally { Rng.Source = saved; }
        }

        [Test]
        public static void PebbleSlowsDuringBellySlide()
        {
            var pet = Spawn("pebble", out var world);
            Enter(pet, "belly_slide");
            double start = pet.Pos.X;
            Tick(pet, world, 8);
            double middle = pet.Pos.X;
            Tick(pet, world, 8);
            double first = middle - start, second = pet.Pos.X - middle;
            Assert.Equal("belly_slide", pet.State);
            Assert.True(first * second > 0, "slide should travel in one direction");
            Assert.True(Math.Abs(first) > Math.Abs(second) + 0.01, "friction should reduce travel over equal intervals");
        }
    }
}
