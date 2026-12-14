using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaApp
{
    /// <summary>
    /// Runs the animals that are out on the desktop: one shared, adaptive timer for all of
    /// them (fast only while something moves), one tiny window each, redrawn only when its
    /// picture changes. Pauses during full-screen apps.
    /// </summary>
    internal sealed class Engine : IDisposable
    {
        private readonly AppState state;
        private readonly SpriteLibrary art;
        private readonly Timer timer = new Timer();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly List<DesktopPet> pets = new List<DesktopPet>();
        private readonly Dictionary<DesktopPet, PetView> views = new Dictionary<DesktopPet, PetView>();

        private double dpi = 1;
        private Rectangle primary, workArea;
        private double lastTick, lastScreenCheck, lastFullscreenCheck, lastZ;
        private bool pausedForFullscreen;
        private bool hidden;

        // Atlas: window tops to perch on, and his fun facts (fetched in the background).
        private readonly Perches perches = new Perches();
        private double lastPerchScan;
        private readonly FunFacts facts;
        private readonly SynchronizationContext ui;
        private bool fetching;
        private double nextFetchAt;
        private int fetchFailures;

        // The shared world: sun and moon, snow, homes, treats, parties (and who does what).
        private readonly World world = new World();
        private readonly Director director = new Director();
        private readonly WorldView worldView;
        private double lastWorldCheck = -10, lastShelterScan = -10, lastIconScan = -100;

        public World World => world;
        private bool worldHidden;

        /// <summary>Something in the saved state changed (e.g. a fact was told): save soon.</summary>
        public event Action StateDirty;

        /// <summary>Double-click on an animal: open the main screen with them selected.</summary>
        public event Action<string> OpenAnimal;
        /// <summary>Right-click menu → Controls.</summary>
        public event Action<string> OpenControls;
        /// <summary>Right-click menu → Put away.</summary>
        public event Action<string> PutAwayRequested;

        public Engine(AppState state, SpriteLibrary art)
        {
            this.state = state;
            this.art = art;
            facts = new FunFacts(state.SettingsFor("atlas"));
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1.0, g.DpiX / 96.0);
            RefreshScreen();
            worldView = new WorldView(() => state.AlwaysOnTop) { BatterySaver = () => state.BatterySaver };
            ApplyWorldSettings();
            timer.Tick += Tick;
            timer.Interval = Scheduler.PausedMs;
            lastTick = Now;
            timer.Start();
        }

        public double Dpi => dpi;
        private double Now => clock.Elapsed.TotalSeconds;

        // ---------- Coordinates (core: y-up points; Windows: y-down pixels) ----------

        private bool RefreshScreen()
        {
            Screen s = Screen.PrimaryScreen;
            bool changed = s.Bounds != primary || s.WorkingArea != workArea;
            primary = s.Bounds;
            workArea = s.WorkingArea;
            return changed;
        }

        private PetContext Context(Point cursorPx) => new PetContext
        {
            Screen = new RectD(0, 0, primary.Width / dpi, primary.Height / dpi),
            FloorY = Math.Max(0, primary.Bottom - workArea.Bottom) / dpi,
            Cursor = new Vec((cursorPx.X - primary.X) / dpi, (primary.Bottom - cursorPx.Y) / dpi),
            Now = Now,
            Pets = pets,
            World = world,
        };

        // ---------- The world ----------

        private string WorldSetting(string key, string def) =>
            state.SettingsFor("world").TryGetValue(key, out object v) && v is string sv ? sv : def;

        /// <summary>Reads the world settings and the clock (sun/moon, Christmas, snow showers, homes).</summary>
        private void ApplyWorldSettings()
        {
            DateTime t = DateTime.Now;
            world.DayNightOn = WorldSetting("daynight", "on") != "off";
            world.HomesOn = WorldSetting("homes", "on") != "off";
            world.ChristmasMode = WorldSetting("christmas", "auto");
            world.Clock = World.ClockAt(t);
            world.Christmas = World.IsChristmas(world.ChristmasMode, t);
            world.Snowing = World.SnowingAt(t, world.Christmas);
        }

        /// <summary>Roofs for the snow: open windows above the taskbar, and the taskbar's app buttons.</summary>
        private void ScanShelters(double now)
        {
            if (now - lastShelterScan < 2) return;
            lastShelterScan = now;
            perches.Refresh(primary, dpi);
            var spans = new List<Span>();
            foreach (Rectangle r in perches.Windows)
            {
                if (r.Bottom <= primary.Top || r.Top >= workArea.Bottom - 20) continue;
                spans.Add(new Span { Kind = "window", X1 = (Math.Max(r.Left, primary.Left) - primary.X) / dpi, X2 = (Math.Min(r.Right, primary.Right) - primary.X) / dpi });
            }
            if (now - lastIconScan > 30)
            {
                lastIconScan = now;
                var taskbar = new Rectangle(primary.X, workArea.Bottom, primary.Width, Math.Max(1, primary.Bottom - workArea.Bottom));
                if (taskbar.Height > 8) TaskbarIcons.RefreshAsync(taskbar);
            }
            foreach (Rectangle r in TaskbarIcons.Last)
                spans.Add(new Span { Kind = "icon", X1 = (r.Left - primary.X) / dpi, X2 = (r.Right - primary.X) / dpi });
            world.Shelters = spans;
        }

        /// <summary>Party! Everyone lines up and marches across the screen.</summary>
        public void StartParty()
        {
            world.PartyRequested = true;
            WakeUp();
        }

        /// <summary>Drops a treat where she let go of it (screen pixels).</summary>
        public void DropTreat(string food, Point px)
        {
            double x = (px.X - primary.X) / dpi, y = (primary.Bottom - px.Y) / dpi;
            var ctx = Context(Cursor.Position);
            x = MathUtil.Clamp(x, ctx.Screen.MinX + 10, ctx.Screen.MaxX - 10);
            world.DropTreat(food, x, Math.Max(ctx.FloorY, y));
            WakeUp();
        }

        /// <summary>Saves a postcard of the animals right now; returns the file (or null).</summary>
        public string SavePostcard()
        {
            try
            {
                var ctx = Context(Cursor.Position);
                DateTime when = DateTime.Now;
                using (Bitmap card = Postcard.Render(world, pets, art, ctx.Screen, ctx.FloorY, when))
                    return Postcard.Save(card, when);
            }
            catch (Exception ex)
            {
                Log.Write("Postcard failed: " + ex);
                return null;
            }
        }

        // ---------- Bringing animals in and out ----------

        /// <summary>Makes the desktop match state.Out (called after any change).</summary>
        public void Sync()
        {
            var ctx = Context(Cursor.Position);
            foreach (string id in state.Out)
            {
                if (pets.Exists(p => p.Info.Id == id && p.Activity != PetActivity.Leaving)) continue;
                PetInfo info = Roster.Find(id);
                if (info == null) continue;
                double x = Rng.Range(ctx.Screen.MinX + 120, Math.Max(ctx.Screen.MinX + 121, ctx.Screen.MaxX - 260));
                DesktopPet pet;
                if (id == "atlas")
                {
                    var atlas = new AtlasPet(info, art.Get(id), () => state.SizeOf(info.Id), x, ctx.Screen.MaxY, facts,
                        (key, def) => state.SettingsFor("atlas").TryGetValue(key, out object v) && v is string sv ? sv : def);
                    atlas.Spoke += () => StateDirty?.Invoke();
                    pet = atlas;
                }
                else if (Registry.Find(id)?.Graph != null)
                {
                    var gp = new GraphPet(info, art.Get(id), () => state.SizeOf(info.Id), x, Registry.Find(id));
                    string pid = info.Id;
                    gp.Setting = (key, def) => state.SettingsFor(pid).TryGetValue(key, out object v) && v is string sv ? sv : def;
                    pet = gp;
                }
                else pet = new StandInPet(info, art.Get(id), () => state.SizeOf(info.Id), x);
                pets.Add(pet);
                views[pet] = new PetView(this, pet);
            }
            foreach (DesktopPet p in pets)
                if (!state.IsOut(p.Info.Id) && p.Activity != PetActivity.Leaving) p.Leave(ctx);
            WakeUp();
        }

        public void PetAction(string id, string action)
        {
            DesktopPet pet = pets.Find(p => p.Info.Id == id && p.Activity != PetActivity.Leaving);
            if (pet == null) return;
            var ctx = Context(Cursor.Position);
            switch (action)
            {
                case Panels.CallOver: pet.CallTo(ctx.Cursor.X); break;
                case Panels.Hop: pet.Hop(); break;
                case Panels.Fact: (pet as AtlasPet)?.TellFact(); break;
                case Panels.Study: (pet as AtlasPet)?.StudyTime(); break;
                case Panels.Nap: (pet as AtlasPet)?.NapTime(); break;
                default: (pet as GraphPet)?.Trigger(action); break;   // registry animals: graph states
            }
            WakeUp();
        }

        public void SetHidden(bool value)
        {
            hidden = value;
            if (hidden) { foreach (PetView v in views.Values) v.Hide(); worldView.Hide(); }
            else foreach (PetView v in views.Values) v.Invalidate();
            WakeUp();
        }

        public void ApplySettings()
        {
            // Skins: swap the artwork in place (same frames geometry, so position and animation carry on).
            foreach (DesktopPet p in pets)
            {
                SpriteSet set = art.Get(p.Info.Id);
                if (!ReferenceEquals(p.Sprites, set)) { p.Sprites = set; views[p].Invalidate(); }
            }
            foreach (PetView v in views.Values) v.SetOnTop(state.AlwaysOnTop);
            worldView.SetOnTop(state.AlwaysOnTop);
            ApplyWorldSettings();
            WakeUp();
        }

        /// <summary>Run the next tick right away (after a click or a change).</summary>
        public void WakeUp()
        {
            timer.Interval = Scheduler.FastMs;
        }

        // ---------- The loop ----------

        private void Tick(object sender, EventArgs e)
        {
            try
            {
                double now = Now;
                double dt = Math.Min(0.25, now - lastTick);   // cap after sleep/resume
                lastTick = now;

                if (now - lastScreenCheck > 2)
                {
                    lastScreenCheck = now;
                    if (RefreshScreen()) foreach (PetView v in views.Values) v.Invalidate();
                }
                if (now - lastFullscreenCheck > 1)
                {
                    lastFullscreenCheck = now;
                    bool fs = state.HideInFullscreen && pets.Count > 0 && NativeExtra.ForegroundIsFullscreen();
                    if (fs != pausedForFullscreen)
                    {
                        pausedForFullscreen = fs;
                        foreach (PetView v in views.Values) { if (fs) v.Hide(); else v.Invalidate(); }
                        if (fs) worldView.Hide();
                    }
                }
                if (now - lastZ > 3 && !hidden && !pausedForFullscreen)
                {
                    lastZ = now;
                    worldView.ReassertZOrder();          // homes first, so the animals end up in front
                    foreach (PetView v in views.Values) v.ReassertZOrder();
                }

                bool paused = hidden || pausedForFullscreen;
                AtlasPet atlasOut = null;
                foreach (DesktopPet p in pets) if (p is AtlasPet a && !a.Done) atlasOut = a;
                if (atlasOut != null) AtlasHousekeeping(atlasOut, now, paused);

                if (!paused && pets.Count > 0)
                {
                    var ctx = Context(Cursor.Position);
                    ctx.Perches = atlasOut != null ? perches.Current : (IReadOnlyList<Surface>)new Surface[0];
                    if (now - lastWorldCheck > 1) { lastWorldCheck = now; ApplyWorldSettings(); }
                    if (world.Snowing) ScanShelters(now);
                    director.Update(dt, ctx, pets);
                    // Movement in small steps for smoothness, at most 4 per tick.
                    double remaining = dt;
                    int steps = 0;
                    while (remaining > 1e-6 && steps < 4)
                    {
                        double step = Math.Min(remaining, 1.0 / 30);
                        foreach (DesktopPet p in pets.ToArray()) p.Tick(step, ctx);
                        remaining -= step;
                        steps++;
                    }
                    for (int i = pets.Count - 1; i >= 0; i--)
                    {
                        DesktopPet p = pets[i];
                        if (p.Done)
                        {
                            views[p].Dispose();
                            views.Remove(p);
                            pets.RemoveAt(i);
                        }
                        else views[p].Render(primary, dpi);
                    }
                    worldView.Render(world, ctx, primary, dpi, now, dt);
                }

                if (pets.Count == 0 && !worldHidden) { worldView.Hide(); worldHidden = true; }
                if (pets.Count > 0) worldHidden = false;

                bool anyFast = false;
                foreach (DesktopPet p in pets) if (p.WantsFastTicks || p.Errand != null) { anyFast = true; break; }
                if (pets.Count > 0 && worldView.Busy(world)) anyFast = true;
                int interval = Scheduler.IntervalMs(pets.Count > 0, anyFast, paused, state.BatterySaver);
                if (timer.Interval != interval) timer.Interval = interval;
            }
            catch (Exception ex)
            {
                Log.Write("Engine tick error: " + ex);
            }
        }

        public int AnimalsOnScreen => pets.Count;

        // ---------- Atlas ----------

        private void AtlasHousekeeping(AtlasPet atlas, double now, bool paused)
        {
            if (!paused)
            {
                // Window tops to perch on: a full scan about once a second, and his own window every frame.
                if (now - lastPerchScan > 1.0) { lastPerchScan = now; perches.Refresh(primary, dpi); }
                else if (atlas.PerchWindow != 0) perches.Follow(atlas.PerchWindow, primary, dpi);
            }

            // His very first hello, once he's landed.
            var store = state.SettingsFor("atlas");
            if (atlas.HasLanded && !(store.TryGetValue("greeted", out object g) && g is bool gb && gb))
            {
                store["greeted"] = true;
                atlas.Greet();
                StateDirty?.Invoke();
            }

            // Keep a few new facts queued up. Small, occasional requests in the background.
            bool newDay = facts.FetchedDay != FunFacts.DayKey(DateTime.Now);
            if (!fetching && now >= nextFetchAt && (facts.WantsMore || newDay))
            {
                fetching = true;
                DateTime today = DateTime.Now;
                Task.Run(() => FunFacts.FetchAsync(today, newDay)).ContinueWith(t =>
                {
                    List<Fact> got = t.Status == TaskStatus.RanToCompletion ? t.Result : new List<Fact>();
                    ui.Post(_ =>
                    {
                        fetching = false;
                        // A day with no "on this day" results (offline) is retried later, not marked done.
                        bool gotDay = newDay && got.Exists(f => f.Source == "onthisday");
                        int added = facts.Accept(got, gotDay ? FunFacts.DayKey(today) : null);
                        if (got.Count == 0) fetchFailures++; else fetchFailures = 0;
                        // Offline: try again in 5, 10, 20... up to 60 minutes. Online: a short rest between batches.
                        nextFetchAt = Now + (got.Count == 0 ? Math.Min(3600, 300 * Math.Pow(2, fetchFailures - 1)) : 20);
                        if (added > 0) StateDirty?.Invoke();
                    }, null);
                });
            }
        }

        public void Dispose()
        {
            timer.Stop();
            timer.Dispose();
            foreach (PetView v in views.Values) v.Dispose();
            views.Clear();
            worldView.Dispose();
            pets.Clear();
        }

        // ================= One animal's window =================

        private sealed class PetView : IDisposable
        {
            private readonly Engine engine;
            private readonly DesktopPet pet;
            private readonly LayeredWindow win = new LayeredWindow(false);
            private Frame lastFrame;
            private bool lastFacing;
            private double lastScale;
            private Point lastPos = new Point(int.MinValue, 0);
            private readonly Dictionary<Frame, Bitmap> cache = new Dictionary<Frame, Bitmap>();
            private readonly ContextMenuStrip menu = new ContextMenuStrip();

            public PetView(Engine engine, DesktopPet pet)
            {
                this.engine = engine;
                this.pet = pet;
                win.Text = pet.Info.Name;
                win.SetOnTop(engine.state.AlwaysOnTop);
                win.MouseClick += (s, e) =>
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        // A click wakes them from a nap, gets them off a perch, ends a ride...
                        if (pet.Errand != null) { if (!pet.Errand.EndsOnClick) return; pet.EndErrand(); }
                        pet.Hop();
                        engine.WakeUp();
                    }
                };
                win.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) engine.OpenAnimal?.Invoke(pet.Info.Id); };
                menu.Items.Add(pet.Info.Name + "'s controls…", null, (s, e) => engine.OpenControls?.Invoke(pet.Info.Id));
                if (pet is AtlasPet)
                    menu.Items.Add("Tell me a fun fact", null, (s, e) => engine.PetAction(pet.Info.Id, Panels.Fact));
                menu.Items.Add("Come here!", null, (s, e) => engine.PetAction(pet.Info.Id, Panels.CallOver));
                menu.Items.Add("Put " + pet.Info.Name + " away", null, (s, e) => engine.PutAwayRequested?.Invoke(pet.Info.Id));
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("Open Arpita's Animals", null, (s, e) => engine.OpenAnimal?.Invoke(pet.Info.Id));
                win.ContextMenuStrip = menu;
            }

            // Speech bubble (Atlas)
            private LayeredWindow bubbleWin;
            private int bubbleFor = -1;

            public void SetOnTop(bool v) { win.SetOnTop(v); bubbleWin?.SetOnTop(v); }
            public void ReassertZOrder() { win.ReassertZOrder(); bubbleWin?.ReassertZOrder(); }
            public void Hide() { win.HideWindow(); bubbleWin?.HideWindow(); ufoWin?.HideWindow(); bubbleKey = null; lastFrame = null; }

            // ---- UFO (Arpa's UFO mode): saucer + see-through beam in its own click-through window ----
            private LayeredWindow ufoWin;
            private bool ufoShown;

            private void RenderUfo(Rectangle primary, double dpi)
            {
                var gp = pet as GraphPet;
                GraphPet.UfoInfo u = gp?.Ufo;
                if (u == null)
                {
                    if (ufoShown) { ufoWin.HideWindow(); ufoShown = false; }
                    return;
                }
                if (ufoWin == null)
                {
                    ufoWin = new LayeredWindow(true) { Text = "UFO" };
                    ufoWin.SetOnTop(engine.state.AlwaysOnTop);
                }
                double k = 3 * dpi;                                   // chunky pixels, a bit bigger than the animals
                int s = Math.Max(1, (int)Math.Round(k));
                int cx = (int)Math.Round(primary.X + u.X * dpi);
                int cy = (int)Math.Round(primary.Bottom - u.Y * dpi);
                int beamEnd = (int)Math.Round(primary.Bottom - u.BeamTo * dpi);
                int beamPx = u.Beam ? Math.Max(0, (beamEnd - cy) / s - (Ufo.SaucerH - Ufo.CenterY)) : 0;
                using (Bitmap b = Ufo.Render(beamPx, k, u.Time, out int w, out int _))
                    ufoWin.SetContent(b, cx - w * s / 2, cy - Ufo.CenterY * s);
                ufoShown = true;
            }

            private string bubbleKey;
            private Size bubbleSize;
            private int[] idleBounds;

            /// <summary>Shows Atlas's bubble over his head (or below him near the top of the screen).
            /// Only redraws when the words or the tail position change; otherwise it just moves.</summary>
            private void RenderBubble(int left, int top, double scale, Rectangle screen, double dpi)
            {
                var atlas = pet as AtlasPet;
                if (atlas == null) return;
                if (atlas.SpeechText == null)
                {
                    if (bubbleKey != null) { bubbleWin?.HideWindow(); bubbleKey = null; }
                    return;
                }
                if (bubbleWin == null)
                {
                    bubbleWin = new LayeredWindow(false) { Text = "Atlas says" };
                    bubbleWin.SetOnTop(engine.state.AlwaysOnTop);
                    bubbleWin.MouseClick += (s, e) => { atlas.DismissSpeech(); engine.WakeUp(); };
                }
                if (idleBounds == null) idleBounds = pet.Sprites.Get("idle").Frames[0].OpaqueBounds();
                int headTop = top + (int)(idleBounds[1] * scale);
                int feet = top + (int)((idleBounds[1] + idleBounds[3]) * scale);
                int cx = left + (int)((idleBounds[0] + idleBounds[2] / 2.0) * scale);

                if (bubbleFor != atlas.SpeechId)
                {
                    using (Bitmap probe = Bubble.Render(atlas.SpeechLead, atlas.SpeechText, dpi, true)) bubbleSize = probe.Size;
                    bubbleFor = atlas.SpeechId;
                }
                int bw = bubbleSize.Width, bh = bubbleSize.Height;
                bool down = headTop - bh - 2 >= screen.Top + 4;
                int by = down ? headTop - bh - 2 : feet + 2;
                int bx = Math.Max(screen.Left + 4, Math.Min(screen.Right - bw - 4, cx - bw / 2));
                int tail = cx - bx;
                string key = atlas.SpeechId + "|" + down + "|" + tail / 4;
                if (key != bubbleKey)
                {
                    using (Bitmap b = Bubble.Render(atlas.SpeechLead, atlas.SpeechText, dpi, down, tail)) bubbleWin.SetContent(b, bx, by);
                    bubbleKey = key;
                }
                else bubbleWin.MoveTo(bx, by);
            }
            public void Invalidate() { lastFrame = null; ClearCache(); }

            public void Render(Rectangle primary, double dpi)
            {
                Frame f = engine.art.Oriented(pet.CurrentFrame, pet.FacingRight);
                double scale = pet.Scale * dpi;
                SpriteSet set = pet.Sprites;
                int left = (int)Math.Round(primary.X + pet.Pos.X * dpi - set.Anchor(f, pet.FacingRight) * scale);
                int pad = 0;
                if (engine.world.Christmas) { f = Hats.On(f, pet.FacingRight, pet.Info.DesktopScale >= 3); pad = Hats.Pad; }   // Santa hats in December
                int top = (int)Math.Round(primary.Bottom - pet.Pos.Y * dpi - (set.GroundRow + 1 + pad) * scale);
                if (!ReferenceEquals(f, lastFrame) || pet.FacingRight != lastFacing || scale != lastScale)
                {
                    if (scale != lastScale) ClearCache();
                    if (!cache.TryGetValue(f, out Bitmap bmp))
                    {
                        bmp = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, scale);
                        cache[f] = bmp;
                    }
                    win.SetContent(bmp, left, top);
                    lastFrame = f;
                    lastFacing = pet.FacingRight;
                    lastScale = scale;
                    lastPos = new Point(left, top);
                }
                else if (left != lastPos.X || top != lastPos.Y)
                {
                    win.MoveTo(left, top);
                    lastPos = new Point(left, top);
                }
                if (pet is AtlasPet) RenderBubble(left, top, scale, primary, dpi);
                if (pet is GraphPet) RenderUfo(primary, dpi);
            }

            private void ClearCache()
            {
                foreach (Bitmap b in cache.Values) b.Dispose();
                cache.Clear();
            }

            public void Dispose()
            {
                win.HideWindow();
                win.Dispose();
                bubbleWin?.HideWindow();
                bubbleWin?.Dispose();
                ufoWin?.HideWindow();
                ufoWin?.Dispose();
                menu.Dispose();
                ClearCache();
            }
        }
    }
}
