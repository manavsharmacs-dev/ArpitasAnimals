using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using ArpitaCore;
using OllyCore;

namespace ArpitaApp
{
    /// <summary>
    /// Everything drawn inside the Arpita's Animals window: the character select screen, settings, and each animal's control panel. Works in a fixed logical
    /// canvas (1280x760, or 680x560 for a standalone control panel); the window scales it.
    /// Pure drawing + input, no Form, so it can also render screenshots.
    /// </summary>
    internal sealed class MainUi
    {
        private enum Overlay { None, Settings, Panel, Ocean }

        public const float MainW = 1280, MainH = 760;
        public const float PanelW = 680, PanelH = 640;

        private readonly SelectModel model;
        private readonly SpriteLibrary art;
        private readonly UiFrame ui = new UiFrame();
        private readonly bool panelOnly;
        private string panelPet;

        private Overlay overlay = Overlay.None;
        private double time;
        private string toast;
        private double toastUntil;
        private string lastFrameSignature = "";
        private string oceanDecorationKind = "coral";
        private bool oceanDecorating;
        private bool oceanBubbles = true;

        // Hooks to the rest of the app
        public Action Minimize;
        public Action Close;
        /// <summary>An animal's panel action (petId, action key), e.g. "call", "hop".</summary>
        public Action<string, string> PetAction;
        public Action SettingsChanged;

        public float W => panelOnly ? PanelW : MainW;
        public float H => panelOnly ? PanelH : MainH;

        public MainUi(SelectModel model, SpriteLibrary art, string panelOnlyPet = null)
        {
            this.model = model;
            this.art = art;
            panelOnly = panelOnlyPet != null;
            panelPet = panelOnlyPet;
        }

        public string PanelPet => panelPet;
        public void SetPanelPet(string id) { panelPet = id; }

        // ================= Public control =================

        public void ShowSelect(string selectPet = null)
        {
            overlay = Overlay.None;
            if (selectPet != null) model.Select(selectPet);
        }

        public void OpenSettings() { overlay = Overlay.Settings; }
        public void OpenOceanWorld(bool underwater = false) { overlay = Overlay.Ocean; oceanUnder = underwater; oceanCam = underwater ? 1 : 0; }

        public void OpenPanel(string petId)
        {
            panelPet = petId;
            overlay = Overlay.Panel;
        }

        public void ShowToast(string text, double seconds = 3.2)
        {
            toast = text;
            toastUntil = time + seconds;
        }

        /// <summary>Advance animations. Returns true if the screen needs repainting.</summary>
        public bool Tick(double dt)
        {
            time += dt;
            bool repaint = false;
            if (toast != null && time > toastUntil + 0.4) { toast = null; repaint = true; }
            if (toast != null) repaint = true;

            // Repaint when any visible portrait moves to its next animation frame.
            if (overlay == Overlay.Ocean)
            {
                EnsureOcean();
                ocean.Update(Math.Min(dt, 0.1));
                oceanCam = Math.Max(0, Math.Min(1, oceanCam + (oceanUnder ? 1 : -1) * dt / 0.9));   // sink/rise over ~1 second
                repaint = true;
            }
            string sig = FrameSignature();
            if (sig != lastFrameSignature) { lastFrameSignature = sig; repaint = true; }
            return repaint;
        }

        /// <summary>Only Ocean World needs a fast timer; elsewhere portraits animate at a few frames a second.</summary>
        public bool WantsFastFrames => overlay == Overlay.Ocean;

        private string FrameSignature()
        {
            var sb = new System.Text.StringBuilder();
            foreach (PetInfo p in Roster.All)
                sb.Append(art.Get(p.Id).Get("idle").IndexAt(time)).Append(',');
            return sb.ToString();
        }

        // ================= Input =================

        public bool MouseMove(PointF p) => ui.MouseMove(p);
        public bool IsClickable(PointF p)
        {
            Hit h = ui.At(p);
            return h != null && (h.Click != null || h.Drag != null) && h.Id != "dim";
        }
        public bool MouseDown(PointF p) => ui.MouseDown(p);
        public bool MouseUp(PointF p)
        {
            if (overlay == Overlay.Ocean && oceanDecorating && p.Y >= 590 && p.Y < 668 && p.X > 150 && p.X < MainW - 24)
            {
                model.State.OceanDecorations.Add(new Dictionary<string, object> { ["kind"] = oceanDecorationKind, ["x"] = Math.Round(p.X / 8) * 8, ["y"] = Math.Round(p.Y / 8) * 8 });
                SettingsChanged?.Invoke();
                return true;
            }
            return ui.MouseUp(p);
        }
        public void MouseLeave() => ui.MouseLeave();
        public bool IsDraggingControl => ui.IsDragging;

        /// <summary>Areas that drag the window (title bar, minus its buttons).</summary>
        public bool IsWindowDragArea(PointF p)
        {
            if (panelOnly) return p.Y < 64 && ui.At(p) == null;
            return p.Y < 64 && ui.At(p) == null;
        }

        public bool KeyEscape()
        {
            if (overlay != Overlay.None && !panelOnly) { overlay = Overlay.None; return true; }
            if (panelOnly) { Close?.Invoke(); return true; }
            return false;
        }

        // ================= Painting =================

        public void Paint(Graphics g)
        {
            Theme.Setup(g);
            ui.BeginPaint();
            try
            {
                if (panelOnly)
                {
                    DrawPanel(g, new RectangleF(0, 0, PanelW, PanelH), panelPet, true);
                    PaintPanelToast(g);
                }
                else
                {
                    if (overlay == Overlay.Ocean) DrawOceanWorld(g);
                    else
                    {
                        DrawBackground(g);
                        DrawSelect(g);
                        DrawTitleBar(g);
                        if (overlay == Overlay.Settings) DrawSettings(g);
                        else if (overlay == Overlay.Panel) DrawPanelOverlay(g);
                    }
                    DrawToast(g);
                }
            }
            finally
            {
                ui.EndPaint();
            }
        }

        private void DrawBackground(Graphics g)
        {
            using (var b = new LinearGradientBrush(new RectangleF(0, 0, MainW, MainH), Theme.BgTop, Theme.BgBottom, 90f))
                g.FillRectangle(b, 0, 0, MainW, MainH);
        }

