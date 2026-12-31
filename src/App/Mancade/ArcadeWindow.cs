using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Windows.Forms;

namespace ArpitaApp.Mancade
{
    internal sealed partial class ArcadeWindow : Form
    {
        private const int W = 640, H = 400;
        private enum ScreenState { Entering, Menu, Help, Playing, Paused, Results }
        private ScreenState state = ScreenState.Entering;
        private readonly Timer timer = new Timer { Interval = 16 };
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly ArcadeAssets assets = new ArcadeAssets();
        private readonly ArcadeInputState input = new ArcadeInputState();
        private readonly HashSet<Keys> keys = new HashSet<Keys>();
        private readonly HashSet<Keys> blocked = new HashSet<Keys>();
        private readonly IReadOnlyList<ArcadeEntry> entries;
        private readonly ArcadeScores scores;
        private readonly Action<ArcadeScores> save;
        private IArcadeGame game;
        private int selected;
        private double last, entrance;
        private bool muted;
        private string message;
        private ArcadeResult result;

        public ArcadeWindow(Icon icon, IReadOnlyList<ArcadeEntry> entries = null, ArcadeScores scores = null, Action<ArcadeScores> save = null, ArcadePreferences preferences = null)
        {
            this.preferences = preferences ?? new ArcadePreferences();
            this.entries = entries ?? ArcadeCatalog.Entries;
            if (this.entries.Count == 0) throw new ArgumentException("Mancade needs at least one entry.", nameof(entries));
            this.scores = scores ?? ScoreStore.Load();
            this.save = save ?? ScoreStore.Save;
            Text = "Mancade"; Icon = icon;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(800, 500); MinimumSize = new Size(420, 300);
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            timer.Tick += (s, e) => TickFrame();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            last = clock.Elapsed.TotalSeconds;
            if (preferences.Reduced) state = ScreenState.Menu; else timer.Start();
        }

        private void TickFrame()
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(0.05, now - last);
            last = now;
            AdvanceFrame(dt);
        }

        internal void AdvanceFrame(double dt)
        {
            try
            {
                if (state == ScreenState.Entering)
                {
                    entrance += dt;
                    if (preferences.Reduced || entrance >= 0.5) { state = ScreenState.Menu; timer.Stop(); }
                }
                else if (state == ScreenState.Menu)
                {
                    bool selecting = pressLeft > 0;
                    pressLeft = preferences.Reduced ? 0 : Math.Max(0, pressLeft - dt);
                    nopeLeft = preferences.Reduced ? 0 : Math.Max(0, nopeLeft - dt);
                    if (pressLeft == 0 && nopeLeft == 0) timer.Stop();
                    if (selecting && pressLeft == 0) ShowInstructionsOrStart();
                }
                else if (state == ScreenState.Results)
                {
                    celebration = preferences.Reduced ? 0 : Math.Max(0, celebration - dt);
                    if (celebration == 0) timer.Stop();
                }
                else if (state == ScreenState.Playing && game != null)
                {
                    game.Update(dt, input.Consume());
                    if (game.Finished)
                    {
                        result = new ArcadeResult(entries[selected].Id, game.Result.Score);
                        newBest = scores.Record(result.GameId, result.Score);
                        if (newBest) save(scores);
                        StopGame(); state = ScreenState.Results; timer.Stop();
                        overlayFocus = 0;
                        celebration = newBest && !preferences.Reduced ? 0.6 : 0;
                        if (celebration > 0) StartAnimation();
                        if (newBest && !muted) SystemSounds.Asterisk.Play();
                    }
                }
            }
            catch (Exception ex) { Fail(ex); }
            Invalidate();
        }

        private void Fail(Exception ex)
        {
            Log.Write("Mancade game stopped: " + ex.GetType().Name);
            StopGame(); state = ScreenState.Menu; timer.Stop();
            message = "That game could not continue. Choose another game.";
            Invalidate();
        }

        private void StopGame()
        {
            IArcadeGame old = game; game = null;
            input.Clear();
            if (old != null) try { old.Dispose(); } catch (Exception ex) { Log.Write("Mancade cleanup: " + ex.GetType().Name); }
        }

        private void StartGame()
        {
            var entry = entries[selected];
            if (entry.Create == null) { message = "This game is being prepared."; Invalidate(); return; }
            StopGame(); message = null;
            try
            {
                game = entry.Create();
                if (game == null) throw new InvalidOperationException();
                game.Initialize(assets);
                blocked.UnionWith(keys);
                state = ScreenState.Playing; last = clock.Elapsed.TotalSeconds; timer.Start();
            }
            catch (Exception ex) { Fail(ex); }
            Invalidate();
        }

        private void ReturnToMenu()
        {
            pressLeft = nopeLeft = celebration = 0;
            StopGame(); state = ScreenState.Menu; message = null; timer.Stop(); Invalidate();
        }

