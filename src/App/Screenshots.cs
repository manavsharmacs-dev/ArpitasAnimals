using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using ArpitaCore;
using OllyCore;

namespace ArpitaApp
{
    /// <summary>
    /// `ArpitasAnimals.exe --screenshots <folder>` renders every screen to PNG files and exits.
    /// Used by the GitHub build so the screens can be reviewed without a Windows PC.
    /// </summary>
    internal static class Screenshots
    {
        public static void Render(string dir)
        {
            Directory.CreateDirectory(dir);
            SpriteLibrary.LoadRegistry();
            Rng.Source = new Random(3);
            using (var art = new SpriteLibrary())
            {
                var state = new AppState { Selected = "quacky" };
                state.Out.Add("olly");
                state.Out.Add("bruno");
                state.Favorites.Add("zorro");
                state.Favorites.Add("quacky");
                var model = new SelectModel(state);
                var select = new MainUi(model, art);
                Shot(select, 0.1, Path.Combine(dir, "01-select.png"));
                model.Select("bruno");
                Shot(select, 0.1, Path.Combine(dir, "02-select-bruno.png"));
                model.SetFavoritesOnly(true);
                Shot(select, 0.1, Path.Combine(dir, "03-favorites-filter.png"));
                model.SetFavoritesOnly(false);
                select.OpenSettings();
                Shot(select, 0.1, Path.Combine(dir, "04-settings.png"));
                IslandPreview(art, dir);
                select.OpenPanel("olly");
                Shot(select, 0.1, Path.Combine(dir, "05-olly-controls.png"));

                // Five out: the limit message
                var full = new AppState { Selected = "zorro" };
                foreach (PetInfo p in Roster.All) full.Out.Add(p.Id);
                var fullUi = new MainUi(new SelectModel(full), art);
                fullUi.ShowToast(SelectModel.FullMessage);
                Shot(fullUi, 0.1, Path.Combine(dir, "06-all-out.png"));

                // Standalone control panel (opened from the desktop dock), Zorro out, Olly resting
                var dockState = new AppState ();
                dockState.Out.Add("zorro");
                var panel = new MainUi(new SelectModel(dockState), art, "olly");
                Shot(panel, 0.1, Path.Combine(dir, "07-dock-panel-olly.png"));

                Shot(new MainUi(new SelectModel(dockState), art, "zorro"), 0.1, Path.Combine(dir, "07b-zorro-controls.png"));
                var zorroTraits = new MainUi(new SelectModel(dockState), art, "bruno") { ShowTraits = true };
                Shot(zorroTraits, 0.1, Path.Combine(dir, "07c-bruno-personality.png"));
                var zorroLooks = new MainUi(new SelectModel(dockState), art, "zorro") { ShowLooks = true };
                Shot(zorroLooks, 0.1, Path.Combine(dir, "07d-zorro-looks.png"));
                Shot(new MainUi(new SelectModel(dockState), art, "quacky"), 0.1, Path.Combine(dir, "07e-quacky-controls.png"));
                Shot(new MainUi(new SelectModel(dockState), art, "arpita"), 0.1, Path.Combine(dir, "07f-arpita-controls.png"));
                Shot(new MainUi(new SelectModel(dockState), art, "arpita") { ShowHere = true }, 0.1, Path.Combine(dir, "07f2-arpita-here.png"));
                Shot(new MainUi(new SelectModel(new AppState { Selected = "arpita" }), art), 0.1, Path.Combine(dir, "07g-select-arpita.png"));
                Shot(new MainUi(new SelectModel(dockState), art, "manny"), 0.1, Path.Combine(dir, "07h-manav-controls.png"));
                Shot(new MainUi(new SelectModel(dockState), art, "manny") { ShowLooks = true }, 0.1, Path.Combine(dir, "07i-manav-outfits.png"));
                Shot(new MainUi(new SelectModel(new AppState { Selected = "manny" }), art), 0.1, Path.Combine(dir, "07j-select-manav.png"));
                Shot(new MainUi(new SelectModel(new AppState { Selected = "mama" }), art), 0.1, Path.Combine(dir, "07k-select-family.png"));
                foreach (string id in Family.Ids) Shot(new MainUi(new SelectModel(dockState), art, id), 0.1, Path.Combine(dir, "07l-" + id + "-controls.png"));
                Shot(new MainUi(new SelectModel(dockState), art, "mama") { ShowLooks = true }, 0.1, Path.Combine(dir, "07m-family-outfits.png"));
                foreach (string id in new[] { Family.Diya, Family.Tierra }) Shot(new MainUi(new SelectModel(dockState), art, id) { ShowLooks = true }, 0.1, Path.Combine(dir, "07n-" + id + "-outfits.png"));

                // The chat: the key page, the first hello, and a conversation
                var talk = new PetChat();
                void ChatShot(string pet, bool key, string name)
                {
                    var c = new ChatUi(talk, art, pet) { HasKey = () => key, HasText = true };
                    c.TalkTo(pet);
                    for (int i = 0; i < 40; i++) c.Tick(1 / 30.0);
                    using (var bmp = new Bitmap((int)ChatUi.W, (int)ChatUi.H, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(bmp)) { c.Paint(g); c.Paint(g); }
                        bmp.Save(Path.Combine(dir, name), ImageFormat.Png);
                    }
                }
                ChatShot("quacky", false, "50-chat-key.png");
                ChatShot("clover", true, "51-chat-hello.png");
                var wait = new System.Threading.Tasks.TaskCompletionSource<int>();
                talk.Transport = (url, key, body, line, stop) => { line("data: {\"choices\":[{\"delta\":{\"content\":\"A black hole is what's left when a huge star collapses: so much stuff squeezed into so little space that its gravity won't let anything escape, not even light.\\n\\nA simple way to picture it:\\n- Space is like a stretched blanket.\\n- The Sun makes a dip in it.\\n- A black hole makes a hole so steep that nothing can climb back out.\\n\\nShall I tell you how we photographed one?\"}}]}"); return System.Threading.Tasks.Task.FromResult(200); };
                talk.Ask("atlas", "Can you explain black holes simply?", "x").Wait();
                talk.Transport = (url, key, body, line, stop) => wait.Task;
                var going = talk.Ask("atlas", "Yes please!! And could one ever reach us?", "x");
                ChatShot("atlas", true, "52-chat-thinking.png");
                wait.SetResult(200);

                // The cottage, with made-up memories
                CottagePack memories = SampleMemories();
                void CottageShot(string name, CottagePack pack, CottageUi.Page page, DateTime day, bool night, int turn = 0)
                {
                    var c = new CottageUi(art) { Pack = pack, Showing = page, Today = () => day, Night = () => night, Look = () => Seasons.At("auto", day) };
                    c.Tick(3.3); c.Turn(turn);
                    using (var bmp = new Bitmap((int)CottageUi.W, (int)CottageUi.H, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(bmp)) c.Paint(g);
                        bmp.Save(Path.Combine(dir, name), ImageFormat.Png);
                    }
                }
                var plain = new DateTime(2026, 9, 3);
                CottageShot("60-cottage-locked.png", null, CottageUi.Page.Room, plain, false);
                CottageShot("61-cottage.png", memories, CottageUi.Page.Room, new DateTime(2026, 12, 16), true);
                CottageShot("62-cottage-party.png", memories, CottageUi.Page.Room, new DateTime(2027, 2, 2), false, 1);
                CottageShot("63-cottage-photo.png", memories, CottageUi.Page.Photo, plain, false, 1);
                CottageShot("64-cottage-letter.png", memories, CottageUi.Page.Letter, plain, false);
                CottageShot("65-cottage-days.png", memories, CottageUi.Page.Days, plain, false);

                CottageShot("66-cottage-holi.png", memories, CottageUi.Page.Room, new DateTime(2027, 3, 22), false);
                CottageShot("67-cottage-diwali.png", memories, CottageUi.Page.Room, new DateTime(2027, 10, 29), true);
                CottageShot("68-cottage-summer.png", memories, CottageUi.Page.Room, new DateTime(2027, 7, 20), true);
                CottageShot("69-cottage-halloween.png", memories, CottageUi.Page.Room, new DateTime(2027, 10, 25), true);

                // The desktop: animals on the taskbar plus the dock
                DesktopPreview(art, Path.Combine(dir, "08-desktop.png"));
                UfoPreview(art, Path.Combine(dir, "33-ufo.png"));
                WorldPreview(art, Path.Combine(dir, "34-snowy-day.png"), night: false);
                WorldPreview(art, Path.Combine(dir, "35-night.png"), night: true);
                using (Bitmap tray = TreatTray.Render(1.0, 1)) tray.Save(Path.Combine(dir, "36-treats.png"), ImageFormat.Png);

                // Atlas: his spotlight and his controls
                var atlasState = new AppState { Selected = "atlas" };
                atlasState.Out.Add("atlas");
                atlasState.Favorites.Add("atlas");
                var atlasModel = new SelectModel(atlasState);
                var atlasUi = new MainUi(atlasModel, art);
                Shot(atlasUi, 0.1, Path.Combine(dir, "09-atlas.png"));
                atlasModel.SetPetSetting("atlas", Panels.FactsSetting, "Often");
                var atlasPanel = new MainUi(atlasModel, art, "atlas");
                Shot(atlasPanel, 0.1, Path.Combine(dir, "10-atlas-controls.png"));

                // Sheldon (first registry companion), wearing his Galaxy skin
                var shState = new AppState { Selected = "sheldon" };
                shState.Out.Add("sheldon");
                shState.SettingsFor("sheldon")[Panels.SkinSetting] = "Galaxy";
                art.SkinOf = id => Panels.SkinOf(shState, id);
                var shModel = new SelectModel(shState);
                Shot(new MainUi(shModel, art), 0.1, Path.Combine(dir, "11-sheldon.png"));
                Shot(new MainUi(shModel, art, "sheldon"), 0.1, Path.Combine(dir, "12-sheldon-controls.png"));
                art.SkinOf = id => "default";

                // Bubbles (aquatic registry companion), wearing her Lavender skin
                var buState = new AppState { Selected = "bubbles" };
                buState.Out.Add("bubbles");
                buState.SettingsFor("bubbles")[Panels.SkinSetting] = "Lavender";
                art.SkinOf = id => Panels.SkinOf(buState, id);
                var buModel = new SelectModel(buState);
                Shot(new MainUi(buModel, art), 0.1, Path.Combine(dir, "13-bubbles.png"));
                Shot(new MainUi(buModel, art, "bubbles"), 0.1, Path.Combine(dir, "14-bubbles-controls.png"));
                art.SkinOf = id => "default";

                // Bandit, wearing his Midnight skin
                var baState = new AppState { Selected = "bandit" };
                baState.Out.Add("bandit");
                baState.SettingsFor("bandit")[Panels.SkinSetting] = "Midnight";
                art.SkinOf = id => Panels.SkinOf(baState, id);
                var baModel = new SelectModel(baState);
                Shot(new MainUi(baModel, art), 0.1, Path.Combine(dir, "15-bandit.png"));
                Shot(new MainUi(baModel, art, "bandit"), 0.1, Path.Combine(dir, "16-bandit-controls.png"));
                art.SkinOf = id => "default";

                // Noodle, wearing his Banana skin
                var noState = new AppState { Selected = "noodle" };
                noState.Out.Add("noodle");
                noState.SettingsFor("noodle")[Panels.SkinSetting] = "Banana";
                art.SkinOf = id => Panels.SkinOf(noState, id);
                var noModel = new SelectModel(noState);
                Shot(new MainUi(noModel, art), 0.1, Path.Combine(dir, "17-noodle.png"));
                Shot(new MainUi(noModel, art, "noodle"), 0.1, Path.Combine(dir, "18-noodle-controls.png"));
                art.SkinOf = id => "default";

                // Twix (id "mochi"), wearing her Tuxedo skin
                var moState = new AppState { Selected = "mochi" };
                moState.Out.Add("mochi");
                moState.SettingsFor("mochi")[Panels.SkinSetting] = "Tuxedo";
                art.SkinOf = id => Panels.SkinOf(moState, id);
                var moModel = new SelectModel(moState);
                Shot(new MainUi(moModel, art), 0.1, Path.Combine(dir, "19-mochi.png"));
                Shot(new MainUi(moModel, art, "mochi"), 0.1, Path.Combine(dir, "20-mochi-controls.png"));
                art.SkinOf = id => "default";

                // Gilly, wearing her Wild Type skin
                var giState = new AppState { Selected = "gilly" };
                giState.Out.Add("gilly");
                giState.SettingsFor("gilly")[Panels.SkinSetting] = "Wild Type";
                art.SkinOf = id => Panels.SkinOf(giState, id);
                var giModel = new SelectModel(giState);
                Shot(new MainUi(giModel, art), 0.1, Path.Combine(dir, "21-gilly.png"));
                Shot(new MainUi(giModel, art, "gilly"), 0.1, Path.Combine(dir, "22-gilly-controls.png"));
                art.SkinOf = id => "default";

                // Sprout, wearing her Strawberry skin
                var spState = new AppState { Selected = "sprout" };
                spState.Out.Add("sprout");
                spState.SettingsFor("sprout")[Panels.SkinSetting] = "Strawberry";
                art.SkinOf = id => Panels.SkinOf(spState, id);
                var spModel = new SelectModel(spState);
                Shot(new MainUi(spModel, art), 0.1, Path.Combine(dir, "23-sprout.png"));
                Shot(new MainUi(spModel, art, "sprout"), 0.1, Path.Combine(dir, "24-sprout-controls.png"));
                foreach (var pet in new[] { (id: "pebble", skin: "Snow", slot: 25), (id: "pudding", skin: "Chocolate", slot: 27), (id: "tater", skin: "Yuzu", slot: 29), (id: "clover", skin: "Default", slot: 31) })
                {
                    var selected = new AppState { Selected = pet.id };
                    selected.Out.Add(pet.id);
                    selected.SettingsFor(pet.id)[Panels.SkinSetting] = pet.skin;
                    art.SkinOf = id => Panels.SkinOf(selected, id);
                    var companion = new SelectModel(selected);
                    Shot(new MainUi(companion, art), 0.1, Path.Combine(dir, pet.slot + "-" + pet.id + ".png"));
                    Shot(new MainUi(companion, art, pet.id), 0.1, Path.Combine(dir, (pet.slot + 1) + "-" + pet.id + "-controls.png"));
                }
                art.SkinOf = id => "default";
            }
        }