        private void DrawTitleBar(Graphics g)
        {
            using (var b = new SolidBrush(Theme.Crimson)) g.FillRectangle(b, 0, 0, MainW, 64);
            using (var b = new SolidBrush(Theme.CrimsonDark)) g.FillRectangle(b, 0, 64, MainW, 6);
            Theme.Text(g, "Arpita's Animals", Theme.F(30), Theme.CreamText, 28, 13);
            Theme.Heart(g, 28 + Theme.Measure(g, "Arpita's Animals", Theme.F(30)) + 12, 24, 3.4f, true, Color.FromArgb(255, 150, 160), Color.FromArgb(255, 210, 214));

            float x = MainW - 150;
            TitleButton(g, "title.settings", new RectangleF(x, 14, 38, 38), () => { overlay = Overlay.Settings; },
                    (gg, r) => Theme.Gear(gg, new PointF(r.X + r.Width / 2, r.Y + r.Height / 2), 10, Theme.CreamText, ButtonFill("title.settings")));
            TitleButton(g, "title.min", new RectangleF(x + 48, 14, 38, 38), () => Minimize?.Invoke(),
                (gg, r) => { using (var b = new SolidBrush(Theme.CreamText)) gg.FillRectangle(b, r.X + 11, r.Y + 23, 16, 3); });
            TitleButton(g, "title.close", new RectangleF(x + 96, 14, 38, 38), () => Close?.Invoke(),
                (gg, r) =>
                {
                    using (var p = new Pen(Theme.CreamText, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        gg.DrawLine(p, r.X + 12, r.Y + 12, r.Right - 12, r.Bottom - 12);
                        gg.DrawLine(p, r.Right - 12, r.Y + 12, r.X + 12, r.Bottom - 12);
                    }
                });
            ui.Add("title.ocean", new RectangleF(820, 14, 190, 38), () => overlay = Overlay.Ocean);
            Theme.FillRound(g, new RectangleF(820, 14, 190, 38), 10, ui.IsHover("title.ocean") ? Color.FromArgb(214, 76, 92) : Theme.CrimsonLight);
            Theme.TextCentered(g, "Ocean World", Theme.F(16), Theme.CreamText, new RectangleF(820, 14, 190, 38));
        }

        // ================= Ocean World =================
        // A side-on beach: land on the left, a sandy slope into the sea, the ocean on the right.
        // The animals she has out (plus the swimmers, who live here) each know what to do with water.

        private OceanScene ocean;
        private string oceanCast;
        private readonly Dictionary<string, Bitmap> oceanBitmaps = new Dictionary<string, Bitmap>();
        private readonly Dictionary<Frame, Frame> oceanDry = new Dictionary<Frame, Frame>();

        private void EnsureOcean()
        {
            var ids = new List<string>(model.State.Out);
            bool anyLand = ids.Exists(id => OceanAbilities.For(id) != SwimKind.Aquatic);
            if (!anyLand) foreach (string id in new[] { "zorro", "tater", "pebble" }) if (!ids.Contains(id)) ids.Add(id);
            foreach (string id in new[] { "bubbles", "clover", "gilly" }) if (!ids.Contains(id)) ids.Add(id);
            string cast = string.Join(",", ids);
            if (ocean != null && cast == oceanCast) return;
            oceanCast = cast;
            ocean = new OceanScene();
            var actors = new List<OceanActor>();
            foreach (string id in ids)
            {
                PetInfo info = Roster.Find(id);
                if (info != null) actors.Add(new OceanActor(info, art.Get(id)));
            }
            ocean.Populate(actors);
        }

        private Bitmap OceanBitmap(string key, Frame f, double scale)
        {
            key += "|" + scale.ToString("0.00");
            if (!oceanBitmaps.TryGetValue(key, out Bitmap b))
            {
                if (oceanBitmaps.Count > 600) { foreach (Bitmap old in oceanBitmaps.Values) old.Dispose(); oceanBitmaps.Clear(); }
                b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, scale);
                oceanBitmaps[key] = b;
            }
            return b;
        }

        /// <summary>A swimmer's frame without the little ripple marks drawn under it for the desktop
        /// (here the real water does that job).</summary>
        private Frame Dry(Frame f)
        {
            if (oceanDry.TryGetValue(f, out Frame done)) return done;
            int n = f.W * f.H;
            var comp = new int[n];
            var keep = new bool[n];
            int best = 0, id = 0;
            var stack = new Stack<int>();
            for (int i = 0; i < n; i++)
            {
                if (comp[i] != 0 || (f.Px[i] >> 24) == 0) continue;
                id++;
                var members = new List<int>();
                stack.Push(i); comp[i] = id;
                while (stack.Count > 0)
                {
                    int c = stack.Pop(); members.Add(c);
                    int cx = c % f.W, cy = c / f.W;
                    if (cx > 0 && comp[c - 1] == 0 && (f.Px[c - 1] >> 24) != 0) { comp[c - 1] = id; stack.Push(c - 1); }
                    if (cx < f.W - 1 && comp[c + 1] == 0 && (f.Px[c + 1] >> 24) != 0) { comp[c + 1] = id; stack.Push(c + 1); }
                    if (cy > 0 && comp[c - f.W] == 0 && (f.Px[c - f.W] >> 24) != 0) { comp[c - f.W] = id; stack.Push(c - f.W); }
                    if (cy < f.H - 1 && comp[c + f.W] == 0 && (f.Px[c + f.W] >> 24) != 0) { comp[c + f.W] = id; stack.Push(c + f.W); }
                }
                if (members.Count > best) { best = members.Count; Array.Clear(keep, 0, n); foreach (int m in members) keep[m] = true; }
            }
            int bottom = 0;
            for (int i = 0; i < n; i++) if (keep[i]) bottom = Math.Max(bottom, i / f.W);
            var px = new uint[n];
            for (int i = 0; i < n; i++)
            {
                if (!keep[i]) continue;
                uint c = f.Px[i];
                int r = (int)((c >> 16) & 255), gr = (int)((c >> 8) & 255), bl = (int)(c & 255);
                bool water = bl >= 170 && gr >= 130 && r <= 170 && bl > r + 30;
                if (water && i / f.W >= bottom - 2) continue;    // a water strip joined to the body (Arpa, Pudding)
                px[i] = c;
            }
            var result = new Frame(f.W, f.H, px);
            oceanDry[f] = result;
            return result;
        }

        // The view: up at the land (0), or sunk underwater (1), easing between them.
        private bool oceanUnder;
        private double oceanCam;
        private const float OceanTop = 72;

        /// <summary>How far the view has sunk (world pixels).</summary>
        private float OceanCamY(OceanTerrain T) => (float)(Ease(oceanCam) * (T.SurfaceY - 110));
        private static double Ease(double k) => k * k * (3 - 2 * k);

        private void ToggleUnderwater()
        {
            oceanUnder = !oceanUnder;
            // a rush of bubbles as the view sinks (or rises)
            for (int i = 0; i < 26; i++)
                ocean?.Bubbles.Add(new OceanBubble { X = 60 + i * 46 + Math.Sin(i) * 14, Y = ocean.Terrain.SurfaceY + 520 - (i % 5) * 40, Vx = 0, Vy = -(140 + (i % 4) * 30), Life = 3 });
        }

