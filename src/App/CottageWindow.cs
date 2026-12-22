using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using ArpitaCore;
using ArpitaApp.Mancade;

namespace ArpitaApp
{
    /// <summary>The inside of the cottage on screen: CottageUi draws it, and the box for the phrase is a real text box.</summary>
    internal sealed class CottageWindow : Form
    {
        private readonly CottageUi ui;
        private readonly ArcadeAssets cabinetAssets = new ArcadeAssets();
        private readonly Timer timer = new Timer { Interval = 66 };
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly TextBox phrase;
        private double last;
        private float k = 1;
        private int cabinetVisit;

        public CottageWindow(SpriteLibrary art, Icon icon, Func<bool> night, Func<SeasonLook> look, ArcadePreferences preferences = null)
        {
            ui = new CottageUi(art) { Night = night, Look = look, Pack = CottageVault.Opened, Close = Hide, OpenArcade = OpenArcade, CabinetAssets = cabinetAssets, Preferences = preferences ?? new ArcadePreferences() };
            ui.TryPhrase = TryPhrase;
            Text = "Arpita's cottage"; Icon = icon;
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            phrase = new TextBox { BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = Theme.Body, MaxLength = 200, TextAlign = HorizontalAlignment.Center, Visible = false };
            phrase.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TryPhrase(); } };
            Controls.Add(phrase);
            timer.Tick += (s, e) => { double now = clock.Elapsed.TotalSeconds; ui.Tick(Math.Min(0.2, now - last)); last = now; Invalidate(); };
        }

        private async void OpenArcade()
        {
            if (ui.CabinetClip == "activated" || ui.Locked || ui.Showing != CottageUi.Page.Room) return;
            int visit = ++cabinetVisit;
            ui.SetCabinetClip("activated");
            try
            {
                Invalidate();
                if (!ui.Preferences.Reduced) await System.Threading.Tasks.Task.Delay(320);
                if (IsDisposed || !Visible || visit != cabinetVisit || ui.Showing != CottageUi.Page.Room) return;
                using (var window = new ArcadeWindow(Icon, preferences: ui.Preferences)) window.ShowDialog(this);
            }
            catch (Exception ex) { Log.Write("Mancade could not open: " + ex.GetType().Name); }
            finally
            {
                if (!IsDisposed && visit == cabinetVisit) { ui.SetCabinetClip("return"); Invalidate(); }
            }
        }

        protected override CreateParams CreateParams { get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x00020000; return cp; } }      // a shadow

        public void Open()
        {
            if (ui.Pack == null) ui.Pack = CottageVault.Opened;
            if (!Visible)
            {
                ui.Back();
                Screen screen = Screen.FromPoint(Cursor.Position);
                Rectangle wa = screen.WorkingArea;
                float dpi;
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1f, g.DpiX / 96f);
                k = Math.Min(dpi, Math.Min((wa.Width - 24) / CottageUi.W, (wa.Height - 24) / CottageUi.H));
                ClientSize = new Size((int)Math.Round(CottageUi.W * k), (int)Math.Round(CottageUi.H * k));
                Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
                phrase.Font = new Font("Segoe UI", 18 * k, FontStyle.Regular, GraphicsUnit.Pixel);
                Show();
            }
            Activate(); BringToFront();
            Arrange();
        }

        private void Arrange()
        {
            RectangleF r = CottageUi.PhraseBox;
            phrase.Bounds = new Rectangle((int)(r.X * k), (int)(r.Y * k), (int)(r.Width * k), (int)(r.Height * k));
            phrase.Visible = ui.Locked;
            if (ui.Locked) phrase.Focus(); else Focus();
            Invalidate();
        }

        private async void TryPhrase()
        {
            if (ui.Opening || !ui.Locked || phrase.Text.Trim().Length == 0) return;
            ui.Opening = true; phrase.ReadOnly = true; Invalidate();
            bool ok = await CottageVault.TryPhrase(phrase.Text);
            ui.Opening = false; phrase.ReadOnly = false;
            if (ok) { ui.Pack = CottageVault.Opened; phrase.Clear(); } else { ui.Message = "That's not it. Check the spelling and try again."; phrase.SelectAll(); }
            Arrange();
        }

        private PointF L(Point p) => new PointF(p.X / k, p.Y / k);
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.ScaleTransform(k, k); ui.Paint(e.Graphics); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (ui.MouseMove(L(e.Location))) Invalidate(); Cursor = ui.Clickable(L(e.Location)) ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (ui.DragArea(L(e.Location))) { NativeExtra.BeginWindowDrag(Handle); return; }
            ui.MouseDown(L(e.Location));
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left) { ui.MouseUp(L(e.Location)); Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); ui.MouseLeave(); }
        protected override void OnMouseWheel(MouseEventArgs e) { ui.Wheel(e.Delta * 0.5f); Invalidate(); }
        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (key == Keys.Escape) { if (ui.Locked || !ui.Back()) Hide(); Invalidate(); return true; }
            if (!ui.Locked && (key == Keys.Left || key == Keys.Right)) { ui.Turn(key == Keys.Left ? -1 : 1); Invalidate(); return true; }
            return base.ProcessCmdKey(ref m, key);
        }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (Visible) { last = clock.Elapsed.TotalSeconds; timer.Start(); } else { timer.Stop(); cabinetVisit++; ui.SetCabinetClip(null); } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); NativeExtra.RoundCorners(Handle); }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing) { if (disposing) { timer.Dispose(); cabinetAssets.Dispose(); } base.Dispose(disposing); }
    }
}