        private static void Shot(MainUi ui, double advance, string path)
        {
            double step = 1.0 / 30;
            for (double t = 0; t < advance; t += step) ui.Tick(step);
            using (var bmp = new Bitmap((int)ui.W, (int)ui.H, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    ui.Paint(g);   // paint twice so hover/hit layout settles
                    g.Clear(Color.Transparent);
                    ui.Paint(g);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        /// <summary>The land and water as it looks on her desktop: playing, flooding, underwater, and in the snow.</summary>
        private static void IslandPreview(SpriteLibrary art, string dir)
        {
            var casts = new[]
            {
                new[] { "zorro", "bruno", "quacky", "bubbles", "pebble" },
                new[] { "mochi", "tater", "clover", "sprout", "olly" },
                new[] { "sheldon", "noodle", "bandit", "gilly", "pudding" },
                new[] { "arpita", "bubbles", "clover", "pebble", "gilly" },      // a night out at Club Arpita
                new[] { "arpita", "manny", "zorro" },      // the two of them
                new[] { "arpita", "diya", "tierra", "papa" },      // her best friends
                new[] { "arpita", "manny", "diya", "zorro", "bruno" },      // the little wonders
            };
            for (int n = 0; n < casts.Length; n++)
            {
                var world = new ArpitaCore.World { DayNightOn = true, Clock = n == 2 ? ArpitaCore.World.HalfCycle + 100 : 300, Christmas = n == 1, BirdhouseSide = n == 1 ? "left" : "right" };
                if (n == 1) world.SnowDepth = 0.9;
                if (n != 2) world.Outside = new Weather { Kind = n == 0 ? "rain" : n == 1 ? "snow" : "cloud", Degrees = n == 1 ? 28 : 61, Town = "DeKalb", AtUtc = DateTime.UtcNow };
                var shore = new Shore();
                shore.Resize(1366, 768, 48);
                var director = new Director();
                var pets = new List<DesktopPet>();
                double x = 420;
                foreach (string id in casts[n])
                {
                    PetInfo info = Roster.Find(id);
                    CompanionSpec spec = Registry.Find(id);
                    pets.Add(id == "zorro" || id == "bruno" ? new DogPet(info, art.Get(id), () => 1.0, x, null)
                        : spec?.Graph != null ? new GraphPet(info, art.Get(id), () => 1.0, x, spec) : (DesktopPet)new StandInPet(info, art.Get(id), () => 1.0, x));
                    x += 190;
                }
                var painter = new ShoreArt();
                double now = 0;
                PetContext Ctx() => new PetContext { Screen = new RectD(0, 0, 1366, 768), FloorY = shore.LandY, Cursor = new Vec(900, 420), Now = now, Pets = pets, World = world, Shore = shore };
                void Run(double secs)
                {
                    for (double end = now + secs; now < end; now += 1.0 / 30)
                    {
                        shore.Update(1.0 / 30, Ctx(), pets);
                        var c = Ctx();
                        director.Update(1.0 / 30, c, pets);
                        foreach (DesktopPet p in pets.ToArray()) p.Tick(1.0 / 30, c);
                    }
                }
                void Snap(string name)
                {
                    using (var bmp = new Bitmap(1366, 768, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(bmp))
                        {
                            using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 1366, 768), Color.FromArgb(88, 80, 140), Color.FromArgb(190, 160, 200), 90f)) g.FillRectangle(b, 0, 0, 1366, 768);
                            using (var b = new SolidBrush(Color.FromArgb(240, 240, 244))) g.FillRectangle(b, 360, 90, 640, 340);
                            painter.Paint(g, shore, world, pets, art, 0, 768);
                            using (var b = new SolidBrush(Color.FromArgb(235, 32, 32, 40))) g.FillRectangle(b, 0, 720, 1366, 48);
                            using (Bitmap d = Dock.RenderDock(art, casts[n], 1.0, null, shore.Underwater)) g.DrawImage(d, 1366 - d.Width - 16, 720 - d.Height - 8);
                        }
                        bmp.Save(Path.Combine(dir, name), ImageFormat.Png);
                    }
                }
                Run(n == 0 ? 22 : 34);
                if (n == 0) { world.Pack.Throw("ball", new Vec(1000, 420)); Run(1.2); }
                Snap((37 + n * 3) + "-island-" + n + ".png");
                if (n == 4)
                {
                    // the island through the year
                    foreach (string id in Seasons.Ids.ToArray())
                    {
                        world.Look = Seasons.Of(id, id == "holi" || id == "easter" || id == "stpatrick" ? "spring" : id == "july4" || id == "rakhi" || id == "janmashtami" || id == "ganesh" ? "summer" : id == "diwali" || id == "dussehra" || id == "karva" || id == "halloween" || id == "thanksgiving" ? "autumn" : "winter");
                        world.SnowDepth = id == "christmas" ? 0.9 : world.Look.Snow;
                        Snap("70-season-" + id + ".png");
                    }
                    world.Look = SeasonLook.Plain; world.SnowDepth = 0;
                }
                if (n == 5)
                {
                    world.Look = Seasons.Of("christmas"); world.SnowDepth = 0;
                    foreach (string key in new[] { "snap_arpita", "snap_both" })
                    {
                        GatherPlan plan = null;
                        for (int i = 0; i < 300 && !(plan?.Together ?? false); i++) { if ((plan == null || plan.Over) && Family.Start(key, Ctx(), pets)) plan = ((GatherPart)pets[1].Errand).Plan; Run(0.1); }
                        Run(4.0); Snap("83-" + key + "-a.png"); Run(3.4); Snap("83-" + key + "-b.png"); Run(8);
                    }
                    world.Look = SeasonLook.Plain; continue;
                }
                if (n == 5 + 1)
                {
                    // The little wonders, world by world.
                    world.Look = SeasonLook.Plain; world.SnowDepth = 0; world.Wonders.Garden = 6;
                    foreach (int way in new[] { 0, -1, 1, 1 })
                    {
                        if (way != 0 && shore.Go(way, pets)) Run(5);
                        if (shore.Place == WorldPlace.Beach && way == 1) continue;
                        world.Clock = 25 * 60; world.Wonders.Now("star"); if (way == 0) world.Wonders.Fireworks(6); Run(2.2); Snap("84-" + Places.Key(shore.Place) + ".png");
                        foreach (Family.Doing d in Family.Together.Where(x => x.At != null && x.When != "music").ToArray())
                        {
                            if (d.When == "puddles") { world.Clock = 300; world.Wonders.Now("rainbow"); Run(7); }
                            GatherPlan plan = null;
                            for (int i = 0; i < 20 && plan == null; i++) { if (Family.Start(d.Key, Ctx(), pets)) plan = pets.Select(p => p.Errand).OfType<GatherPart>().First().Plan; else Run(0.5); }
                            if (plan == null) continue;
                            for (int i = 0; i < 340 && !plan.Together && !plan.Over; i++) Run(0.1);
                            Run(d.Special == "castle" ? 11 : d.Key == "snowman" ? 12.2 : d.Move == "sled" || d.When != null ? 4 : 8.4); Snap("85-" + d.Key + ".png"); Run(d.Seconds);
                            world.Clock = 25 * 60;
                        }
                        if (shore.Place == WorldPlace.Garden)
                        {
                            shore.SetUnderwater(true); Run(14); Pond pond = world.Wonders.Pond; Snap("87-pond.png");
                            foreach (string[] w in Pond.ToDo)
                            {
                                pond.Click(w[0], Ctx(), pets); for (int i = 0; i < 200 && pond.Now != null && pond.T < 0; i++) Run(0.1);
                                Run(w[0] == "pond_pearl" ? 6 : w[0] == "pond_race" ? 9 : w[0] == "pond_shrine" ? 5 : w[0] == "pond_turtle" ? 24 : w[0] == "pond_dragon" ? 9 : 4); if (w[0] == "pond_lamp") for (int i = 1; i < 7; i++) pond.Click("pond_lamp" + i, Ctx(), pets);
                                Run(0.2); Snap("87-" + w[0] + ".png"); if (w[0] == "pond_dragon") { Run(5); Snap("87-pond_dragon2.png"); } pond.End(); Run(5);
                            }
                            shore.SetUnderwater(false); Run(4);
                        }
                        if (shore.Place == WorldPlace.Arctic) { shore.SetUnderwater(true); Run(14); world.Wonders.Click("chest", Ctx(), pets); Run(0.4); Snap("86-arctic-under.png"); shore.SetUnderwater(false); Run(4); }
                    }
                    continue;
                }
                if (n == 4)
                    foreach (string[] t in Manav.Together)
                    {
                        for (int i = 0; i < 300 && !Manav.Start(t[0], Ctx(), pets); i++) Run(0.5);
                        for (int i = 0; i < 300 && !((pets[1].Errand as CoupleHalf)?.Plan.Together ?? true); i++) Run(0.1);
                        Run(1.6); Snap("49-" + t[0] + ".png"); Run(12);
                    }
                shore.SetUnderwater(true);
                Run(1.0); Snap((38 + n * 3) + "-flooding-" + n + ".png");
                foreach (DesktopPet p in pets) (p.Errand as Swim)?.GoClub();
                Run(14); Snap((39 + n * 3) + "-underwater-" + n + ".png");
                if (n == 0)
                {
                    // The worlds beside the beach: halfway there, there, and under their water.
                    shore.SetUnderwater(false); Run(4);
                    foreach (int way in new[] { -1, 1, 1 })
                    {
                        if (!shore.Go(way, pets)) continue;
                        Run(1.0); Snap("80-trip-" + Places.Key(shore.Place) + way + ".png"); Run(3); Snap("81-" + Places.Key(shore.Place) + ".png");
                        if (shore.Place == WorldPlace.Beach) continue;
                        shore.SetUnderwater(true); Run(14); Snap("82-" + Places.Key(shore.Place) + "-under.png"); shore.SetUnderwater(false); Run(4);
                    }
                }
            }
        }

