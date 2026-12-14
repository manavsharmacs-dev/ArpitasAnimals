using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ArpitaApp
{
    /// <summary>
    /// A borderless window that shows a MainUi (the main screen, or one animal's control panel).
    /// Scales the logical canvas to the screen, and only animates while visible.
    /// </summary>
    internal sealed class UiWindow : Form
    {
        private readonly MainUi ui;
        private readonly Timer timer = new Timer();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private double last;
        private float k = 1;

        public UiWindow(MainUi ui, string title, bool showInTaskbar, Icon icon)
        {
            this.ui = ui;
            Text = title;
            Icon = icon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = showInTaskbar;
            KeyPreview = true;
            BackColor = Theme.Cream;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            timer.Interval = 100;
            timer.Tick += OnTimer;
            FitToScreen(Screen.PrimaryScreen);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000;   // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeExtra.RoundCorners(Handle);
        }

        /// <summary>Size the window for this screen: scaled for DPI, shrunk to fit small laptop screens.</summary>
        public void FitToScreen(Screen screen)
        {
            float dpi;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1f, g.DpiX / 96f);
            Rectangle wa = screen.WorkingArea;
            k = Math.Min(dpi, Math.Min((wa.Width - 24) / ui.W, (wa.Height - 24) / ui.H));
            ClientSize = new Size((int)Math.Round(ui.W * k), (int)Math.Round(ui.H * k));
        }

        public void CenterOn(Screen screen)
        {
            Rectangle wa = screen.WorkingArea;
            Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
        }

        /// <summary>Show near a point (screen pixels), kept on screen.</summary>
        public void PlaceNear(Point p)
        {
            Rectangle wa = Screen.FromPoint(p).WorkingArea;
            int x = Math.Max(wa.Left + 8, Math.Min(p.X - Width / 2, wa.Right - Width - 8));
            int y = Math.Max(wa.Top + 8, Math.Min(p.Y - Height - 16, wa.Bottom - Height - 8));
            Location = new Point(x, y);
        }

        public void ShowWindow()
        {
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
            Invalidate();
        }

        private PointF Logical(Point p) => new PointF(p.X / k, p.Y / k);

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.ScaleTransform(k, k);
            ui.Paint(e.Graphics);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF p = Logical(e.Location);
            if (ui.MouseMove(p)) Invalidate();
            Cursor = ui.IsClickable(p) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            PointF p = Logical(e.Location);
            if (ui.IsWindowDragArea(p))
            {
                NativeExtra.BeginWindowDrag(Handle);
                return;
            }
            ui.MouseDown(p);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            ui.MouseUp(Logical(e.Location));
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            ui.MouseLeave();
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape && ui.KeyEscape()) Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateTimer();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateTimer();
        }

        /// <summary>Animate only while the window can actually be seen.</summary>
        private void UpdateTimer()
        {
            bool run = Visible && WindowState != FormWindowState.Minimized;
            if (run && !timer.Enabled) { last = clock.Elapsed.TotalSeconds; timer.Start(); }
            else if (!run && timer.Enabled) timer.Stop();
        }

        private void OnTimer(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            double dt = Math.Min(0.2, now - last);
            last = now;
            if (ui.Tick(dt)) Invalidate();
            int want = ui.WantsFastFrames ? 33 : 100;
            if (timer.Interval != want) timer.Interval = want;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;     // Alt+F4 just hides it; the animals keep playing
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }
}
