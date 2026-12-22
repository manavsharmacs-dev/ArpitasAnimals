using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using ArpitaApp.Mancade;

internal static class Program
{
    private sealed class Game : IArcadeGame
    {
        public int Updates, Renders, Disposals;
        public bool Finished { get; set; }
        public ArcadeInput LastInput;
        public ArcadeResult Result => new ArcadeResult("test", 42);
        public void Initialize(ArcadeAssets assets)
        {
            Check(assets.Load("../missing") == null, "Asset name validation");
        }
        public void Update(double seconds, ArcadeInput input)
        {
            Check(seconds >= 0 && seconds <= 0.05, "Frame delta");
            Updates++; LastInput = input;
        }
        public void Render(Graphics graphics)
        {
            Check(!graphics.IsVisible(20, 370), "Game cannot paint host controls");
            Renders++;
            graphics.FillRectangle(Brushes.Black, 0, 0, 10, 10);
        }
        public void Dispose() { Disposals++; }
    }

    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
    }

    private static void PumpUntil(Func<bool> done)
    {
        var clock = Stopwatch.StartNew();
        while (!done())
        {
            if (clock.ElapsedMilliseconds > 6000) throw new TimeoutException();
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    [STAThread]
    private static int Main()
    {
        try
        {
            CheckEmbeddedArt();
            CheckCottageDoor();
            CheckCatalog();
            Game current = null;
            int saves = 0;
            var scores = new ArcadeScores();
            var entries = new[] { new ArcadeEntry("test", "Test", () => current = new Game()) };
            var prefs = new ArcadePreferences();
            prefs.Set("reducedMotion", true);
            prefs.Set("seen-test", true);
            using (var window = new ArcadeWindow(SystemIcons.Application, entries, scores, s => saves++, prefs))
            {
                window.Show();
                PumpUntil(() => State(window) == "Menu");
                window.HandleKey(Keys.M); // Keep the smoke test silent.
                window.HandleKey(Keys.Enter);
                Game first = current;
                Check(first != null, "Start");
                window.HandleKey(Keys.Enter); // A held menu key must not trigger gameplay.
                PumpUntil(() => first.Updates > 0);
                Check(first.LastInput.Pressed == ArcadeAction.None, "Menu input isolation");
                window.HandleKey(Keys.Space);
                PumpUntil(() => first.LastInput.Pressed == ArcadeAction.Primary);
                using (var image = new Bitmap(window.Width, window.Height)) window.DrawToBitmap(image, window.ClientRectangle);
                Check(first.Renders > 0, "Render");
                window.HandleKey(Keys.P);
                Check(State(window) == "Paused", "Pause");
                int updates = first.Updates;
                Application.DoEvents();
                Check(first.Updates == updates, "Paused update");
                window.HandleKey(Keys.R);
                Game second = current;
                Check(second != first && first.Disposals == 1, "Restart cleanup");
                window.HandleKey(Keys.Left);
                window.AdvanceFrame(0.016);
                Check(second.LastInput.Held == ArcadeAction.Left, "Hold before focus loss");
                typeof(ArcadeWindow).GetMethod("OnDeactivate", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(window, new object[] { EventArgs.Empty });
                Check(State(window) == "Paused", "Focus loss pauses");
                window.HandleKey(Keys.Space);
                Check(State(window) == "Playing", "Resume");
                window.AdvanceFrame(0.016);
                Check(second.LastInput.Held == ArcadeAction.None && second.LastInput.Pressed == ArcadeAction.None, "Focus loss clears holds");
                Check(saves == 0 && scores.Best("test") == 0, "No score saved before finish");
                second.Finished = true;
                PumpUntil(() => State(window) == "Results");
                Check(second.Disposals == 1 && saves == 1 && scores.Best("test") == 42, "Results and score");
                window.HandleKey(Keys.Escape);
                Check(State(window) == "Menu", "Return to selection");
                window.Close();
            }
            Console.WriteLine("Mancade Windows host smoke test passed.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void CheckEmbeddedArt()
    {
        using (var assets = new ArcadeAssets())
            foreach (string key in new[] { "cabinet-idle", "cabinet-glow", "cabinet-hover", "cabinet-activated",
                                           "arpa", "arpa-down", "arpa-hit", "reed-body", "reed-cap-top", "reed-cap-bottom",
                                           "olly-catch", "olly-hurt", "mama-bonked", "papa-bonked", "hole-back", "hole-front", "olly", "banana", "coconut", "papa", "mama", "cabinet-return", "heart-full", "heart-empty", "padlock", "card-9slice" })
                Check(assets.Load(key) != null, "Embedded Mancade art " + key);
    }

    private static void CheckCottageDoor()
    {
        ArpitaApp.SpriteLibrary.LoadRegistry();
        using (var art = new ArpitaApp.SpriteLibrary())
        using (var cottage = new ArpitaApp.CottageWindow(art, SystemIcons.Application, () => false, () => ArpitaCore.SeasonLook.Plain))
        {
            var ui = (ArpitaApp.CottageUi)typeof(ArpitaApp.CottageWindow)
                .GetField("ui", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(cottage);
            ui.Pack = new ArpitaCore.CottagePack();
            cottage.Open();
            cottage.Refresh();
            var bounds = cottage.Bounds;
            var cabinet = new PointF(Cabinet.Bounds.X + 20, Cabinet.Bounds.Y + 20);
            Check(ui.Clickable(cabinet), "Unlocked cabinet hit area");
            bool entered = false;
            using (var closeDialog = new System.Windows.Forms.Timer { Interval = 25 })
            {
                closeDialog.Tick += (sender, args) =>
                {
                    foreach (Form form in Application.OpenForms)
                    {
                        if (!(form is ArcadeWindow arcade)) continue;
                        entered = arcade.Owner == cottage;
                        closeDialog.Stop();
                        arcade.HandleKey(Keys.Escape);
                        break;
                    }
                };
                closeDialog.Start();
                ui.MouseDown(cabinet);
                ui.MouseUp(cabinet);
                PumpUntil(() => !closeDialog.Enabled && ui.CabinetClip == "return");
            }
            Check(entered && cottage.Visible && cottage.Enabled && cottage.Bounds == bounds && ui.Showing == ArpitaApp.CottageUi.Page.Room,
                  "Return to the same unlocked cottage");
        }
    }

    private static void Tap(ArcadeWindow window, Keys key)
    {
        window.HandleKey(key);
        typeof(ArcadeWindow).GetMethod("OnKeyUp", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(window, new object[] { new KeyEventArgs(key) });
    }

    private static void CheckCatalog()
    {
        string[] ids = { "flappy-quacky", "banana-drop", "whack-a-papa" };
        Check(ArcadeCatalog.Entries[0].Name == "Floppy Cow", "Floppy Cow replaces Flappy Quacky");
        Check(ArcadeCatalog.Entries.Count == 6, "Six menu slots");
        var stored = new ArpitaCore.AppState();
        var prefs = new ArcadePreferences(stored.SettingsFor("arcade"));
        using (var window = new ArcadeWindow(SystemIcons.Application, scores: new ArcadeScores(), save: scores => { }, preferences: prefs))
        {
            window.Show();
            PumpUntil(() => State(window) == "Menu");
            Tap(window, Keys.M);
            Tap(window, Keys.T);
            Check(new ArcadePreferences(ArpitaCore.AppState.FromJson(stored.ToJson()).SettingsFor("arcade")).Reduced, "Reduced motion persists");
            // An initial WinForms mouse move can focus any card under the runner's pointer.
            // Hover the first card at logical (128,112) before exercising keyboard navigation.
            float scale = Math.Min(window.ClientSize.Width / 640f, window.ClientSize.Height / 400f);
            int x = (int)((window.ClientSize.Width - 640 * scale) / 2 + 128 * scale);
            int y = (int)((window.ClientSize.Height - 400 * scale) / 2 + 112 * scale);
            typeof(ArcadeWindow).GetMethod("OnMouseMove", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(window, new object[] { new MouseEventArgs(MouseButtons.None, 0, x, y, 0) });
            Tap(window, Keys.Down);
            for (int i = 3; i < 6; i++)
            {
                Check(ArcadeCatalog.Entries[i].Create == null, "Locked catalog slot");
                Tap(window, Keys.Enter);
                Check(State(window) == "Menu", "Locked card stays on menu");
                Tap(window, Keys.Tab);
            }
            for (int i = 0; i < ids.Length; i++)
            {
                var entry = ArcadeCatalog.Entries[i];
                Check(entry.Id == ids[i] && entry.Create != null, "Catalog factory " + ids[i]);
                if (i > 0) Tap(window, Keys.Right);
                Tap(window, Keys.Enter);
                Check(State(window) == "Help", "Instant first visit instructions");
                Tap(window, Keys.Enter);
                var gameField = typeof(ArcadeWindow).GetField("game", BindingFlags.Instance | BindingFlags.NonPublic);
                var first = (IArcadeGame)gameField.GetValue(window);
                if (i == 0) Check(first is FloppyCowGame, "Factory creates Floppy Cow");
                Check(first != null && first.Result.GameId == entry.Id, "Started " + entry.Id);
                Tap(window, Keys.P);
                Check(State(window) == "Paused", "Pause " + entry.Id);
                Tap(window, Keys.P);
                Check(State(window) == "Playing", "Resume " + entry.Id);
                Tap(window, Keys.P);
                Tap(window, Keys.R);
                Check(gameField.GetValue(window) != first && State(window) == "Playing", "Fresh restart " + entry.Id);
                Tap(window, Keys.Space);
                window.AdvanceFrame(0.016);
                window.Refresh();
                if (entry.Id == "whack-a-papa")
                {
                    var whack = (WhackAPapaGame)gameField.GetValue(window);
                    var sim = (ArpitaCore.Mancade.WhackAPapaSim)typeof(WhackAPapaGame)
                        .GetField("sim", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(whack);
                    sim.DebugSetLane(2, ArpitaCore.Mancade.WhackAPapaSim.Who.Papa, ArpitaCore.Mancade.WhackAPapaSim.LanePhase.Active, 0, 1);
                    window.ClientSize = new Size(960, 500);
                    // Logical (500, 200), with a 1.25x viewport and 80px left letterbox.
                    typeof(ArcadeWindow).GetMethod("OnMouseClick", BindingFlags.Instance | BindingFlags.NonPublic)
                        .Invoke(window, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 705, 250, 0) });
                    window.AdvanceFrame(0.016);
                    Check(sim.FocusLane == 2 && sim.PapaHits == 1, "Click hits the visible lane");
                }
                for (int frame = 0; frame < 100000 && State(window) == "Playing"; frame++) window.AdvanceFrame(0.05);
                Check(State(window) == "Results", "Round completed " + entry.Id);
                Tap(window, Keys.Escape);
                Check(State(window) == "Menu", "Results to menu " + entry.Id);
            }
            Tap(window, Keys.Escape);
            Check(!window.Visible, "Exit");
        }
    }

    private static string State(ArcadeWindow window) => typeof(ArcadeWindow)
        .GetField("state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window).ToString();
}
