using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaApp
{
    /// <summary>Paints the pieces of the land and water and says where each goes. Used by the desktop windows
    /// (ShoreView) and by the pictures (screenshots, postcards), so both always match.</summary>
    internal sealed class ShoreArt
    {
        /// <summary>One piece: its picture, the height of its top edge (points, y up) and how far it has slid.</summary>
        public sealed class Piece { public string Name; public Canvas Art; public double Top, Slide, X; }

        private readonly Dictionary<string, Canvas> made = new Dictionary<string, Canvas>();
        private double width, depth;
        private WorldPlace place;
        public List<Dictionary<string, object>> Decorations = new List<Dictionary<string, object>>();
        private static Frame caveArt;
        /// <summary>Goes up whenever a piece has to be painted again.</summary>
        public int Version { get; private set; }

        public void Fit(Shore s)
        {
            if (s.Width == width && s.SeaDepth == depth && s.Place == place) return;
            width = s.Width; depth = s.SeaDepth; place = s.Place;
            made.Clear(); Version++;
        }
        public void DecorationsChanged() { foreach (string k in new[] { "bed0", "bed1", "bed2", "bed3" }) made.Remove(k); Version++; }

        private Canvas Get(string name, Func<Canvas> paint)
        {
            if (!made.TryGetValue(name, out Canvas c)) made[name] = c = paint();
            return c;
        }

        private static double Slide(double t, double speed) => Math.Floor(t * speed % Scenery.WaveLoop / Scenery.Px) * Scenery.Px;
        public static int SnowLevel(World w) => w == null || w.SnowDepth < 0.05 ? 0 : w.SnowDepth < 0.35 ? 1 : w.SnowDepth < 0.7 ? 2 : 3;

        public Piece Land(Shore s, World w)
        {
            int snow = SnowLevel(w);
            SeasonLook look = w?.Look ?? SeasonLook.Plain;
            if (!Places.Snows(place)) snow = 0;
            string name = "land" + snow + look.Key + Places.Key(place);
            return new Piece { Name = name, Art = Get(name, () => Scenery.Land(width, snow, look, place)), Top = s.SurfaceY + Shore.WaterTop + s.LandRise + Scenery.LandAbove + Scenery.TreeRoom, X = s.Shift };
        }
        // On the way to another world the scenery slides by s.Shift; everyone stays with us.
        public Piece Back(Shore s) => new Piece { Name = "back", Art = Get("back", () => Scenery.BackStrip(width, place)), Top = s.Waterline + Scenery.BackUp, Slide = Slide(s.Time, 11), X = s.Shift };
        public Piece Sea(Shore s) => new Piece { Name = "sea", Art = Get("sea", () => Scenery.Sea(width, depth, place)), Top = s.Waterline, X = s.Shift };
        public Piece Bed(Shore s)
        {
            int f = (int)(s.Time * 2.2) % 4;
            return new Piece { Name = "bed" + f, Art = Get("bed" + f, () => Scenery.Bed(width, Decorations, f, place)), Top = s.Waterline - s.SeaDepth + Scenery.BedStrip, X = s.Shift };
        }
        public Piece Front(Shore s) => new Piece { Name = "front", Art = Get("front", () => Scenery.FrontStrip(width, place)), Top = s.Waterline + Scenery.FrontUp, Slide = Scenery.WaveLoop - Scenery.Px - Slide(s.Time, 19), X = s.Shift };
        public Piece School(Shore s, int i)
        {
            double dir = i % 2 == 0 ? 1 : -1, span = width + 240, at = (Scenery.Hash(i, 95) * width + s.Time * (24 + i * 7)) % span;
            string name = "fish" + i + (dir > 0 ? "R" : "L");
            return new Piece { Name = name, Art = Get(name, () => dir > 0 ? Scenery.School(i, place) : Scenery.Flip(Scenery.School(i, place))), X = (dir > 0 ? at - 120 : width + 120 - at) + s.Shift, Top = s.Waterline - s.Height * (0.3 + 0.19 * i) + Math.Sin(s.Time * 1.4 + i) * 5 };
        }

        /// <summary>The shadows of two humpbacks passing slowly a long way off in the Arctic; two koi near the top of the garden's pond, seen from the land too. Null when there's nothing.</summary>
        public Piece Distant(Shore s, int i)
        {
            if (place == WorldPlace.Beach || place == WorldPlace.Arctic && s.Flood <= 0) return null;
            bool whale = place == WorldPlace.Arctic;
            double dir = i % 2 == 0 ? 1 : -1, wide = whale ? 460 : 60, span = width + 2 * wide + (whale ? 260 : 0), at = (Scenery.Hash(i, whale ? 197 : 198) * width + s.Time * (whale ? 13 + i * 5 : 16 + i * 6)) % span;
            int f = whale ? (int)(s.Time * 3 + i * 2.5) % 6 : 0;
            string name = "far" + i + f + (dir > 0 ? "R" : "L");
            return new Piece { Name = name, Art = Get(name, () => dir > 0 ? Scenery.Distant(place, i, f) : Scenery.Flip(Scenery.Distant(place, i, f))), X = (dir > 0 ? at - wide : width + wide - at - wide) + s.Shift, Top = s.Waterline - (whale ? s.Height * (0.1 + 0.36 * i) : 9 + i * 7) + Math.Sin(s.Time * (whale ? 0.5 : 1.2) + i * 2) * (whale ? 9 : 2) };
        }

        private readonly Dictionary<string, Canvas> wonders = new Dictionary<string, Canvas>();
        /// <summary>One of the little wonders. Null when there's no such picture.</summary>
        public Piece Of(Wonders.Sprite x)
        {
            int q = (int)Math.Ceiling(MathUtil.Clamp(x.Alpha, 0, 1) * 4);
            string name = "w|" + x.Art + "|" + x.Frame + (x.Flip ? "L" : "R") + q;
            if (!wonders.TryGetValue(name, out Canvas c)) wonders[name] = c = SpriteLibrary.Wonder(x.Art, x.Frame, x.Flip, q);
            return c == null || q == 0 ? null : new Piece { Name = name, Art = c, X = x.X - c.W * Scenery.Px / 2, Top = x.Y + c.H * Scenery.Px };
        }

        // ---------- Club Arpita, with its lights ----------

        public const int ClubPadX = 34, ClubPadTop = 40;
        /// <summary>The club and everything behind the dancers; homes/club_front.png goes in front of them.</summary>
        public static Canvas Club(Frame art, ClubLights lights, double now)
        {
            var c = new Canvas(art.W + 2 * ClubPadX, art.H + ClubPadTop);
            List<ClubLights.Beam> beams = lights.Beams(now);
            void Beam(ClubLights.Beam b)
            {
                double ox = ClubPadX + b.X, oy = ClubPadTop + b.Y, ca = Math.Cos(b.Angle), sa = Math.Sin(b.Angle), tan = Math.Tan(0.11);
                int n = (int)b.Length, x0 = Math.Max(0, (int)ox - n), x1 = Math.Min(c.W, (int)ox + n), y0 = b.Room ? (int)oy : Math.Max(0, (int)oy - n), y1 = b.Room ? Math.Min(c.H, (int)oy + n) : (int)oy;
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        double dx = x + 0.5 - ox, dy = oy - y, along = dx * ca + dy * sa;
                        if (along < 2 || along > b.Length || Math.Abs(dy * ca - dx * sa) > along * tan) continue;
                        if (b.Room && !ClubRoom.Open(x - ClubPadX, y - ClubPadTop)) continue;
                        c.Blend(x, y, 1, 1, ((uint)(255 * b.Strength * (1 - along / b.Length)) << 24) | b.Color);
                    }
            }
            foreach (ClubLights.Beam b in beams) if (!b.Room) Beam(b);
            c.Blit(art, ClubPadX, ClubPadTop, 1);
            foreach (ClubLights.Beam b in beams) if (b.Room) Beam(b);
            foreach (ClubLights.Glow g in lights.Glows(now))
            {
                int r = (int)Math.Ceiling(g.R), gx = ClubPadX + (int)g.X, gy = ClubPadTop + (int)g.Y;
                for (int y = -r; y <= r; y++)
                    for (int x = -r; x <= r; x++)
                    {
                        int q = x * x + y * y;
                        if (q >= g.R * g.R || g.Room && !ClubRoom.Open(gx + x - ClubPadX, gy + y - ClubPadTop)) continue;
                        double d = Math.Sqrt(q) / g.R;
                        c.Blend(gx + x, gy + y, 1, 1, ((uint)(255 * g.Strength * (1 - d) * (1 - d * 0.3)) << 24) | g.Color);
                    }
            }
            return c;
        }

        // ---------- Pictures (no windows): screenshots and postcards ----------

        /// <summary>Draws the whole world into a picture, one pixel per point. (0, 0) of the picture is the
        /// top-left of the area `from`..`from + height` (points, y up).</summary>
        public void Paint(Graphics g, Shore s, World w, IReadOnlyList<DesktopPet> pets, SpriteLibrary art, double from, double height)
        {
            Fit(s);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            GraphicsState st = g.Save();
            g.IntersectClip(new RectangleF(0, 0, (float)s.Width, (float)(height - Math.Max(0, s.Bottom - from))));
            float Y(double up) => (float)(from + height - up);
            void Draw(Piece p) { using (Bitmap b = p.Art.ToBitmap()) g.DrawImage(b, (float)(p.X - p.Slide), Y(p.Top), (float)(b.Width * Scenery.Px), (float)(b.Height * Scenery.Px)); }
            void Pic(Frame f, double cx, double bottom, double k, bool flip = false)
            {
                if (f == null) return;
                using (Bitmap b = SpriteLibrary.ToBitmap((flip ? Pix.Mirror(f) : f).Px, f.W, f.H, 1)) g.DrawImage(b, (float)(cx - f.W * k / 2), Y(bottom + f.H * k), (float)(f.W * k), (float)(f.H * k));
            }
            void Animal(DesktopPet p)
            {
                if (p.Done || (p as DogPet)?.Hidden == true) return;
                Frame f = art.Pose(p, w.Look.Hat, out double ax, out double ground);
                double k = p.Scale;
                using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, 1)) g.DrawImage(b, (float)(p.Pos.X - ax * k), Y(p.Pos.Y) - (float)(ground * k), (float)(f.W * k), (float)(f.H * k));
            }

            void Wonder(string layer) { foreach (Wonders.Sprite x in w.Wonders.Sprites) if (x.Layer == layer && Of(x) is Piece q) Draw(q); }
            Wonder("sky");
            if (s.Flood < 0.97)
            {
                Draw(Land(s, w));
                foreach (Thing t in Things(s, w, pets))
                    if (t.Home != null) Pic(WorldView.Decorated(WorldView.Picture(t.Home.Kind.Kind, w, DateTime.Now), w.SnowDepth, w.Look, w.Now), t.Home.X + s.Shift, t.Y, t.Home.Kind.Scale, t.Home.Flip);
                    else if (t.Wonder != null) { if (Of(t.Wonder) is Piece q) Draw(q); }
                    else if (t.Pet != null) { if (!(w.Wonders.Pulling && t.Pet is DogPet)) Animal(t.Pet); }
                    else if (t.Toy != null) Pic(SpriteLibrary.Prop(t.Toy.Kind), t.Toy.X, t.Y, Toy.Scale);
                    else if (t.Poop != null) Pic(SpriteLibrary.Prop(t.Poop.Big ? "poop_big" : "poop_small"), t.Poop.X, t.Y, Toy.Scale);
                    else if (t.Fight != null) Pic(SpriteLibrary.Prop("cloud_" + (int)(w.Now * 12) % 4), t.Fight.X, t.Y, Toy.Scale);
            }
            Draw(Back(s));
            Draw(Sea(s));
            for (int i = 0; i < 2; i++) if (Distant(s, i) is Piece far) Draw(far);
            if (s.Flood > 0)
            {
                for (int i = 0; i < 3; i++) Draw(School(s, i));
                Draw(Bed(s));
                Wonder("deep");
                if (pets.Any(p => p.Info.Id == "inky" && !p.Done))
                {
                    if (caveArt == null) caveArt = SpriteLibrary.LoadHome("inky_cave");
                    Pic(caveArt, ClubRoom.CaveX(s.Width), s.Waterline - s.SeaDepth + ClubRoom.CaveUp, 2);
                }
                Home club = w.Homes.Find(h => h.Underwater);
                if (club != null)
                {
                    Canvas c = Club(SpriteLibrary.LoadHome("club_big"), w.Lights, w.Now);
                    double foot = s.Waterline - s.SeaDepth + ClubRoom.Up;
                    Draw(new Piece { Art = c, X = club.X - c.W, Top = foot + c.H * Scenery.Px });
                    foreach (DesktopPet p in pets) if (p.Errand is Swim i && i.Inside) Animal(p);
                    Pic(SpriteLibrary.LoadHome("club_front"), club.X, foot, ClubRoom.Scale);
                }
            }
            foreach (DesktopPet p in pets) if (Shore.InWater(p) && !(p.Errand is Swim i && i.Inside)) Animal(p);
            Draw(Front(s));
            Wonder("water");
            foreach (Shore.Bit b in s.Bits)
                using (Bitmap bm = b.Drop ? null : Scenery.Bubble(b.Size).ToBitmap())
                    if (bm != null) g.DrawImage(bm, (float)b.X - bm.Width, Y(s.Waterline + b.Y) - bm.Height, bm.Width * 2, bm.Height * 2);
                    else g.FillRectangle(Brushes.AliceBlue, (float)b.X, Y(s.Waterline + b.Y), 4, 4);
            g.Restore(st);
        }

        /// <summary>Something standing on the land, with how far back it is.</summary>
        public sealed class Thing { public double Lane, Y; public Home Home; public DesktopPet Pet; public Wonders.Sprite Wonder; public Toy Toy; public Poop Poop; public FightCloud Fight; }

        /// <summary>Everything on the land, back first.</summary>
        public static List<Thing> Things(Shore s, World w, IReadOnlyList<DesktopPet> pets)
        {
            var list = new List<Thing>();
            foreach (Home h in w.Homes)
            {
                if (h.Underwater) continue;
                bool back = h.Kind.Kind == "cottage" || h.Kind.Kind == "birdhouse";
                double lane = back ? Shore.CottageLane : Shore.HomeLane;
                list.Add(new Thing { Home = h, Lane = h.Kind.Kind == "cottage" ? lane + 1 : lane + 0.5, Y = s.LandY + lane + h.Lift });
            }
            foreach (DesktopPet p in pets) if (!p.Done && !Shore.InWater(p)) list.Add(new Thing { Pet = p, Lane = p.Lane, Y = p.Pos.Y });
            foreach (Wonders.Sprite x in w.Wonders.Sprites) if (x.Layer == "land") list.Add(new Thing { Wonder = x, Lane = x.Lane, Y = x.Y });
            foreach (Toy t in w.Pack.Toys) if (!t.Hidden) list.Add(new Thing { Toy = t, Lane = t.Lane - 1, Y = s.LandY + t.Lane + t.Y - t.HalfH });
            foreach (Poop p in w.Pack.Poops) list.Add(new Thing { Poop = p, Lane = p.Lane + 0.2, Y = s.LandY + p.Lane });
            if (w.Pack.Fight != null) list.Add(new Thing { Fight = w.Pack.Fight, Lane = w.Pack.Fight.Lane - 2, Y = s.LandY + w.Pack.Fight.Lane - 8 + w.Pack.Fight.JitterY });
            list.Sort((a, b) => b.Lane.CompareTo(a.Lane));
            return list;
        }
    }

    /// <summary>The land and water on her desktop: one see-through window per piece. Each piece is painted once;
    /// after that Windows only moves and crops it.</summary>
    internal sealed class ShoreView : IDisposable
    {
        private sealed class Layer { public LayeredWindow Win; public string Key; }
        private readonly Dictionary<string, Layer> layers = new Dictionary<string, Layer>();
        private readonly Dictionary<string, ScreenImage> images = new Dictionary<string, ScreenImage>();
        private readonly List<LayeredWindow> bubbles = new List<LayeredWindow>();
        private readonly List<string> bubbleKeys = new List<string>();
        public readonly ShoreArt Art = new ShoreArt();
        private int version = -1;
        private double scale;
        private Frame clubArt;
        private Canvas cave;
        /// <summary>Inky's cave is on the seabed while he's out.</summary>
        public bool InkyOut;
        private double lastClub, lastSplash;
        /// <summary>She clicked the water while decorating (screen pixels).</summary>
        public event Action<Point> SeaClicked;

        /// <summary>She clicked one of the little wonders.</summary>
        public event Action<string> WonderClicked;
        private readonly Dictionary<string, string> clicks = new Dictionary<string, string>();
        private readonly HashSet<string> shown = new HashSet<string>();
        private readonly List<Wonders.Sprite> lastWonders = new List<Wonders.Sprite>();
        public LayeredWindow WonderWin(Wonders.Sprite x) => Win("w:" + x.Id);

        private Layer Get(string name)
        {
            if (layers.TryGetValue(name, out Layer l)) return l;
            l = new Layer { Win = new LayeredWindow(true) { Text = "Arpita's Animals " + name } };
            l.Win.SetOnTop(false);
            if (name == "sea") l.Win.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) SeaClicked?.Invoke(Cursor.Position); };
            if (name.StartsWith("w:")) l.Win.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left && clicks.TryGetValue(name, out string what) && what != null) WonderClicked?.Invoke(what); };
            layers[name] = l;
            return l;
        }

        public LayeredWindow Win(string name) => layers.TryGetValue(name, out Layer l) ? l.Win : null;

        private void Hide(string name) { if (layers.TryGetValue(name, out Layer l) && l.Key != null) { l.Win.HideWindow(); l.Key = null; } }

        private ScreenImage Image(ShoreArt.Piece p)
        {
            if (!images.TryGetValue(p.Name, out ScreenImage img)) images[p.Name] = img = new ScreenImage(p.Art, scale);
            return img;
        }

        private void Show(string name, ShoreArt.Piece p, Shore s, Rectangle screen, double dpi, bool wide = true)
        {
            ScreenImage img = Image(p);
            int top = (int)Math.Round(screen.Bottom - p.Top * dpi), bottom = (int)Math.Round(screen.Bottom - s.Bottom * dpi);
            int left = screen.Left + (int)Math.Round(p.X * dpi), slide = (int)Math.Round(p.Slide * dpi);
            int y0 = Math.Max(top, screen.Top), y1 = Math.Min(top + img.H, bottom);
            int x0 = Math.Max(left, screen.Left), x1 = wide ? Math.Min(screen.Right, left + img.W - slide) : Math.Min(left + img.W, screen.Right);
            if (y1 <= y0 || x1 <= x0) { Hide(name); return; }
            var part = new Rectangle(wide ? slide + x0 - left : x0 - left, y0 - top, x1 - x0, y1 - y0);
            string key = p.Name + part + x0 + "," + y0 + "|" + version;
            Layer l = Get(name);
            if (l.Key == key) return;
            l.Win.Present(img, part, x0, y0);
            l.Key = key;
        }

        public void Render(Shore s, World w, Rectangle screen, double dpi, bool decorating)
        {
            Art.Fit(s);
            if (version != Art.Version || scale != Scenery.Px * dpi)
            {
                foreach (ScreenImage i in images.Values) i.Dispose();
                images.Clear();
                version = Art.Version; scale = Scenery.Px * dpi;
            }
            if (s.Flood < 0.97)
            {
                ShoreArt.Piece land = Art.Land(s, w);
                foreach (string old in new List<string>(images.Keys)) if (old.StartsWith("land") && old != land.Name) { images[old].Dispose(); images.Remove(old); }
                Show("land", land, s, screen, dpi);
            }
            else Hide("land");
            Show("back", Art.Back(s), s, screen, dpi);
            Show("sea", Art.Sea(s), s, screen, dpi);
            Show("front", Art.Front(s), s, screen, dpi);
            for (int i = 0; i < 2; i++) if (Art.Distant(s, i) is ShoreArt.Piece far) Show("far" + i, far, s, screen, dpi, false); else Hide("far" + i);
            // Underwater the sea takes the clicks, not the apps hidden behind it.
            Win("sea")?.SetClickThrough(!(s.Flood > 0.5 || decorating));
            if (s.Flood > 0)
            {
                Show("bed", Art.Bed(s), s, screen, dpi);
                for (int i = 0; i < 3; i++) Show("fish" + i, Art.School(s, i), s, screen, dpi, false);
                if (cave == null && SpriteLibrary.LoadHome("inky_cave") is Frame f)
                {
                    cave = new Canvas(f.W, f.H);
                    Array.Copy(f.Px, cave.Px, f.Px.Length);
                }
                if (cave != null && InkyOut && s.Place == WorldPlace.Beach) Show("cave", new ShoreArt.Piece { Name = "cave", Art = cave, X = ClubRoom.CaveX(s.Width) - cave.W * Scenery.Px / 2, Top = s.Waterline - s.SeaDepth + ClubRoom.CaveUp + cave.H * Scenery.Px }, s, screen, dpi, false);
                else Hide("cave");
                Club(s, w, screen, dpi);
            }
            else foreach (string n in new[] { "bed", "fish0", "fish1", "fish2", "club", "clubfront", "cave" }) Hide(n);
            // The little wonders.
            var gone = new List<string>(shown); shown.Clear(); lastWonders.Clear(); lastWonders.AddRange(w.Wonders.Sprites);
            foreach (Wonders.Sprite x in lastWonders)
            {
                string name = "w:" + x.Id;
                if (!(Art.Of(x) is ShoreArt.Piece q)) continue;
                shown.Add(name); clicks[name] = x.Click;
                Show(name, q, s, screen, dpi, false);
                Win(name)?.SetClickThrough(x.Click == null || decorating);
            }
            foreach (string name in gone) if (!shown.Contains(name)) Hide(name);
            Bits(s, screen, dpi);
        }

        private void Club(Shore s, World w, Rectangle screen, double dpi)
        {
            Home club = w.Homes.Find(h => h.Underwater);
            if (club == null) { Hide("club"); Hide("clubfront"); return; }
            if (clubArt == null) clubArt = SpriteLibrary.LoadHome("club_big");
            if (clubArt == null) return;
            int width = (int)Math.Round((clubArt.W + 2 * ShoreArt.ClubPadX) * scale), height = (int)Math.Round((clubArt.H + ShoreArt.ClubPadTop) * scale);
            int x = screen.Left + (int)Math.Round(club.X * dpi) - width / 2, y = (int)Math.Round(screen.Bottom - (s.Waterline - s.SeaDepth + ClubRoom.Up) * dpi) - height;
            Layer l = Get("club");
            if (y > screen.Bottom - s.Bottom * dpi - height) { Hide("club"); Hide("clubfront"); return; }       // still below the view
            // The rim of the arch, the DJ desk and the ropes: in front of whoever is inside.
            Layer rim = Get("clubfront");
            int fx = x + (int)Math.Round(ShoreArt.ClubPadX * scale), fy = y + (int)Math.Round(ShoreArt.ClubPadTop * scale);
            if (rim.Key != "front" + scale)
            {
                Frame f = SpriteLibrary.LoadHome("club_front");
                using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, scale)) rim.Win.SetContent(b, fx, fy);
                rim.Key = "front" + scale;
            }
            else rim.Win.MoveTo(fx, fy);
            if (l.Key != null && s.Time - lastClub < 1 / 8.0) { l.Win.MoveTo(x, y); return; }
            lastClub = s.Time;
            Canvas c = ShoreArt.Club(clubArt, w.Lights, w.Now);
            using (Bitmap b = SpriteLibrary.ToBitmap(c.Px, c.W, c.H, scale)) l.Win.SetContent(b, x, y);
            l.Key = "club";
        }

        /// <summary>Bubbles get a tiny window each; spray from a splash shares one.</summary>
        private void Bits(Shore s, Rectangle screen, double dpi)
        {
            int n = 0;
            double x0 = double.MaxValue, x1 = double.MinValue, top = 0;
            foreach (Shore.Bit b in s.Bits)
            {
                if (b.Drop) { x0 = Math.Min(x0, b.X); x1 = Math.Max(x1, b.X); top = Math.Max(top, b.Y); continue; }
                int px = screen.Left + (int)Math.Round(b.X * dpi), py = (int)Math.Round(screen.Bottom - (s.Waterline + b.Y) * dpi);
                if (n >= 24 || py > screen.Bottom - s.Bottom * dpi - 14 || py < screen.Top) continue;
                if (n == bubbles.Count) { bubbles.Add(new LayeredWindow(true) { Text = "Bubble" }); bubbles[n].SetOnTop(s.Flood > 0); bubbleKeys.Add(null); }
                string key = "b" + b.Size + "|" + scale;
                if (bubbleKeys[n] != key)
                {
                    Canvas c = Scenery.Bubble(b.Size);
                    using (Bitmap bm = SpriteLibrary.ToBitmap(c.Px, c.W, c.H, scale)) bubbles[n].SetContent(bm, px, py);
                    bubbleKeys[n] = key;
                }
                else bubbles[n].MoveTo(px, py);
                n++;
            }
            for (int i = n; i < bubbles.Count; i++) if (bubbleKeys[i] != null) { bubbles[i].HideWindow(); bubbleKeys[i] = null; }

            if (x1 < x0) { Hide("splash"); return; }
            Layer l = Get("splash");
            if (l.Key != null && s.Time - lastSplash < 1 / 30.0) return;
            lastSplash = s.Time;
            int k = Math.Max(1, (int)Math.Round(scale)), W = (int)((x1 - x0) * dpi) + 4 * k, H = (int)(top * dpi) + 6 * k;
            var cv = new Canvas(W, H);
            foreach (Shore.Bit b in s.Bits) if (b.Drop) cv.Fill((int)((b.X - x0) * dpi) + k, H - 4 * k - (int)(b.Y * dpi), 2 * k, 2 * k, 0xFFE2F9FF);
            using (Bitmap bm = cv.ToBitmap()) l.Win.SetContent(bm, screen.Left + (int)(x0 * dpi) - k, (int)Math.Round(screen.Bottom - s.Waterline * dpi) - H + 2 * k);
            l.Key = "splash";
        }

        public void HideAll()
        {
            foreach (string n in new List<string>(layers.Keys)) Hide(n);
            for (int i = 0; i < bubbles.Count; i++) { bubbles[i].HideWindow(); bubbleKeys[i] = null; }
        }

        /// <summary>Adds the water in front of the swimmers (front first).</summary>
        public void AddFront(List<LayeredWindow> order) { order.AddRange(bubbles); order.Add(Win("splash")); AddWonders(order, "water"); order.Add(Win("front")); }
        public void AddWonders(List<LayeredWindow> order, string layer) { foreach (Wonders.Sprite x in lastWonders) if (x.Layer == layer) order.Add(WonderWin(x)); }
        /// <summary>Adds the water behind the swimmers.</summary>
        public void AddBack(List<LayeredWindow> order) { AddWonders(order, "deep"); foreach (string n in new[] { "cave", "club", "bed", "fish0", "fish1", "fish2", "far0", "far1", "sea", "back" }) order.Add(Win(n)); }

        public void Dispose()
        {
            foreach (Layer l in layers.Values) { l.Win.HideWindow(); l.Win.Dispose(); }
            foreach (LayeredWindow b in bubbles) { b.HideWindow(); b.Dispose(); }
            foreach (ScreenImage i in images.Values) i.Dispose();
            layers.Clear(); bubbles.Clear(); images.Clear();
        }
    }

    /// <summary>The dogs' things on screen: toys she can throw, poops she can scoop, the play-fight cloud and the leash.</summary>
    internal sealed class PackView : IDisposable
    {
        private readonly Func<PetContext> ctx;
        private readonly Func<Rectangle> screen;
        private readonly Func<double> dpi;
        private Pack pack;
        private readonly Dictionary<object, LayeredWindow> wins = new Dictionary<object, LayeredWindow>();
        private readonly Dictionary<object, string> keys = new Dictionary<object, string>();
        private readonly Dictionary<DogPet, LayeredWindow> leashes = new Dictionary<DogPet, LayeredWindow>();
        private readonly Dictionary<DogPet, string> leashKeys = new Dictionary<DogPet, string>();

        public PackView(Func<PetContext> ctx, Func<Rectangle> screen, Func<double> dpi) { this.ctx = ctx; this.screen = screen; this.dpi = dpi; }

        public LayeredWindow Win(object o) => wins.TryGetValue(o, out LayeredWindow w) ? w : null;
        public IEnumerable<LayeredWindow> Leashes => leashes.Values;
        public IEnumerable<LayeredWindow> All => wins.Values;

        private LayeredWindow Make(object o)
        {
            var w = new LayeredWindow(false) { Text = o is Toy t0 ? t0.Kind : o is Poop ? "Oops" : "Play fight!" };
            w.SetOnTop(false);
            if (o is Poop poop) w.MouseClick += (s, e) => pack.Scoop(poop);
            else if (o is FightCloud) w.MouseClick += (s, e) => pack.EndFight();
            else if (o is Toy toy)
            {
                bool down = false, drag = false;
                Vec start = default(Vec), grip = default(Vec);
                var track = new List<KeyValuePair<double, Vec>>();
                w.MouseDown += (s, e) => { if (e.Button != MouseButtons.Left) return; down = true; drag = false; start = ctx().Cursor; track.Clear(); };
                w.MouseMove += (s, e) =>
                {
                    if (!down) return;
                    PetContext c = ctx();
                    if (!drag && c.Cursor.DistanceTo(start) > 5)
                    {
                        drag = true;
                        grip = new Vec(toy.X - c.Cursor.X, c.FloorY + toy.Lane + toy.Y - c.Cursor.Y);
                        pack.Grab(toy);
                    }
                    if (!drag) return;
                    toy.X = c.Cursor.X + grip.X;
                    toy.Y = Math.Max(toy.HalfH, c.Cursor.Y + grip.Y - c.FloorY - toy.Lane);
                    track.Add(new KeyValuePair<double, Vec>(c.Now, c.Cursor));
                    if (track.Count > 12) track.RemoveAt(0);
                };
                w.MouseUp += (s, e) =>
                {
                    if (!down) return;
                    down = false;
                    if (!drag) { pack.Click(toy); return; }
                    PetContext c = ctx();
                    var first = new KeyValuePair<double, Vec>(c.Now, c.Cursor);
                    foreach (var p in track) if (c.Now - p.Key <= 0.1) { first = p; break; }
                    double t = c.Now - first.Key;
                    Vec v = t > 0.005 ? (c.Cursor - first.Value) / t : new Vec(0, 0);
                    v = v.ClampedTo(2000);
                    pack.Throw(toy, v.X, v.Y, c.Cursor.X);
                };
            }
            wins[o] = w;
            return w;
        }

        private void Show(object o, Frame f, string key, double cx, double bottom, double k, double angle = 0)
        {
            if (f == null) return;
            LayeredWindow w = Win(o) ?? Make(o);
            Rectangle scr = screen();
            double d = dpi();
            int size = angle == 0 ? 0 : (int)Math.Ceiling(Math.Sqrt(f.W * f.W + f.H * f.H) * k * d) + 2;
            int wpx = angle == 0 ? (int)Math.Round(f.W * k * d) : size, hpx = angle == 0 ? (int)Math.Round(f.H * k * d) : size;
            int x = scr.Left + (int)Math.Round(cx * d) - wpx / 2, y = (int)Math.Round(scr.Bottom - (bottom + f.H * k / 2) * d) - hpx / 2;
            key += "|" + d;
            if (keys.TryGetValue(o, out string old) && old == key) { w.MoveTo(x, y); return; }
            if (angle == 0) using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, k * d)) w.SetContent(b, x, y);
            else
                using (Bitmap b = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, 1))
                using (var r = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(r))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.TranslateTransform(size / 2f, size / 2f); g.RotateTransform((float)(-angle * 180 / Math.PI)); g.ScaleTransform((float)(k * d), (float)(k * d));
                        g.DrawImage(b, -f.W / 2f, -f.H / 2f, f.W, f.H);
                    }
                    w.SetContent(r, x, y);
                }
            keys[o] = key;
        }

        /// <summary>floor: the ground at lane 0, in points.</summary>
        public void Render(World w, double floor, bool lanes, bool hidden)
        {
            pack = w.Pack;
            var live = new HashSet<object>();
            if (!hidden)
            {
                foreach (Toy t in pack.Toys)
                {
                    if (t.Hidden) continue;
                    live.Add(t);
                    Frame f = SpriteLibrary.Prop(t.Kind);
                    bool flip = t.Carrier != null && !t.Carrier.FacingRight;
                    int step = t.Carrier != null ? 0 : (int)Math.Round(t.Angle / 0.26) % 24;
                    Show(t, f == null ? null : flip ? Pix.Mirror(f) : f, t.Kind + flip + step, t.X, floor + (lanes ? t.Lane : 0) + t.Y - t.HalfH, Toy.Scale, step * 0.26);
                }
                int stink = (int)(w.Now * 2) % 2;
                foreach (Poop p in pack.Poops) { live.Add(p); Show(p, Smelly(p.Big, stink), "poop" + stink, p.X, floor + (lanes ? p.Lane : 0), Toy.Scale); }
                if (pack.Fight != null)
                {
                    live.Add(pack.Fight);
                    int c = (int)(w.Now * 12) % 4;
                    Show(pack.Fight, SpriteLibrary.Prop("cloud_" + c), "cloud" + c, pack.Fight.X + pack.Fight.JitterX, floor + (lanes ? pack.Fight.Lane : 0) - 8 + pack.Fight.JitterY, Toy.Scale);
                }
            }
            foreach (object o in new List<object>(wins.Keys)) if (!live.Contains(o)) { wins[o].HideWindow(); wins[o].Dispose(); wins.Remove(o); keys.Remove(o); }
            RenderLeashes(hidden);
        }

        private static readonly Dictionary<string, Frame> smelly = new Dictionary<string, Frame>();
        /// <summary>A poop with its little stink lines.</summary>
        private static Frame Smelly(bool big, int i)
        {
            string key = big + "" + i;
            if (smelly.TryGetValue(key, out Frame f)) return f;
            Frame p = SpriteLibrary.Prop(big ? "poop_big" : "poop_small"), st = SpriteLibrary.Prop("stink_" + i);
            if (p == null || st == null) return p;
            var c = new Canvas(Math.Max(p.W, st.W), p.H + st.H + 1);
            c.Blit(st, (c.W - st.W) / 2, 0, 1, 200);
            c.Blit(p, (c.W - p.W) / 2, st.H + 1, 1);
            return smelly[key] = new Frame(c.W, c.H, c.Px);
        }

        private void RenderLeashes(bool hidden)
        {
            PetContext c = ctx();
            Rectangle scr = screen();
            double d = dpi();
            foreach (DogPet dog in new List<DogPet>(leashes.Keys))
                if (hidden || !dog.Leashed || dog.Done || dog.Hidden) { leashes[dog].HideWindow(); leashes[dog].Dispose(); leashes.Remove(dog); leashKeys.Remove(dog); }
            if (hidden) return;
            foreach (DogPet dog in pack.Dogs)
            {
                if (!dog.Leashed || dog.Hidden) continue;
                var a = new PointF((float)(scr.Left + dog.Collar.X * d), (float)(scr.Bottom - dog.Collar.Y * d));
                var b = new PointF((float)(scr.Left + c.Cursor.X * d), (float)(scr.Bottom - c.Cursor.Y * d));
                string key = (int)a.X + "," + (int)a.Y + "," + (int)b.X + "," + (int)b.Y;
                if (!leashes.TryGetValue(dog, out LayeredWindow w)) { leashes[dog] = w = new LayeredWindow(true) { Text = "Leash" }; w.SetOnTop(true); }
                if (leashKeys.TryGetValue(dog, out string old) && old == key) continue;
                leashKeys[dog] = key;
                float dist = (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)), sag = Math.Max(0, 1 - dist / (float)(dog.LeashLength * d)) * 80 * (float)d;
                var mid = new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2 + sag);
                float m = 10 * (float)d, x0 = Math.Min(a.X, b.X) - m, y0 = Math.Min(a.Y, b.Y) - m, x1 = Math.Max(a.X, b.X) + m, y1 = Math.Max(Math.Max(a.Y, b.Y), mid.Y) + m;
                using (var bmp = new Bitmap((int)(x1 - x0) + 1, (int)(y1 - y0) + 1, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    using (var path = new GraphicsPath())
                    using (var dark = new Pen(Color.FromArgb(107, 15, 26), 4.6f * (float)d) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var light = new Pen(dog.IsZorro ? Color.FromArgb(230, 56, 77) : Color.FromArgb(51, 133, 235), 2.4f * (float)d) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TranslateTransform(-x0, -y0);
                        path.AddBezier(a, new PointF((a.X + 2 * mid.X) / 3, (a.Y + 2 * mid.Y) / 3), new PointF((b.X + 2 * mid.X) / 3, (b.Y + 2 * mid.Y) / 3), b);
                        path.StartFigure();
                        path.AddEllipse(b.X - 5 * (float)d, b.Y - 5 * (float)d, 10 * (float)d, 10 * (float)d);
                        g.DrawPath(dark, path); g.DrawPath(light, path);
                    }
                    w.SetContent(bmp, (int)x0, (int)y0);
                }
            }
        }

        public void Hide() { foreach (LayeredWindow w in wins.Values) w.HideWindow(); keys.Clear(); foreach (LayeredWindow w in leashes.Values) w.HideWindow(); leashKeys.Clear(); }
        public void Dispose() { foreach (LayeredWindow w in wins.Values) w.Dispose(); foreach (LayeredWindow w in leashes.Values) w.Dispose(); wins.Clear(); leashes.Clear(); }
    }
}