        /// <summary>The world: homes, hats, snow (day) or the moon (night), friends doing their thing — as a postcard.</summary>
        private static void WorldPreview(SpriteLibrary art, string path, bool night)
        {
            var world = new ArpitaCore.World { DayNightOn = true, HomesOn = true, Christmas = true, Snowing = !night };
            world.Clock = night ? ArpitaCore.World.HalfCycle + 420 : 300;
            var director = new Director();
            director.NightBedtimeRate = director.DayVisitRate = director.DogNapRate = director.GillyRideRate = 0;
            director.QuackyRideRate = director.SprayRate = director.TwixScareRate = director.TaterSoakRate = 0;
            string[] ids = night ? new[] { "zorro", "bruno", "mochi", "bubbles", "clover", "quacky", "tater" }
                                 : new[] { "zorro", "bruno", "mochi", "pebble", "tater", "bubbles", "sheldon", "gilly" };
            var pets = new List<DesktopPet>();
            double x = 120;
            foreach (string id in ids)
            {
                PetInfo info = Roster.Find(id);
                CompanionSpec spec = Registry.Find(id);
                DesktopPet p = spec?.Graph != null ? new GraphPet(info, art.Get(id), () => 1.0, x, spec) : (DesktopPet)new StandInPet(info, art.Get(id), () => 1.0, x);
                pets.Add(p);
                x += 150;
            }
            var screen = new RectD(0, 0, 1366, 768);
            PetContext Ctx(double t) => new PetContext { Screen = screen, FloorY = 48, Cursor = new Vec(683, 400), Now = t, Pets = pets, World = world };
            double now = 0;
            void Run(double secs) { for (double end = now + secs; now < end; now += 1.0 / 30) { var c = Ctx(now); director.Update(1.0 / 30, c, pets); foreach (DesktopPet p in pets.ToArray()) p.Tick(1.0 / 30, c); } }
            Run(1);
            if (night)
            {
                foreach (DesktopPet p in pets) if (p.Info.Id != "zorro" && p.Info.Id != "bruno" && p.Info.Id != "quacky") p.Give(Director.HomeVisit(p, Ctx(now), true));
                Director.DogNap(pets[0], pets[1], Ctx(now));
                var arpa = (GraphPet)pets.First(p => p.Info.Id == "clover");
                arpa.EndErrand();
                arpa.Trigger("float");
                Run(0.5);
                pets.First(p => p.Info.Id == "quacky").Give(new Ride(arpa, 999, new[] { "sit" }, true, () => true));
                Run(9);
            }
            else
            {
                Run(12);
                pets.First(p => p.Info.Id == "gilly").Give(new Ride(pets.First(p => p.Info.Id == "sheldon"), 999, new[] { "rest" }, false, () => true));
                world.DropTreat("fish", 800, 49);
                Run(4);
                world.Hearts(500, 120, 4);
                Run(0.4);
            }
            using (Bitmap card = Postcard.Render(world, pets, art, screen, 48, new DateTime(2026, 12, 24, night ? 21 : 10, 30, 0)))
                card.Save(path, ImageFormat.Png);
        }

