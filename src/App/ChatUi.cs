using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>
    /// What the chat looks like: everyone's faces down the side, the one she's talking to on a little stage on top
    /// (thinking, talking, loving it), and the conversation in pixel speech bubbles. ChatWindow puts it on screen and
    /// adds the boxes she types in.
    /// </summary>
    internal sealed class ChatUi
    {
        public const float W = 700, H = 740, Rail = 88, Stage = 196, Bottom = 78;
        public static readonly RectangleF InputBox = new RectangleF(Rail + 34, H - 56, W - Rail - 122, 36);
        public static readonly RectangleF KeyBox = new RectangleF(Rail + 70, Stage + 250, W - Rail - 140, 24);

        public readonly PetChat Chat;
        private readonly SpriteLibrary art;
        private readonly UiFrame ui = new UiFrame();
        public string Pet { get; private set; }
        public Func<bool> HasKey = () => false;
        public Func<bool> Night = () => false;
        public Action Send, Close, SaveKey, RemoveKey, GetKey;
        public Action<string> AskThis, Copy;
        /// <summary>She's typing in (or changing) the key.</summary>
        public bool KeyPage { get { return changingKey || !HasKey(); } }
        private bool changingKey;
        public bool Checking;
        public string KeyMessage;
        public bool HasText;

        private double time, heartsUntil, copiedUntil;
        private float scroll, railScroll, contentH, viewH;      // scroll: how far up from the newest
        private static readonly Color Sand = Color.FromArgb(255, 249, 241);

        public ChatUi(PetChat chat, SpriteLibrary art, string pet) { Chat = chat; this.art = art; Pet = pet; }

        public void TalkTo(string id) { Pet = id; scroll = 0; changingKey = false; KeyMessage = null; ShowFace(); }
        public void DoneWithKey() { changingKey = false; KeyMessage = null; Checking = false; }
        public void ToNewest() { scroll = 0; }
        public void Hearts() { heartsUntil = time + 2.6; }
        public void Copied() { copiedUntil = time + 1.4; }

        public bool Tick(double dt) { time += dt; return true; }
        /// <summary>Only the stage is moving, so only that needs repainting.</summary>
        public static readonly RectangleF StageArea = new RectangleF(0, 0, W, Stage);
        public bool Fast => Chat.Who != null || time < heartsUntil || ui.IsDragging;

        // ---------- Mouse ----------
        public bool MouseMove(PointF p) => ui.MouseMove(p);
        public void MouseDown(PointF p) => ui.MouseDown(p);
        public void MouseUp(PointF p) => ui.MouseUp(p);
        public void MouseLeave() => ui.MouseLeave();
        public bool Clickable(PointF p) => ui.At(p)?.Click != null;
        public bool DragArea(PointF p) => p.Y < Stage && p.X > Rail && ui.At(p) == null;
        public void Wheel(PointF p, float by)
        {
            if (p.X < Rail) railScroll = Clamp(railScroll - by, 0, RailMax);
            else scroll = Clamp(scroll + by, 0, Math.Max(0, contentH - viewH));
        }
        private static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v));
        private const float Face = 62;
        private static float RailMax => Math.Max(0, Roster.All.Count * Face + 16 - H);
        private void ShowFace()
        {
            int i = Roster.All.ToList().FindIndex(p => p.Id == Pet);
            railScroll = Clamp(railScroll, Math.Max(0, (i + 1) * Face + 24 - H), Math.Max(0, i * Face));
            railScroll = Clamp(railScroll, 0, RailMax);
        }

        // ---------- Drawing ----------

        public void Paint(Graphics g)
        {
            Theme.Setup(g);
            ui.BeginPaint();
            try
            {
                using (var b = new SolidBrush(Sand)) g.FillRectangle(b, 0, 0, W, H);
                if (KeyPage) DrawKeyPage(g); else { DrawTalk(g); DrawInput(g); }
                DrawStage(g);
                DrawRail(g);
                using (var p = new Pen(Theme.CrimsonDark, 3)) g.DrawRectangle(p, 1, 1, W - 3, H - 3);
            }
            finally { ui.EndPaint(); }
        }

        /// <summary>A box with stepped pixel corners.</summary>
        private static void PixelBox(Graphics g, RectangleF r, Color c, float s = 4)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var b = new SolidBrush(c))
            {
                g.FillRectangle(b, r.X + 2 * s, r.Y, r.Width - 4 * s, r.Height);
                g.FillRectangle(b, r.X + s, r.Y + s, r.Width - 2 * s, r.Height - 2 * s);
                g.FillRectangle(b, r.X, r.Y + 2 * s, r.Width, r.Height - 4 * s);
            }
            g.SmoothingMode = old;
        }
        private static void PixelBox(Graphics g, RectangleF r, Color fill, Color line, float s = 4)
        {
            PixelBox(g, r, line, s);
            PixelBox(g, new RectangleF(r.X + s * 0.75f, r.Y + s * 0.75f, r.Width - s * 1.5f, r.Height - s * 1.5f), fill, s);
        }
        private static Color Mix(Color a, Color b, double t) => Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        private static Color Accent(PetInfo p) => Color.FromArgb((int)(p.Accent >> 16 & 255), (int)(p.Accent >> 8 & 255), (int)(p.Accent & 255));

        private static readonly string[] PawRows = { ".XX.XX.", ".XX.XX.", "X.....X", "X.XXX.X", ".XXXXX.", ".XXXXX." };
        private static void Paw(Graphics g, float x, float y, float s, Color c)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var b = new SolidBrush(c))
                for (int r = 0; r < PawRows.Length; r++)
                    for (int q = 0; q < 7; q++) if (PawRows[r][q] == 'X') g.FillRectangle(b, x + q * s, y + r * s, s, s);
            g.SmoothingMode = old;
        }

        private void DrawRail(Graphics g)
        {
            using (var b = new LinearGradientBrush(new RectangleF(0, 0, Rail, H), Theme.Crimson, Theme.CrimsonDark, 90f)) g.FillRectangle(b, 0, 0, Rail, H);
            float y = 12 - railScroll;
            foreach (PetInfo p in Roster.All)
            {
                string id = "face." + p.Id, mine = p.Id;
                var r = new RectangleF(17, y, 52, 52);
                if (r.Bottom > 0 && r.Y < H)
                {
                    bool on = p.Id == Pet;
                    ui.Add(id, new RectangleF(0, y - 4, Rail, Face), () => TalkTo(mine));
                    if (on) PixelBox(g, new RectangleF(6, y - 5, Rail + 10, 62), Sand);
                    else if (ui.IsHover(id)) PixelBox(g, new RectangleF(10, y - 4, Rail - 20, 60), Theme.CrimsonLight);
                    PixelBox(g, r, Accent(p), on ? Theme.Crimson : Theme.CrimsonDark);
                    art.DrawPortrait(g, p.Id, new RectangleF(r.X + 6, r.Y + 7, r.Width - 12, r.Height - 12), on ? time : 0, 2);
                    if (Chat.Who == p.Id) Paw(g, r.Right - 14, r.Bottom - 12 + (float)Math.Sin(time * 8) * 2, 2, Theme.Red);
                    else if (Chat.With(p.Id).Count > 0) using (var b = new SolidBrush(Theme.Gold)) g.FillRectangle(b, r.Right - 8, r.Bottom - 8, 8, 8);
                }
                y += Face;
            }
        }

        // ---- the stage ----

        private Bitmap sky, land;
        private string sceneKey;
        /// <summary>The parts of the stage that don't move, painted once (a pixel each, then scaled up).</summary>
        private void Scene(bool sea, bool ice, bool night, int cols, int rows, Color top, Color low)
        {
            string key = sea + "|" + ice + "|" + night;
            if (key == sceneKey) return;
            sceneKey = key;
            sky?.Dispose(); land?.Dispose();
            sky = new Bitmap(cols, rows); land = new Bitmap(cols, rows);
            void Dot(double x, double y, double w, double h, Color c) { x = Math.Floor(x); y = Math.Floor(y); for (int a = (int)x; a < x + w && a < cols; a++) for (int b = Math.Max(0, (int)y); b < y + h && b < rows; b++) land.SetPixel(a, b, c); }
            for (int y = 0; y < rows; y++) for (int x = 0; x < cols; x++) sky.SetPixel(x, y, Mix(top, low, y / 3 * 3 / (double)rows));
            // The ground: grass, ice or sand, with tufts.
            Color g1 = sea ? Color.FromArgb(226, 206, 156) : ice ? Color.FromArgb(240, 248, 255) : night ? Color.FromArgb(58, 98, 92) : Color.FromArgb(124, 190, 92);
            Color g2 = sea ? Color.FromArgb(198, 172, 122) : ice ? Color.FromArgb(206, 226, 244) : night ? Color.FromArgb(42, 74, 78) : Color.FromArgb(92, 160, 72);
            for (int x = 0; x < cols; x++)
            {
                int up = (int)(Math.Sin(x * 0.07) * 1.6 + Math.Sin(x * 0.19 + 2));
                Dot(x, rows - 10 - up, 1, 1, Mix(g1, Color.White, 0.35)); Dot(x, rows - 9 - up, 1, 12, g1);
                if (Scenery.Hash(x, 7) < 0.22) Dot(x, rows - 10 - up - 1, 1, 1, g1);
                if (Scenery.Hash(x, 9) < 0.4) Dot(x, rows - 6 + Scenery.Hash(x, 3) * 5, 2, 1, g2);
                if (!sea && !ice && Scenery.Hash(x, 11) < 0.05) { Dot(x, rows - 7, 1, 1, Color.FromArgb(255, 180, 205)); }
            }
        }

        private void DrawStage(Graphics g)
        {
            PetInfo p = Roster.Find(Pet);
            var area = new RectangleF(Rail, 0, W - Rail, Stage);
            GraphicsState st = g.Save();
            g.SetClip(area);
            g.SmoothingMode = SmoothingMode.None;
            bool night = Night() || Pet == "atlas", sea = Shore.Of(Pet) == Habitat.Swimmer, ice = Pet == "pebble";
            const int Px = 4;
            int cols = (int)(area.Width / Px) + 1, rows = (int)(Stage / Px);
            Color top = sea ? Color.FromArgb(64, 176, 206) : night ? Color.FromArgb(38, 34, 84) : Color.FromArgb(126, 200, 240);
            Color low = sea ? Color.FromArgb(22, 92, 150) : night ? Color.FromArgb(110, 78, 140) : Color.FromArgb(255, 226, 206);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            Scene(sea, ice, night, cols, rows, top, low);
            g.DrawImage(sky, new RectangleF(area.X, 0, cols * Px, rows * Px), new RectangleF(0, 0, cols, rows), GraphicsUnit.Pixel);
            void Dot(double x, double y, double w, double h, Color c) { using (var b = new SolidBrush(c)) g.FillRectangle(b, area.X + (float)Math.Floor(x) * Px, (float)Math.Floor(y) * Px, (float)w * Px, (float)h * Px); }
            if (sea)
            {
                for (int i = 0; i < 5; i++) for (int y = 0; y < rows; y++) Dot(20 + i * 31 - y * 0.35 + Math.Sin(time * 0.4 + i) * 2, y, 6, 1, Color.FromArgb(Math.Max(0, 34 - y / 2), 255, 255, 255));
                for (int i = 0; i < 14; i++) { double rise = (time * (3 + i % 4) + i * 17) % (rows + 6); Dot(Scenery.Hash(i, 5) * cols + Math.Sin(time + i) * 1.5, rows - rise, i % 3 == 0 ? 2 : 1, i % 3 == 0 ? 2 : 1, Color.FromArgb(150, 214, 246, 255)); }
            }
            else if (night)
            {
                for (int i = 0; i < 46; i++) if (((int)(time * 1.5) + i) % 9 != 0) Dot(Scenery.Hash(i, 1) * cols, Scenery.Hash(i, 2) * rows * 0.7, 1, 1, Color.FromArgb(i % 4 == 0 ? 255 : 150, 255, 244, 200));
                for (int y = -6; y <= 6; y++) for (int x = -6; x <= 6; x++) if (x * x + y * y <= 40 && (x + 3) * (x + 3) + (y + 2) * (y + 2) > 28) Dot(cols - 46 + x, 12 + y, 1, 1, Color.FromArgb(255, 244, 196));
            }
            else
            {
                for (int y = -6; y <= 6; y++) for (int x = -6; x <= 6; x++) if (x * x + y * y <= 40) Dot(cols - 46 + x, 13 + y, 1, 1, x + y < -4 ? Color.FromArgb(255, 246, 190) : Color.FromArgb(255, 216, 90));
                for (int i = 0; i < 4; i++)
                {
                    double x = (i * 47 + time * (0.7 + i * 0.2)) % (cols + 24) - 18, y = 7 + i * 5 % 13;
                    Dot(x, y, 14, 3, Color.FromArgb(220, 255, 255, 255)); Dot(x + 3, y - 2, 7, 2, Color.FromArgb(220, 255, 255, 255));
                }
            }
            g.DrawImage(land, new RectangleF(area.X, 0, cols * Px, rows * Px), new RectangleF(0, 0, cols, rows), GraphicsUnit.Pixel);

            // The one she's talking to.
            bool busy = Chat.Who == Pet, writing = busy && Chat.With(Pet).LastOrDefault()?.Hers == false;
            SpriteSet set = art.Get(Pet);
            string First(params string[] want) => want.FirstOrDefault(set.Has) ?? "idle";
            string clip = time < heartsUntil ? First("love", "laugh", "happy", "wag", "flap", "clap") : writing ? First("talk", "happy", "laugh", "wag", "flap", "croak", "idle") : busy ? First("think", "read", "sit", "loaf", "idle") : "idle";
            float bob = writing ? (float)Math.Abs(Math.Sin(time * 7)) * 4 : sea ? (float)Math.Sin(time * 2) * 4 : 0;
            var box = new RectangleF(area.X + 22, 34, 178, sea ? 120 : 138);
            if (!sea) using (var b = new SolidBrush(Color.FromArgb(60, 30, 20, 40))) g.FillEllipse(b, box.X + 34, box.Bottom - 6, box.Width - 68, 12);
            art.DrawPortrait(g, Pet, new RectangleF(box.X, box.Y - bob, box.Width, box.Height), time, 5, clip);

            // Thinking: a little thought cloud.
            if (busy && !writing)
            {
                var c = new RectangleF(box.Right - 18, 14, 66, 38);
                PixelBox(g, c, Color.White, Theme.Ink, 4);
                PixelBox(g, new RectangleF(c.X - 8, c.Bottom + 2, 14, 12), Color.White, Theme.Ink, 2);
                for (int i = 0; i < 3; i++) using (var b = new SolidBrush(Theme.Red)) g.FillRectangle(b, c.X + 16 + i * 13, c.Y + 15 - (float)Math.Max(0, Math.Sin(time * 6 - i * 0.9)) * 6, 8, 8);
            }
            if (time < heartsUntil)
                for (int i = 0; i < 9; i++)
                {
                    double life = 2.6 - (heartsUntil - time) - i * 0.12;
                    if (life > 0 && life < 2) Theme.Heart(g, box.X + 30 + (float)(Scenery.Hash(i, 21) * 130 + Math.Sin(time * 3 + i) * 5), box.Y + 80 - (float)life * 62, life > 1.5 ? 2 : 3, true);
                }

            // Name and what they're up to.
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float nx = area.X + 232;
            string name = p.Name.ToUpperInvariant();
            Theme.Text(g, name, Theme.F(40), Color.FromArgb(120, 30, 10, 30), nx + 3, 61);
            Theme.Text(g, name, Theme.F(40), Color.White, nx, 58);
            string status = busy ? (Chat.Doing ?? (writing ? "Talking..." : "Thinking...")) : Chat.Who != null ? Roster.Find(Chat.Who).Name + " is answering" : "Ask me anything";
            float w = Theme.Measure(g, status, Theme.F(15)) + 44;
            var pill = new RectangleF(nx, 112, w, 30);
            PixelBox(g, pill, Color.FromArgb(235, Theme.CrimsonDark));
            if (busy) Paw(g, pill.X + 12, pill.Y + 9, 2, Color.FromArgb(255, 190, 200)); else Theme.Heart(g, pill.X + 12, pill.Y + 9, 2, true, Color.FromArgb(255, 120, 140), Color.FromArgb(255, 120, 140));
            Theme.Text(g, status, Theme.F(15), Color.White, pill.X + 32, pill.Y + 5);
            g.Restore(st);
            Theme.Setup(g);

            // Buttons
            float bx = W - 46;
            Tool(g, "x", bx, () => Close?.Invoke(), "Close", r => { using (var pen = new Pen(Color.White, 3)) { g.DrawLine(pen, r.X + 11, r.Y + 11, r.Right - 11, r.Bottom - 11); g.DrawLine(pen, r.Right - 11, r.Y + 11, r.X + 11, r.Bottom - 11); } });
            if (HasKey()) Tool(g, "key", bx -= 40, () => { changingKey = !changingKey; KeyMessage = null; }, "Your DeepSeek key", r =>
            {
                using (var pen = new Pen(Color.White, 3)) { g.DrawEllipse(pen, r.X + 8, r.Y + 11, 10, 10); g.DrawLine(pen, r.X + 18, r.Y + 16, r.X + 26, r.Y + 16); g.DrawLine(pen, r.X + 24, r.Y + 16, r.X + 24, r.Y + 21); }
            });
            if (!KeyPage && Chat.With(Pet).Count > 0 && !busy) Tool(g, "new", bx - 40, () => { Chat.Clear(Pet); scroll = 0; }, "Start over", r => Theme.TextCentered(g, "+", Theme.F(24), Color.White, new RectangleF(r.X, r.Y - 2, r.Width, r.Height)));
        }

        private void Tool(Graphics g, string id, float x, Action click, string tip, Action<RectangleF> icon)
        {
            var r = new RectangleF(x, 12, 32, 32);
            ui.Add("tool." + id, r, click);
            bool hot = ui.IsHover("tool." + id);
            PixelBox(g, r, hot ? Theme.Red : Color.FromArgb(200, Theme.CrimsonDark));
            icon(r);
            if (!hot) return;
            float w = Theme.Measure(g, tip, Theme.F(13)) + 20;
            var t = new RectangleF(Math.Min(W - w - 12, r.X - w / 2 + 16), 48, w, 24);
            PixelBox(g, t, Theme.CrimsonDark, 3);
            Theme.TextCentered(g, tip, Theme.F(13), Color.White, t);
        }

        // ---- the conversation ----

        private readonly Dictionary<ChatLine, (int len, SizeF size)> sizes = new Dictionary<ChatLine, (int, SizeF)>();
        private static readonly StringFormat Wrap = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.LineLimit | StringFormatFlags.MeasureTrailingSpaces };
        private const float MaxBubble = 430;

        private SizeF SizeOf(Graphics g, ChatLine l)
        {
            if (sizes.TryGetValue(l, out var s) && s.len == l.Text.Length) return s.size;
            if (sizes.Count > 400) sizes.Clear();
            SizeF m = g.MeasureString(l.Text, Theme.F(16, false), (int)MaxBubble, Wrap);
            m = new SizeF(Math.Min(MaxBubble, (float)Math.Ceiling(m.Width) + 5), (float)Math.Ceiling(m.Height) + 2);
            sizes[l] = (l.Text.Length, m);
            return m;
        }

        private ChatLine hello; private string helloOf;

        private void DrawTalk(Graphics g)
        {
            PetInfo p = Roster.Find(Pet);
            List<ChatLine> chat = Chat.With(Pet);
            viewH = H - Bottom - Stage;
            // Faint paw prints wandering down the page.
            for (int i = 0; i < 7; i++) Paw(g, Rail + (i % 2 == 0 ? 70 : 480) + i * 11 % 40, Stage + 30 + i * 64, 5, Color.FromArgb(255, 243, 228));
            if (helloOf != Pet) { helloOf = Pet; hello = new ChatLine { Text = PetChat.Hello(Pet) }; }
            bool waiting = Chat.Who == Pet && chat.LastOrDefault()?.Hers == true;
            string[] chips = chat.Count == 0 ? PetChat.Starters(Pet) : new string[0];

            float total = 22;
            foreach (ChatLine l in new[] { hello }.Concat(chat)) total += SizeOf(g, l).Height + 24 + 14;
            total += chips.Length * 46 + (chips.Length > 0 ? 30 : 0) + (waiting ? 54 : 0);
            contentH = total;
            scroll = Clamp(scroll, 0, Math.Max(0, contentH - viewH));
            float y = Stage + 20 + (contentH > viewH ? viewH - contentH + scroll : 0);

            GraphicsState st = g.Save();
            g.SetClip(new RectangleF(Rail, Stage, W - Rail, viewH));
            int n = 0;
            foreach (ChatLine l in new[] { hello }.Concat(chat))
            {
                SizeF s = SizeOf(g, l);
                float bw = s.Width + 34, bh = s.Height + 24;
                if (y + bh > Stage && y < H - Bottom)
                {
                    var r = l.Hers ? new RectangleF(W - 26 - bw, y, bw, bh) : new RectangleF(Rail + 72, y, bw, bh);
                    Color fill = l.Hers ? Theme.Red : l.Failed ? Color.FromArgb(255, 240, 214) : Mix(Accent(p), Color.White, 0.62), line = l.Hers ? Theme.Crimson : l.Failed ? Color.FromArgb(214, 160, 70) : Mix(Accent(p), Theme.Ink, 0.45);
                    Tail(g, r, l.Hers, fill, line);
                    if (!l.Hers)
                    {
                        var f = new RectangleF(Rail + 18, r.Bottom - 40, 40, 40);
                        PixelBox(g, f, Accent(p), line, 3);
                        art.DrawPortrait(g, Pet, new RectangleF(f.X + 5, f.Y + 6, 30, 29), 0, 2);
                    }
                    using (var b = new SolidBrush(l.Hers ? Color.White : Theme.Body)) g.DrawString(l.Text, Theme.F(16, false), b, new RectangleF(r.X + 17, r.Y + 12, MaxBubble, s.Height + 8), Wrap);
                    if (!l.Hers && !l.Failed && l != hello)
                    {
                        string id = "line." + n, say = l.Text;
                        ui.Add(id, RectangleF.Intersect(r, new RectangleF(Rail, Stage, W - Rail, viewH)), () => Copy?.Invoke(say));
                        if (ui.IsHover(id))
                        {
                            var t = new RectangleF(Math.Min(r.Right - 24, W - 84), Math.Max(Stage + 4, r.Y - 10), 64, 22);
                            PixelBox(g, t, Theme.CrimsonDark, 3);
                            Theme.TextCentered(g, time < copiedUntil ? "Copied!" : "Copy", Theme.F(12), Color.White, t);
                        }
                    }
                }
                y += bh + 14; n++;
            }
            if (waiting)
                // Paw prints walking along while they think.
                for (int i = 0; i < 5; i++)
                {
                    double at = (time * 3) % 6 - i;
                    if (at > 0) Paw(g, Rail + 80 + i * 30, y + (i % 2 == 0 ? 6 : 16), 3, Mix(Mix(Accent(p), Theme.Ink, 0.35), Sand, Math.Min(0.8, at / 6)));
                }
            if (chips.Length > 0)
            {
                Theme.Text(g, "Anything at all. Or try one of these:", Theme.F(14), Theme.InkSoft, Rail + 76, y + 2);
                y += 28;
                for (int i = 0; i < chips.Length; i++)
                {
                    string ask = chips[i], id = "chip." + i;
                    float w = Theme.Measure(g, ask, Theme.F(16)) + 56;
                    var r = new RectangleF(Rail + 72 + (ui.IsHover(id) ? 4 : 0), y, w, 38);
                    ui.Add(id, new RectangleF(Rail + 72, y, w, 38), () => AskThis?.Invoke(ask));
                    PixelBox(g, r, ui.IsHover(id) ? Theme.Red : Color.White, Theme.Crimson);
                    Paw(g, r.X + 15, r.Y + 13, 2, ui.IsHover(id) ? Color.White : Theme.Red);
                    Theme.Text(g, ask, Theme.F(16), ui.IsHover(id) ? Color.White : Theme.Crimson, r.X + 38, r.Y + 8);
                    y += 46;
                }
            }
            g.Restore(st);
            if (contentH > viewH + 1)
            {
                float h = Math.Max(36, viewH * viewH / contentH), at = (viewH - h - 8) * (1 - scroll / (contentH - viewH));
                using (var b = new SolidBrush(Color.FromArgb(110, Theme.Crimson))) g.FillRectangle(b, W - 11, Stage + 4 + at, 5, h);
            }
        }

        private static void Tail(Graphics g, RectangleF r, bool right, Color fill, Color line)
        {
            PixelBox(g, r, fill, line);
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            using (var lb = new SolidBrush(line)) using (var fb = new SolidBrush(fill))
            {
                float x = right ? r.Right - 4 : r.X - 8, y = r.Bottom - 24;
                g.FillRectangle(lb, x, y, 12, 12);
                g.FillRectangle(fb, right ? x - 2 : x + 4, y + 3, 10, 6);
            }
            g.SmoothingMode = old;
        }

        private void DrawInput(Graphics g)
        {
            using (var b = new SolidBrush(Mix(Accent(Roster.Find(Pet)), Color.White, 0.4))) g.FillRectangle(b, Rail, H - Bottom, W - Rail, Bottom);
            using (var b = new SolidBrush(Color.FromArgb(60, Theme.Crimson))) g.FillRectangle(b, Rail, H - Bottom, W - Rail, 3);
            PixelBox(g, new RectangleF(InputBox.X - 18, InputBox.Y - 10, InputBox.Width + 32, InputBox.Height + 20), Color.White, Theme.Crimson);
            var r = new RectangleF(W - 70, InputBox.Y - 10, 56, 56);
            bool busy = Chat.Who != null, can = busy || HasText;
            ui.Add("send", r, () => { if (Chat.Who != null) Chat.Stop(); else Send?.Invoke(); }, can);
            PixelBox(g, r, !can ? Color.FromArgb(222, 170, 174) : ui.IsHover("send") ? Theme.ButtonRedHover : Theme.ButtonRed, can ? Theme.CrimsonDark : Color.FromArgb(200, 140, 146));
            if (busy) using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, r.X + 19, r.Y + 19, 18, 18);
            else Paw(g, r.X + 14, r.Y + 16, 4, Color.White);
        }

        // ---- the key ----

        private void DrawKeyPage(Graphics g)
        {
            PetInfo p = Roster.Find(Pet);
            for (int i = 0; i < 7; i++) Paw(g, Rail + (i % 2 == 0 ? 20 : 560) + i * 5, Stage + 30 + i * 72, 5, Color.FromArgb(255, 240, 224));
            var card = new RectangleF(Rail + 32, Stage + 26, W - Rail - 64, 428);
            PixelBox(g, card, Color.White, Theme.Crimson, 5);
            float x = card.X + 38, w = card.Width - 76;
            Theme.Text(g, changingKey ? "Your DeepSeek key" : "Give everyone a voice!", Theme.F(28), Theme.Crimson, x, card.Y + 24);
            Theme.Heart(g, card.Right - 66, card.Y + 30, 4, true);
            Theme.TextWrapped(g, changingKey ? "It's saved and locked on this computer. Paste a new one to swap it, or remove it." :
                p.Name + " and all the others can answer anything you ask. They just need a key from DeepSeek, the service that does the thinking. Manav can give you one.",
                Theme.F(16, false), Theme.Body, new RectangleF(x - 3, card.Y + 68, w + 6, 96));
            Theme.Text(g, "Paste the key here", Theme.F(14), Theme.InkSoft, x, KeyBox.Y - 34);
            PixelBox(g, new RectangleF(KeyBox.X - 14, KeyBox.Y - 10, KeyBox.Width + 28, KeyBox.Height + 20), Sand, Theme.CardLine);
            if (KeyMessage != null) Theme.TextWrapped(g, KeyMessage, Theme.F(14), Theme.ButtonRed, new RectangleF(x - 3, KeyBox.Bottom + 14, w + 6, 40));
            float by = KeyBox.Bottom + 48;
            Button(g, "key.save", new RectangleF(x - 2, by, 168, 44), Checking ? "Checking..." : "Save the key", true, () => { if (!Checking) SaveKey?.Invoke(); });
            if (changingKey)
            {
                Button(g, "key.remove", new RectangleF(x + 178, by, 140, 44), "Remove it", false, () => RemoveKey?.Invoke());
                Button(g, "key.back", new RectangleF(x + 328, by, 100, 44), "Back", false, DoneWithKey);
            }
            else Button(g, "key.get", new RectangleF(x + 178, by, 200, 44), "Get one at DeepSeek", false, () => GetKey?.Invoke());
            Theme.TextWrapped(g, "The key is locked to your account on this computer. What you type in the chat goes to DeepSeek to be answered, and chats aren't kept after you quit the app.",
                Theme.F(13, false), Theme.InkSoft, new RectangleF(x - 3, card.Bottom - 78, w + 6, 62));
        }

        private void Button(Graphics g, string id, RectangleF r, string label, bool main, Action click)
        {
            ui.Add(id, r, click);
            bool hot = ui.IsHover(id);
            PixelBox(g, r, main ? hot ? Theme.ButtonRedHover : Theme.ButtonRed : hot ? Theme.MutedHover : Theme.Muted, main ? Theme.CrimsonDark : Theme.CardLine);
            Theme.TextCentered(g, label, Theme.F(16), main ? Color.White : Theme.Ink, r);
        }
    }
}