        private void TogglePause()
        {
            if (state == ScreenState.Playing)
            {
                state = ScreenState.Paused; overlayFocus = 0; timer.Stop(); input.Clear();
            }
            else if (state == ScreenState.Paused)
            {
                blocked.UnionWith(keys);
                state = ScreenState.Playing; last = clock.Elapsed.TotalSeconds; timer.Start();
            }
            Invalidate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            if (state == ScreenState.Playing) TogglePause();
            keys.Clear(); blocked.Clear(); input.Clear();
            base.OnDeactivate(e);
        }

        private static ArcadeAction ActionFor(Keys key)
        {
            switch (key)
            {
                case Keys.Up: case Keys.W: return ArcadeAction.Up;
                case Keys.Down: case Keys.S: return ArcadeAction.Down;
                case Keys.Left: case Keys.A: return ArcadeAction.Left;
                case Keys.Right: case Keys.D: return ArcadeAction.Right;
                case Keys.Space: case Keys.Enter: return ArcadeAction.Primary;
                case Keys.X: return ArcadeAction.Secondary;
                default: return ArcadeAction.None;
            }
        }

        private void RefreshInput()
        {
            ArcadeAction held = ArcadeAction.None;
            foreach (Keys key in keys) if (!blocked.Contains(key)) held |= ActionFor(key);
            input.SetHeld(held);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            return HandleKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (HandleKey(e.KeyData)) e.Handled = true;
            else base.OnKeyDown(e);
        }

        internal bool HandleKey(Keys keyData)
        {
            if (keyData == (Keys.OemQuestion | Keys.Shift) || keyData == Keys.F1)
            {
                if (!keys.Add(keyData & Keys.KeyCode)) return true;
                if (state == ScreenState.Help) { if (game == null) ReturnToMenu(); else AcceptHelp(); }
                else if (state == ScreenState.Playing || state == ScreenState.Menu && entries[selected].Create != null)
                {
                    if (state == ScreenState.Playing) TogglePause();
                    pressLeft = 0; state = ScreenState.Help; overlayFocus = 0; timer.Stop();
                }
                Invalidate(); return true;
            }
            if ((keyData & Keys.Modifiers) != Keys.None) return false;
            Keys key = keyData & Keys.KeyCode;
            bool fresh = keys.Add(key);
            if (key == Keys.Escape)
            {
                if (fresh) { if (state == ScreenState.Menu || state == ScreenState.Entering) Close(); else ReturnToMenu(); }
                return true;
            }
            if (key == Keys.M) { if (fresh) { muted = !muted; Invalidate(); } return true; }
            if (key == Keys.P) { if (fresh) TogglePause(); return true; }
            if (key == Keys.R && (state == ScreenState.Paused || state == ScreenState.Results))
            { if (fresh) StartGame(); return true; }
            if (key == Keys.T && state == ScreenState.Menu) { if (fresh) ToggleMotion(); return true; }
            if (key == Keys.Tab && (state == ScreenState.Menu || Overlay))
            {
                if (fresh && pressLeft == 0)
                {
                    if (Overlay) overlayFocus = (overlayFocus + 1) % ChoiceCount;
                    else { selected = (selected + 1) % entries.Count; message = null; }
                    Invalidate();
                }
                return true;
            }
            ArcadeAction action = ActionFor(key);
            if (action == ArcadeAction.None) { keys.Remove(key); return false; }
            if (state == ScreenState.Playing) RefreshInput();
            else if (fresh && state == ScreenState.Menu)
            {
                if (pressLeft > 0) return true;
                int row = selected / 3 * 3, columns = Math.Min(3, entries.Count - row), from = selected;
                message = null;
                if (action == ArcadeAction.Left) selected = row + (selected - row + columns - 1) % columns;
                if (action == ArcadeAction.Right) selected = row + (selected - row + 1) % columns;
                // Up and down go a row at a time, and the last row may hold fewer than three.
                int rows = (entries.Count + 2) / 3;
                if (action == ArcadeAction.Up || action == ArcadeAction.Down)
                    selected = Math.Min(entries.Count - 1, (from / 3 + (action == ArcadeAction.Down ? 1 : rows - 1)) % rows * 3 + from % 3);
                if (action == ArcadeAction.Primary) SelectCard();
                Invalidate();
            }
            else if (fresh && Overlay)
            {
                if (action == ArcadeAction.Primary) Choose(overlayFocus);
                else if (action == ArcadeAction.Up) overlayFocus = (overlayFocus + ChoiceCount - 1) % ChoiceCount;
                else if (action == ArcadeAction.Down) overlayFocus = (overlayFocus + 1) % ChoiceCount;
                Invalidate();
            }
            return true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            keys.Remove(e.KeyCode);
            blocked.Remove(e.KeyCode);
            if (state == ScreenState.Playing) RefreshInput();
            base.OnKeyUp(e);
        }