        private void DrawOceanWorld(Graphics g)
        {
            EnsureOcean();
            OceanTerrain T = ocean.Terrain;
            float cam = OceanCamY(T);
            float land = (float)T.LandY, sy = (float)T.SurfaceY, bed = (float)T.SeabedY;

            GraphicsState st = g.Save();
            g.SetClip(new RectangleF(0, OceanTop, MainW, MainH - OceanTop));
            g.TranslateTransform(0, -cam);

            // sky and the pixel sun
            using (var b = new LinearGradientBrush(new RectangleF(0, OceanTop - 2, MainW, sy - OceanTop + 4), Color.FromArgb(120, 196, 238), Color.FromArgb(214, 238, 246), 90f))
                g.FillRectangle(b, 0, OceanTop - 2, MainW, sy - OceanTop + 4);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(OceanBitmap("sun" + ((int)(time * 2) % 2), SkyArt.Sun(time), 3), 1100, 90);
            using (var b = new SolidBrush(Color.FromArgb(150, 255, 255, 255)))
            {
                g.FillEllipse(b, 180, 120, 120, 30); g.FillEllipse(b, 230, 108, 90, 30);
                g.FillEllipse(b, 820, 150, 140, 28); g.FillEllipse(b, 880, 138, 80, 26);
            }

            // the raised land at the back: far hills, grass on top, a sandy bank down to the water
            using (var b = new SolidBrush(Color.FromArgb(150, 196, 140)))
            {
                GraphicsState hills = g.Save();
                g.IntersectClip(new RectangleF(0, OceanTop - 2, MainW, land - OceanTop + 4));
                g.FillEllipse(b, -120, land - 90, 520, 200); g.FillEllipse(b, 300, land - 70, 600, 180); g.FillEllipse(b, 820, land - 100, 560, 220);
                g.Restore(hills);
            }
            using (var b = new SolidBrush(Color.FromArgb(124, 178, 84))) g.FillRectangle(b, 0, land, MainW, 12);
            using (var b = new SolidBrush(Color.FromArgb(226, 196, 136))) g.FillRectangle(b, 0, land + 12, MainW, sy - land);
            using (var b = new SolidBrush(Color.FromArgb(92, 146, 64)))
                for (int x = 6; x < MainW; x += 22) g.FillRectangle(b, x, land + 10, 10, 4);
            using (var b = new SolidBrush(Color.FromArgb(206, 172, 112)))
                for (int x = 14; x < MainW; x += 37) g.FillRectangle(b, x, land + 26 + (x % 3) * 9, 9, 3);
            // under the water: the bank drops away to the deep, then the seabed
            using (var b = new SolidBrush(Color.FromArgb(230, 200, 140))) g.FillRectangle(b, 0, bed, MainW, 200);
            using (var b = new SolidBrush(Color.FromArgb(206, 172, 112)))
                for (int x = 10; x < MainW; x += 34) g.FillRectangle(b, x, bed + 6 + (x % 3) * 3, 12, 3);
            // rocks and kelp on the seabed
            using (var rock = new SolidBrush(Color.FromArgb(108, 118, 128)))
            using (var kelp = new SolidBrush(Color.FromArgb(70, 150, 96)))
                for (int i = 0; i < 9; i++)
                {
                    float x = 40 + i * 140 + (i % 2) * 30;
                    if (i % 3 == 0) g.FillEllipse(rock, x, bed - 16, 46, 24);
                    else
                        for (int k = 0; k < 14; k++)
                            g.FillRectangle(kelp, x + (float)Math.Sin(time * 1.2 + k * 0.5 + i) * 4, bed - 6 - k * 9, 6, 9);
                }

            // homes: up on the land, Club Arpita on the seabed
            foreach (OceanHome h in ocean.Homes)
            {
                Frame hf = SpriteLibrary.LoadHome(h.Kind.Kind);
                if (hf == null) continue;
                Bitmap hb = OceanBitmap("home." + h.Kind.Kind, hf, h.Scale);
                g.DrawImage(hb, (float)(h.X - hb.Width / 2.0), (float)(h.BaseY - hb.Height));
            }

            foreach (var d in model.State.OceanDecorations)
            {
                string kind = Json.Str(d.TryGetValue("kind", out object kv) ? kv : null) ?? "coral";
                float x = (float)(Json.Num(d.TryGetValue("x", out object xv) ? xv : null) ?? 0);
                float y = (float)(Json.Num(d.TryGetValue("y", out object yv) ? yv : null) ?? 0);
                DrawOceanDecoration(g, kind, x, y);
            }

            // the animals
            var order = new List<OceanActor>(ocean.Actors);
            order.Sort((a, b) => a.Y.CompareTo(b.Y));
            foreach (OceanActor a in order)
            {
                Frame raw = a.Frame;
                Frame f = a.Kind == SwimKind.Aquatic || a.Info.Id == "pudding" ? Dry(raw) : raw;
                f = art.Oriented(f, a.FacingRight);
                Bitmap bmp = OceanBitmap(a.Info.Id + "#" + f.GetHashCode() + (a.FacingRight ? "R" : "L"), f, a.Scale);
                float left = (float)(a.X - a.Sprites.Anchor(raw, a.FacingRight) * a.Scale);
                float ttop = (float)(a.Y - (a.Sprites.GroundRow + 1) * a.Scale);
                g.DrawImage(bmp, left, ttop);
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Default;

            // the sea over everything in it, darker the deeper it goes
            using (var b = new LinearGradientBrush(new RectangleF(0, sy, MainW, bed - sy + 4), Color.FromArgb(100, 40, 160, 210), Color.FromArgb(140, 14, 64, 128), 90f))
                g.FillRectangle(b, 0, sy, MainW, bed - sy + 4);
            using (var b = new SolidBrush(Color.FromArgb(24, 255, 255, 255)))
                for (int i = 0; i < 7; i++)
                {
                    float x0 = (float)(60 + i * 190 + Math.Sin(time * 0.3 + i) * 14);
                    g.FillPolygon(b, new[] { new PointF(x0, sy), new PointF(x0 + 30, sy), new PointF(x0 + 160, bed), new PointF(x0 + 100, bed) });
                }
            using (var p = new Pen(Color.FromArgb(220, 214, 244, 255), 3))
            {
                var pts = new List<PointF>();
                for (float x = 0; x <= MainW; x += 8) pts.Add(new PointF(x, sy + (float)Math.Sin(time * 2 + x * 0.05) * 1.6f));
                g.DrawLines(p, pts.ToArray());
            }

            // bubbles, splashes, ambient bubbles
            using (var p = new Pen(Color.FromArgb(200, 225, 248, 255), 2))
            using (var drop = new SolidBrush(Color.FromArgb(220, 200, 240, 255)))
                foreach (OceanBubble bub in ocean.Bubbles)
                {
                    if (bub.Splash) g.FillRectangle(drop, (float)bub.X - 2, (float)bub.Y - 2, 4, 4);
                    else g.DrawEllipse(p, (float)bub.X - 3, (float)bub.Y - 3, 6, 6);
                }
            if (oceanBubbles)
                using (var p = new Pen(Color.FromArgb(150, 210, 244, 255), 2))
                    for (int i = 0; i < 14; i++)
                    {
                        float x = 30 + i * 92;
                        float range = bed - sy - 16;
                        float y = bed - 8 - (float)((time * 22 + i * 47) % range);
                        g.DrawEllipse(p, x + (float)Math.Sin(time * 2 + i) * 3, y, 5, 5);
                    }
            g.Restore(st);

            // the bar at the top
            using (var b = new SolidBrush(Theme.Cream)) g.FillRectangle(b, 0, 0, MainW, OceanTop);
            Theme.Text(g, "\u2039  Back", Theme.F(20), Theme.Crimson, 28, 22);
            ui.Add("ocean.back", new RectangleF(16, 8, 115, 55), () => overlay = Overlay.None);
            Theme.TextCentered(g, "Ocean World", Theme.F(26), Theme.Crimson, new RectangleF(420, 12, 440, 46));
            string hint = oceanDecorating ? "Choose a decoration, then click to place it"
                : oceanUnder ? "Underwater \u00b7 tap \u25b2 to come back up" : "Tap \u25bc to go underwater";
            Theme.TextCentered(g, hint, Theme.F(13, false), Theme.InkSoft, new RectangleF(880, 22, 380, 28));

            // buttons floating on the water, with the dive arrow in the middle
            PixelButton(g, "ocean.decorate", new RectangleF(180, 694, 200, 50), oceanDecorating ? "Place: " + oceanDecorationKind : "Decorate", () => oceanDecorating = !oceanDecorating);
            PixelButton(g, "ocean.item", new RectangleF(394, 694, 200, 50), "Next decoration", () => oceanDecorationKind = oceanDecorationKind == "coral" ? "kelp" : oceanDecorationKind == "kelp" ? "shell" : "coral");
            PixelButton(g, "ocean.bubbles", new RectangleF(686, 694, 200, 50), oceanBubbles ? "Bubbles: On" : "Bubbles: Off", () => oceanBubbles = !oceanBubbles);
            var arrow = new RectangleF(612, 688, 60, 60);
            ui.Add("ocean.dive", arrow, ToggleUnderwater);
            using (var b = new SolidBrush(ui.IsHover("ocean.dive") ? Color.FromArgb(214, 76, 92) : Theme.Crimson)) g.FillEllipse(b, arrow);
            using (var p = new Pen(Theme.Cream, 3)) g.DrawEllipse(p, arrow.X + 2, arrow.Y + 2, arrow.Width - 4, arrow.Height - 4);
            float cx = arrow.X + arrow.Width / 2, cy = arrow.Y + arrow.Height / 2;
            float dir = oceanUnder ? -1 : 1;
            // bob gently, pointing the way it'll go
            cy += (float)Math.Sin(time * 3) * 2 * dir;
            using (var b = new SolidBrush(Theme.Cream))
                g.FillPolygon(b, new[] { new PointF(cx - 13, cy - 6 * dir), new PointF(cx + 13, cy - 6 * dir), new PointF(cx, cy + 9 * dir) });
        }

        private void PixelButton(Graphics g, string id, RectangleF r, string text, Action click)
        {
            ui.Add(id, r, click);
            using (var b = new SolidBrush(ui.IsHover(id) ? Theme.MutedHover : Theme.Cream)) g.FillRectangle(b, r);
            using (var p = new Pen(Theme.Crimson, 3)) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            Theme.TextCentered(g, text, Theme.F(16), Theme.Ink, r);
        }

        private static void DrawOceanDecoration(Graphics g, string kind, float x, float y)
        {
            if (kind == "shell")
            {
                using (var b = new SolidBrush(Color.FromArgb(255, 221, 183))) g.FillRectangle(b, x - 12, y - 8, 24, 16);
                using (var b = new SolidBrush(Color.FromArgb(221, 150, 153))) { g.FillRectangle(b, x - 8, y - 8, 3, 12); g.FillRectangle(b, x - 1, y - 8, 3, 12); g.FillRectangle(b, x + 6, y - 8, 3, 12); }
            }
            else if (kind == "kelp")
            {
                using (var b = new SolidBrush(Color.FromArgb(95, 171, 105))) { g.FillRectangle(b, x - 10, y - 64, 10, 64); g.FillRectangle(b, x + 5, y - 49, 9, 49); g.FillRectangle(b, x - 25, y - 42, 9, 42); }
            }
            else
            {
                using (var b = new SolidBrush(Color.FromArgb(236, 113, 145))) { g.FillRectangle(b, x - 5, y - 44, 12, 44); g.FillRectangle(b, x - 24, y - 60, 11, 24); g.FillRectangle(b, x + 10, y - 58, 11, 24); g.FillRectangle(b, x - 38, y - 76, 13, 22); g.FillRectangle(b, x + 24, y - 74, 13, 22); }
                using (var b = new SolidBrush(Color.FromArgb(82, 115, 104))) g.FillRectangle(b, x - 34, y, 70, 10);
            }
        }

        private Color ButtonFill(string id) => ui.IsHover(id) ? Color.FromArgb(214, 76, 92) : Theme.CrimsonLight;

        private void TitleButton(Graphics g, string id, RectangleF r, Action click, Action<Graphics, RectangleF> icon)
        {
            ui.Add(id, r, click);
            Theme.FillRound(g, r, 8, ButtonFill(id));
            icon(g, r);
        }

        // ================= Character select =================

        private static readonly Dictionary<string, Color> ChipColors = new Dictionary<string, Color>
        {
            ["olly"] = Color.FromArgb(160, 84, 34),
            ["quacky"] = Color.FromArgb(40, 112, 72),
            ["zorro"] = Color.FromArgb(176, 136, 70),
            ["bruno"] = Color.FromArgb(70, 70, 92),
            ["atlas"] = Color.FromArgb(128, 78, 44),
            ["sheldon"] = Color.FromArgb(96, 130, 52),
            ["bubbles"] = Color.FromArgb(56, 152, 190),
            ["bandit"] = Color.FromArgb(112, 94, 116),
            ["noodle"] = Color.FromArgb(168, 118, 66),
            ["mochi"] = Color.FromArgb(178, 141, 130),
            ["gilly"] = Color.FromArgb(240, 166, 184),
            ["sprout"] = Color.FromArgb(143, 203, 120),
            ["pebble"] = Color.FromArgb(83, 107, 134),
            ["pudding"] = Color.FromArgb(230, 211, 188),
            ["tater"] = Color.FromArgb(213, 160, 105),
            ["clover"] = Color.FromArgb(70, 140, 170),
        };

        private static Color ChipColor(string id) => ChipColors.TryGetValue(id, out Color c) ? c : Theme.CrimsonLight;

        private void DrawSelect(Graphics g)
        {
            DrawSpotlight(g, new RectangleF(28, 92, 492, 598));
            DrawRoster(g);
            DrawBottomBar(g);
        }

        private void DrawSpotlight(Graphics g, RectangleF panel)
        {
            PetInfo p = model.Selected;
            bool isOut = model.State.IsOut(p.Id);
            Theme.FillRound(g, panel, 22, Theme.Cream);
            Theme.StrokeRound(g, panel, 22, Theme.Crimson, 4);

            // Stage with spotlight
            var stage = new RectangleF(panel.X + 20, panel.Y + 20, panel.Width - 40, 260);
            Theme.FillRound(g, stage, 16, Color.FromArgb(214, 236, 250));
            using (var b = new SolidBrush(Color.FromArgb(232, 244, 252)))
                g.FillPolygon(b, new[] { new PointF(stage.X + 152, stage.Y), new PointF(stage.Right - 152, stage.Y), new PointF(stage.Right - 80, stage.Bottom - 22), new PointF(stage.X + 80, stage.Bottom - 22) });
            using (var grass = new SolidBrush(Color.FromArgb(96, 170, 92)))
            using (var tufts = new SolidBrush(Color.FromArgb(120, 190, 110)))
            {
                g.FillRectangle(grass, stage.X, stage.Bottom - 24, stage.Width, 24);
                for (float gx = stage.X; gx < stage.Right - 6; gx += 16) g.FillRectangle(tufts, gx, stage.Bottom - 32, 8, 8);
            }
            using (var sh = new SolidBrush(Color.FromArgb(70, 60, 40, 30)))
                g.FillEllipse(sh, stage.X + stage.Width / 2 - 70, stage.Bottom - 34, 140, 16);
            art.DrawPortrait(g, p.Id, new RectangleF(stage.X + 60, stage.Y + 24, stage.Width - 120, stage.Height - 50), time, 8);

            // Name + heart
            Theme.Text(g, p.Name.ToUpperInvariant(), Theme.F(40), Theme.Crimson, panel.X + 28, panel.Y + 292);
            float nameW = Theme.Measure(g, p.Name.ToUpperInvariant(), Theme.F(40));
            bool fav = model.State.IsFavorite(p.Id);
            var heartR = new RectangleF(panel.X + 28 + nameW + 14, panel.Y + 300, 44, 38);
            ui.Add("spot.heart", heartR, () => model.ToggleFavorite(p.Id));
            if (ui.IsHover("spot.heart")) Theme.FillRound(g, heartR, 10, Theme.Muted);
            Theme.Heart(g, heartR.X + 4, heartR.Y + 4, 5, fav);

            Theme.Text(g, p.Species, Theme.F(18, false), Theme.InkSoft, panel.X + 30, panel.Y + 344);
            // Status pill
            string status = isOut ? "On the desktop" : "Resting";
            float stW = Theme.Measure(g, status, Theme.F(14)) + 34;
            var pill = new RectangleF(panel.Right - stW - 26, panel.Y + 344, stW, 26);
            Theme.FillRound(g, pill, 13, isOut ? Theme.Green : Theme.Muted);
            using (var dot = new SolidBrush(isOut ? Color.White : Theme.InkSoft)) g.FillEllipse(dot, pill.X + 10, pill.Y + 9, 8, 8);
            Theme.Text(g, status, Theme.F(14), isOut ? Color.White : Theme.Ink, pill.X + 24, pill.Y + 4);

            Theme.TextWrapped(g, p.Bio, Theme.F(17, false), Theme.Body, new RectangleF(panel.X + 30, panel.Y + 376, panel.Width - 60, 52));

            // Personality bars
            for (int i = 0; i < Roster.StatNames.Length; i++)
            {
                float y = panel.Y + 434 + i * 22;
                Theme.Text(g, Roster.StatNames[i], Theme.F(15), Theme.Ink, panel.X + 30, y);
                for (int k = 0; k < 5; k++)
                    Theme.FillRound(g, new RectangleF(panel.X + 142 + k * 34, y + 2, 28, 16), 4, k < p.Stats[i] ? Theme.Red : Theme.Muted);
            }

            // Buttons
            var main = new RectangleF(panel.X + 30, panel.Bottom - 56, 242, 42);
            if (isOut)
                SecondaryButton(g, "spot.out", main, "Put away", true, () => model.PutAway(p.Id));
            else
                PrimaryButton(g, "spot.out", main, "Bring out", !model.IsFull, () =>
                {
                    if (model.BringOut(p.Id) == BringOutResult.Full) ShowToast(SelectModel.FullMessage);
                }, 20, true);
            SecondaryButton(g, "spot.controls", new RectangleF(panel.X + 288, panel.Bottom - 56, 174, 42), "Controls", true,
                () => OpenPanel(p.Id), true);
        }

        private void DrawRoster(Graphics g)
        {
            Theme.Text(g, "Choose your animals", Theme.F(26), Theme.Crimson, 556, 88);
            Theme.Text(g, "Click an animal to meet them. Up to " + AppState.MaxOut + " can play at once.", Theme.F(15, false), Theme.InkSoft, 558, 124);

            // All / Favorites filter
            bool favOnly = model.State.FavoritesOnly;
            var all = new RectangleF(1062, 92, 78, 32);
            var favs = new RectangleF(1146, 92, 106, 32);
            FilterPill(g, "filter.all", all, "All", !favOnly, () => model.SetFavoritesOnly(false), false);
            FilterPill(g, "filter.fav", favs, "Favorites", favOnly, () => model.SetFavoritesOnly(true), true);

            PetInfo[] slots = model.Slots();
            const float cw = 128, gap = 14, gx = 556, gy = 160;
            int rows = (slots.Length + 4) / 5;
            float ch = Math.Min(150, (530 - gap * (rows - 1)) / rows);   // more rows → shorter cards
            bool anyFav = model.State.Favorites.Count > 0;
            for (int i = 0; i < slots.Length; i++)
            {
                int r = i / 5, c = i % 5;
                var card = new RectangleF(gx + c * (cw + gap), gy + r * (ch + gap), cw, ch);
                PetInfo p = slots[i];
                if (p != null) DrawCard(g, card, p);
                else if (favOnly && i == 0 && !anyFav)
                {
                    Theme.FillRound(g, new RectangleF(card.X, card.Y, cw * 5 + gap * 4, ch), 14, Theme.Locked);
                    Theme.TextCentered(g, "No favorites yet. Tap the heart on an animal to add them here!", Theme.F(18, false), Theme.InkSoft,
                        new RectangleF(card.X, card.Y, cw * 5 + gap * 4, ch));
                    break;
                }
                else if (!favOnly)
                {
                    Theme.FillRound(g, card, 14, Theme.Locked);
                    Theme.StrokeRound(g, card, 14, Theme.LockedLine, 3);
                    Theme.TextCentered(g, "?", Theme.F(54), Color.FromArgb(214, 190, 180), new RectangleF(card.X, card.Y + 6, cw, ch - 50));
                    Theme.TextCentered(g, "Coming soon", Theme.F(14, false), Theme.LockedText, new RectangleF(card.X, card.Bottom - 42, cw, 30));
                }
            }
        }

        private void FilterPill(Graphics g, string id, RectangleF r, string label, bool active, Action click, bool heart)
        {
            ui.Add(id, r, click);
            Color bg = active ? Theme.Crimson : (ui.IsHover(id) ? Theme.MutedHover : Theme.Muted);
            Theme.FillRound(g, r, 16, bg);
            float textX = r.X + 14;
            if (heart)
            {
                Theme.Heart(g, r.X + 12, r.Y + 10, 2, true, active ? Color.FromArgb(255, 150, 160) : Theme.Red, active ? Color.White : Theme.Crimson);
                textX = r.X + 32;
            }
            else textX = r.X + (r.Width - Theme.Measure(g, label, Theme.F(15))) / 2;
            Theme.Text(g, label, Theme.F(15), active ? Color.White : Theme.Ink, textX, r.Y + 7);
        }

        private void DrawCard(Graphics g, RectangleF card, PetInfo p)
        {
            string id = "card." + p.Id;
            bool selected = model.State.Selected == p.Id;
            bool hover = ui.IsHover(id) || ui.IsHover("heart." + p.Id);
            ui.Add(id, card, () => model.Select(p.Id));
            Theme.FillRound(g, card, 14, Theme.Cream);
            Theme.StrokeRound(g, card, 14, selected ? Color.FromArgb(220, 30, 50) : (hover ? Theme.CrimsonLight : Theme.CardLine), selected ? 6 : 3);
            var portrait = new RectangleF(card.X + 10, card.Y + 10, card.Width - 20, card.Height - 56);
            uint a = p.Accent;
            Theme.FillRound(g, portrait, 10, Color.FromArgb((int)((a >> 16) & 255), (int)((a >> 8) & 255), (int)(a & 255)));
            art.DrawPortrait(g, p.Id, new RectangleF(portrait.X + 8, portrait.Y + 10, portrait.Width - 16, portrait.Height - 14), time, 4);
            Theme.TextCentered(g, p.Name, Theme.F(18), Theme.Ink, new RectangleF(card.X, card.Bottom - 42, card.Width, 30));

            // Heart (favorite) in the corner
            bool fav = model.State.IsFavorite(p.Id);
            var hr = new RectangleF(portrait.X + 4, portrait.Y + 4, 30, 26);
            ui.Add("heart." + p.Id, hr, () => model.ToggleFavorite(p.Id));
            if (fav || hover || ui.IsHover("heart." + p.Id))
            {
                Theme.FillRound(g, hr, 8, Color.FromArgb(ui.IsHover("heart." + p.Id) ? 230 : 170, 255, 255, 255));
                Theme.Heart(g, hr.X + 4.5f, hr.Y + 4, 3, fav);
            }

            if (model.State.IsOut(p.Id))
            {
                var badge = new RectangleF(portrait.Right - 46, portrait.Y + 6, 42, 20);
                Theme.FillRound(g, badge, 9, Theme.Green);
                Theme.TextCentered(g, "OUT", Theme.F(12), Color.White, badge);
            }
        }

        private void DrawBottomBar(Graphics g)
        {
            var bar = new RectangleF(28, 704, MainW - 56, 44);
            Theme.FillRound(g, bar, 14, Theme.Crimson);
            float x = 48;
            if (model.State.Out.Count == 0)
            {
                Theme.Text(g, "No one's out yet. Pick an animal and press Bring out!", Theme.F(16, false), Theme.CreamText, x, 716);
            }
            else
            {
                Theme.Text(g, "On your desktop:", Theme.F(16), Theme.CreamText, x, 716);
                x += Theme.Measure(g, "On your desktop:", Theme.F(16)) + 14;
                foreach (string id in model.State.Out)
                {
                    PetInfo p = Roster.Find(id);
                    float w = Theme.Measure(g, p.Name, Theme.F(16)) + 26;
                    var chip = new RectangleF(x, 710, w, 32);
                    string hid = "chip." + id;
                    ui.Add(hid, chip, () => OpenPanel(id));
                    Theme.FillRound(g, chip, 10, ui.IsHover(hid) ? Lighter(ChipColor(id)) : ChipColor(id));
                    Theme.Text(g, p.Name, Theme.F(16), Color.White, x + 13, 715);
                    x += w + 8;
                }
            }
            string count = model.State.Out.Count + " / " + AppState.MaxOut + " out";
            Theme.Text(g, count, Theme.F(15), Theme.CreamText, 690, 717);
            BarButton(g, "bar.all", new RectangleF(788, 710, 196, 32), "Bring everyone out", () =>
            {
                if (model.IsFull) ShowToast(SelectModel.FullMessage);
                else model.BringEveryoneOut();
            });
            BarButton(g, "bar.none", new RectangleF(994, 710, 196, 32), "Put everyone away", () => model.PutEveryoneAway());
            ui.Add("bar.settings", new RectangleF(1200, 710, 32, 32), () => overlay = Overlay.Settings);
            Theme.Gear(g, new PointF(1216, 726), 10, ui.IsHover("bar.settings") ? Color.White : Theme.CreamText, Theme.Crimson);
        }

        private static Color Lighter(Color c) => Color.FromArgb(Math.Min(255, c.R + 30), Math.Min(255, c.G + 30), Math.Min(255, c.B + 30));

        private void BarButton(Graphics g, string id, RectangleF r, string label, Action click)
        {
            ui.Add(id, r, click);
            Theme.FillRound(g, r, 10, ui.IsHover(id) ? Color.FromArgb(214, 76, 92) : Theme.CrimsonLight);
            Theme.TextCentered(g, label, Theme.F(15), Theme.CreamText, r);
        }

        // ================= Buttons =================

        private void PrimaryButton(Graphics g, string id, RectangleF r, string label, bool enabled, Action click, float size = 20, bool playIcon = false)
        {
            ui.Add(id, r, click);
            Color bg = !enabled ? Color.FromArgb(214, 150, 156) : (ui.IsHover(id) ? Theme.ButtonRedHover : Theme.ButtonRed);
            if (ui.IsPressed(id) && enabled) bg = Theme.Crimson;
            Theme.FillRound(g, r, 12, bg);
            float tw = Theme.Measure(g, label, Theme.F(size));
            float total = tw + (playIcon ? 26 : 0);
            float x = r.X + (r.Width - total) / 2;
            if (playIcon)
            {
                Theme.Play(g, new RectangleF(x, r.Y + r.Height / 2 - 8, 14, 16), Color.White);
                x += 26;
            }
            Theme.Text(g, label, Theme.F(size), Color.White, x, r.Y + (r.Height - Theme.F(size).Height) / 2);
        }

        private void SecondaryButton(Graphics g, string id, RectangleF r, string label, bool enabled, Action click, bool gearIcon = false, float size = 18)
        {
            ui.Add(id, r, click, enabled);
            Color bg = ui.IsHover(id) && enabled ? Theme.MutedHover : Theme.Muted;
            Theme.FillRound(g, r, 12, bg);
            float tw = Theme.Measure(g, label, Theme.F(size));
            float total = tw + (gearIcon ? 28 : 0);
            float x = r.X + (r.Width - total) / 2;
            if (gearIcon)
            {
                Theme.Gear(g, new PointF(x + 9, r.Y + r.Height / 2), 9, Theme.Ink, bg);
                x += 28;
            }
            Theme.Text(g, label, Theme.F(size), enabled ? Theme.Ink : Theme.LockedText, x, r.Y + (r.Height - Theme.F(size).Height) / 2);
        }

        // ================= Settings overlay =================

        private void Dim(Graphics g)
        {
            using (var b = new SolidBrush(Color.FromArgb(120, 60, 10, 20))) g.FillRectangle(b, 0, 0, MainW, MainH);
            ui.Add("dim", new RectangleF(0, 0, MainW, MainH), () => overlay = Overlay.None);
        }

        private void DrawSettings(Graphics g)
        {
            Dim(g);
            var card = new RectangleF(250, 22, 780, 716);
            ui.Add("settings.card", card, null);
            Theme.FillRound(g, card, 24, Theme.Cream);
            Theme.StrokeRound(g, card, 24, Theme.Crimson, 5);
            Theme.Text(g, "Settings", Theme.F(32), Theme.Crimson, card.X + 36, card.Y + 26);
            CloseX(g, "settings.x", new RectangleF(card.Right - 62, card.Y + 22, 40, 40), () => overlay = Overlay.None);

            AppState s = model.State;
            float y = card.Y + 84;
            const float Row = 66;
            var world = s.SettingsFor("world");
            string W(string k, string d) => world.TryGetValue(k, out object v) && v is string sv ? sv : d;
            Toggle(g, "set.top", card.X + 36, y, card.Width - 72, "Animals stay on top of other windows",
                "Off: they play on your desktop, behind your apps", s.AlwaysOnTop, v => s.AlwaysOnTop = v); y += Row;
            Toggle(g, "set.full", card.X + 36, y, card.Width - 72, "Hide animals during full-screen videos and games",
                "They come back when you're done", s.HideInFullscreen, v => s.HideInFullscreen = v); y += Row;
            Toggle(g, "set.dock", card.X + 36, y, card.Width - 72, "Show the animal buttons on the desktop",
                "Little faces near the taskbar: click one for that animal's controls", s.ShowDock, v => s.ShowDock = v); y += Row;
            Toggle(g, "set.battery", card.X + 36, y, card.Width - 72, "Battery saver",
                "Calmer, lighter animation for longer battery life", s.BatterySaver, v => s.BatterySaver = v); y += Row;
            Toggle(g, "set.daynight", card.X + 36, y, card.Width - 72, "Sun and moon",
                "Day and night take turns every 20 minutes; the animals get sleepy at night", W("daynight", "on") != "off",
                v => world["daynight"] = v ? "on" : "off"); y += Row;
            Toggle(g, "set.christmas", card.X + 36, y, card.Width - 72, "Christmas snow and Santa hats",
                "Every December: snow showers, hats, and everyone hides from the snow", W("christmas", "auto") != "off",
                v => world["christmas"] = v ? "auto" : "off"); y += Row;
            Toggle(g, "set.homes", card.X + 36, y, card.Width - 72, "Animal homes on the taskbar",
                "Doggie bed, cat tree, Club Arpita and more: they go home to nap", W("homes", "on") != "off",
                v => world["homes"] = v ? "on" : "off"); y += Row;
            Toggle(g, "set.start", card.X + 36, y, card.Width - 72, "Start Arpita's Animals when Windows starts",
                "Your animals come back out every time", s.StartWithWindows, v => s.StartWithWindows = v);

            PrimaryButton(g, "set.done", new RectangleF(card.Right - 186, card.Bottom - 64, 150, 46), "Done", true, () => overlay = Overlay.None);
        }

        private void Toggle(Graphics g, string id, float x, float y, float w, string label, string hint, bool value, Action<bool> set)
        {
            var row = new RectangleF(x, y, w, 62);
            ui.Add(id, row, () => { set(!value); SettingsChanged?.Invoke(); });
            if (ui.IsHover(id)) Theme.FillRound(g, new RectangleF(x - 12, y - 4, w + 24, 66), 12, Color.FromArgb(250, 238, 232));
            Theme.Text(g, label, Theme.F(19), Theme.Ink, x, y + 6);
            Theme.Text(g, hint, Theme.F(14, false), Theme.InkSoft, x, y + 34);
            var sw = new RectangleF(x + w - 64, y + 14, 64, 34);
            Theme.FillRound(g, sw, 17, value ? Theme.ButtonRed : Theme.LockedLine);
            float knobX = value ? sw.Right - 30 : sw.X + 4;
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, knobX, sw.Y + 4, 26, 26);
        }

