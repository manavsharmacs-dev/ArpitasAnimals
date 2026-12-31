using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>
    /// Inside her cottage: photos in the gold frame with the day each was taken on the plate below, a letter on the
    /// side table, a calendar that counts down to the next special day, and the two of them by the fire.
    /// CottageWindow puts it on screen. The room is Art/homes/cottage_room.png (tools/cottage_room.py), four times as big;
    /// mac/Sources/CottageView.swift is the same on the Mac.
    /// </summary>
    internal sealed class CottageUi
    {
        public const float W = 960, H = 600;
        private static RectangleF R(float x, float y, float w, float h) => new RectangleF(x * 4, y * 4, w * 4, h * 4);
        private static readonly RectangleF FrameBox = R(80, 13, 76, 57), Plaque = R(92, 79, 52, 8), Calendar = R(181, 9, 38, 33), Envelope = R(24, 73, 24, 15), Glass = R(15, 18, 38, 40), Cabinet = R(65, 71, 24, 54);
        /// <summary>The arcade machine's one game, in the browser. It plays without wifi after it has been opened once with it.</summary>
        public const string Arcade = "https://arpadrive.chuchobay-racers.workers.dev";
        public static readonly RectangleF PhraseBox = new RectangleF(298, 334, 364, 28);
        private static readonly RectangleF Paper = new RectangleF(190, 26, 580, 548), PaperText = new RectangleF(236, 66, 488, 462);

        public enum Page { Room, Photo, Letter, Days }
        public Page Showing = Page.Room;
        public CottagePack Pack;
        public bool Locked => Pack == null;
        public bool Opening;
        public string Message;
        public Func<bool> Night = () => false;
        public Func<SeasonLook> Look = () => SeasonLook.Plain;
        public Func<DateTime> Today = () => DateTime.Today;
        public Action Close, TryPhrase;

        private readonly SpriteLibrary art;
        private readonly UiFrame ui = new UiFrame();
        private readonly Dictionary<CottagePhoto, Image> pictures = new Dictionary<CottagePhoto, Image>();
        private static Bitmap room, dressed;
        private static string dressedFor = "";
        private int photo;
        private float scroll, letterH;
        private double time;

        public CottageUi(SpriteLibrary art) { this.art = art; }

        public void Tick(double dt) { time += dt; }
        public bool MouseMove(PointF p) => ui.MouseMove(p);
        public void MouseDown(PointF p) => ui.MouseDown(p);
        public void MouseUp(PointF p) => ui.MouseUp(p);
        public void MouseLeave() => ui.MouseLeave();
        public bool Clickable(PointF p) => ui.At(p)?.Click != null;
        public bool DragArea(PointF p) => Showing == Page.Room && ui.At(p) == null;
        public void Wheel(float by) { if (Showing == Page.Letter) scroll = Math.Max(0, Math.Min(Math.Max(0, letterH - PaperText.Height), scroll - by)); else if (by != 0) Turn(by < 0 ? 1 : -1); }
        public void Turn(int by) { if (Pack != null && Pack.Photos.Count > 0 && Showing != Page.Letter) photo = (photo + by + Pack.Photos.Count) % Pack.Photos.Count; }
        /// <summary>Back to the room; false if she's already there.</summary>
        public bool Back() { if (Showing == Page.Room) return false; Showing = Page.Room; return true; }

        private Image Picture(CottagePhoto p)
        {
            if (!pictures.TryGetValue(p, out Image img))
                try { img = Image.FromStream(new MemoryStream(p.Jpeg)); } catch (Exception ex) { Log.Write("Couldn't show a photo: " + ex.GetType().Name); }
            return pictures[p] = img;
        }

        private static Bitmap Art(string name)
        {
            Frame f = SpriteLibrary.LoadHome(name);
            if (f == null) return null;
            return SpriteLibrary.ToBitmap(f.Px, f.W, f.H, 1);
        }

        // ---------- Drawing ----------

        public void Paint(Graphics g)
        {
            Theme.Setup(g);
            ui.BeginPaint();
            try
            {
                DrawRoom(g);
                if (Locked) DrawLock(g);
                else if (Showing == Page.Photo) DrawPhoto(g);
                else if (Showing == Page.Letter) DrawLetter(g);
                else if (Showing == Page.Days) DrawDays(g);
                bool back = !Locked && Showing != Page.Room;
                Button(g, "close", new RectangleF(W - 50, 14, 36, 36), "×", () => { if (!Back()) Close?.Invoke(); }, 24);
                using (var p = new Pen(Pixel(0x3a2630), 4)) g.DrawRectangle(p, 2, 2, W - 4, H - 4);
            }
            finally { ui.EndPaint(); }
        }

        private static Color Pixel(int rgb, int a = 255) => Color.FromArgb(a, rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);
        private static void Fill(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        /// <summary>A block of the room's big pixels.</summary>
        private static void Dot(Graphics g, Color c, double x, double y, double w = 1, double h = 1) => Fill(g, c, (float)Math.Floor(x) * 4, (float)Math.Floor(y) * 4, (float)w * 4, (float)h * 4);
        private static double Hash(int a, int b) { double v = Math.Sin(a * 127.1 + b * 311.7) * 43758.5453; return v - Math.Floor(v); }

        private void Button(Graphics g, string id, RectangleF r, string text, Action click, float size = 20)
        {
            ui.Add(id, r, click);
            Theme.FillRound(g, r, 10, ui.IsHover(id) ? Theme.ButtonRedHover : Theme.ButtonRed);
            Theme.StrokeRound(g, r, 10, Theme.CrimsonDark, 2);
            Theme.TextCentered(g, text, Theme.F(size), Color.White, new RectangleF(r.X, r.Y - 1, r.Width, r.Height));
        }

        private static void Picture(Graphics g, Image img, RectangleF box)
        {
            if (img == null) return;
            float s = Math.Min(box.Width / img.Width, box.Height / img.Height), w = img.Width * s, h = img.Height * s;
            InterpolationMode old = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(img, new RectangleF(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h));
            g.InterpolationMode = old;
        }

        private void DrawRoom(Graphics g)
        {
            SeasonLook look = Look();
            bool night = Night(), snow = look.Id == "christmas" || look.Snow > 0;
            DateTime today = Today();
            // what's outside
            using (var b = new LinearGradientBrush(new RectangleF(Glass.X, Glass.Y - 1, Glass.Width, Glass.Height + 2), night ? Pixel(0x201c4c) : Pixel(0x7ec8f0), night ? Pixel(0x6e4e8c) : Pixel(0xffe2ce), 90f)) g.FillRectangle(b, Glass);
            if (night) for (int i = 0; i < 12; i++) { if ((int)(time + i) % 7 != 0) Dot(g, Pixel(0xfff4c8), 15 + Hash(i, 1) * 37, 18 + Hash(i, 2) * 26); }
            for (int x = 0; x < 38; x++) { double up = 7 + Math.Sin(x * 0.2) * 2; Dot(g, snow ? Pixel(0xeef4ff) : night ? Pixel(0x2f5a50) : Color.FromArgb((int)look.Hill), 15 + x, 58 - Math.Floor(up), 1, Math.Floor(up)); }
            if (snow) for (int i = 0; i < 26; i++) Dot(g, Color.White, 15 + (Hash(i, 3) * 38 + Math.Sin(time + i) * 2 + 38) % 37, 18 + (Hash(i, 4) * 40 + time * (5 + i % 4)) % 39);
            else if (look.FallColors.Length > 0)
                for (int i = 0; i < 14; i++)
                {
                    Color c = Color.FromArgb((int)look.FallColors[i % look.FallColors.Length]);
                    bool lights = look.Fall == "firefly" || look.Fall == "firework" || look.Fall == "spark";
                    if (!lights) Dot(g, c, 15 + (Hash(i, 3) * 38 + Math.Sin(time + i) * 3 + 38) % 37, 18 + (Hash(i, 4) * 40 + time * (3 + i % 3)) % 39);
                    else if (night && Math.Sin(time * 2 + i * 1.7) > 0.2) Dot(g, c, 15 + Hash(i, 3) * 37, (look.Fall == "firework" ? 19 : 36) + Hash(i, 4) * 18);
                }
            if (room == null) { room = Art("cottage_room"); }
            if (dressedFor != look.Id) { dressedFor = look.Id; dressed = look.Id == "" ? null : Art("cottage_" + look.Id); }
            g.DrawImage(room, new RectangleF(0, 0, W, H), new RectangleF(0, 0, room.Width, room.Height), GraphicsUnit.Pixel);
            // the fire, and its glow
            int beat = (int)(time * 7);
            for (int i = 0; i < 18 && look.Id != "summer"; i++)      // (flowers in the hearth in summer)
            {
                double mid = 1 - Math.Abs(i - 8.5) / 9, tall = 4 + mid * 12 + Hash(i, beat) * 5;
                Dot(g, Pixel(0xe8552c), 191 + i, 104 - tall, 1, tall);
                if (mid > 0.15) Dot(g, Pixel(0xffa23a), 191 + i, 104 - tall * 0.68, 1, tall * 0.68);
                if (mid > 0.4) Dot(g, Pixel(0xffe27a), 191 + i, 104 - tall * 0.36, 1, tall * 0.36);
            }
            if (look.Id != "summer") using (var path = new GraphicsPath())
            {
                path.AddEllipse(560, 260, 480, 330);
                using (var b = new PathGradientBrush(path) { CenterColor = Pixel(0xffa850, night ? 74 + beat % 3 * 5 : 40 + beat % 3 * 4), SurroundColors = new[] { Pixel(0xffa850, 0) } }) g.FillPath(b, path);
            }
            if (dressed != null) g.DrawImage(dressed, new RectangleF(0, 0, W, H), new RectangleF(0, 0, dressed.Width, dressed.Height), GraphicsUnit.Pixel);
            // the arcade machine, with its name over the screen
            foreach (var k in new[] { (65, 71, 24, 54, 0x3a2630), (67, 73, 20, 50, 0x961828), (68, 74, 18, 8, 0xfbd876), (69, 85, 16, 18, 0x141a3a), (70, 86, 14, 6, 0x7ec8f0), (70, 92, 14, 10, 0x4a4a5a), (76, 93, 2, 2, 0xffffff), (76, 98, 2, 3, 0xffffff), (73, 97, 8, 4, 0xc81e32), (74, 95, 6, 2, 0xc81e32), (73, 101, 2, 2, 0x141a3a), (79, 101, 2, 2, 0x141a3a), (66, 104, 22, 6, 0x3a2630), (71, 105, 2, 3, 0xffffff), (70, 103, 4, 3, 0xc81e32), (78, 106, 3, 3, 0xfbd876), (82, 106, 3, 3, 0x5fc8ff), (72, 113, 10, 8, 0x3a2630), (76, 115, 2, 3, 0xfbd876) }) Dot(g, Pixel(k.Item5), k.Item1, k.Item2, k.Item3, k.Item4);
            Theme.TextCentered(g, "ARPADRIVE", Theme.F(12), Theme.Crimson, new RectangleF(272, 296, 72, 32));
            // the two of them on the rug
            art.DrawPortrait(g, "arpita", new RectangleF(372, 364, 100, 190), time, 2);
            art.DrawPortrait(g, "manny", new RectangleF(478, 354, 110, 200), time + 0.7, 2, "idle", false);
            float bob = (float)Math.Sin(time * 2) * 4;
            foreach (var d in new[] { (0, 0, 2, 1), (3, 0, 2, 1), (0, 1, 5, 1), (1, 2, 3, 1), (2, 3, 1, 1) }) Fill(g, Pixel(0xe23a52), 466 + d.Item1 * 4, 372 + bob + d.Item2 * 4, d.Item3 * 4, d.Item4 * 4);
            if (Locked) return;

            if (Pack.Photos.Count > 0)
            {
                CottagePhoto p = Pack.Photos[photo];
                Picture(g, Picture(p), FrameBox);
                Label(g, CottagePack.Label(p.Taken), Plaque, 16);
                ui.Add("photo", FrameBox, () => Showing = Page.Photo);
                if (Pack.Photos.Count > 1) { Button(g, "prev", new RectangleF(FrameBox.X + 6, FrameBox.Y + 96, 32, 36), "‹", () => Turn(-1)); Button(g, "next", new RectangleF(FrameBox.Right - 38, FrameBox.Y + 96, 32, 36), "›", () => Turn(1)); }
            }
            if (Pack.Letter.Length > 0)
            {
                ui.Add("letter", RectangleF.Inflate(Envelope, 8, 8), () => { Showing = Page.Letter; scroll = 0; });
                if (ui.IsHover("letter")) using (var pen = new Pen(Theme.Gold, 4)) g.DrawRectangle(pen, Envelope.X - 4, Envelope.Y - 4, Envelope.Width + 8, Envelope.Height + 8);
            }
            if (Showing == Page.Room)
            {
                ui.Add("arcade", Cabinet, () =>
                {
                    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Arcade) { UseShellExecute = true }); }
                    catch (Exception ex) { Log.Write("Couldn't open ArpaDrive: " + ex.Message); }
                });
                if (ui.IsHover("arcade")) using (var pen = new Pen(Theme.Gold, 4)) g.DrawRectangle(pen, Cabinet.X - 4, Cabinet.Y - 4, Cabinet.Width + 8, Cabinet.Height + 8);
            }
            SpecialDay next = Pack.Coming(today).FirstOrDefault();
            if (next != null)
            {
                int left = next.DaysLeft(today);
                Theme.TextCentered(g, next.Name.ToUpperInvariant(), Fit(g, next.Name.ToUpperInvariant(), 14, Calendar.Width - 10), Color.White, new RectangleF(Calendar.X, Calendar.Y, Calendar.Width, 34));
                Theme.TextCentered(g, left == 0 ? "Today!" : left.ToString(), Theme.F(left == 0 ? 34 : 52), Theme.Crimson, new RectangleF(Calendar.X, Calendar.Y + 34, Calendar.Width, left == 0 ? 90 : 66));
                if (left > 0) Theme.TextCentered(g, left == 1 ? "day to go" : "days to go", Theme.F(15), Theme.InkSoft, new RectangleF(Calendar.X, Calendar.Y + 98, Calendar.Width, 24));
                ui.Add("days", Calendar, () => Showing = Page.Days);
                if (ui.IsHover("days")) using (var pen = new Pen(Theme.Gold, 4)) g.DrawRectangle(pen, Calendar.X - 4, Calendar.Y - 4, Calendar.Width + 8, Calendar.Height + 8);
            }
            List<SpecialDay> on = Pack.On(today);
            Holiday holiday = look.Id == "" ? null : Seasons.Today(today);
            string cheer = on.Count > 0 ? on[0].Greeting(today) : holiday?.Say;
            if (cheer != null)
            {
                string[] colors = { "#ff5fa2", "#ffd34a", "#5fc8ff", "#7cdc6a", "#ffffff" };
                for (int i = 0; i < 70 && (on.Count > 0 || holiday.Party); i++) Fill(g, ColorTranslator.FromHtml(colors[i % 5]), (float)(Hash(i, 5) * W + Math.Sin(time + i) * 14), (float)((Hash(i, 6) * H + time * (40 + i % 5 * 14)) % H), 8, 8);
                var banner = new RectangleF(250, 556, 460, 36);
                Theme.FillRound(g, banner, 12, Theme.Crimson); Theme.StrokeRound(g, banner, 12, Theme.Gold, 3);
                Theme.TextCentered(g, cheer, Fit(g, cheer, 20, 430), Color.White, banner);
            }
        }

        private static Font Fit(Graphics g, string s, float px, float width) { while (px > 9 && Theme.Measure(g, s, Theme.F(px)) > width) px--; return Theme.F(px); }
        /// <summary>The date, engraved in the gold plate.</summary>
        private static void Label(Graphics g, string s, RectangleF r, float px)
        {
            Font f = Fit(g, s, px, r.Width - 12);
            Theme.TextCentered(g, s, f, Color.FromArgb(150, 255, 240, 190), new RectangleF(r.X, r.Y + 1, r.Width, r.Height));
            Theme.TextCentered(g, s, f, Pixel(0x5a3410), r);
        }

        private static void Dim(Graphics g, int a) => Fill(g, Color.FromArgb(a, 40, 16, 24), 0, 0, W, H);

        private void DrawPhoto(Graphics g)
        {
            Dim(g, 190);
            ui.Add("back", new RectangleF(0, 0, W, H), () => Back());
            CottagePhoto p = Pack.Photos[photo];
            Image img = Picture(p);
            if (img == null) return;
            float s = Math.Min(740f / img.Width, 468f / img.Height), w = img.Width * s, h = img.Height * s;
            var r = new RectangleF((W - w) / 2, 28 + (468 - h) / 2, w, h);
            Color[] rings = { Pixel(0x3a2630), Pixel(0xa06a1e), Pixel(0xe0a93c), Pixel(0xfbd876), Pixel(0xa06a1e) };
            for (int i = 0; i < rings.Length; i++) { float o = (rings.Length - i) * 4; Fill(g, rings[i], r.X - o, r.Y - o, r.Width + o * 2, r.Height + o * 2); }
            Picture(g, img, r);
            ui.Add("photo", r, () => Turn(1));
            string label = CottagePack.Label(p.Taken);
            if (label.Length > 0)
            {
                var plate = new RectangleF(W / 2 - 130, r.Bottom + 28, 260, 40);
                Fill(g, Pixel(0x3a2630), plate.X - 4, plate.Y - 4, plate.Width + 8, plate.Height + 8); Fill(g, Pixel(0xe0a93c), plate.X, plate.Y, plate.Width, plate.Height);
                Fill(g, Pixel(0xfbd876), plate.X, plate.Y, plate.Width, 4); Fill(g, Pixel(0xa06a1e), plate.X, plate.Bottom - 4, plate.Width, 4);
                Label(g, label, plate, 20);
            }
            if (Pack.Photos.Count > 1) { Button(g, "prev", new RectangleF(24, 240, 44, 52), "‹", () => Turn(-1), 30); Button(g, "next", new RectangleF(W - 68, 240, 44, 52), "›", () => Turn(1), 30); }
        }

        private static Font letterFont;
        private void DrawLetter(Graphics g)
        {
            Dim(g, 170);
            ui.Add("back", new RectangleF(0, 0, W, H), () => Back());
            ui.Add("paper", Paper, null);
            Fill(g, Pixel(0x3a2630), Paper.X - 4, Paper.Y - 4, Paper.Width + 8, Paper.Height + 8);
            Fill(g, Pixel(0xfff8ea), Paper.X, Paper.Y, Paper.Width, Paper.Height);
            Fill(g, Pixel(0xeed9bd), Paper.X, Paper.Bottom - 8, Paper.Width, 8); Fill(g, Pixel(0xeed9bd), Paper.Right - 8, Paper.Y, 8, Paper.Height);
            for (int i = 0; i < 2; i++) Fill(g, Pixel(i == 0 ? 0xc81e32 : 0xe4697a), Paper.X + 12 + i * 4, Paper.Y + 12 + i * 4, Paper.Width - 32 - i * 8, 2);
            if (letterFont == null) letterFont = new Font("Segoe Print", 19, FontStyle.Regular, GraphicsUnit.Pixel);
            using (var f = new StringFormat { Trimming = StringTrimming.Word })
            using (var b = new SolidBrush(Pixel(0x5a2c34)))
            {
                // Line by line, so the empty ones between paragraphs stay.
                GraphicsState st = g.Save();
                g.SetClip(PaperText);
                float y = 0, row = letterFont.GetHeight(g) / g.Transform.Elements[3];
                foreach (string line in Pack.Letter.Replace("\r", "").Split('\n'))
                {
                    float h = line.Trim().Length == 0 ? row * 0.7f : g.MeasureString(line, letterFont, (int)PaperText.Width, f).Height;
                    if (y + h > scroll && y < scroll + PaperText.Height) g.DrawString(line, letterFont, b, new RectangleF(PaperText.X, PaperText.Y + y - scroll, PaperText.Width, h + 4), f);
                    y += h;
                }
                letterH = y + 6;
                g.Restore(st);
            }
            if (letterH > PaperText.Height)
            {
                float track = PaperText.Height, bar = Math.Max(40, track * PaperText.Height / letterH), y = PaperText.Y + (track - bar) * scroll / (letterH - PaperText.Height);
                Fill(g, Pixel(0xf0dcc4), Paper.Right - 28, PaperText.Y, 6, track); Fill(g, Pixel(0xc9304a), Paper.Right - 28, y, 6, bar);
            }
        }

        private void DrawDays(Graphics g)
        {
            Dim(g, 170);
            ui.Add("back", new RectangleF(0, 0, W, H), () => Back());
            DateTime today = Today();
            List<SpecialDay> days = Pack.Coming(today);
            float h = 92 + days.Count * 74, x = 250, y = (H - h) / 2;
            ui.Add("card", new RectangleF(x, y, 460, h), null);
            Fill(g, Pixel(0x3a2630), x - 4, y - 4, 468, h + 8); Fill(g, Pixel(0xfffaf2), x, y, 460, h); Fill(g, Theme.Crimson, x, y, 460, 60);
            Theme.TextCentered(g, "Our special days", Theme.F(26), Color.White, new RectangleF(x, y, 460, 60));
            y += 76;
            foreach (SpecialDay d in days)
            {
                int left = d.DaysLeft(today);
                Theme.Text(g, d.Name, Theme.F(20), Theme.Body, x + 28, y + 6);
                Theme.Text(g, d.Next(today).ToString("dddd, MMMM d", System.Globalization.CultureInfo.InvariantCulture), Theme.F(15, false), Theme.InkSoft, x + 28, y + 34);
                Theme.TextCentered(g, left == 0 ? "Today!" : left == 1 ? "Tomorrow" : left + " days", Theme.F(20), Theme.Crimson, new RectangleF(x + 310, y + 8, 140, 44));
                y += 74;
                if (d != days.Last()) Fill(g, Pixel(0xf0dcc8), x + 28, y - 8, 404, 2);
            }
        }

        private void DrawLock(Graphics g)
        {
            Dim(g, 150);
            var card = new RectangleF(250, 130, 460, 330);
            Fill(g, Pixel(0x3a2630), card.X - 4, card.Y - 4, card.Width + 8, card.Height + 8); Fill(g, Pixel(0xfffaf2), card.X, card.Y, card.Width, card.Height); Fill(g, Theme.Crimson, card.X, card.Y, card.Width, 12);
            // a little padlock with a heart for a keyhole
            float lx = 456, ly = 162;
            Fill(g, Pixel(0x8d949e), lx + 8, ly, 32, 6); Fill(g, Pixel(0x8d949e), lx + 6, ly + 4, 6, 24); Fill(g, Pixel(0x8d949e), lx + 36, ly + 4, 6, 24);
            Fill(g, Pixel(0x3a2630), lx - 4, ly + 20, 56, 44); Fill(g, Theme.Gold, lx, ly + 24, 48, 36);
            foreach (var d in new[] { (0, 0, 2, 1), (3, 0, 2, 1), (0, 1, 5, 1), (1, 2, 3, 1), (2, 3, 1, 1) }) Fill(g, Theme.Crimson, lx + 14 + d.Item1 * 4, ly + 34 + d.Item2 * 4, d.Item3 * 4, d.Item4 * 4);
            Theme.TextCentered(g, "Arpita's cottage is locked", Theme.F(24), Theme.Crimson, new RectangleF(card.X, 236, card.Width, 34));
            Theme.TextCentered(g, "Manav has the secret phrase. Type it to open the door.", Theme.F(15, false), Theme.Body, new RectangleF(card.X, 274, card.Width, 26));
            var box = RectangleF.Inflate(PhraseBox, 12, 10);
            Theme.FillRound(g, box, 8, Color.White); Theme.StrokeRound(g, box, 8, Theme.CardLine, 2);
            Theme.TextCentered(g, Opening ? "Trying the lock…" : Message ?? "You'll only have to do this once.", Theme.F(14, false), Message != null && !Opening ? Theme.ButtonRed : Theme.InkSoft, new RectangleF(card.X, 374, card.Width, 24));
            if (!Opening) Button(g, "open", new RectangleF(W / 2 - 80, 404, 160, 42), "Open", () => TryPhrase?.Invoke(), 18);
        }
    }
}