        private RectangleF Viewport()
        {
            float scale = Math.Min(ClientSize.Width / (float)W, ClientSize.Height / (float)H);
            return new RectangleF((ClientSize.Width - W * scale) / 2, (ClientSize.Height - H * scale) / 2, W * scale, H * scale);
        }

        private void ToggleMotion()
        {
            preferences.Set("reducedMotion", !preferences.Enabled("reducedMotion"));
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (state != ScreenState.Menu || pressLeft > 0) return;
            RectangleF v = Viewport();
            if (!v.Contains(e.Location)) return;
            var point = new PointF((e.X-v.X)*W/v.Width, (e.Y-v.Y)*H/v.Height);
            for (int i = 0; i < entries.Count; i++)
                if (Card(i).Contains(point) && selected != i) { selected = i; message = null; Invalidate(); break; }
        }
        private static readonly RectangleF ExitBox = new RectangleF(526, 360, 102, 32);
        private static readonly RectangleF PauseBox = new RectangleF(12, 360, 110, 32);
        private static readonly RectangleF MuteBox = new RectangleF(132, 360, 110, 32);

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            RectangleF v = Viewport();
            if (!v.Contains(e.Location)) return;
            var p = new PointF((e.X - v.X) * W / v.Width, (e.Y - v.Y) * H / v.Height);
            if (ExitBox.Contains(p)) { if (state == ScreenState.Menu || state == ScreenState.Entering) Close(); else ReturnToMenu(); }
            else if (MuteBox.Contains(p)) muted = !muted;
            else if (state == ScreenState.Menu && MotionBox.Contains(p)) ToggleMotion();
            else if (state == ScreenState.Playing && PauseBox.Contains(p)) TogglePause();
            else if (state == ScreenState.Menu)
            {
                for (int i = 0; i < entries.Count; i++)
                    if (pressLeft == 0 && Card(i).Contains(p)) { selected = i; SelectCard(); break; }
            }
            else if (Overlay)
            {
                for (int i = 0; i < ChoiceCount; i++)
                    if (Choice(i).Contains(p)) { Choose(i); break; }
            }
            else if (state == ScreenState.Playing && game is WhackAPapaGame && WhackAPapaGame.LaneAt(p) is int lane)
                input.PressLane(lane);
            Invalidate();
        }

        private static void Box(Graphics g, RectangleF r, string label, bool active = false)
        {
            using (var b = new SolidBrush(active ? Theme.Crimson : Color.FromArgb(52, 38, 72))) g.FillRectangle(b, r);
            using (var p = new Pen(active ? Theme.Gold : Color.FromArgb(133, 100, 166), 2)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            Theme.TextCentered(g, label, Theme.F(16), Color.White, r);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Color.FromArgb(19, 14, 28));
            RectangleF v = Viewport();
            if (v.Width <= 0 || v.Height <= 0) return;
            GraphicsState saved = g.Save();
            try
            {
                g.TranslateTransform(v.X, v.Y); g.ScaleTransform(v.Width / W, v.Height / H);
                g.SetClip(new Rectangle(0, 0, W, H));
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                using (var b = new SolidBrush(Color.FromArgb(32, 23, 48))) g.FillRectangle(b, 0, 0, W, H);
                if ((state == ScreenState.Playing || state == ScreenState.Paused) && game != null)
                {
                    GraphicsState gs = g.Save();
                    try
                    {
                        g.IntersectClip(new Rectangle(0, 0, W, ArpitaCore.Mancade.MancadeMath.PlayH));
                        game.Render(g);
                    }
                    catch (Exception ex) { Fail(ex); } finally { g.Restore(gs); }
                }
                if (state == ScreenState.Entering || state == ScreenState.Menu)
                    DrawMenu(g);
                else if (Overlay) DrawOverlay(g);
                if (state == ScreenState.Menu)
                    Box(g, MotionBox, preferences.SystemReduced ? "Motion: Windows off" : preferences.Reduced ? "Motion: reduced (T)" : "Motion: full (T)");
                Box(g, ExitBox, state == ScreenState.Menu || state == ScreenState.Entering ? "Exit" : "Selection");
                Box(g, MuteBox, muted ? "Sound off" : "Sound on");
                if (state == ScreenState.Playing) Box(g, PauseBox, "Pause");
                if (state == ScreenState.Entering)
                    using (var b = new SolidBrush(Color.FromArgb((int)(220 * Math.Max(0, 1 - entrance / 0.5)), 20, 10, 30))) g.FillRectangle(b, 0, 0, W, H);
            }
            finally { g.Restore(saved); }
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); StopGame(); assets.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
