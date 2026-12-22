using System;
using System.Collections.Generic;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    public static class StateTests
    {
        [Test]
        public static void StateRoundTripsThroughJson()
        {
            var s = new AppState
            {
                Welcomed = true, FavoritesOnly = true, Selected = "bruno",
                AlwaysOnTop = false, BatterySaver = true, ShowDock = false, StartWithWindows = false,
                DockX = 1200, DockY = 700,
            };
            s.Out.AddRange(new[] { "zorro", "quacky" });
            s.Favorites.Add("bruno");
            s.Sizes["olly"] = 1.4;
            s.SettingsFor("olly")["spots"] = new List<object> { 1.0, 2.0 };

            AppState t = AppState.FromJson(s.ToJson());
            Assert.True(t.Welcomed);
            Assert.True(t.FavoritesOnly);
            Assert.Equal("bruno", t.Selected);
            Assert.False(t.AlwaysOnTop);
            Assert.True(t.BatterySaver);
            Assert.False(t.ShowDock);
            Assert.False(t.StartWithWindows);
            Assert.Equal(1200, t.DockX.Value);
            Assert.Equal("zorro,quacky", string.Join(",", t.Out));
            Assert.Equal("bruno", string.Join(",", t.Favorites));
            Assert.Near(1.4, t.SizeOf("olly"), 1e-9);
            Assert.True(t.PetSettings.ContainsKey("olly"));
        }

        [Test]
        public static void BrokenOrHandEditedStateIsCleanedUp()
        {
            AppState t = AppState.FromJson("{\"out\":[\"olly\",\"olly\",\"dragon\",\"zorro\"],\"favorites\":[\"nope\"],\"selected\":\"ghost\",\"sizes\":{\"olly\":99}}");
            Assert.Equal("olly,zorro", string.Join(",", t.Out));
            Assert.Equal(0, t.Favorites.Count);
            Assert.Equal("olly", t.Selected);
            Assert.Near(AppState.MaxSize, t.SizeOf("olly"), 1e-9);

            AppState empty = AppState.FromJson("this is not json");
            Assert.False(empty.Welcomed);
            Assert.Equal(0, empty.Out.Count);
        }

        [Test]
        public static void FreshStateStartsUnwelcomed()
        {
            var s = new AppState();
            Assert.False(s.Welcomed);
            Assert.True(s.StartWithWindows);
            Assert.True(s.HideInFullscreen);
            Assert.True(s.ShowDock);
        }
    }

    public static class SelectTests
    {
        /// <summary>Adds pretend animals (like the future 15) for the duration of a test.</summary>
        private static void WithExtraAnimals(int n, Action body)
        {
            var extra = new List<PetInfo>();
            for (int i = 0; i < n; i++)
                extra.Add(new PetInfo { Id = "test" + i, Name = "Test " + i, Species = "Test", Bio = "", Stats = new[] { 3, 3, 3, 3, 3 }, Tags = new string[0] });
            Roster.All.AddRange(extra);
            try { body(); }
            finally { foreach (var p in extra) Roster.All.Remove(p); }
        }

        [Test]
        public static void RosterHasAllAnimalsAndGrowsToFitThem()
        {
            Assert.Equal("olly,quacky,zorro,bruno,atlas,sheldon,bubbles,bandit,noodle,mochi,gilly,sprout,pebble,pudding,tater,clover,inky,boop,teddy,arpita,manny,arpit,antra,mama,papa,diya,tierra", string.Join(",", Roster.All.Select(p => p.Id)));
            var m = new SelectModel(new AppState());
            PetInfo[] slots = m.Slots();
            Assert.Equal(24, slots.Length);                       // always at least four free places
            Assert.Equal(19, slots.Count(p => p != null));
            Assert.True(slots.All(p => p == null || !p.IsPerson), "people aren't among the animals");
            m.ShowPage(true);                                     // the people have their own page
            Assert.Equal("arpita,manny,arpit,antra,mama,papa,diya,tierra", string.Join(",", m.Slots().Where(p => p != null).Select(p => p.Id)));
            Assert.Equal(12, m.Slots().Length);       // eight of them and four open spots
            Assert.True(new SelectModel(new AppState { Selected = "arpita" }).People, "opens on the page of whoever is selected");
            foreach (PetInfo p in Roster.All) Assert.Equal(5, p.Stats.Length, p.Id);
        }

        [Test]
        public static void FavoritesComeFirstAndCanBeFiltered()
        {
            var m = new SelectModel(new AppState());
            int changes = 0;
            m.Changed += () => changes++;
            m.ToggleFavorite("bruno");
            m.ToggleFavorite("quacky");
            Assert.Equal("quacky,bruno,olly,zorro,atlas,sheldon,bubbles,bandit,noodle,mochi,gilly,sprout,pebble,pudding,tater,clover,inky,boop,teddy", string.Join(",", m.Slots().Where(p => p != null).Select(p => p.Id)));
            m.SetFavoritesOnly(true);
            Assert.Equal("quacky,bruno", string.Join(",", m.Slots().Where(p => p != null).Select(p => p.Id)));
            m.ToggleFavorite("bruno");   // un-heart
            Assert.Equal("quacky", string.Join(",", m.Slots().Where(p => p != null).Select(p => p.Id)));
            Assert.Equal(4, changes);
        }

        [Test]
        public static void AtMostFiveAnimalsCanBeOut()
        {
            WithExtraAnimals(4, () =>
            {
                var m = new SelectModel(new AppState());
                var events = new List<string>();
                m.OutChanged += (id, o) => events.Add(id + (o ? "+" : "-"));
                foreach (string id in new[] { "olly", "quacky", "zorro", "bruno", "test0" })
                    Assert.Equal(BringOutResult.Ok, m.BringOut(id), id);
                Assert.True(m.IsFull);
                Assert.Equal(BringOutResult.Full, m.BringOut("test1"));
                Assert.Equal(BringOutResult.AlreadyOut, m.BringOut("olly"));
                Assert.Equal(BringOutResult.Unknown, m.BringOut("dragon"));
                Assert.Equal(5, m.OutCount);
                Assert.True(m.PutAway("zorro"));
                Assert.False(m.PutAway("zorro"));
                Assert.Equal(BringOutResult.Ok, m.BringOut("test1"));
                Assert.Equal(7, events.Count);
                Assert.Contains("5", SelectModel.FullMessage);
            });
        }

        [Test]
        public static void BringEveryoneOutPrefersFavoritesAndStopsAtFive()
        {
            WithExtraAnimals(6, () =>
            {
                var s = new AppState();
                s.Favorites.AddRange(new[] { "test5", "test4" });
                var m = new SelectModel(s);
                Assert.Equal(5, m.BringEveryoneOut());
                Assert.True(s.Out.Contains("test5") && s.Out.Contains("test4"), string.Join(",", s.Out));
                Assert.Equal(0, m.BringEveryoneOut());
                Assert.Equal(5, m.PutEveryoneAway());
                Assert.Equal(0, s.Out.Count);
            });
        }

        [Test]
        public static void SizesAreClamped()
        {
            var m = new SelectModel(new AppState());
            m.SetSize("olly", 5);
            Assert.Near(AppState.MaxSize, m.State.SizeOf("olly"), 1e-9);
            m.SetSize("olly", 0.1);
            Assert.Near(AppState.MinSize, m.State.SizeOf("olly"), 1e-9);
            Assert.Near(1.0, m.State.SizeOf("bruno"), 1e-9);
        }

        [Test]
        public static void EveryAnimalHasControlsAndNothingIsComingSoon()
        {
            foreach (PetInfo p in Roster.All)
            {
                List<PanelItem> items = Panels.For(p);
                Assert.True(items.Any(i => i.Kind == PanelItemKind.Size), p.Id + " size");
                Assert.True(items.Any(i => i.Key == Panels.CallOver && i.NeedsOut), p.Id + " call");
                Assert.True(items.Count >= 4, p.Id);
            }
            Assert.True(Panels.For(Roster.Find("olly")).All(i => !i.ComingSoon));
        }
    }

    public static class PetTests
    {
        private static PetContext World(List<DesktopPet> pets, double now = 0) => new PetContext
        {
            Screen = new RectD(0, 0, 1366, 768),
            FloorY = 40,
            Cursor = new Vec(683, 400),
            Now = now,
            Pets = pets,
        };

        private static StandInPet Make(string id, double x, SpriteSet art = null) =>
            new StandInPet(Roster.Find(id), art ?? Art.Olly(), () => 1.0, x);

        private static void Run(List<DesktopPet> pets, double seconds, Action<PetContext> each = null)
        {
            double t = 0;
            while (t < seconds)
            {
                var ctx = World(pets, t);
                foreach (DesktopPet p in pets.ToArray()) p.Update(1.0 / 30, ctx);
                each?.Invoke(ctx);
                t += 1.0 / 30;
            }
        }

        [Test]
        public static void ArtLoadsForOllyAndQuacky()
        {
            SpriteSet o = Art.Olly(), q = Art.Quacky();
            foreach (string clip in new[] { "idle", "walk", "run", "sleep" })
            {
                Assert.True(o.Get(clip).Frames.Length > 0, "olly " + clip);
                Assert.True(q.Get(clip).Frames.Length > 0, "quacky " + clip);
            }
            Assert.True(q.Has("fly"));
            Assert.True(o.Get("idle").At(0).OpaqueBounds()[2] > 10);
        }

        [Test]
        public static void AnimalsLandOnTheTaskbarAndStayOnScreen()
        {
            var pets = new List<DesktopPet> { Make("olly", 100), Make("zorro", 700), Make("bruno", 1250), Make("quacky", 400, Art.Quacky()) };
            bool landed = false;
            Run(pets, 120, ctx =>
            {
                foreach (DesktopPet p in pets)
                {
                    Assert.True(p.Pos.X >= -1 && p.Pos.X <= 1367, p.Info.Id + " x=" + p.Pos.X);
                    Assert.True(p.Pos.Y >= ctx.FloorY - 0.01, p.Info.Id + " below floor");
                    Assert.False(double.IsNaN(p.Pos.X) || double.IsNaN(p.Pos.Y));
                    Assert.False(p.Done);
                }
                if (ctx.Now > 3) landed = pets.All(p => p.Activity != PetActivity.Arriving);
            });
            Assert.True(landed, "everyone finished arriving");
            Assert.True(pets.All(p => Math.Abs(p.Pos.Y - 40) < 30), "near the floor");
        }

        [Test]
        public static void DogsChaseTheDuckAndTheDuckRunsAway()
        {
            var zorro = Make("zorro", 500);
            var duck = Make("quacky", 650, Art.Quacky());
            var pets = new List<DesktopPet> { zorro, duck };
            bool chased = false, fled = false;
            Run(pets, 300, ctx =>
            {
                if (zorro.Activity == PetActivity.Chasing) chased = true;
                if (duck.Activity == PetActivity.Fleeing) fled = true;
            });
            Assert.True(chased, "Zorro chased Quacky at least once in 5 minutes");
            Assert.True(fled, "Quacky ran away at least once");
        }

        [Test]
        public static void ComeHereWalksToTheCursor()
        {
            var olly = Make("olly", 100);
            var pets = new List<DesktopPet> { olly };
            Run(pets, 2);
            olly.CallTo(900);
            Assert.Equal(PetActivity.Coming, olly.Activity);
            Assert.True(olly.WantsFastTicks);
            Run(pets, 12);
            Assert.Near(900, olly.Pos.X, 60);
        }

        [Test]
        public static void PuttingAwayRunsOffScreenThenFinishes()
        {
            var bruno = Make("bruno", 1200);
            var pets = new List<DesktopPet> { bruno };
            Run(pets, 2);
            bruno.Leave(World(pets));
            Assert.Equal(PetActivity.Leaving, bruno.Activity);
            Run(pets, 20);
            Assert.True(bruno.Done, "left the screen");
        }

        [Test]
        public static void IdleAnimalsLetTheAppSlowDown()
        {
            Assert.Equal(Scheduler.PausedMs, Scheduler.IntervalMs(false, false, false, false));
            Assert.Equal(Scheduler.PausedMs, Scheduler.IntervalMs(true, true, true, false));
            Assert.Equal(Scheduler.IdleMs, Scheduler.IntervalMs(true, false, false, false));
            Assert.Equal(Scheduler.FastMs, Scheduler.IntervalMs(true, true, false, false));
            Assert.Equal(Scheduler.BatteryFastMs, Scheduler.IntervalMs(true, true, false, true));

            // A sleepy animal should spend a good share of its time not moving.
            var bruno = Make("bruno", 600);
            var pets = new List<DesktopPet> { bruno };
            int slow = 0, total = 0;
            Run(pets, 600, ctx => { total++; if (!bruno.WantsFastTicks) slow++; });
            Assert.True(slow > total / 2, "Bruno idle " + slow + "/" + total);
        }
    }
}
