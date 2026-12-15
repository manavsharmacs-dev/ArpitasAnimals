using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>The chat on screen: ChatUi draws it, and the two boxes she types in are real text boxes on top.</summary>
    internal sealed class ChatWindow : Form
    {
        private readonly ChatUi ui;
        private readonly Timer timer = new Timer { Interval = 33 };
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly TextBox say, keyBox;
        private readonly Label hint;
        private double last;
        private bool wasFast;
        private float k = 1;
        private string key;

        public ChatWindow(PetChat chat, SpriteLibrary art, Icon icon, Func<bool> night)
        {
            ui = new ChatUi(chat, art, Roster.All[0].Id) { Night = night, HasKey = () => key != null };
            key = KeyVault.Load();
            Text = "Chat - Arpita's Animals";
            Icon = icon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            BackColor = Theme.Cream;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            say = new TextBox { Multiline = true, BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = Theme.Body, MaxLength = 6000, AcceptsReturn = true };
            keyBox = new TextBox { BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(255, 249, 241), ForeColor = Theme.Body, UseSystemPasswordChar = true, MaxLength = 400 };
            Controls.Add(say); Controls.Add(keyBox);
            // The box's hint (multi-line boxes have none of their own).
            hint = new Label { AutoSize = false, BackColor = Color.White, ForeColor = Theme.LockedText, Cursor = Cursors.IBeam, TextAlign = ContentAlignment.TopLeft };
            hint.Click += (s, e) => say.Focus();
            Controls.Add(hint); hint.BringToFront();
            say.TextChanged += (s, e) => { bool has = say.Text.Trim().Length > 0; if (has != ui.HasText) { ui.HasText = has; Invalidate(); } hint.Visible = say.TextLength == 0 && say.Visible; say.ScrollBars = say.GetLineFromCharIndex(say.TextLength) > 1 ? ScrollBars.Vertical : ScrollBars.None; };
            say.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && !e.Shift) { e.SuppressKeyPress = true; SendIt(); } };
            keyBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SaveKey(); } };
            foreach (TextBox t in new[] { say, keyBox })
            {
                t.MouseWheel += (s, e) => OnMouseWheel(e);
                t.KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.A) { e.SuppressKeyPress = true; ((TextBox)s).SelectAll(); } };
            }

            ui.Send = SendIt;
            ui.Close = Hide;
            ui.AskThis = Ask;
            ui.Copy = t => { try { Clipboard.SetText(t.Replace("\r", "").Replace("\n", Environment.NewLine)); ui.Copied(); } catch (Exception) { } };
            ui.SaveKey = SaveKey;
            ui.RemoveKey = () => { KeyVault.Remove(); key = null; ui.DoneWithKey(); Arrange(); };
            ui.GetKey = () => { try { Process.Start(new ProcessStartInfo("https://platform.deepseek.com/api_keys") { UseShellExecute = true }); } catch (Exception ex) { Log.Write("Couldn't open the DeepSeek page: " + ex.Message); } };
            chat.Changed += () => { if (Visible) Invalidate(); };
            timer.Tick += (s, e) =>
            {
                double now = clock.Elapsed.TotalSeconds;
                ui.Tick(Math.Min(0.2, now - last)); last = now;
                int want = ui.Fast ? 50 : 125;
                if (timer.Interval != want) timer.Interval = want;
                if (ui.Fast || wasFast) Invalidate(); else Invalidate(Rectangle.Ceiling(new RectangleF(0, 0, ChatUi.StageArea.Width * k, ChatUi.StageArea.Height * k)));
                wasFast = ui.Fast;
            };
            Fit(Screen.PrimaryScreen);
        }

        protected override CreateParams CreateParams { get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x00020000; return cp; } }      // a shadow

        private void Fit(Screen screen)
        {
            float dpi;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1f, g.DpiX / 96f);
            Rectangle wa = screen.WorkingArea;
            k = Math.Min(dpi, Math.Min((wa.Width - 24) / ChatUi.W, (wa.Height - 24) / ChatUi.H));
            ClientSize = new Size((int)Math.Round(ChatUi.W * k), (int)Math.Round(ChatUi.H * k));
            say.Font = new Font("Segoe UI", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            keyBox.Font = new Font("Segoe UI", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            Arrange();
        }

        private void Arrange()
        {
            void Place(Control c, RectangleF r, bool show) { c.Bounds = new Rectangle((int)(r.X * k), (int)(r.Y * k), (int)(r.Width * k), (int)(r.Height * k)); if (c.Visible != show) c.Visible = show; }
            Place(say, ChatUi.InputBox, !ui.KeyPage);
            Place(keyBox, ChatUi.KeyBox, ui.KeyPage);
            hint.Font = say.Font; hint.Text = "Ask " + Roster.Find(ui.Pet).Name + " anything...";
            hint.Bounds = new Rectangle(say.Left + 3, say.Top, say.Width - 3, say.Height); hint.Visible = !ui.KeyPage && say.TextLength == 0;
            if (Visible) (ui.KeyPage ? keyBox : say).Focus();
            Invalidate();
        }

        /// <summary>Opens the chat with this one.</summary>
        public void TalkTo(string id)
        {
            ui.TalkTo(id);
            if (!Visible)
            {
                Screen screen = Screen.FromPoint(Cursor.Position);
                Fit(screen);
                Location = new Point(screen.WorkingArea.X + (screen.WorkingArea.Width - Width) / 2, screen.WorkingArea.Y + (screen.WorkingArea.Height - Height) / 2);
                Show();
            }
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate(); BringToFront();
            Arrange();
        }

        private void SendIt()
        {
            string t = say.Text.Trim();
            if (t.Length == 0 || ui.Chat.Who != null) return;
            say.Clear();
            Ask(t);
        }

        private async void Ask(string text)
        {
            if (key == null || ui.Chat.Who != null) return;
            string low = text.ToLowerInvariant();
            if (new[] { "thank", "love you", "love u", "good boy", "good girl", "cute", "<3" }.Any(low.Contains)) ui.Hearts();
            ui.ToNewest();
            await ui.Chat.Ask(ui.Pet, text.Replace("\r\n", "\n"), key);
        }

        private async void SaveKey()
        {
            if (ui.Checking) return;
            string k2 = PetChat.CleanKey(keyBox.Text);
            if (k2 == null) { ui.KeyMessage = "That doesn't look like a DeepSeek key. They start with sk- and have no spaces."; keyBox.SelectAll(); Invalidate(); return; }
            ui.Checking = true; ui.KeyMessage = null; Invalidate();
            string problem = await PetChat.CheckKey(k2);
            ui.Checking = false;
            if (problem != null && !problem.StartsWith("The key works")) { ui.KeyMessage = problem; keyBox.SelectAll(); Invalidate(); return; }
            if (!KeyVault.Save(k2)) { ui.KeyMessage = "I couldn't save it on this computer. Try again?"; Invalidate(); return; }
            key = k2;
            keyBox.Clear();
            ui.DoneWithKey();
            ui.Hearts();
            if (problem != null) MessageBox.Show(this, problem, "Arpita's Animals");
            Arrange();
        }

        // ---------- Form ----------

        private PointF L(Point p) => new PointF(p.X / k, p.Y / k);
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.ScaleTransform(k, k); ui.Paint(e.Graphics); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (ui.MouseMove(L(e.Location))) Invalidate(); Cursor = ui.Clickable(L(e.Location)) ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (ui.DragArea(L(e.Location))) { NativeExtra.BeginWindowDrag(Handle); return; }
            ui.MouseDown(L(e.Location)); Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            ui.MouseUp(L(e.Location));
            if (Visible) Arrange();
        }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); ui.MouseLeave(); Invalidate(); }
        protected override void OnMouseWheel(MouseEventArgs e) { ui.Wheel(L(PointToClient(Cursor.Position)), e.Delta * 0.5f); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; Hide(); } }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (Visible) { last = clock.Elapsed.TotalSeconds; timer.Start(); } else timer.Stop(); }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeExtra.RoundCorners(Handle);
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }
}
