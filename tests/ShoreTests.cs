using System;
using System.Collections.Generic;
using System.Linq;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaTests
{
    /// <summary>The land and water on the desktop: land behind, water in front, flood to go underwater; and the dogs.</summary>
    public static class ShoreTests
    {
        private static readonly string[] DogClips = { "idle", "walk", "run", "carry_run", "sit", "lie", "sleep", "bark", "wag", "pet_up", "pet_fwd", "bow", "belly", "scratch", "squat" };

        private static SpriteSet Fake(IEnumerable<string> clips)
        {
            var set = new SpriteSet { GroundRow = 48, AnchorX = 29.5 };
            foreach (string c in clips.Distinct())
            {
                var px = new uint[60 * 50];
                for (int y = 26; y < 49; y++) for (int x = 12; x < 48; x++) px[y * 60 + x] = 0xFFF4F1EA;
                set.Add(c, new Clip(new[] { new Frame(60, 50, px), new Frame(60, 50, (uint[])px.Clone()) }, 0.15));
            }
            return set;
        }

        internal sealed class Sim
        {
            public readonly World World = new World { DayNightOn = true };
            public readonly Director Director = new Director();
            public readonly Shore Shore = new Shore();
            public readonly List<DesktopPet> Pets = new List<DesktopPet>();
            public Vec Cursor = new Vec(683, 600);
            public double T;

            public Sim(params string[] ids)
            {
                Shore.Resize(1366, 768, 48);
                double x = 250;
                foreach (string id in ids)
                {
                    PetInfo info = Roster.Find(id);
                    CompanionSpec spec = Registry.Find(id);
                    DesktopPet p = id == "zorro" || id == "bruno" ? new DogPet(info, Fake(DogClips), () => 1, x, null)
                        : spec?.Graph != null ? new GraphPet(info, Fake(spec.Animations.Keys.Concat(new[] { "idle" })), () => 1, x, spec)
                        : (DesktopPet)new StandInPet(info, id == "olly" ? Art.Olly() : id == "quacky" ? Art.Quacky() : info.IsPerson ? Fake(new[] { "idle", "walk", "run", "pet", "carry", "love", "laugh", "hug", "swim", "ride", "saddle" }) : Fake(DogClips), () => 1, x);
                    Pets.Add(p);
                    x += 190;
                }
                Run(2);
            }
            public T Get<T>(string id) where T : DesktopPet => (T)Pets.First(p => p.Info.Id == id);
            public PetContext Ctx() => new PetContext { Screen = new RectD(0, 0, 1366, 768), FloorY = Shore.LandY, Cursor = Cursor, Now = T, Pets = Pets, World = World, Shore = Shore };
            public void Run(double secs, Action each = null)
            {
                const double dt = 1.0 / 30;
                for (double end = T + secs; T < end;)
                {
                    Shore.Update(dt, Ctx(), Pets);
                    var c = Ctx();
                    if (Shore.Travelling) World.Wonders.Update(dt, c, Pets); else Director.Update(dt, c, Pets);      // like the app: on the way to another world everybody just runs along
                    if (!Shore.Travelling) foreach (DesktopPet p in Pets.ToArray()) p.Tick(dt, c);
                    World.Wonders.KeepOff(dt, c, Pets);
                    T += dt;
                    each?.Invoke();
                }
            }
        }

        /// <summary>Nobody is ever somewhere they shouldn't be.</summary>
        private static void CheckRules(Sim s)
        {
            foreach (DesktopPet p in s.Pets)
            {
                string id = p.Info.Id, at = id + " (" + p.CurrentClip + ", errand " + p.Errand?.Kind + ", flood " + s.Shore.Flood.ToString("F2") + ", y " + p.Pos.Y.ToString("F0") + ")";
                bool wet = Shore.InWater(p);
                Habitat h = Shore.Of(id);
                if (h == Habitat.Land && !(p.Errand is Ride)) Assert.True(!wet, at + " is a land animal in the water");
                if (h == Habitat.Swimmer && !(p.Errand is Ride)) Assert.True(wet, at + " left the water");
                if (!wet && !(p.Errand is Ride) && p.Activity != PetActivity.Arriving)
                {
                    Assert.True(p.Pos.Y >= s.Shore.LandY - 7, at + " is below the land " + s.Shore.LandY);
                    Assert.True(!new[] { "swim", "float", "surface", "splash" }.Contains(p.CurrentClip), at + " swims on land");
                }
                if (wet && p.Errand is Swim sw && sw.Submerged) Assert.True(!new[] { "walk", "run", "waddle", "scoot", "scurry", "slither" }.Contains(p.CurrentClip), at + " walks in the water");
                Assert.True(p.Pos.X > -5 && p.Pos.X < 1371, at + " left the screen");
                Assert.True(p.Pos.Y > s.Shore.Bottom, at + " is under the seabed");
            }
        }

        [Test]
        public static void TheLandIsBehindTheWaterAndTheWaterIsByTheTaskbar()
        {
            var s = new Shore(); s.Resize(1366, 768, 48);
            Assert.True(s.SurfaceY > s.Bottom && s.SurfaceY < s.Bottom + 80, "the water is a strip just above the taskbar");
            Assert.True(s.LandY > s.SurfaceY + Shore.WaterTop, "the land is behind (above) the water");
            s.Resize(1366, 768, 0);
            Assert.True(s.SurfaceY >= 80, "there's still water when the taskbar hides itself");
        }

        [Test]
        public static void EveryoneStaysWhereTheyBelongThroughFloodsAndBack()
        {
            string[] all = Roster.All.Select(p => p.Id).Where(i => i != "atlas").ToArray();
            for (int i = 0; i < all.Length; i += 4)
            {
                var s = new Sim(all.Skip(i).Take(4).ToArray());
                s.Run(120, () => CheckRules(s));
                s.Shore.SetUnderwater(true);
                s.Run(20, () => CheckRules(s));
                Assert.Near(1, s.Shore.Flood, 0.001);
                foreach (DesktopPet p in s.Pets)
                    if (Shore.Of(p.Info.Id) == Habitat.Diver || Shore.Of(p.Info.Id) == Habitat.Swimmer)
                        Assert.True(p.Errand is Swim sw && sw.Depth < -60, p.Info.Id + " comes along underwater");
                s.Shore.SetUnderwater(false);
                s.Run(60, () => CheckRules(s));
                for (int n = 0; n < 12; n++) { s.Shore.SetUnderwater(!s.Shore.Underwater); s.Run(Rng.Range(0.2, 3), () => CheckRules(s)); }
            }
        }

        [Test]
        public static void PebbleSproutPuddingQuackyAndTaterGoForSwimsAndComeBack()
        {
            var s = new Sim("pebble", "sprout", "pudding", "quacky", "tater");
            var swam = new HashSet<string>(); var back = new HashSet<string>();
            s.Run(400, () => { foreach (DesktopPet p in s.Pets) if (p.Errand is Swim w && w.Submerged) swam.Add(p.Info.Id); else if (swam.Contains(p.Info.Id) && p.Errand == null) back.Add(p.Info.Id); });
            Assert.Equal(5, swam.Count, string.Join(",", swam)); Assert.Equal(5, back.Count, string.Join(",", back));
        }

        [Test]
        public static void ArpitaGoesInsideHerCottageAndComesOutAgain()
        {
            var s = new Sim(Arpita.Id, "olly");
            DesktopPet her = s.Get<DesktopPet>(Arpita.Id);
            bool In() => her.Errand is Visit v && v.Indoors;
            s.Run(6); her.EndErrand();
            Assert.True(Arpita.Start("home", her, s.Ctx(), s.Pets), "she sets off");
            for (int i = 0; i < 40 && !In(); i++) s.Run(1, () => CheckRules(s));
            Assert.True(In(), "she's inside"); Assert.Near(s.World.Cottage.X, her.Pos.X, 4);
            for (int i = 0; i < 60 && In(); i++) s.Run(1);
            Assert.True(!In(), "she comes out by herself");
            // In again, then a flood: she comes along for the swim.
            her.EndErrand(); Arpita.Start("home", her, s.Ctx(), s.Pets);
            for (int i = 0; i < 40 && !In(); i++) s.Run(1);
            s.Shore.SetUnderwater(true); s.Run(20, () => CheckRules(s));
            Assert.True(her.Errand is Swim, "she comes underwater too");
            s.Shore.SetUnderwater(false); s.Run(40, () => CheckRules(s));
            // Pressed while she's in: out she comes. And she waits out the snow in there.
            var snow = Director.ShelterFor(her, s.Ctx()) as Visit;
            Assert.True(snow != null && snow.Inside, "she shelters in her cottage");
            Assert.True(Arpita.GoInside(new PetContext { World = s.World }, 5) == null, "no cottage without the island");
        }

        [Test]
        public static void TheSwimmersGoInsideClubArpitaAndDanceAndLeaveAgain()
        {
            var s = new Sim("bubbles", "clover", "gilly", "pudding", Arpita.Id);
            s.Shore.SetUnderwater(true); s.Run(6);
            foreach (DesktopPet p in s.Pets) ((Swim)p.Errand).GoClub();
            int most = 0;
            s.Run(25, () =>
            {
                CheckRules(s);
                var inside = s.Pets.Where(p => p.Errand is Swim w && w.Inside).ToList();
                most = Math.Max(most, inside.Count);
                Assert.Equal(inside.Count, inside.Select(p => ((Swim)p.Errand).Spot).Distinct().Count(), "one each");
                Home club = s.World.Homes.Find(h => h.Underwater);
                foreach (DesktopPet p in inside)
                {
                    double px = 135 + (p.Pos.X - club.X) / 2, mid = ((Swim)p.Errand).Depth + s.Shore.SeaDepth - ClubRoom.Up;
                    Assert.True(ClubRoom.Open(px, ClubRoom.H - mid / 2), p.Info.Id + " is in the wall at " + px + ", " + (ClubRoom.H - mid / 2));
                }
            });
            Assert.True(most >= 4, "they go in: " + most);
            s.Shore.SetUnderwater(false); s.Run(30, () => CheckRules(s));
            Assert.True(!s.Pets.Any(p => p.Errand is Swim w && w.Inside), "nobody is left in there");
            // And they wander in by themselves.
            s.Shore.SetUnderwater(true); bool alone = false;
            s.Run(120, () => alone |= s.Pets.Any(p => p.Errand is Swim w && w.Inside));
            Assert.True(alone, "they go by themselves");
        }

        [Test]
        public static void TheSkyAndTheSignKnowTheTimeAndTheWeather()
        {
            Assert.Near(World.HalfCycle / 2, Weather.SkyClock(12, 6, 18), 0.01);
            Assert.Near(World.HalfCycle * 1.5, Weather.SkyClock(0, 6, 18), 0.01);
            var w = new World();
            w.SetTime(new DateTime(2026, 12, 15, 19, 0, 0), "real");
            Assert.True(w.MoonUp && !w.IsNight, "dark, but not bedtime yet");
            w.SetTime(new DateTime(2026, 12, 15, 23, 0, 0), "real");
            Assert.True(w.MoonUp && w.IsNight);
            Weather.ClockText(new DateTime(2026, 1, 1, 0, 5, 0), false, out string t, out string half); Assert.Equal("12:05 AM", t + " " + half);
            Weather.ClockText(new DateTime(2026, 1, 1, 23, 5, 0), true, out t, out half); Assert.Equal("23:05", t + half);
            Weather o = Weather.Parse("{\"current\":{\"temperature_2m\":30.5,\"weather_code\":73},\"daily\":{\"sunrise\":[\"2026-12-15T07:15\"],\"sunset\":[\"2026-12-15T16:24\"]}}", "DeKalb", DateTime.UtcNow);
            Assert.Equal("snow", o.Kind); Assert.Near(7.25, o.Sunrise, 0.01); Assert.Near(16.4, o.Sunset, 0.01);
            Assert.True(Weather.Parse("oops", "x", DateTime.UtcNow) == null);
            Weather.Load("{\"states\":{\"IL\":\"Illinois\"}}");
            string places = "{\"results\":[{\"name\":\"De Kalb\",\"latitude\":32.7,\"longitude\":-88.6,\"admin1\":\"Mississippi\",\"country_code\":\"US\"},{\"name\":\"DeKalb\",\"latitude\":41.9,\"longitude\":-88.7,\"admin1\":\"Illinois\",\"country_code\":\"US\"}]}";
            Assert.Near(41.9, Weather.ParsePlace("DeKalb, IL", places).Lat, 0.01);
            Assert.Near(32.7, Weather.ParsePlace("DeKalb", places).Lat, 0.01);
            Assert.True(Weather.ParsePlace("DeKalb, Ohio", places) == null && Weather.ParsePlace("Nowhere", "{}") == null);
        }

        [Test]
        public static void HomesStandOnTheLandClubArpitaIsOnTheSeabedAndTheBirdhouseHangsOnHerWall()
        {
            var s = new Sim("zorro", "quacky", "bubbles", "olly");
            Home house = s.World.Cottage, bird = s.World.Homes.Find(h => h.Kind.Kind == "birdhouse"), club = s.World.Homes.Find(h => h.Kind.Kind == "club");
            Assert.True(house != null && bird != null && club != null, "house, birdhouse and club");
            Assert.True(club.Underwater && !house.Underwater);
            Assert.True(bird.X > house.X && bird.Lift > 0 && !bird.Flip, "on the right wall");
            s.World.BirdhouseSide = "left"; s.Run(0.1);
            Assert.True(bird.X < house.X && bird.Flip, "moved to the left wall");
            DesktopPet quacky = s.Get<DesktopPet>("quacky");
            quacky.EndErrand();
            quacky.Give(Director.HomeVisit(quacky, s.Ctx(), true));
            s.Run(25);
            Assert.Near(bird.SlotX(0), quacky.Pos.X, 4, "Quacky sleeps in the birdhouse");
            Assert.Near(s.Shore.LandY + Shore.CottageLane + bird.PerchPt, quacky.Pos.Y, 4);
            s.World.BirdhouseSide = "off"; s.Run(0.1);
            Assert.True(!s.World.Homes.Exists(h => h.Kind.Kind == "birdhouse"));
            Assert.Equal("nest", s.World.KindFor("quacky"), "back to his nest");
        }

        [Test]
        public static void APartyCallsEveryoneOutOfTheWaterFirst()
        {
            var s = new Sim("pebble", "zorro", "bubbles");
            s.Shore.SetUnderwater(true); s.Run(6);
            s.Shore.SetUnderwater(false); s.Shore.EveryoneOut = true; s.World.PartyRequested = true;
            bool together = false;
            s.Run(40, () => together |= s.Pets.All(p => p.Errand is Parade));
            Assert.True(together, "everyone's marching: " + string.Join(", ", s.Pets.Select(p => p.Info.Id + " " + p.Errand?.Kind)));
        }

        // ---------- the dogs ----------

        [Test]
        public static void PettingBellyRubsAndScratches()
        {
            var s = new Sim("zorro", "bruno");
            DogPet z = s.Get<DogPet>("zorro"), b = s.Get<DogPet>("bruno");
            z.Idle(); z.Pet();
            Assert.Equal(DogMode.Petted, z.Mode);
            s.Run(0.5); Assert.True(s.World.Effects.Exists(e => e.Kind == "heart"), "hearts");
            z.BellyRub(); Assert.Equal("belly", z.CurrentClip);
            b.Idle(); b.BellyRub(); Assert.Equal("scratch", b.CurrentClip);
        }

        [Test]
        public static void PickingUpDroppingInBedAndLettingOut()
        {
            var s = new Sim("bruno");
            DogPet b = s.Get<DogPet>("bruno");
            b.Idle();
            s.Cursor = new Vec(b.Pos.X, b.Pos.Y + 20);
            b.PickUp(s.Cursor);
            s.Cursor = new Vec(700, 500); s.Run(0.2);
            Assert.Near(700, b.Pos.X, 30); Assert.True(b.Pos.Y > 420, "up in the air");
            b.LetGo(); s.Run(2);
            Assert.Near(s.Shore.LandY + b.Lane, b.Pos.Y, 2, "back on the land");
            b.PutInBed(); s.Run(6);
            Home bed = s.World.HomeOf("bruno");
            Assert.Near(bed.SlotX(1), b.Pos.X, 2); Assert.Equal("sleep", b.CurrentClip);
            s.Run(60); Assert.Equal(DogMode.Bed, b.Mode, "stays there");
            b.LetOut(); Assert.True(!b.InBed);
        }

        [Test]
        public static void TheyFetchTheBallAndBringItBack()
        {
            var s = new Sim("zorro");
            DogPet z = s.Get<DogPet>("zorro");
            bool carried = false, presented = false;
            for (int i = 0; i < 4 && !presented; i++)
            {
                z.Idle();
                s.World.Pack.Throw("ball", new Vec(300, 500));
                s.Run(20, () => { carried |= z.Carrying != null; presented |= carried && z.Mode == DogMode.Present; });
            }
            Assert.True(carried, "picked it up"); Assert.True(presented, "brought it back and sat down");
        }

        [Test]
        public static void PlayFightsLeashAndPotty()
        {
            var s = new Sim("zorro", "bruno");
            DogPet z = s.Get<DogPet>("zorro"), b = s.Get<DogPet>("bruno");
            s.World.Pack.StartFight(z, b, 30); s.Run(1);
            Assert.True(z.Hidden && b.Hidden, "in the cloud");
            s.World.Pack.EndFight(); s.Run(3);
            Assert.True(!z.Hidden && !b.Hidden && s.World.Pack.Fight == null);

            z.Idle(); z.ToggleLeash(); Assert.True(z.Leashed);
            for (int i = 0; i < 90; i++) { s.Cursor = new Vec(200 + i * 10, 400); s.Run(1.0 / 30); Assert.True(Math.Abs(s.Cursor.X - z.Pos.X) < z.LeashLength + 30, "the leash holds"); }
            bool tugged = false;
            s.Run(40, () => { if (s.World.Pack.Tug.HasValue) { tugged = true; s.Cursor = s.World.Pack.Tug.Value; } });
            Assert.True(tugged, "he tugs the pointer along when she rests the mouse");
            z.ToggleLeash(); Assert.True(!z.Leashed);

            b.EndErrand(); b.Idle(); b.Potty(); s.Run(3);
            Assert.True(s.World.Pack.Poops.Exists(p => p.Big), "a giant one");
            s.World.Pack.ScoopAll(); Assert.Equal(0, s.World.Pack.Poops.Count);
        }

        [Test]
        public static void PersonalitySlidersChangeThem()
        {
            PetInfo info = Roster.Find("zorro");
            var d = new DogPet(info, Fake(DogClips), () => 1, 300, (k, def) => k == "trait.poop" ? "0" : def);
            Assert.Near(0, d.Trait("poop"), 0.001); Assert.Near(0.92, d.Trait("energy"), 0.001, "his real personality");
            Assert.Near(0.2, new DogPet(Roster.Find("bruno"), Fake(DogClips), () => 1, 300, null).Trait("energy"), 0.001);
        }

        [Test]
        public static void ArpitaRidesTeddyAndTheyHopAround()
        {
            var s = new Sim("arpita", "teddy");
            DesktopPet her = s.Get<DesktopPet>("arpita"), deer = s.Get<DesktopPet>("teddy");
            bool began = false;
            for (int i = 0; i < 400 && !began; i++) { began = Arpita.Start("deer", her, s.Ctx(), s.Pets); if (!began) s.Run(0.5); }
            Assert.True(began, "she sets off");
            bool bowed = false, rode = false; double high = 0, lo = 1e9, hi = -1e9;
            s.Run(32, () =>
            {
                if (!(her.Errand is DeerRide r)) return;
                bowed |= r.Now == DeerRide.Part.Bowing;
                if (r.Now != DeerRide.Part.Riding) return;
                rode = true; lo = Math.Min(lo, deer.Pos.X); hi = Math.Max(hi, deer.Pos.X); high = Math.Max(high, deer.Pos.Y - s.Shore.LandY - deer.Lane);
                Assert.Near(deer.Pos.X, her.Pos.X, 6, "she stays on his back"); Assert.True(her.Lane < deer.Lane && her.FacingRight == deer.FacingRight, "in front of him, looking where he's going");
                Assert.True(her.Pos.Y > deer.Pos.Y + 8 && her.Pos.Y < deer.Pos.Y + 22, "at saddle height");
            });
            Assert.True(bowed && rode, "he bows and off they go"); Assert.True(hi - lo > 300, "all over the meadow: " + (hi - lo)); Assert.True(high > 40, "with big leaps: " + high);
            Assert.True(!(her.Errand is DeerRide) && !(deer.Errand is Carrying), "and she gets off again");
            s.Run(2); if (her.Errand == null) Assert.Near(s.Shore.LandY + her.Lane, her.Pos.Y, 1, "with her feet on the ground");

            // Swept away in the middle of it: nobody's left hanging in the air.
            began = false;
            for (int i = 0; i < 400 && !began; i++) { began = Arpita.Start("deer", her, s.Ctx(), s.Pets); if (!began) s.Run(0.5); }
            for (int i = 0; i < 600 && !(her.Errand is DeerRide r && r.Now == DeerRide.Part.Riding); i++) s.Run(1.0 / 30);
            Assert.True(her.Errand is DeerRide, "riding again");
            deer.EndErrand(); s.Run(1); Assert.True(!(her.Errand is DeerRide), "she hops off when he's called away");
        }

        [Test]
        public static void BoopGetsATrimAndHerWoolGrowsBack()
        {
            var s = new Sim("arpita", "boop"); AnimalPlay play = s.World.Animals; string wool = "default"; double cut = 0; play.OnCut = t => cut = t;
            Action<double> run = secs => { for (double e = s.T + secs; s.T < e;) { s.Run(1.0 / 30); play.Update(1.0 / 30, s.Ctx(), s.Pets, null, (p, v) => wool = v); } };
            bool began = false;
            for (int i = 0; i < 200 && !began; i++) { began = play.Trim(s.Ctx(), s.Pets); if (!began) run(0.5); }
            Assert.True(began, "Arpita's up for it"); run(28);
            Assert.True(cut > 0, "cut"); Assert.Equal("wool_1", wool);
            play.CutAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 130; run(0.1); Assert.Equal("wool_3", wool, "two minutes on");
            play.CutAt -= 200; run(0.1); Assert.Equal("default", wool, "all grown back");
        }

        // ---------------- her family ----------------

        [Test]
        public static void EveryoneGoesToTheOtherWorldsAndBack()
        {
            var s = Everybody("zorro", "clover");
            s.Shore.SetPlace(WorldPlace.Beach);
            int changed = 0; s.Shore.PlaceChanged += () => changed++;
            foreach (var (dir, to) in new[] { (-1, WorldPlace.Arctic), (1, WorldPlace.Beach), (1, WorldPlace.Garden) })
            {
                Assert.True(s.Shore.Go(dir, s.Pets), "off to " + to);
                Assert.False(s.Shore.Go(dir, s.Pets), "not twice at once");
                double most = 0;
                for (int i = 0; i < 40 && s.Shore.Travelling; i++) { s.Shore.Update(0.1, s.Ctx(), s.Pets); most = Math.Max(most, Math.Abs(s.Shore.Shift)); }
                Assert.False(s.Shore.Travelling, "got there"); Assert.Equal(to, s.Shore.Place); Assert.Equal(0.0, s.Shore.Shift);
                Assert.True(most > s.Shore.Width * 0.9, "the scenery slid right across: " + most);
                s.Run(3);
                if (to != WorldPlace.Beach) Assert.True(s.World.Homes.TrueForAll(h => h.Kind.Kind == "sign"), "only the signpost comes along");
                Assert.True(Arpita.GoInside(s.Ctx(), 5) == null || to == WorldPlace.Beach, "the cottage is at the beach");
            }
            Assert.Equal(3, changed);
            Assert.False(s.Shore.Go(1, s.Pets), "nothing right of the garden");
            s.Shore.SetUnderwater(true); s.Run(3); Assert.False(s.Shore.Go(-1, s.Pets), "not from under the water");
            s.Shore.SetUnderwater(false); s.Run(3); Assert.True(s.Shore.Go(-1, s.Pets), "back again once we're up");
        }

        [Test]
        public static void PeopleStayOutAWhileAndInTheSnow()
        {
            var s = Everybody("zorro");
            s.Director.DayVisitRate = s.Director.NightBedtimeRate = 5;          // the animals would all be off home at once
            bool inside = false;
            s.Run(Director.PeopleSettle - 20, () => inside |= s.Pets.Any(p => p.Info.IsPerson && p.Errand is Visit));
            Assert.False(inside, "nobody went in straight after coming out");
            s.Director.DayVisitRate = s.Director.NightBedtimeRate = 0;
            s.World.Snowing = true;
            s.Run(30, () => inside |= s.Pets.Any(p => p.Info.IsPerson && p.Errand?.Kind == "shelter"));
            Assert.False(inside, "they stay out in the snow");
        }

        private static Sim Everybody(params string[] extra)
        {
            Family.Load(System.IO.File.ReadAllText(ArtFile("family.json"))); Personality.Load(System.IO.File.ReadAllText(ArtFile("personality.json")));
            var s = new Sim(new[] { "arpita", "arpit", "antra", "mama", "papa", "diya", "tierra" }.Concat(extra).ToArray());
            s.Run(6); return s;
        }
        private static string ArtFile(string name)
        {
            string d = AppDomain.CurrentDomain.BaseDirectory;
            while (d != null && !System.IO.File.Exists(System.IO.Path.Combine(d, "src/App/Art", name))) d = System.IO.Path.GetDirectoryName(d);
            return System.IO.Path.Combine(d ?? ".", "src/App/Art", name);
        }

        [Test]
        public static void TheFamilyDoesThingsTogether()
        {
            var s = Everybody("manny");
            foreach (Family.Doing d in Family.Together)
            {
                bool began = false, together = false, hid = false; int least = 99;
                for (int i = 0; i < 300 && !began; i++) { began = Family.Start(d.Key, s.Ctx(), s.Pets); if (!began) s.Run(0.5); }
                Assert.True(began, d.Key + " can't start");
                GatherPlan plan = s.Pets.Select(p => p.Errand).OfType<GatherPart>().First(g => g.Plan.What == d).Plan;
                s.Run(40, () => { if (plan.Over) return; if (plan.Together) { together = true; least = Math.Min(least, plan.Parts.Count); } hid |= plan.Fighting; });
                Assert.True(together && plan.Over, d.Key + " never happened"); Assert.True(least >= d.Min && plan.Parts.Count <= d.Max, d.Key + ": " + least);
                Assert.Equal(d.Special == "tussle", hid, d.Key); if (d.Special == "coin") Assert.True(plan.Heads != null, "the coin landed");
                foreach (string[] say in d.Say) if (say[1] != "same") foreach (string who in say[1].StartsWith("first:") ? say[1].Substring(6).Split(',') : say[1] == "lead" ? new[] { d.Lead } : say[1] == "rest" ? (d.From ?? d.Need) : new[] { say[1] })
                    Assert.True(Personality.All[who].Lines.ContainsKey(say[2]), who + " has nothing to say for " + say[2]);
                s.Run(20);
            }
        }

        [Test]
        public static void MamaChasesEverybodyButTheDogsAndCatchesNobody()
        {
            var s = Everybody("zorro", "sheldon"); DesktopPet mama = s.Get<DesktopPet>("mama"); bool began = false, ran = false, dog = false, swung = false;
            for (int i = 0; i < 300 && !began; i++) { began = Family.Anger(s.Ctx(), s.Pets, null, true); if (!began) s.Run(0.5); }
            Assert.True(began, "she's mad");
            s.Run(15, () => { ran |= s.Pets.Any(p => p.Errand is Dodge && p.Info.IsPerson); dog |= s.Get<DesktopPet>("zorro").Errand is Dodge; swung |= (mama.Errand as Rage)?.Swinging == true; });
            Assert.True(ran, "somebody runs"); Assert.True(swung, "she swings"); Assert.False(dog, "never at the dogs");
            s.Run(4); Assert.True(!(mama.Errand is Rage) && !s.Pets.Any(p => p.Errand is Dodge), "and then it's over");
            foreach (DesktopPet p in s.Pets.Where(p => p.Info.IsPerson)) Assert.True(p.Pos.X > 0 && p.Pos.X < s.Shore.Width, p.Info.Id + " is still on the screen");
        }

        [Test]
        public static void PapaPranksSomebody()
        {
            var s = Everybody(); bool began = false, boo = false;
            for (int i = 0; i < 300 && !began; i++) { began = Family.Prank(s.Ctx(), s.Pets, true); if (!began) s.Run(0.5); }
            Assert.True(began, "he has an idea");
            // Something else may interrupt him (Mama's velna, say): then he tries again.
            DesktopPet papa = s.Get<DesktopPet>("papa");
            for (int tries = 0; tries < 4 && !boo; tries++) { s.Run(30, () => boo |= papa.SpeechLine == "BOO!!"); if (!boo && !(papa.Errand is Boo)) Family.Prank(s.Ctx(), s.Pets, true); }
            Assert.True(boo, "BOO!!");
        }

        [Test]
        public static void ARocketshipTakesTierraHome()
        {
            var s = Everybody(); DesktopPet her = s.Get<DesktopPet>("tierra");
            Assert.True(Family.CallBus(her, s.Ctx(), s.Pets), "for Tierra"); var ride = (RocketRide)her.Errand; double start = her.Pos.Y; bool aboard = false, waved = false, counted = false;
            s.Run(0.1); Assert.True(ride.Bottom > start + 200, "it comes down from above");
            s.Run(12, () => { if (her.Done) return; if (ride.Call == "1...") { counted = true; aboard = ride.Hides && Math.Abs(ride.Bottom - her.Pos.Y) < 1; } waved |= s.Pets.Any(p => p.Errand is Wave); });
            Assert.True(aboard, "she's in it, on the ground: " + ride.Bottom + " " + her.Pos.Y + " " + start + " " + ride.Hides); Assert.True(counted, "3, 2, 1"); Assert.True(waved, "they wave"); Assert.True(her.Done, "off she goes");
            s = Everybody(); s.Shore.SetUnderwater(true); s.Run(12); her = s.Get<DesktopPet>("tierra");
            Assert.True(Family.CallBus(her, s.Ctx(), s.Pets), "from under water too"); s.Run(12); Assert.True(her.Done, "gone from there too");
        }

        [Test]
        public static void DiyaTakesTheirPicture()
        {
            foreach (string key in new[] { "snap_arpita", "snap_tierra", "snap_both" })
            {
                var s = Everybody(); DesktopPet diya = s.Get<DesktopPet>("diya"); bool print = false; GatherPlan plan = null;
                for (int i = 0; i < 400 && !(plan?.Together ?? false); i++)          // somebody else may get in the way (Mama's velna, say): then she tries again
                {
                    if (plan == null || plan.Over) { plan = null; if (Family.Start(key, s.Ctx(), s.Pets)) { plan = ((GatherPart)diya.Errand).Plan; Assert.True(diya.SpeechLine != null, "she calls them over"); } }
                    s.Run(0.1);
                }
                Assert.True(plan != null, key);
                Assert.True(plan.Together, key + ": they come"); Assert.Equal(key == "snap_both" ? 3 : 2, plan.Parts.Count);
                Assert.True(plan.Parts[0].Who == diya, "she stands to one side"); Assert.True(plan.Parts[1].Who.Pos.X - diya.Pos.X > 70, "with room for the shot");
                s.Run(9, () => print |= s.World.Effects.Any(e => e.Kind == key)); Assert.True(print, "and there's the print");
            }
        }

        [Test]
        public static void TheBusComesForArpitAndOnlyForHim()
        {
            var s = Everybody(); DesktopPet him = s.Get<DesktopPet>("arpit");
            Assert.False(Family.CallBus(s.Get<DesktopPet>("papa"), s.Ctx(), s.Pets), "not for Papa");
            Assert.True(Family.CallBus(him, s.Ctx(), s.Pets), "for Arpit"); var ride = (BusRide)him.Errand; double start = him.Pos.Y, high = 0; bool waved = false, seen = false;
            s.Run(0.1); Assert.True(ride.Left < 0, "it comes in from the side");
            s.Run(12, () => { if (him.Done) return; high = Math.Max(high, him.Pos.Y - start); waved |= s.Pets.Any(p => p.Errand is Wave); seen |= ride.Left > 0 && ride.Left + BusRide.W < s.Shore.Width; });
            Assert.True(him.Done, "he's gone"); Assert.True(high > 40, "up he went: " + high); Assert.True(waved, "they wave"); Assert.True(seen, "she can see all of it");
            // From under water, with a dive or a party in the middle of it, and from a swim off the beach.
            foreach (string how in new[] { "under", "dive", "surface", "party" })
            {
                s = Everybody(); if (how == "under" || how == "surface") { s.Shore.SetUnderwater(true); s.Run(12); }
                him = s.Get<DesktopPet>("arpit"); Assert.True(Family.CallBus(him, s.Ctx(), s.Pets), how); s.Run(1);
                if (how == "dive") s.Shore.SetUnderwater(true); else if (how == "surface") s.Shore.SetUnderwater(false); else if (how == "party") s.World.PartyRequested = true;
                s.Run(2); Assert.True(him.Errand is BusRide, how + ": still waiting for it");
                s.Run(8); Assert.True(him.Done, how + ": he's gone");
            }
        }

        [Test]
        public static void EightPeopleFitBesideFiveAnimals()
        {
            var st = new AppState(); var m = new SelectModel(st);
            foreach (string id in new[] { "olly", "quacky", "zorro", "bruno", "atlas", "arpita", "manny", "arpit", "antra", "mama", "papa", "diya", "tierra" }) Assert.Equal(BringOutResult.Ok, m.BringOut(id), id);
            Assert.Equal(BringOutResult.Full, m.BringOut("sheldon")); st.Sanitize(); Assert.Equal(13, st.Out.Count);
        }
    }
}
