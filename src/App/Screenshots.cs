using System;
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

                // The desktop: animals on the taskbar plus the dock
                DesktopPreview(art, Path.Combine(dir, "08-desktop.png"));
                UfoPreview(art, Path.Combine(dir, "33-ufo.png"));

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

        /// <summary>Arpa's UFO mode: the saucer beaming her up out of the water while Manav swims below.</summary>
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
