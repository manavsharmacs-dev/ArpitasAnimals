using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using ArpitaCore;
using OllyCore;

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
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1.0, g.DpiX / 96.0);
            RefreshScreen();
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
        };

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
                var pet = new StandInPet(info, art.Get(id), () => state.SizeOf(info.Id), x);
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
            }
            WakeUp();
        }

        public void SetHidden(bool value)
        {
            hidden = value;
            if (hidden) foreach (PetView v in views.Values) v.Hide();
            else foreach (PetView v in views.Values) v.Invalidate();
            WakeUp();
        }

        public void ApplySettings()
        {
            foreach (PetView v in views.Values) v.SetOnTop(state.AlwaysOnTop);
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
                    }
                }
                if (now - lastZ > 3 && !hidden && !pausedForFullscreen)
                {
                    lastZ = now;
                    foreach (PetView v in views.Values) v.ReassertZOrder();
                }

                bool paused = hidden || pausedForFullscreen;
                if (!paused && pets.Count > 0)
                {
                    var ctx = Context(Cursor.Position);
                    // Movement in small steps for smoothness, at most 4 per tick.
                    double remaining = dt;
                    int steps = 0;
                    while (remaining > 1e-6 && steps < 4)
                    {
                        double step = Math.Min(remaining, 1.0 / 30);
                        foreach (DesktopPet p in pets.ToArray()) p.Update(step, ctx);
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
                }

                bool anyFast = false;
                foreach (DesktopPet p in pets) if (p.WantsFastTicks) { anyFast = true; break; }
                int interval = Scheduler.IntervalMs(pets.Count > 0, anyFast, paused, state.BatterySaver);
                if (timer.Interval != interval) timer.Interval = interval;
            }
            catch (Exception ex)
            {
                Log.Write("Engine tick error: " + ex);
            }
        }

        public int AnimalsOnScreen => pets.Count;

        public void Dispose()
        {
            timer.Stop();
            timer.Dispose();
            foreach (PetView v in views.Values) v.Dispose();
            views.Clear();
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
                    if (e.Button == MouseButtons.Left) { pet.Hop(); engine.WakeUp(); }
                };
                win.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) engine.OpenAnimal?.Invoke(pet.Info.Id); };
                menu.Items.Add(pet.Info.Name + "'s controls…", null, (s, e) => engine.OpenControls?.Invoke(pet.Info.Id));
                menu.Items.Add("Come here!", null, (s, e) => engine.PetAction(pet.Info.Id, Panels.CallOver));
                menu.Items.Add("Put " + pet.Info.Name + " away", null, (s, e) => engine.PutAwayRequested?.Invoke(pet.Info.Id));
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("Open Arpita's Animals", null, (s, e) => engine.OpenAnimal?.Invoke(pet.Info.Id));
                win.ContextMenuStrip = menu;
            }

            public void SetOnTop(bool v) => win.SetOnTop(v);
            public void ReassertZOrder() => win.ReassertZOrder();
            public void Hide() { win.HideWindow(); lastFrame = null; }
            public void Invalidate() { lastFrame = null; }

            public void Render(Rectangle primary, double dpi)
            {
                Frame f = engine.art.Oriented(pet.CurrentFrame, pet.FacingRight);
                double scale = pet.Scale * dpi;
                SpriteSet set = pet.Sprites;
                int left = (int)Math.Round(primary.X + pet.Pos.X * dpi - set.Anchor(f, pet.FacingRight) * scale);
                int top = (int)Math.Round(primary.Bottom - pet.Pos.Y * dpi - (set.GroundRow + 1) * scale);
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
                menu.Dispose();
                ClearCache();
            }
        }
    }
}
