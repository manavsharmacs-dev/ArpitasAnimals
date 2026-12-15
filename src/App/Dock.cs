using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>
    /// The little bar on the desktop (near the taskbar) with a face for each animal that's out.
    /// Click a face for that animal's controls, the house for the main screen. Drag to move it.
    /// </summary>
    internal sealed class Dock : IDisposable
    {
        private const float Item = 48, Gap = 8, Pad = 10, Label = 30;
        /// <summary>Buttons before the animals: house, treats, party, postcard, underwater, chat.</summary>
        public const int Tools = 6;
        private static readonly string[] ToolNames = { "Arpita's Animals", "Treats", "Party!", "Postcard", "Go underwater", "Chat" };

        private readonly SpriteLibrary art;
        private readonly LayeredWindow win = new LayeredWindow(false);
        private readonly Func<double> dpi;
        private List<string> ids = new List<string>();
        private int hover = -1;
        private Point downAt;
        private Point winAtDown;
        private bool down, dragging;
        private Point pos;
        private bool hasPos;
        private string lastKey;

        public event Action OpenMain;
        /// <summary>The treats button (with its spot on screen, to open the tray above it).</summary>
        public event Action<Rectangle> Treats;
        public event Action Party;
        public event Action Postcard;
        public event Action Chat;
        /// <summary>The go-down / come-up button.</summary>
        public event Action Dive;
        private bool under;
        public void SetUnderwater(bool value) { if (under == value) return; under = value; if (win.IsShown) Redraw(true); }
        public event Action<string> OpenPanel;
        /// <summary>Raised after the user drags the dock somewhere new.</summary>
        public event Action<Point> Moved;

        public Dock(SpriteLibrary art, Func<double> dpi)
        {
            this.art = art;
            this.dpi = dpi;
            win.Text = "Arpita's Animals";
            win.MouseMove += OnMove;
            win.MouseDown += OnDown;
            win.MouseUp += OnUp;
            win.MouseLeave += (s, e) => { if (!down) { hover = -1; Redraw(); } };
            win.SetOnTop(true);
        }

        public void SetPosition(Point? p)
        {
            hasPos = p.HasValue;
            if (p.HasValue) pos = p.Value;
            lastKey = null;
        }

        /// <summary>Shows the dock with these animals (or hides it when `visible` is false).</summary>
        public void Update(List<string> outIds, bool visible)
        {
            if (!visible) { win.HideWindow(); lastKey = null; return; }
            ids = new List<string>(outIds);
            if (hover >= ids.Count + Tools) hover = -1;
            Redraw();
        }

        public void Hide() { win.HideWindow(); lastKey = null; }

        public LayeredWindow Window => win;
        public void ReassertZOrder() => win.ReassertZOrder();

        private double K => dpi();

        private void Redraw(bool force = false)
        {
            string key = string.Join(",", ids) + "|" + hover + "|" + K + under + "|" + pos + hasPos;
            if (!force && key == lastKey) return;
            lastKey = key;
            using (Bitmap bmp = RenderDock(art, ids.ToArray(), K, hover, under))
            {
                if (!hasPos)
                {
                    Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                    pos = new Point(wa.Right - bmp.Width - 16, wa.Bottom - bmp.Height - 8);
                }
                pos = ClampToScreen(pos, bmp.Size);
                win.SetContent(bmp, pos.X, pos.Y);
            }
        }

        private static Point ClampToScreen(Point p, Size s)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x = Math.Max(wa.Left, Math.Min(p.X, wa.Right - s.Width));
            int y = Math.Max(wa.Top, Math.Min(p.Y, wa.Bottom - s.Height));
            return new Point(x, y);
        }

        /// <summary>The dock's spot on screen.</summary>
        public Rectangle Bounds => new Rectangle(pos, win.ContentSize);

        /// <summary>Index under the mouse: 0 = house, 1-5 = treats/party/postcard/dive/chat, then the animals; -1 = none.</summary>
        private int IndexAt(Point client)
        {
            double k = K;
            float y0 = (float)(Label * k), y1 = (float)((Label + Pad * 2 + Item) * k);
            if (client.Y < y0 || client.Y > y1) return -1;
            float x = (float)(client.X / k) - Pad;
            if (x < 0) return -1;
            int i = (int)(x / (Item + Gap));
            if (i > ids.Count + Tools - 1 || x - i * (Item + Gap) > Item) return -1;
            return i;
        }

        private void OnMove(object sender, MouseEventArgs e)
        {
            if (down && !dragging && (Math.Abs(Cursor.Position.X - downAt.X) > 4 || Math.Abs(Cursor.Position.Y - downAt.Y) > 4))
                dragging = true;
            if (dragging)
            {
                pos = new Point(winAtDown.X + Cursor.Position.X - downAt.X, winAtDown.Y + Cursor.Position.Y - downAt.Y);
                hasPos = true;
                Redraw();
                return;
            }
            int h = IndexAt(e.Location);
            if (h != hover) { hover = h; Redraw(); }
        }

        private void OnDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            down = true;
            dragging = false;
            downAt = Cursor.Position;
            winAtDown = pos;
        }

        private void OnUp(object sender, MouseEventArgs e)
        {
            if (!down) return;
            down = false;
            if (dragging)
            {
                dragging = false;
                Moved?.Invoke(pos);
                return;
            }
            int i = IndexAt(e.Location);
            if (i == 0) OpenMain?.Invoke();
            else if (i == 1) Treats?.Invoke(Bounds);
            else if (i == 2) Party?.Invoke();
            else if (i == 3) Postcard?.Invoke();
            else if (i == 4) Dive?.Invoke();
            else if (i == 5) Chat?.Invoke();
            else if (i >= Tools && i < ids.Count + Tools) OpenPanel?.Invoke(ids[i - Tools]);
        }

        /// <summary>Draws the dock (shared with the screenshot renderer).</summary>
        public static Bitmap RenderDock(SpriteLibrary art, string[] ids, double k, int? hover, bool under = false)
        {
            int n = ids.Length + Tools;
            float wl = Pad * 2 + n * Item + (n - 1) * Gap;
            float hl = Label + Pad * 2 + Item;
            var bmp = new Bitmap(Math.Max(1, (int)Math.Ceiling(wl * k)), Math.Max(1, (int)Math.Ceiling(hl * k)), PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                Theme.Setup(g);
                g.ScaleTransform((float)k, (float)k);
                var bar = new RectangleF(0.5f, Label, wl - 1, hl - Label - 0.5f);
                Theme.FillRound(g, bar, 18, Color.FromArgb(242, Theme.Crimson));
                Theme.StrokeRound(g, bar, 18, Theme.CrimsonDark, 2);

                for (int i = 0; i < n; i++)
                {
                    var r = new RectangleF(Pad + i * (Item + Gap), Label + Pad, Item, Item);
                    bool hot = hover == i;
                    if (i == 0)
                    {
                        Theme.FillRound(g, r, 14, hot ? Color.FromArgb(214, 76, 92) : Theme.CrimsonLight);
                        Theme.House(g, new RectangleF(r.X + 13, r.Y + 12, 22, 22), Theme.CreamText);
                    }
                    else if (i < Tools)
                    {
                        Theme.FillRound(g, r, 14, hot ? Color.FromArgb(214, 76, 92) : Theme.CrimsonLight);
                        ToolIcon(g, i, r, under);
                    }
                    else
                    {
                        PetInfo p = Roster.Find(ids[i - Tools]);
                        uint a = p.Accent;
                        using (var b = new SolidBrush(Color.FromArgb((int)((a >> 16) & 255), (int)((a >> 8) & 255), (int)(a & 255))))
                            g.FillEllipse(b, r);
                        var clip = new GraphicsPath();
                        clip.AddEllipse(r);
                        GraphicsState st = g.Save();
                        g.SetClip(clip);
                        art.DrawPortrait(g, p.Id, new RectangleF(r.X + 3, r.Y + 6, r.Width - 6, r.Height - 6), 0, 2);
                        g.Restore(st);
                        using (var pen = new Pen(hot ? Color.White : Theme.CreamText, hot ? 3.5f : 2.5f)) g.DrawEllipse(pen, r);
                    }
                }

                if (hover.HasValue && hover.Value >= 0 && hover.Value < n)
                {
                    string label = hover.Value == 4 && under ? "Back up to the land" : hover.Value < Tools ? ToolNames[hover.Value] : Roster.Find(ids[hover.Value - Tools]).Name + "'s controls";
                    float tw = Theme.Measure(g, label, Theme.F(13)) + 20;
                    float cx = Pad + hover.Value * (Item + Gap) + Item / 2;
                    float lx = Math.Max(0, Math.Min(wl - tw, cx - tw / 2));
                    var lr = new RectangleF(lx, 2, tw, Label - 6);
                    Theme.FillRound(g, lr, 10, Theme.CrimsonDark);
                    Theme.TextCentered(g, label, Theme.F(13), Theme.CreamText, lr);
                }
            }
            return bmp;
        }

        /// <summary>Pixel icons for the treat jar, party popper and camera.</summary>
        private static void ToolIcon(Graphics g, int i, RectangleF r, bool under)
        {
            Frame f;
            if (i == 1) f = Pix.Treats["bone"];
            else if (i == 2) f = Pix.Map(
                "......y.p..",
                "..p.....y..",
                "....kkk..p.",
                "...kpyk.y..",
                "..kpyrk....",
                ".kpyrrk..y.",
                "kpyrrk..p..",
                "krrrk......",
                "kkkk.......");
            else if (i == 4)
            {
                string[] down = { "....kkk....", "....kck....", "....kck....", ".kkkkckkkk.", "..kcccccck.", "...kcccck..", "....kcck...", "b..b.kk.b..", ".bb.bbbb.bb", "..........." };
                string[] up = { ".....kk....", "....kcck...", "...kcccck..", "..kcccccck.", ".kkkkckkkk.", "....kck....", "....kck....", "b..bkkk.b..", ".bb.bbbb.bb", "..........." };
                f = Pix.Map(under ? up : down);
            }
            else if (i == 5) f = Pix.Map(
                ".kkkkkkkkk.",
                "kwwwwwwwwwk",
                "kwrrwwwrrwk",
                "kwrrrwrrrwk",
                "kwwrrrrrwwk",
                "kwwwrrrwwwk",
                "kwwwwrwwwwk",
                ".kkwwkkkkk.",
                "..kwk......",
                "..kk.......");
            else f = Pix.Map(
                "...kkkk....",
                "kkkkwwkkkkk",
                "kgggggggggk",
                "kggkkkkkggk",
                "kgkbbBbbkgk",
                "kgkbcbBbkgk",
                "kgkbbbbbkgk",
                "kggkkkkkggk",
                "kgggggggggk",
                "kkkkkkkkkkk");
            float s = 3;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, 1))
                g.DrawImage(b, r.X + (r.Width - f.W * s) / 2, r.Y + (r.Height - f.H * s) / 2, f.W * s, f.H * s);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }

        public void Dispose() => win.Dispose();
    }
}
