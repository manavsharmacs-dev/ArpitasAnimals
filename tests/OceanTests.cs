using System;
using System.Collections.Generic;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    /// <summary>Ocean World: everyone knows what water is, and every home is on the right ground.</summary>
    public static class OceanTests
    {
        private static SpriteSet Fake(IEnumerable<string> clips)
        {
            var set = new SpriteSet { GroundRow = 48, AnchorX = 29.5 };
            foreach (string c in clips.Concat(new[] { "idle", "walk", "sit" }).Distinct())
            {
                var px = new uint[60 * 50];
                for (int y = 26; y < 49; y++) for (int x = 12; x < 48; x++) px[y * 60 + x] = 0xFFF4F1EA;
                set.Add(c, new Clip(new[] { new Frame(60, 50, px) }, 0.15));
            }
            return set;
        }

        private static OceanScene Scene(params string[] ids)
        {
            var scene = new OceanScene(seed: 7);
            var actors = new List<OceanActor>();
            foreach (string id in ids)
            {
                CompanionSpec spec = Registry.Find(id);
                IEnumerable<string> clips = spec != null ? spec.Animations.Keys : new[] { "run", "lie", "sleep", "bark", "wag", "fly", "land" };
                actors.Add(new OceanActor(Roster.Find(id), Fake(clips)));
            }
            scene.Populate(actors);
            return scene;
        }

        private static void Run(OceanScene s, double secs, Action each = null)
        {
            for (double t = 0; t < secs; t += 1.0 / 30) { s.Update(1.0 / 30); each?.Invoke(); }
        }

        [Test]
        public static void TheLandIsRaisedBehindTheWater()
        {
            var t = new OceanTerrain();
            Assert.True(t.LandY < t.SurfaceY, "the land is up above the water");
            Assert.True(t.SeabedY - t.SurfaceY > 400, "a deep sea to sink into");
            Assert.Near(t.LandY, t.GroundY(100), 0.01);
        }

        [Test]
        public static void EveryAnimalKnowsWhatItCanDoInWater()
        {
            Assert.Equal(SwimKind.Aquatic, OceanAbilities.For("bubbles"));
            Assert.Equal(SwimKind.Aquatic, OceanAbilities.For("clover"));
            Assert.Equal(SwimKind.Aquatic, OceanAbilities.For("gilly"));
            foreach (string id in new[] { "pebble", "sheldon", "sprout", "pudding" }) Assert.Equal(SwimKind.Dive, OceanAbilities.For(id), id);
            foreach (string id in new[] { "zorro", "bruno", "quacky", "tater" }) Assert.Equal(SwimKind.Paddle, OceanAbilities.For(id), id);
            foreach (string id in new[] { "olly", "mochi", "bandit", "noodle" }) Assert.Equal(SwimKind.None, OceanAbilities.For(id), id);
            Assert.Equal(SwimKind.Flier, OceanAbilities.For("atlas"));
            foreach (PetInfo p in Roster.All) OceanAbilities.For(p.Id);   // everyone has an answer
        }

        [Test]
        public static void HomesSitOnTheRightGround()
        {
            OceanScene s = Scene("zorro", "bruno", "mochi", "tater", "pebble", "sheldon", "sprout", "bandit", "olly", "quacky", "bubbles", "clover", "gilly");
            OceanTerrain t = s.Terrain;
            OceanHome club = s.HomeOf("bubbles");
            Assert.Equal("club", club.Kind.Kind);
            Assert.True(club.Underwater && club.BaseY == t.SeabedY, "Club Arpita is on the seabed");
            Assert.True(s.HomeOf("bubbles") == s.HomeOf("clover") && s.HomeOf("clover") == s.HomeOf("gilly"), "the swimmers share it");
            Assert.True(s.HomeOf("zorro") == s.HomeOf("bruno"), "one doggie bed");
            var land = s.Homes.Where(h => !h.Underwater).OrderBy(h => h.X).ToList();
            Assert.Equal(9, land.Count, "every land home is there");
            foreach (OceanHome h in land)
            {
                Assert.Near(t.LandY, h.BaseY, 0.01, h.Kind.Kind + " stands up on the land");
                Assert.True(h.X - h.Width / 2 >= t.Left && h.X + h.Width / 2 <= t.Right, h.Kind.Kind + " fits on screen");
            }
            for (int i = 1; i < land.Count; i++)
                Assert.True(land[i].X - land[i].Width / 2 >= land[i - 1].X + land[i - 1].Width / 2, land[i - 1].Kind.Kind + " and " + land[i].Kind.Kind + " don't overlap");
        }

        [Test]
        public static void LandAnimalsNeverGoInTheWater()
        {
            OceanScene s = Scene("olly", "mochi", "bandit", "noodle", "bubbles");
            OceanTerrain t = s.Terrain;
            bool twixHissed = false, banditWashed = false;
            Run(s, 240, () =>
            {
                foreach (OceanActor a in s.Actors.Where(a => a.Kind == SwimKind.None))
                {
                    Assert.Equal(OceanPlace.Land, a.Place, a.Info.Id + " stays on land");
                    Assert.True(a.Y <= t.LandY + 0.5, a.Info.Id + " never goes down into the water (" + a.Y + ")");
                }
                OceanActor twix = s.Actors.First(a => a.Info.Id == "mochi");
                if (twix.Doing == "edge" && twix.Clip == "startled") twixHissed = true;
                OceanActor bandit = s.Actors.First(a => a.Info.Id == "bandit");
                if (bandit.Doing == "edge" && bandit.Clip == "rummage") banditWashed = true;
            });
            Assert.True(twixHissed, "Twix goes to the water's edge and hisses at it");
            Assert.True(banditWashed, "Bandit washes his snack at the edge");
        }

        [Test]
        public static void SwimmersStayInTheSeaAndDiveAndLeap()
        {
            OceanScene s = Scene("bubbles", "clover", "gilly", "zorro");
            OceanTerrain t = s.Terrain;
            bool dove = false, leapt = false, atClub = false;
            Run(s, 240, () =>
            {
                foreach (OceanActor a in s.Actors.Where(a => a.Kind == SwimKind.Aquatic))
                {
                    Assert.True(a.Place != OceanPlace.Land, a.Info.Id + " never comes on land");
                    if (a.Place != OceanPlace.Air) Assert.True(a.Y > t.LandY, a.Info.Id + " stays in the water (leaps aside)");
                    Assert.True(a.Y <= t.SeabedY + 0.5, a.Info.Id + " never goes into the sand");
                    if (a.Place == OceanPlace.Under) dove = true;
                    if (a.Place == OceanPlace.Air && a.Y < t.SurfaceY - 20) leapt = true;
                    if (a.Doing == "club") atClub = true;
                }
            });
            Assert.True(dove, "they dive");
            Assert.True(leapt, "Manav/Arpa leap out of the water");
            Assert.True(atClub, "they hang out at Club Arpita");
        }

        [Test]
        public static void PaddlersWadeInAndFloatAtTheSurfaceThenComeBack()
        {
            OceanScene s = Scene("zorro", "tater", "bubbles");
            OceanTerrain t = s.Terrain;
            bool swam = false, back = false, under = false, jumped = false;
            Run(s, 300, () =>
            {
                foreach (OceanActor a in s.Actors.Where(a => a.Kind == SwimKind.Paddle))
                {
                    if (a.Place == OceanPlace.Under) under = true;
                    if (a.Doing == "jump_in") jumped = true;
                    if (a.Place == OceanPlace.Surface)
                    {
                        swam = true;
                        Assert.True(a.Y > t.SurfaceY && a.Y < t.SurfaceY + a.BodyH, a.Info.Id + " floats with its head above water");
                    }
                    if (swam && a.Place == OceanPlace.Land) back = true;
                }
            });
            Assert.True(jumped, "they jump in off the land");
            Assert.True(swam, "they go for a swim");
            Assert.True(!under, "paddlers never dive");
            Assert.True(back, "and come back to the beach");
        }

        [Test]
        public static void DiversSwimUnderwaterAndComeBackToLand()
        {
            OceanScene s = Scene("pebble", "sheldon", "bubbles");
            OceanTerrain t = s.Terrain;
            bool under = false, back = false;
            Run(s, 300, () =>
            {
                foreach (OceanActor a in s.Actors.Where(a => a.Kind == SwimKind.Dive))
                {
                    if (a.Place == OceanPlace.Under) { under = true; Assert.True(a.Y > t.SurfaceY && a.Y <= t.SeabedY + 0.5, a.Info.Id + " under the water, above the sand"); }
                    if (under && a.Place == OceanPlace.Land) back = true;
                }
            });
            Assert.True(under && back);
        }

        [Test]
        public static void TheyGoHomeAndRestThere()
        {
            OceanScene s = Scene("zorro", "mochi", "pebble");
            bool twixUpTree = false, zorroInBed = false;
            Run(s, 240, () =>
            {
                OceanActor twix = s.Actors.First(a => a.Info.Id == "mochi");
                OceanHome tree = s.HomeOf("mochi");
                if (twix.Doing == "home" && Math.Abs(twix.X - tree.SlotX(0)) < 3 && Math.Abs(twix.Y - tree.PerchY) < 0.5) twixUpTree = true;
                OceanActor zorro = s.Actors.First(a => a.Info.Id == "zorro");
                OceanHome bed = s.HomeOf("zorro");
                if (zorro.Doing == "home" && Math.Abs(zorro.X - bed.SlotX(0)) < 3) zorroInBed = true;
            });
            Assert.True(twixUpTree, "Twix rests on top of her cat tree");
            Assert.True(zorroInBed, "Zorro naps in the doggie bed");
        }

        [Test]
        public static void AtlasFliesOutOverTheSeaAndBack()
        {
            OceanScene s = Scene("atlas", "bubbles");
            OceanTerrain t = s.Terrain;
            bool flew = false, landed = false;
            Run(s, 240, () =>
            {
                OceanActor a = s.Actors.First(x => x.Info.Id == "atlas");
                if (a.Doing == "fly") { flew = true; Assert.True(a.Y < t.SurfaceY - 20, "always above the water"); }
                if (flew && a.Place == OceanPlace.Land) landed = true;
            });
            Assert.True(flew && landed, "out over the water and back to land");
        }
    }
}