        private void CloseX(Graphics g, string id, RectangleF r, Action click)
        {
            ui.Add(id, r, click);
            Theme.FillRound(g, r, 10, ui.IsHover(id) ? Theme.Muted : Color.FromArgb(0, 0, 0, 0));
            using (var p = new Pen(Theme.Crimson, 3.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(p, r.X + 12, r.Y + 12, r.Right - 12, r.Bottom - 12);
                g.DrawLine(p, r.Right - 12, r.Y + 12, r.X + 12, r.Bottom - 12);
            }
        }

        // ================= Animal control panel =================

        private void DrawPanelOverlay(Graphics g)
        {
            Dim(g);
            var card = new RectangleF((MainW - PanelW) / 2, (MainH - PanelH) / 2 + 20, PanelW, PanelH);
            DrawPanel(g, card, panelPet, false);
        }

        /// <summary>One animal's controls. Used as an overlay on the select screen and on its
        /// own in the small window that opens from the desktop dock.</summary>
        private void DrawPanel(Graphics g, RectangleF card, string petId, bool standalone)
        {
            PetInfo p = Roster.Find(petId) ?? Roster.All[0];
            bool isOut = model.State.IsOut(p.Id);
            ui.Add("panel.card", card, null);
            Theme.FillRound(g, card, standalone ? 0 : 24, Theme.Cream);
            if (!standalone) Theme.StrokeRound(g, card, 24, Theme.Crimson, 5);
            else
            {
                using (var b = new SolidBrush(Theme.Crimson)) g.FillRectangle(b, card.X, card.Y, card.Width, 64);
                using (var b = new SolidBrush(Theme.CrimsonDark)) g.FillRectangle(b, card.X, card.Y + 64, card.Width, 5);
            }

            // Header: portrait, name, status
            float top = standalone ? card.Y + 84 : card.Y + 26;
            if (standalone)
            {
                Theme.Text(g, "Arpita's Animals", Theme.F(22), Theme.CreamText, card.X + 24, card.Y + 18);
                Theme.Heart(g, card.X + 24 + Theme.Measure(g, "Arpita's Animals", Theme.F(22)) + 10, card.Y + 26, 2.6f, true,
                    Color.FromArgb(255, 150, 160), Color.FromArgb(255, 210, 214));
                TitleButtonAt(g, "panel.home", new RectangleF(card.Right - 104, card.Y + 14, 38, 38), () => PetAction?.Invoke(p.Id, "open-main"),
                    (gg, r) => Theme.House(gg, new RectangleF(r.X + 10, r.Y + 9, 18, 18), Theme.CreamText));
                TitleButtonAt(g, "panel.x", new RectangleF(card.Right - 56, card.Y + 14, 38, 38), () => Close?.Invoke(),
                    (gg, r) =>
                    {
                        using (var pen = new Pen(Theme.CreamText, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            gg.DrawLine(pen, r.X + 12, r.Y + 12, r.Right - 12, r.Bottom - 12);
                            gg.DrawLine(pen, r.Right - 12, r.Y + 12, r.X + 12, r.Bottom - 12);
                        }
                    });
            }
            else
            {
                CloseX(g, "panel.x", new RectangleF(card.Right - 62, card.Y + 22, 40, 40), () => overlay = Overlay.None);
            }

            uint a = p.Accent;
            var face = new RectangleF(card.X + 30, top, 86, 86);
            Theme.FillRound(g, face, 16, Color.FromArgb((int)((a >> 16) & 255), (int)((a >> 8) & 255), (int)(a & 255)));
            art.DrawPortrait(g, p.Id, new RectangleF(face.X + 6, face.Y + 8, face.Width - 12, face.Height - 12), time, 4);
            Theme.Text(g, p.Name + "'s controls", Theme.F(30), Theme.Crimson, face.Right + 20, top + 6);
            string status = isOut ? "On the desktop" : "Resting";
            var pill = new RectangleF(face.Right + 22, top + 50, Theme.Measure(g, status, Theme.F(14)) + 34, 26);
            Theme.FillRound(g, pill, 13, isOut ? Theme.Green : Theme.Muted);
            using (var dot = new SolidBrush(isOut ? Color.White : Theme.InkSoft)) g.FillEllipse(dot, pill.X + 10, pill.Y + 9, 8, 8);
            Theme.Text(g, status, Theme.F(14), isOut ? Color.White : Theme.Ink, pill.X + 24, pill.Y + 4);
            var outBtn = new RectangleF(card.Right - 196, top + 44, 166, 38);
            if (isOut) SecondaryButton(g, "panel.out", outBtn, "Put away", true, () => model.PutAway(p.Id), false, 16);
            else PrimaryButton(g, "panel.out", outBtn, "Bring out", !model.IsFull, () =>
            {
                if (model.BringOut(p.Id) == BringOutResult.Full) ShowToast(SelectModel.FullMessage);
            }, 16, true);

            // Size slider
            float y = top + 112;
            Theme.Text(g, "Size", Theme.F(19), Theme.Ink, card.X + 30, y + 6);
            var track = new RectangleF(card.X + 150, y + 14, card.Width - 300, 10);
            double size = model.State.SizeOf(p.Id);
            double k = (size - AppState.MinSize) / (AppState.MaxSize - AppState.MinSize);
            Theme.FillRound(g, track, 5, Theme.Muted);
            Theme.FillRound(g, new RectangleF(track.X, track.Y, (float)(track.Width * k), track.Height), 5, Theme.Red);
            float knob = track.X + (float)(track.Width * k);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, knob - 13, track.Y - 8, 26, 26);
            using (var pen = new Pen(Theme.Crimson, 3)) g.DrawEllipse(pen, knob - 13, track.Y - 8, 26, 26);
            ui.Add("panel.size", new RectangleF(track.X - 16, track.Y - 16, track.Width + 32, 42), null, true, mx =>
            {
                double v = AppState.MinSize + Math.Max(0, Math.Min(1, (mx - track.X) / track.Width)) * (AppState.MaxSize - AppState.MinSize);
                model.SetSize(p.Id, Math.Round(v * 20) / 20);
            });
            Theme.Text(g, "Small", Theme.F(13, false), Theme.InkSoft, track.X - 2, y + 32);
            Theme.Text(g, "Big", Theme.F(13, false), Theme.InkSoft, track.Right - 20, y + 32);
            Theme.Text(g, Math.Round(size * 100) + "%", Theme.F(17), Theme.Ink, track.Right + 26, y + 6);

            // Actions
            y += 74;
            Theme.Text(g, "Things to do", Theme.F(19), Theme.Ink, card.X + 30, y);
            y += 34;
            List<PanelItem> items = Panels.For(p);
            int col = 0;
            float colW = (card.Width - 60 - 16) / 2;
            foreach (PanelItem it in items)
            {
                if (it.Kind != PanelItemKind.Action) continue;
                var r = new RectangleF(card.X + 30 + col * (colW + 16), y, colW, 52);
                DrawActionRow(g, r, p, it, isOut);
                col++;
                if (col == 2) { col = 0; y += 62; }
            }
            if (col != 0) y += 62;

            // Settings of its own (e.g. Atlas's fun-fact frequency, perching)
            foreach (PanelItem it in items)
            {
                var row = new RectangleF(card.X + 30, y, card.Width - 60, 52);
                if (it.Kind == PanelItemKind.Choice) { DrawChoiceRow(g, row, p, it); y += 62; }
                else if (it.Kind == PanelItemKind.Toggle) { DrawToggleRow(g, row, p, it); y += 62; }
            }

            if (!standalone)
                PrimaryButton(g, "panel.done", new RectangleF(card.Right - 176, card.Bottom - 66, 146, 44), "Done", true, () => overlay = Overlay.None, 18);
        }

        private void TitleButtonAt(Graphics g, string id, RectangleF r, Action click, Action<Graphics, RectangleF> icon)
        {
            ui.Add(id, r, click);
            Theme.FillRound(g, r, 8, ButtonFill(id));
            icon(g, r);
        }

        private void DrawChoiceRow(Graphics g, RectangleF r, PetInfo p, PanelItem it)
        {
            Theme.FillRound(g, r, 12, Color.FromArgb(255, 244, 240));
            Theme.Text(g, it.Label, Theme.F(16), Theme.Ink, r.X + 16, r.Y + 14);
            string value = model.PetSetting(p.Id, it.Key, it.Default ?? it.Options[0]);
            float x = r.Right - 10;
            for (int i = it.Options.Length - 1; i >= 0; i--)
            {
                string opt = it.Options[i];
                float w = Theme.Measure(g, opt, Theme.F(14)) + 26;
                x -= w;
                var pill = new RectangleF(x, r.Y + 9, w, 34);
                string id = "choice." + it.Key + "." + opt;
                bool on = string.Equals(value, opt, StringComparison.OrdinalIgnoreCase);
                Theme.FillRound(g, pill, 17, on ? Theme.ButtonRed : (ui.IsHover(id) ? Theme.MutedHover : Theme.Muted));
                Theme.TextCentered(g, opt, Theme.F(14), on ? Color.White : Theme.Ink, pill);
                ui.Add(id, pill, () => { model.SetPetSetting(p.Id, it.Key, opt); SettingsChanged?.Invoke(); });
                x -= 6;
            }
        }

        private void DrawToggleRow(Graphics g, RectangleF r, PetInfo p, PanelItem it)
        {
            string id = "toggle." + it.Key;
            bool on = model.PetSetting(p.Id, it.Key, it.Default ?? "on") != "off";
            Theme.FillRound(g, r, 12, ui.IsHover(id) ? Color.FromArgb(255, 236, 232) : Color.FromArgb(255, 244, 240));
            Theme.Text(g, it.Label, Theme.F(16), Theme.Ink, r.X + 16, r.Y + 7);
            if (it.Hint != null) Theme.Text(g, it.Hint, Theme.F(12.5f, false), Theme.InkSoft, r.X + 16, r.Y + 29);
            var sw = new RectangleF(r.Right - 74, r.Y + 11, 60, 30);
            Theme.FillRound(g, sw, 15, on ? Theme.ButtonRed : Theme.LockedLine);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, on ? sw.Right - 27 : sw.X + 3, sw.Y + 3, 24, 24);
            ui.Add(id, r, () => { model.SetPetSetting(p.Id, it.Key, on ? "off" : "on"); SettingsChanged?.Invoke(); });
        }