        /// <summary>Arpa's UFO mode: the saucer beaming her up out of the water while Manny swims below.</summary>
        private static void UfoPreview(SpriteLibrary art, string path)
        {
            const int w = 900, h = 520, taskbar = 48;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(40, 96, 160), Color.FromArgb(120, 170, 220), 90f))
                    g.FillRectangle(b, 0, 0, w, h);
                using (var b = new SolidBrush(Color.FromArgb(235, 32, 32, 40))) g.FillRectangle(b, 0, h - taskbar, w, taskbar);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;

                double floor = h - taskbar;
                Action<string, string, double, double, double, bool> draw = (id, clip, x, baseY, at, face) =>
                {
                    PetInfo info = Roster.Find(id);
                    SpriteSet set = art.Get(id);
                    Frame f = art.Oriented(set.Get(clip).At(at), face);
                    double sc = info.DesktopScale;
                    float left = (float)(x - set.Anchor(f, face) * sc);
                    float top = (float)(baseY - (set.GroundRow + 1) * sc);
                    g.DrawImage(art.Raw(f), new RectangleF(left, top, (float)(f.W * sc), (float)(f.H * sc)));
                };
                draw("bubbles", "swim", 660, floor + 6, 0.3, false);

                double cowX = 360, cowBase = floor - 170;
                int s = 3, saucerY = 70;
                int beamPx = (int)((cowBase + 20 - saucerY) / s) - (Ufo.SaucerH - Ufo.CenterY);
                using (Bitmap u = Ufo.Render(beamPx, s, 1.3, out int uw, out int _))
                    g.DrawImage(u, (float)(cowX - uw * s / 2), saucerY - Ufo.CenterY * s);
                draw("clover", "abducted", cowX, cowBase, 0.5, true);
                bmp.Save(path, ImageFormat.Png);
            }
        }

        /// <summary>A fake desktop with the animals walking on the taskbar and the dock.</summary>
        private static CottagePack SampleMemories()
        {
            var p = new CottagePack { Letter = "Dear you,\n\nThis is where the letter goes. It's only here to see how it looks on the page, so it says nothing much.\n\n" + string.Join(" ", Enumerable.Repeat("Another line about nothing in particular.", 22)) + "\n\nYours" };
            foreach (int[] size in new[] { new[] { 800, 600, 2025, 8, 21 }, new[] { 450, 800, 2026, 5, 21 } })
                using (var b = new Bitmap(size[0], size[1]))
                using (Graphics g = Graphics.FromImage(b))
                using (var m = new MemoryStream())
                {
                    g.Clear(Color.SteelBlue); g.FillEllipse(Brushes.Gold, 60, 60, 160, 160); g.FillRectangle(Brushes.SeaGreen, 0, size[1] * 2 / 3, size[0], size[1]);
                    b.Save(m, ImageFormat.Jpeg);
                    p.Photos.Add(new CottagePhoto { Jpeg = m.ToArray(), Taken = new DateTime(size[2], size[3], size[4]) });
                }
            foreach (var d in new[] { ("anniversary", "Our anniversary", new DateTime(2025, 2, 2)), ("met", "The day we met", new DateTime(2024, 10, 5)), ("birthday-her", "Your birthday", new DateTime(2000, 5, 6)), ("birthday-him", "Manav's birthday", new DateTime(2000, 7, 8)) })
                p.Days.Add(new SpecialDay { Kind = d.Item1, Name = d.Item2, Date = d.Item3 });
            return p;
        }

        private static void DesktopPreview(SpriteLibrary art, string path)
        {
            const int w = 1366, h = 768, taskbar = 48;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Theme.Setup(g);
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(40, 96, 160), Color.FromArgb(120, 170, 220), 90f))
                    g.FillRectangle(b, 0, 0, w, h);
                using (var b = new SolidBrush(Color.FromArgb(235, 32, 32, 40))) g.FillRectangle(b, 0, h - taskbar, w, taskbar);
                // A pretend app window
                using (var b = new SolidBrush(Color.FromArgb(245, 245, 248))) g.FillRectangle(b, 300, 230, 640, 330);
                using (var b = new SolidBrush(Color.FromArgb(225, 225, 232))) g.FillRectangle(b, 300, 230, 640, 36);

                var ctx = new PetContext { Screen = new RectD(0, 0, w, h), FloorY = taskbar };
                string[] ids = { "olly", "zorro", "quacky", "bruno", "atlas" };
                double[] xs = { 160, 520, 690, 980, 800 };
                double[] baseY = { h - taskbar, h - taskbar, h - taskbar, h - taskbar, 230 };   // Atlas perches on the window
                string[] clips = { "idle", "run", "fly", "walk", "talk" };
                bool[] facing = { true, true, true, false, false };
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                for (int i = 0; i < ids.Length; i++)
                {
                    PetInfo info = Roster.Find(ids[i]);
                    SpriteSet set = art.Get(ids[i]);
                    Frame f = art.Oriented(set.Get(clips[i]).At(0.1), facing[i]);
                    double scale = info.DesktopScale;
                    float left = (float)(xs[i] - set.Anchor(f, facing[i]) * scale);
                    float top = (float)(baseY[i] - (set.GroundRow + 1) * scale);
                    g.DrawImage(art.Raw(f), new RectangleF(left, top, (float)(f.W * scale), (float)(f.H * scale)));
                    if (ids[i] == "atlas")
                    {
                        int[] ob = f.OpaqueBounds();
                        float head = top + (float)(ob[1] * scale);
                        using (Bitmap bub = Bubble.Render("Owl fact!", FactLibrary.Owls[2], 1.0, true, -1))
                            g.DrawImage(bub, (float)(xs[i] - bub.Width / 2), head - bub.Height - 2);
                    }
                }
                using (Bitmap dock = Dock.RenderDock(art, new[] { "olly", "zorro", "quacky", "bruno", "atlas" }, 1.0, null))
                    g.DrawImage(dock, w - dock.Width - 16, h - taskbar - dock.Height - 12);
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}
