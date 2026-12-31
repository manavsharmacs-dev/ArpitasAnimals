using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ArpitaCore;
using Json = OllyCore.Json;
using Microsoft.Win32;

namespace ArpitaApp
{
    /// <summary>
    /// Owns everything: saved state, the select screen, the per-animal control panel,
    /// the desktop animals, the little dock of faces, and the tray icon.
    /// </summary>
    internal sealed class AppController : ApplicationContext
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "ArpitasAnimals";

        private readonly AppState state;
        private readonly SelectModel model;
        private readonly SpriteLibrary art = new SpriteLibrary();
        private readonly Icon icon;
        private readonly Engine engine;
        private readonly Dock dock;
        private readonly TreatTray treats;
        private readonly NotifyIcon tray;
        private readonly MainUi mainUi, panelUi;
        private readonly UiWindow mainWin, panelWin;
        private readonly Timer saveTimer = new Timer { Interval = 700 };
        private readonly Timer housekeeping = new Timer { Interval = 3000 };
        private readonly Timer specialDays = new Timer { Interval = 25000 };
        private ToolStripMenuItem pauseItem, diveItem;
        private bool paused;
        private ChatWindow chat;
        private CottageWindow cottage;

        public AppController(bool startup)
        {
            state = Store.Load();
            model = new SelectModel(state);
            art.SkinOf = id => Panels.SkinOf(state, id);
            icon = MakeIcon();

            // ---- Windows ----
            mainUi = new MainUi(model, art);
            mainWin = new UiWindow(mainUi, "Arpita's Animals", true, icon);
            mainUi.Minimize = () => mainWin.WindowState = FormWindowState.Minimized;
            mainUi.Close = () => mainWin.Hide();
            mainUi.PetAction = OnPetAction;
            mainUi.SettingsChanged = OnSettingsChanged;
            mainUi.TownClicked = ChooseTown;

            mainUi.Dive = ToggleDive;
            mainUi.IsUnderwater = () => engine != null && engine.Underwater;

            panelUi = new MainUi(model, art, Roster.All[0].Id);
            panelWin = new UiWindow(panelUi, "Animal controls", false, icon);
            panelWin.TopMost = true;
            panelUi.Close = () => panelWin.Hide();
            panelUi.PetAction = OnPetAction;
            panelUi.SettingsChanged = OnSettingsChanged;

            // ---- Desktop ----
            engine = new Engine(state, art);
            engine.OpenAnimal += id => ShowMain(id);
            engine.OpenControls += id => ShowPanel(id, Cursor.Position);
            engine.OpenChat += ShowChat;
            engine.OpenCottage += ShowCottage;
            engine.PutAwayRequested += id => model.PutAway(id);
            engine.StateDirty += SaveSoon;
            engine.ViewChanged += OnViewChanged;

            dock = new Dock(art, () => engine.Dpi);
            if (state.DockX.HasValue && state.DockY.HasValue) dock.SetPosition(new Point(state.DockX.Value, state.DockY.Value));
            dock.OpenMain += () => ShowMain(null);
            dock.OpenPanel += id => ShowPanel(id, Cursor.Position);
            dock.Moved += p => { state.DockX = p.X; state.DockY = p.Y; SaveSoon(); treats.Hide(); };

            // Treats, Party!, Postcard
            treats = new TreatTray(() => engine.Dpi);
            treats.Dropped += (food, at) => engine.DropTreat(food, at);
            dock.Treats += r => treats.Toggle(r);
            dock.Party += () => { treats.Hide(); engine.StartParty(); };
            dock.Postcard += () =>
            {
                string path = engine.SavePostcard();
                if (path == null) return;
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); }
                catch (Exception ex) { Log.Write("Couldn't open postcard: " + ex.Message); }
            };

            dock.Dive += ToggleDive;
            dock.Travel += dir => { treats.Hide(); engine.Travel(dir); };
            dock.Chat += () => ShowChat(null);
            engine.Buttons = () => dock.Window;

            // ---- Tray ----
            tray = new NotifyIcon { Icon = icon, Text = "Arpita's Animals", Visible = true, ContextMenuStrip = BuildTrayMenu() };
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowMain(null); };

            // ---- Wiring ----
            model.Changed += OnModelChanged;
            model.OutChanged += (id, isOut) => { engine.Sync(); RefreshDock(); SaveSoon(); };
            saveTimer.Tick += (s, e) => { saveTimer.Stop(); Store.Save(state); };
            CottageVault.OpenRemembered();
            specialDays.Tick += (s, e) => CheckSpecialDay();
            specialDays.Start();
            housekeeping.Tick += (s, e) => { if (state.ShowDock && !paused) dock.ReassertZOrder(); };
            housekeeping.Start();
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            Microsoft.Win32.SystemEvents.SessionEnding += (s, e) => Store.Save(state);   // laptop shutting down

            ApplyStartWithWindows();
            engine.Sync();
            RefreshDock();

            // Very first launch: everyone comes out and the select screen says hi.
            // Launches with Windows: just let the animals out quietly.
            bool firstRun = !state.Welcomed;
            if (firstRun) Welcome();
            if (firstRun || !startup)
            {
                mainWin.CenterOn(Screen.PrimaryScreen);
                mainWin.ShowWindow();
            }
            Log.Write("Started (" + (startup ? "with Windows" : "opened") + "), " + state.Out.Count + " animals out");
        }

        // ---------- Showing windows ----------

        public void ShowMain(string selectPet)
        {
            if (engine.Underwater) engine.ToggleUnderwater();      // the water would be in front of the window
            panelWin.Hide();
            mainUi.ShowSelect(selectPet);
            if (!mainWin.Visible) mainWin.CenterOn(Screen.FromPoint(Cursor.Position));
            mainWin.ShowWindow();
        }

        /// <summary>The chat window, with this one (or whoever she talked to last).</summary>
        private string lastChat;
        private void ShowChat(string id)
        {
            if (engine.Underwater) engine.ToggleUnderwater();
            treats.Hide(); panelWin.Hide();
            if (chat == null) chat = new ChatWindow(new PetChat(), art, icon, () => engine.MoonUp);
            lastChat = id ?? lastChat ?? (state.Out.Count > 0 ? state.Out[0] : model.Selected.Id);
            chat.TalkTo(lastChat);
        }

        private void ShowCottage()
        {
            if (engine.Underwater) engine.ToggleUnderwater();
            treats.Hide(); panelWin.Hide();
            if (cottage == null) cottage = new CottageWindow(art, icon, () => engine.MoonUp, () => engine.World.Look, new Mancade.ArcadePreferences(state.SettingsFor("arcade"), SaveSoon));
            cottage.Open();
        }

        /// <summary>On an anniversary or a birthday (once she has unlocked the cottage), or a holiday: a party, once that day.</summary>
        private void CheckSpecialDay()
        {
            CottagePack pack = CottageVault.Opened;
            if (paused) return;
            DateTime today = DateTime.Today;
            var world = state.SettingsFor("world");
            string key = today.ToString("yyyy-MM-dd");
            bool Done(string what) => world.TryGetValue(what, out object last) && (last as string) == key;
            SpecialDay day = pack?.On(today).FirstOrDefault();
            if (day != null && !Done("partied"))
            {
                if (engine.Celebrate(day.Greeting(today))) { engine.World.Wonders.Fireworks(60); world["partied"] = key; SaveSoon(); }
                return;
            }
            // A holiday: somebody says so, in their turn.
            Holiday h = engine.World.SeasonMode == "off" ? null : Seasons.Today(today);
            if (h != null && !Done("greeted") && engine.Celebrate(h.Say, h.Party)) { world["greeted"] = key; SaveSoon(); }
        }

        private void ShowPanel(string id, Point near)
        {
            // If the main window is open, use its built-in panel instead of a second window.
            if (mainWin.Visible && mainWin.WindowState != FormWindowState.Minimized)
            {
                mainUi.OpenPanel(id);
                mainWin.ShowWindow();
                return;
            }
            panelUi.SetPanelPet(id);
            if (!panelWin.Visible) panelWin.PlaceNear(near);
            panelWin.ShowWindow();
        }

        // ---------- Events ----------

        private void OnPetAction(string id, string key)
        {
            if (key == "open-main") { ShowMain(id); return; }
            if (key == Panels.Chat) { ShowChat(id); return; }
            engine.PetAction(id, key);
        }

        private void OnModelChanged()
        {
            SaveSoon();
            RefreshDock();
            if (mainWin.Visible) mainWin.Invalidate();
            if (panelWin.Visible) panelWin.Invalidate();
        }

        /// <summary>She types a town; we find it and the island shows its weather.</summary>
        private async void ChooseTown()
        {
            var set = state.SettingsFor("world");
            string typed = TownPrompt.Ask(Json.Str(Json.Get(set, "town")));
            if (typed == null) return;
            if (typed == "") { set.Remove("town"); set.Remove("lat"); set.Remove("lon"); engine.RefreshWeather(); OnSettingsChanged(); mainWin.Invalidate(); return; }
            Weather.Place p = null;
            bool online = true;
            try { p = await System.Threading.Tasks.Task.Run(() => Weather.FindPlace(typed)); }
            catch (Exception ex) { online = false; Log.Write("Couldn't look up a town: " + ex.Message); }
            if (p == null) mainUi.ShowToast(online ? "I couldn't find \"" + typed + "\". Try it like DeKalb, IL." : "I couldn't look that up. Are you online?", 5);
            else
            {
                set["town"] = p.Name; set["lat"] = p.Lat; set["lon"] = p.Lon;
                engine.RefreshWeather(); OnSettingsChanged();
            }
            mainWin.Invalidate();
        }

        private void OnSettingsChanged()
        {
            engine.ApplySettings();
            ApplyStartWithWindows();
            RefreshDock();
            SaveSoon();
        }

        private void Welcome()
        {
            state.Welcomed = true;
            if (state.Out.Count == 0) model.BringEveryoneOut();
            mainUi.ShowToast("Hi Arpita! Your animals are out. Heart your favorites!", 6);
            Store.Save(state);
            tray.ShowBalloonTip(4000, "Your animals are out!",
                "Click their faces near the taskbar for each animal's controls. They'll be here every time you start your laptop.", ToolTipIcon.None);
        }

        private void OnDisplayChanged(object sender, EventArgs e)
        {
            mainWin.FitToScreen(Screen.FromControl(mainWin));
            panelWin.FitToScreen(Screen.FromControl(panelWin));
            RefreshDock();
        }

        private void ToggleDive()
        {
            treats.Hide();
            // The water comes up over everything, so this window gets out of its way.
            if (!engine.Underwater && mainWin.Visible) mainWin.Hide();
            engine.ToggleUnderwater();
        }

        /// <summary>The view went under or came back up: turn the arrow round and keep the buttons above the water.</summary>
        private void OnViewChanged()
        {
            if (dock == null) return;
            dock.SetUnderwater(engine.Underwater);
            dock.SetPlace(engine.Place, !engine.Underwater && !engine.Travelling);
            if (diveItem != null) diveItem.Text = engine.Underwater ? "Back up to the land" : "Go underwater";
            RefreshDock();
            dock.ReassertZOrder();
        }

        private void RefreshDock()
        {
            // Underwater the buttons always show, or there'd be no way back up.
            dock.Update(state.Out, !paused && (engine.Underwater || state.ShowDock && state.Out.Count > 0));
        }

        private void SaveSoon()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        // ---------- Tray ----------

        private ContextMenuStrip BuildTrayMenu()
        {
            var m = new ContextMenuStrip();
            m.Items.Add("Open Arpita's Animals", null, (s, e) => ShowMain(null));
            m.Items.Add("Chat…", null, (s, e) => ShowChat(null));
            if (CottageVault.HasPack) m.Items.Add("Inside your cottage…", null, (s, e) => ShowCottage());
            m.Items.Add("Bring everyone out", null, (s, e) =>
            {
                if (engine.Underwater) engine.ToggleUnderwater();
                if (model.BringEveryoneOut() == 0 && model.IsFull) tray.ShowBalloonTip(2500, "Arpita's Animals", SelectModel.FullMessage, ToolTipIcon.None);
            });
            m.Items.Add("Put everyone away", null, (s, e) => model.PutEveryoneAway());
            m.Items.Add(new ToolStripSeparator());
            diveItem = new ToolStripMenuItem("Go underwater", null, (s, e) => ToggleDive());
            m.Items.Add(diveItem);
            var decorate = new ToolStripMenuItem("Decorate the seabed");
            foreach (string[] k in new[] { new[] { "Coral", "coral" }, new[] { "Seaweed", "kelp" }, new[] { "Sea grass", "grass" }, new[] { "Shell", "shell" } })
                decorate.DropDownItems.Add(k[0] + " (then click the sand)", null, (s, e) => { if (mainWin.Visible) mainWin.Hide(); engine.Decorate(k[1]); });
            decorate.DropDownItems.Add("Clear them all", null, (s, e) => engine.ClearDecorations());
            m.Items.Add(decorate);
            m.Items.Add(new ToolStripSeparator());
            pauseItem = new ToolStripMenuItem("Hide animals for now", null, (s, e) => SetPaused(!paused));
            m.Items.Add(pauseItem);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Quit", null, (s, e) => Quit());
            return m;
        }

        private void SetPaused(bool value)
        {
            paused = value;
            pauseItem.Checked = paused;
            engine.SetHidden(paused);
            if (paused) treats.Hide();
            RefreshDock();
        }

        // ---------- Start with Windows ----------

        private void ApplyStartWithWindows()
        {
            try
            {
                using (RegistryKey key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (key == null) return;
                    if (state.StartWithWindows) key.SetValue(RunName, "\"" + Application.ExecutablePath + "\" --startup");
                    else if (key.GetValue(RunName) != null) key.DeleteValue(RunName, false);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Startup setting failed: " + ex.Message);
            }
        }

        // ---------- Quit ----------

        public void Quit()
        {
            saveTimer.Stop();
            Store.Save(state);
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            tray.Visible = false;
            tray.Dispose();
            engine.Dispose();
            treats.Dispose();
            dock.Dispose();
            mainWin.Dispose();
            panelWin.Dispose();
            cottage?.Dispose();
            art.Dispose();
            Log.Write("Quit");
            ExitThread();
        }

        // ---------- Icon: the same pixel heart as the title bar ----------

        public static Icon MakeIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.None;
                    g.Clear(Color.Transparent);
                    Theme.Heart(g, 2, 4, 4, true, Theme.Red, Theme.CrimsonDark);
                }
                IntPtr h = bmp.GetHicon();
                return Icon.FromHandle(h);
            }
        }
    }
}