        private void DrawActionRow(Graphics g, RectangleF r, PetInfo p, PanelItem it, bool isOut)
        {
            string id = "act." + it.Key;
            bool soon = it.ComingSoon;
            bool blocked = !soon && it.NeedsOut && !isOut;
            bool hover = ui.IsHover(id);
            Color bg = soon ? Theme.Locked : (blocked ? Theme.Locked : (hover ? Color.FromArgb(255, 226, 226) : Color.FromArgb(255, 238, 236)));
            Theme.FillRound(g, r, 12, bg);
            Theme.StrokeRound(g, r, 12, soon || blocked ? Theme.LockedLine : (hover ? Theme.Red : Theme.CrimsonLight), 2);
            Color text = soon || blocked ? Theme.LockedText : Theme.Ink;
            Theme.Text(g, it.Label, Theme.F(16), text, r.X + 16, r.Y + 7);
            string sub = soon ? "Coming soon" : blocked ? "Bring " + p.Name + " out first" : (it.Hint ?? "");
            Theme.Text(g, sub, Theme.F(12.5f, false), soon || blocked ? Theme.LockedText : Theme.InkSoft, r.X + 16, r.Y + 29);
            ui.Add(id, r, () =>
            {
                if (soon) ShowToast(it.Label + " is coming in the next update!");
                else if (blocked) ShowToast("Bring " + p.Name + " out first!");
                else PetAction?.Invoke(p.Id, it.Key);
            });
        }

