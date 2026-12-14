using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ArpitaCore;
using OllyCore;

namespace ArpitaApp
{
    /// <summary>
    /// The little tray of treats that pops up above the dock. She presses on a treat and drags it out
    /// onto the desktop; when she lets go it drops to the taskbar and the animals come running
    /// (whoever loves that treat most comes fastest).
    /// </summary>
    internal sealed class TreatTray : IDisposable
    {
        private const float Cell = 46, Pad = 10, Head = 30;
        private readonly LayeredWindow win = new LayeredWindow(false);
        private readonly LayeredWindow drag = new LayeredWindow(true);
        private readonly Func<double> dpi;
        private readonly Timer autoHide = new Timer { Interval = 12000 };
        private bool shown;
        private Point pos;
        private int hover = -1;
        private string dragging;

        /// <summary>A treat was dropped at this screen point (pixels).</summary>
        public event Action<string, Point> Dropped;

        public TreatTray(Func<double> dpi)
        {
            this.dpi = dpi;
            win.Text = "Treats";
            win.SetOnTop(true);
            drag.SetOnTop(true);
            win.MouseMove += OnMove;
            win.MouseDown += OnDown;
            win.MouseUp += OnUp;
            win.MouseLeave += (s, e) => { if (dragging == null && hover != -1) { hover = -1; Redraw(); } };
            autoHide.Tick += (s, e) => { if (dragging == null) Hide(); };
        }

        public bool Shown => shown;

        public void Toggle(Rectangle dock)
        {
            if (shown) { Hide(); return; }
            double k = dpi();
            Size size = TraySize(k);
            pos = new Point(dock.X + (int)(Pad * k), dock.Y - size.Height + (int)(Head * k) - 4);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            pos.X = Math.Max(wa.Left, Math.Min(pos.X, wa.Right - size.Width));
            pos.Y = Math.Max(wa.Top, pos.Y);
            shown = true;
            Redraw();
            autoHide.Stop(); autoHide.Start();
        }

        public void Hide()
        {
            shown = false;
            win.HideWindow();
            drag.HideWindow();
            dragging = null;
            autoHide.Stop();
        }

        private static Size TraySize(double k)
        {
            float w = Pad * 2 + TreatBook.Foods.Length * Cell, h = Head + Pad + Cell;
            return new Size((int)Math.Ceiling(w * k), (int)Math.Ceiling(h * k));
        }

        private int IndexAt(Point client)
        {
            double k = dpi();
            float x = (float)(client.X / k) - Pad, y = (float)(client.Y / k);
            if (y < Head || y > Head + Cell || x < 0) return -1;
            int i = (int)(x / Cell);
            return i >= 0 && i < TreatBook.Foods.Length ? i : -1;
        }

        private void Redraw()
        {
            if (!shown) return;
            using (Bitmap b = Render(dpi(), hover)) win.SetContent(b, pos.X, pos.Y);
        }

        public static Bitmap Render(double k, int hover)
        {
            Size size = TraySize(k);
            var bmp = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                Theme.Setup(g);
                g.ScaleTransform((float)k, (float)k);
                float w = Pad * 2 + TreatBook.Foods.Length * Cell;
                var card = new RectangleF(0.5f, Head - 4, w - 1, Pad + Cell + 3);
                Theme.FillRound(g, card, 16, Theme.Cream);
                Theme.StrokeRound(g, card, 16, Theme.Crimson, 2.5f);
                string tip = hover >= 0 ? TreatBook.Names[TreatBook.Foods[hover]] + " — drag it out!" : "Drag a treat onto the desktop";
                float tw = Theme.Measure(g, tip, Theme.F(13)) + 20;
                var lr = new RectangleF(Math.Max(0, (w - tw) / 2), 0, tw, Head - 8);
                Theme.FillRound(g, lr, 10, Theme.CrimsonDark);
                Theme.TextCentered(g, tip, Theme.F(13), Theme.CreamText, lr);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                for (int i = 0; i < TreatBook.Foods.Length; i++)
                {
                    var r = new RectangleF(Pad + i * Cell + 3, Head + 2, Cell - 6, Cell - 6);
                    if (i == hover) Theme.FillRound(g, r, 12, Color.FromArgb(255, 226, 232));
                    Frame f = Pix.Treats[TreatBook.Foods[i]];
                    float s = 3;
                    using (Bitmap t = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, 1))
                        g.DrawImage(t, r.X + (r.Width - f.W * s) / 2, r.Y + (r.Height - f.H * s) / 2, f.W * s, f.H * s);
                }
            }
            return bmp;
        }

        private void OnMove(object sender, MouseEventArgs e)
        {
            if (dragging != null) { MoveDrag(); return; }
            int h = IndexAt(e.Location);
            if (h != hover) { hover = h; Redraw(); }
        }

        private void OnDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int i = IndexAt(e.Location);
            if (i < 0) return;
            dragging = TreatBook.Foods[i];
            Frame f = Pix.Treats[dragging];
            int s = Math.Max(1, (int)Math.Round(2 * dpi()));
            using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, s))
            {
                Point c = Cursor.Position;
                drag.SetContent(b, c.X - b.Width / 2, c.Y - b.Height / 2);
            }
            autoHide.Stop(); autoHide.Start();
        }

        private void MoveDrag()
        {
            Point c = Cursor.Position;
            Size sz = drag.ContentSize;
            drag.MoveTo(c.X - sz.Width / 2, c.Y - sz.Height / 2);
        }

        private void OnUp(object sender, MouseEventArgs e)
        {
            if (dragging == null) return;
            string food = dragging;
            dragging = null;
            drag.HideWindow();
            Point c = Cursor.Position;
            // Let go over the tray itself = changed her mind.
            if (new Rectangle(pos, win.ContentSize).Contains(c)) return;
            Dropped?.Invoke(food, c);
        }

        public void Dispose()
        {
            autoHide.Dispose();
            win.Dispose();
            drag.Dispose();
        }
    }
}
