using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Windows.Forms;

namespace ArpitaApp.Mancade
{
    internal sealed class ArcadeWindow : Form
    {
        private const int W = 640, H = 400;
        private enum ScreenState { Entering, Menu, Playing, Paused, Results }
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

        public ArcadeWindow(Icon icon, IReadOnlyList<ArcadeEntry> entries = null, ArcadeScores scores = null, Action<ArcadeScores> save = null)
        {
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
            timer.Start();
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
                    if (entrance >= 0.5) { state = ScreenState.Menu; timer.Stop(); }
                }
                else if (state == ScreenState.Playing && game != null)
                {
                    game.Update(dt, input.Consume());
                    if (game.Finished)
                    {
                        result = new ArcadeResult(entries[selected].Id, game.Result.Score);
                        if (scores.Record(result.GameId, result.Score)) save(scores);
                        StopGame(); state = ScreenState.Results; timer.Stop();
                        if (!muted) SystemSounds.Asterisk.Play();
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
            StopGame(); state = ScreenState.Menu; message = null; timer.Stop(); Invalidate();
        }

        private void TogglePause()
        {
            if (state == ScreenState.Playing)
            {
                state = ScreenState.Paused; timer.Stop(); input.Clear();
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
            ArcadeAction action = ActionFor(key);
            if (action == ArcadeAction.None) { keys.Remove(key); return false; }
            if (state == ScreenState.Playing) RefreshInput();
            else if (fresh && state == ScreenState.Menu)
            {
                if (action == ArcadeAction.Up) selected = (selected + entries.Count - 1) % entries.Count;
                if (action == ArcadeAction.Down) selected = (selected + 1) % entries.Count;
                if (action == ArcadeAction.Primary) StartGame();
                Invalidate();
            }
            else if (fresh && action == ArcadeAction.Primary && state == ScreenState.Paused) TogglePause();
            else if (fresh && action == ArcadeAction.Primary && state == ScreenState.Results) ReturnToMenu();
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

        private static RectangleF Row(int i) => new RectangleF(112, 94 + i * 68, 416, 56);
        private static readonly RectangleF ExitBox = new RectangleF(526, 360, 102, 32);
        private static readonly RectangleF PauseBox = new RectangleF(12, 360, 110, 32);
        private static readonly RectangleF MuteBox = new RectangleF(132, 360, 110, 32);
        private static readonly RectangleF ContinueBox = new RectangleF(220, 178, 200, 44);
        private static readonly RectangleF RestartBox = new RectangleF(220, 234, 200, 44);

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            RectangleF v = Viewport();
            if (!v.Contains(e.Location)) return;
            var p = new PointF((e.X - v.X) * W / v.Width, (e.Y - v.Y) * H / v.Height);
            if (ExitBox.Contains(p)) { if (state == ScreenState.Menu || state == ScreenState.Entering) Close(); else ReturnToMenu(); }
            else if (MuteBox.Contains(p)) muted = !muted;
            else if (PauseBox.Contains(p)) TogglePause();
            else if (state == ScreenState.Menu)
            {
                for (int i = 0; i < entries.Count; i++)
                    if (Row(i).Contains(p)) { selected = i; StartGame(); break; }
            }
            else if (state == ScreenState.Paused && ContinueBox.Contains(p)) TogglePause();
            else if ((state == ScreenState.Paused || state == ScreenState.Results) && RestartBox.Contains(p)) StartGame();
            else if (state == ScreenState.Results && ContinueBox.Contains(p)) ReturnToMenu();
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
                {
                    Theme.TextCentered(g, "MANCADE", Theme.F(32), Theme.Gold, new RectangleF(0, 12, W, 48));
                    Theme.TextCentered(g, "Choose a game", Theme.F(16), Color.White, new RectangleF(0, 60, W, 26));
                    for (int i = 0; i < entries.Count; i++)
                    {
                        var entry = entries[i];
                        Box(g, Row(i), entry.Name + (entry.Create == null ? "  ·  Coming soon" : "  ·  Best " + scores.Best(entry.Id)), i == selected);
                    }
                    Theme.TextCentered(g, message ?? "↑ / ↓ select   •   Enter play", Theme.F(14), Theme.CreamText, new RectangleF(0, 306, W, 32));
                }
                else if (state == ScreenState.Paused || state == ScreenState.Results)
                {
                    using (var b = new SolidBrush(Color.FromArgb(205, 25, 16, 38))) g.FillRectangle(b, 0, 0, W, H);
                    Theme.TextCentered(g, state == ScreenState.Paused ? "Paused" : "Game finished", Theme.F(28), Theme.Gold, new RectangleF(0, 80, W, 48));
                    if (state == ScreenState.Results) Theme.TextCentered(g, "Score: " + result.Score, Theme.F(18), Color.White, new RectangleF(0, 130, W, 36));
                    Box(g, ContinueBox, state == ScreenState.Paused ? "Resume" : "Selection", true);
                    Box(g, RestartBox, "Restart");
                }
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