        // ================= Toast =================

        private void DrawToast(Graphics g)
        {
            if (toast == null) return;
            double fade = Math.Min(1, Math.Max(0, (toastUntil + 0.4 - time) / 0.4));
            int a = (int)(255 * fade);
            float w = Math.Min(MainW - 120, Theme.Measure(g, toast, Theme.F(17)) + 60);
            var r = new RectangleF((MainW - w) / 2, 642, w, 48);
            Theme.FillRound(g, r, 24, Color.FromArgb(a, Theme.CrimsonDark));
            Theme.TextCentered(g, toast, Theme.F(17), Color.FromArgb(a, Theme.CreamText), r);
        }

        // Panel-only windows draw their toast near the bottom of their own canvas.
        public void PaintPanelToast(Graphics g)
        {
            if (toast == null) return;
            double fade = Math.Min(1, Math.Max(0, (toastUntil + 0.4 - time) / 0.4));
            int a = (int)(255 * fade);
            float w = Math.Min(PanelW - 40, Theme.Measure(g, toast, Theme.F(15)) + 40);
            var r = new RectangleF((PanelW - w) / 2, PanelH - 58, w, 40);
            Theme.FillRound(g, r, 20, Color.FromArgb(a, Theme.CrimsonDark));
            Theme.TextCentered(g, toast, Theme.F(15), Color.FromArgb(a, Theme.CreamText), r);
        }
    }
}
