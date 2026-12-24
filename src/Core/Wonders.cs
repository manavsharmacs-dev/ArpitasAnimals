using System;
using System.Collections.Generic;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// The little wonders: things in each world to look at and click. The garden she waters, the record player, the bonfire, the sandcastle,
    /// the balloon; the bridge and the lanterns; the ice, the sled, the snowman and the cocoa; the jellyfish and the sunken ship; shooting stars,
    /// fireworks and rainbows. What people do with them is in Art/wonders.json (it works like family.json), their pictures come from
    /// tools/wonders_art.py. This says what is where; the app only draws it. The Mac app has the same in mac/Sources/Wonders.swift.
    /// </summary>
    public sealed class Wonders
    {
        public sealed class Thing { public string Key, Art, Does; public WorldPlace Place; public double At, X, Lane, Wide; public bool Flat; }
        /// <summary>One picture on screen. X is its middle and Y its bottom, in points from the bottom left; Lane only matters on the land.</summary>
        public sealed class Sprite { public string Id, Art, Click, Layer = "land"; public int Frame; public double X, Y, Lane, Alpha = 1; public bool Flip; }
        private sealed class Bit { public int Id, Frame; public string Art = "bits", Layer = "sky"; public double X, Y, Vx, Vy, Age, Life; public int Frames; }
        private sealed class Remains { public string Art, At; public int[] Frames; public double X, Lane, Left; public WorldPlace Place; }

        public static readonly List<Thing> Things = new List<Thing>();
        private static Dictionary<string, object> no = new Dictionary<string, object>();
        public static void Load(string json)
        {
            var root = Json.Obj(Json.TryParse(json ?? "")); if (root == null) return;
            Things.Clear(); no = Json.Obj(Json.Get(root, "no")) ?? no;
            foreach (var j in Json.Arr(Json.Get(root, "things")).Select(Json.Obj))
                Things.Add(new Thing { Key = Json.Str(Json.Get(j, "key")), Art = Json.Str(Json.Get(j, "art")), Does = Json.Str(Json.Get(j, "does")), Place = Of(Json.Str(Json.Get(j, "place"))), At = Json.Num(Json.Get(j, "x")) ?? 0.5, Lane = Json.Num(Json.Get(j, "lane")) ?? 0, Wide = Json.Num(Json.Get(j, "wide")) ?? 0, Flat = Json.Bool(Json.Get(j, "flat")) == true });
            Pond.Load(root); Family.Add(root);
        }
        /// <summary>The world she's in, for the buttons.</summary>
        public static WorldPlace Here;
        /// <summary>What anybody can do in this world: key and button.</summary>
        public static List<string[]> HereToDo() => InPond ? Pond.ToDo : Family.Together.Where(d => d.At != null && d.When == null && (d.Place == null || Of(d.Place) == Here) && !(d.Sky && Here == WorldPlace.Arctic)).Select(d => new[] { d.Key, d.Title }).Concat(Here == WorldPlace.Beach ? new[] { new[] { "record", "Play a record" } } : new string[0][]).ToList();
        public static bool InPond;
        public static string HereName => InPond ? "In the pond" : Here == WorldPlace.Arctic ? "In the Arctic" : Here == WorldPlace.Garden ? "In the garden" : "On the beach";
        public static bool Is(string key) => Pond.Is(key) || key == "record" || Family.Together.Exists(d => d.At != null && d.Key == key);
        /// <summary>How far back anybody can walk here: they go round the front of the igloo, not over it.</summary>
        public static double Deepest(WorldPlace place, double x, double width)
        {
            double lane = Shore.MaxLane;
            foreach (Thing t in Things) if (t.Wide > 0 && t.Place == place) { double k = MathUtil.Clamp((Math.Abs(x - t.At * width) - t.Wide) / 70, 0, 1); lane = Math.Min(lane, t.Lane - 6 + (Shore.MaxLane - t.Lane + 6) * k * k * (3 - 2 * k)); }
            return lane;
        }
        private readonly Dictionary<string, double> lanes = new Dictionary<string, double>(), xs = new Dictionary<string, double>();
        /// <summary>After everybody has moved, on the land and on the way to another world.</summary>
        public void KeepOff(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            Shore s = ctx.Shore; if (s == null) return;
            if (s.Place != lanesAt) { lanesAt = s.Place; lanes.Clear(); xs.Clear(); }
            foreach (DesktopPet p in pets) if (p.HasLane && !p.Done && !Shore.InWater(p)) KeepOff(p, s, ctx.World, dt); else { lanes.Remove(p.Info.Id); xs.Remove(p.Info.Id); }
        }
        private WorldPlace lanesAt;
        /// <summary>Nobody walks through anything: round the front of the igloo and the bridge, and past everything else on the side they came from.</summary>
        private void KeepOff(DesktopPet p, Shore s, World w, double dt)
        {
            bool busy = p.Errand is GatherPart g && g.Plan.Together;
            double was = lanes.TryGetValue(p.Info.Id, out double q) ? q : p.Lane, x = p.Pos.X;
            if (!busy)
            {
                double far = Deepest(s.Place, x, s.Width); if (p.Lane > far) p.Lane = far;
                Visit v = p.Errand as Visit;
                bool free = v != null && v.Arrived || w.Animals.Busy(p) || p is DogPet && p.Activity != PetActivity.Walking && p.Activity != PetActivity.Idle;
                // Somebody who has to get to the other side of it walks back out and round its end.
                double? want = p.Errand is GatherPart to ? to.Plan.Lane : p.Errand is Eat ? Shore.TreatLane : v != null && v.AtHome ? v.Lane : (double?)null;
                void Side(double at, double lane, double half)
                {
                    if (Math.Abs(x - at) > half + 12) return;
                    bool front = was <= lane, round = want.HasValue && (front ? want > lane : want <= lane);
                    if (round && xs.TryGetValue(p.Info.Id, out double from)) { double way = from < at ? -1 : 1; p.Lane = front ? lane : lane + 1; p.Pos = new Vec(MathUtil.Clamp(from + way * 100 * dt, 30, s.Width - 30), p.Pos.Y); p.FacingRight = way > 0; }
                    else if (front && p.Lane > lane - 3) p.Lane = Math.Max(0, lane - 3);
                    else if (!front && p.Lane < lane + 1) { p.Lane = lane + 1; if (p.Errand is Swim) p.Pos = new Vec(p.Pos.X + (x < at ? -90 : 90) * dt, p.Pos.Y); }
                }
                if (!free)
                {
                    foreach (Thing t in Things) if (t.Place == s.Place && !t.Flat && t.Wide == 0) Side(t.At * s.Width, t.Lane, t.Key == "garden" ? 58 : 34);
                    foreach (Remains r in remains) if (r.Place == s.Place) Side(r.X, r.Lane, 36);
                    if (s.Place == WorldPlace.Beach && v == null) foreach (Home h in w.Homes) if (!h.Underwater && h.Lift == 0 && h.Kind.H > 20) Side(h.X, h.Kind.Kind == "cottage" ? Shore.CottageLane : Shore.HomeLane, h.WidthPt / 2);
                }
            }
            xs[p.Info.Id] = p.Pos.X;
            lanes[p.Info.Id] = p.Lane;
        }
        private static WorldPlace Of(string s) => s == "arctic" ? WorldPlace.Arctic : s == "garden" ? WorldPlace.Garden : WorldPlace.Beach;
        private static string Line(string k) { object o = Json.Get(no, k); var a = Json.Arr(o); return a == null ? Json.Str(o) : Json.Str(a[Rng.Source.Next(a.Count)]); }

        public const int Bloom = 6;
        /// <summary>How far the garden has grown (0 to Bloom), and the day it was last watered. It waits for her: a missed day costs nothing.</summary>
        public int Garden; public string Watered = "";
        /// <summary>She watered it: save it.</summary>
        public Action Changed;
        /// <summary>The day, for the garden and New Year's.</summary>
        public Func<DateTime> Clock = () => DateTime.Now;
        /// <summary>What's at the bottom of the garden's pond.</summary>
        public readonly Pond Pond = new Pond();
        /// <summary>His notes for the message in a bottle (they come from the locked cottage; no notes, no bottle).</summary>
        public Func<List<string>> Notes = () => null;
        public bool BottleOut { get; private set; }
        private double bottleIn = 60; private string lastNote;
        public readonly List<Sprite> Sprites = new List<Sprite>();
        public int Song { get; private set; } = -1;
        public bool Playing => music > 0;
        public bool Puddles => puddles > 0;
        /// <summary>Zorro and Bruno are pulling the sled (they're in its picture).</summary>
        public bool Pulling { get; private set; }
        public bool StarOut => star >= 0;
        public bool ChestOpen => chest > 0;

        private double t, music, puddles, rainbow, chest, star = -1, starIn = 25, fire, fireIn, showIn = 5, pour;
        private bool wet;
        private int ids;
        private readonly List<Bit> bits = new List<Bit>();
        private readonly List<Remains> remains = new List<Remains>();
        private GatherPlan plan;

        private static bool Dark(World w) => w.MoonUp;
        private static double Hash(int i, int k) { double v = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }
        private double BalloonX(double width) => (0.3 * width + t * 5) % (width + 120) - 60;
        private static readonly double[] PuddleAt = { 0.25, 0.42, 0.75 };

        /// <summary>Whether it could happen here and now (never mind who).</summary>
        internal static bool Can(Family.Doing d, PetContext ctx, IList<DesktopPet> pets)
        {
            if (d.At == null) return true;
            Shore s = ctx.Shore; Wonders o = ctx.World.Wonders;
            if (s == null || o.plan != null || d.Place != null && Of(d.Place) != s.Place || d.Sky && s.Place == WorldPlace.Arctic) return false;
            if (d.Night && !Dark(ctx.World) && ctx.World.DayNightOn || d.When == "puddles" && !o.Puddles || d.When == "music" && !o.Playing) return false;
            if (o.remains.Exists(r => r.At == d.At && r.Place == s.Place)) return false;
            return !d.Dogs || new[] { "zorro", "bruno" }.All(id => Family.Find(pets, id) is DogPet g && !g.Hidden && Family.Ready(g, ctx, true));
        }

        /// <summary>Where they do it.</summary>
        internal Thing Spot(Family.Doing d, PetContext ctx)
        {
            if (d.At == null) return null;
            double w = ctx.Shore?.Width ?? ctx.Screen.MaxX;
            Thing at = Things.Find(x => x.Key == d.At);
            if (at != null) return new Thing { Key = at.Key, X = at.At * w, Lane = at.Lane, Flat = at.Flat };
            if (d.At == "balloon") return new Thing { Key = d.At, X = MathUtil.Clamp(BalloonX(w), 220, w - 220), Lane = 12 };
            return new Thing { Key = d.At, X = PuddleAt[Rng.Source.Next(3)] * w, Lane = 12 };
        }
        internal void Began(GatherPlan p) { plan = p; }

        /// <summary>For so many seconds, over whichever world she's in.</summary>
        public void Fireworks(double secs) { fire = Math.Max(fire, secs); }
        /// <summary>For trying things out.</summary>
        public void Now(string what) { if (what == "star") starIn = 0; if (what == "bottle") bottleIn = 0; if (what == "rainbow") { rainbow = 80; puddles = 120; } }

        private void Burst(double x, double y, int n, string layer, params int[] frames)
        {
            for (int i = 0; i < n; i++) bits.Add(new Bit { Id = ids++ % 24, Frame = frames[i % frames.Length], Layer = layer, X = x + Rng.Range(-14, 14), Y = y + Rng.Range(-8, 14), Vx = Rng.Range(-36, 36), Vy = Rng.Range(14, 60), Life = Rng.Range(1, 1.8) });
        }

        /// <summary>She clicked one of them.</summary>
        public void Click(string what, PetContext ctx, IList<DesktopPet> pets, DesktopPet asked = null)
        {
            Shore s = ctx.Shore; if (s == null) return;
            if (Pond.Is(what)) { Pond.Click(what, ctx, pets, asked); return; }
            DesktopPet who = asked ?? pets.Where(p => p.Info.IsPerson && !p.Done && !Shore.InWater(p) && p.Errand?.Hides != true && !(p.Errand is Visit v && v.Indoors)).OrderBy(p => p.Info.Id == "arpita" ? 0 : 1 + Rng.Range(0, 1)).FirstOrDefault();
            void Say(string line) { if (who != null && line != null) { who.Hush(); who.Say(line, 3.2); } }
            if (what == "garden")
            {
                string day = Clock().ToString("yyyy-MM-dd");
                Thing g = Things.Find(x => x.Key == "garden");
                if (Watered == day) { Say(Line("watered")); return; }
                Watered = day; pour = 2.6; Garden = Math.Min(Bloom, Garden + 1); Changed?.Invoke();
                Say(Line(Garden == Bloom ? "bloom" : "water"));
            }
            else if (what == "record")
            {
                Song = (Song + 1) % 3; music = 24;
                if (ctx.World.Lights.Music is HouseGroove h) h.Bpm = new[] { 84.0, 120, 144 }[Song];
                Say((Json.Arr(Json.Get(no, "music"))?[Song]) as string);
                if (plan == null) Family.Start("record_dance", ctx, pets);
            }
            else if (what == "star") { if (star < 0) return; Vec p = StarAt(s); star = -1; starIn = Rng.Range(45, 100); Burst(p.X, p.Y, 14, "sky", 0, 0, 1); Say(Line("wish")); }
            else if (what == "bottle")
            {
                List<string> can = Notes(); DesktopPet reader = who ?? pets.FirstOrDefault(p => !p.Done && !Shore.InWater(p) && p.Errand?.Hides != true);
                if (!BottleOut || reader == null || can == null || can.Count == 0) return;
                if (can.Count > 1) can = can.Where(n => n != lastNote).ToList();
                lastNote = can[Rng.Source.Next(can.Count)]; BottleOut = false; bottleIn = Rng.Range(600, 1200); reader.Hush(); reader.Say(lastNote, 14);
                for (int i = 0; i < 5; i++) ctx.World.Puff("heart", reader.Pos.X + i * 12 - 24, reader.Pos.Y + 90, Rng.Range(-14, 14), Rng.Range(30, 60), 1.8);
            }
            else if (what == "chest") { if (chest <= 0) { chest = 9; Burst(ChestX(s), s.Waterline - s.SeaDepth + 74, 12, "deep", 2, 3, 2, 1); } }
            else
            {
                Family.Doing d = Family.Together.Find(x => x.At != null && x.Key == what);
                if (plan != null && plan.What == d) return;
                if (plan != null && !plan.Over) { foreach (GatherPart p in plan.Parts) if (p.Who.Errand == p) p.Who.EndErrand(); plan.Over = true; plan = null; }      // something else, then
                if (d == null || plan != null || Family.Start(what, ctx, pets, true, asked?.Info.Id)) return;
                if (asked != null && (Shore.InWater(asked) || s.Flood > 0.02)) { Say("When we're back on land!"); return; }
                bool dogs = d.Dogs && !new[] { "zorro", "bruno" }.All(id => Family.Find(pets, id) != null);
                Say(Line(d.Night && !Dark(ctx.World) && ctx.World.DayNightOn ? "night" : dogs ? "dogs" : "people"));
            }
        }

        private Vec StarAt(Shore s) => new Vec(s.Width * (0.08 + 0.84 * star / 7), s.Height * (0.86 - 0.24 * star / 7));
        private static double ShipX(Shore s) => Math.Max(360, s.Width * 0.3);
        private static double ChestX(Shore s) => ShipX(s) - 126;

        public void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            t += dt;
            Shore s = ctx.Shore; World w = ctx.World;
            if (s != null)
            {
                Here = s.Place; InPond = s.Place == WorldPlace.Garden && s.Underwater;
            }
            if (plan != null && (plan.Over || plan.Parts.TrueForAll(p => p.Who.Errand != p)))
            {
                if (plan.Finished && s != null) foreach (Family.Prop q in plan.What.Set.Where(q => q.Left != null)) remains.Add(new Remains { Art = q.Art, At = plan.What.At, Frames = q.Left, X = plan.Center + q.X, Lane = plan.Lane + q.Lane, Left = q.Linger, Place = s.Place });
                plan = null;
            }
            foreach (Remains r in remains) r.Left -= dt;
            remains.RemoveAll(r => r.Left <= 0);
            Pulling = plan != null && plan.What.Dogs && plan.Together;
            if (Pulling) foreach (string id in new[] { "zorro", "bruno" }) if (Family.Find(pets, id) is DesktopPet g) { g.Hush(); g.Pos = new Vec(MathUtil.Clamp(plan.Center + Moves.Whole("sled", plan.T, plan.What.Seconds, plan.Center, s.Width).X + (id == "zorro" ? 20 : 90), 40, s.Width - 40), g.Pos.Y); }
            if (music > 0 && (music -= dt) <= 0 && w.Lights.Music is HouseGroove h) h.Bpm = 108;
            if (s?.Place == WorldPlace.Beach && !BottleOut && (bottleIn -= dt) <= 0) { BottleOut = Notes()?.Count > 0; bottleIn = 60; }
            chest -= dt; pour -= dt; rainbow -= dt; puddles -= dt;
            if (wet && !w.Raining && s?.Place != WorldPlace.Arctic) { puddles = 150; if (!Dark(w)) rainbow = 90; }
            wet = w.Raining;
            if (star >= 0) { if ((star += dt) > 7) { star = -1; starIn = Rng.Range(45, 100); } }
            else if ((Dark(w) || s?.Place == WorldPlace.Arctic || starIn <= 0) && (starIn -= dt) <= 0) star = 0;

            DateTime now = Clock();
            bool newYear = now.Month == 12 && now.Day == 31 && now.Hour >= 18 || now.Month == 1 && now.Day == 1 && (now.Hour < 3 || now.Hour >= 18);
            if (newYear && (showIn -= dt) <= 0) { showIn = 420; Fireworks(45); }
            if (fire > 0 && s != null)
            {
                fire -= dt;
                if ((fireIn -= dt) <= 0) { fireIn = Rng.Range(0.35, 0.9); bits.Add(new Bit { Id = 100 + ids++ % 8, Art = "firework" + Rng.Source.Next(3), Frames = 8, X = s.Width * Rng.Range(0.1, 0.9), Y = s.Height * Rng.Range(0.5, 0.8), Life = 1.4 }); }
            }
            if (music > 0 && s != null && Rng.Chance(dt * 1.6)) { Thing r = Things.Find(x => x.Key == "record"); if (s.Place == WorldPlace.Beach && s.Flood < 0.02) bits.Add(new Bit { Id = ids++ % 24, Frame = 5, X = r.At * s.Width + 20, Y = s.LandY + r.Lane + 74, Vx = Rng.Range(4, 24), Vy = Rng.Range(20, 36), Life = 1.8, Layer = "land" }); }
            Pond.Update(dt, ctx, pets);
            foreach (double[] b in Pond.TakeSparks()) if (s != null) Burst(b[0], s.Waterline - s.SeaDepth + b[1], (int)b[2], "deep", (int)b[3]);
            foreach (Bit b in bits) { b.Age += dt; b.X += b.Vx * dt; b.Y += b.Vy * dt; if (b.Frames == 0) b.Vy -= 22 * dt; }
            bits.RemoveAll(b => b.Age > b.Life);
            Lay(ctx);
        }

        /// <summary>What there is to draw this moment.</summary>
        private void Lay(PetContext ctx)
        {
            Sprites.Clear();
            Shore s = ctx.Shore; World w = ctx.World;
            if (s == null) return;
            void Put(string id, string art, int frame, double x, double y, string layer = "land", double lane = 0, string click = null, bool flip = false, double alpha = 1) =>
                Sprites.Add(new Sprite { Id = id, Art = art, Frame = frame, X = x + s.Shift, Y = y, Layer = layer, Lane = lane, Click = click, Flip = flip, Alpha = alpha });
            WorldPlace here = s.Place; bool dark = Dark(w), land = s.Flood < 0.97;
            if (land)
            {
                double floor = s.LandY;
                string busy = plan?.What.At;
                foreach (Thing th in Things)
                {
                    if (th.Place != here || remains.Exists(r => r.At == th.Key && r.Place == here)) continue;
                    if (th.Key == busy && plan.Together && plan.What.Set.Count > 0) continue;
                    double x = th.At * s.Width; int f = 0;
                    if (th.Key == "garden") { f = Garden; if (pour > 0) Put("can", "can", pour < 2.2 && pour > 0.4 ? 1 : 0, x + 26 - (2.6 - pour) * 20, floor + th.Lane + 70, "land", th.Lane - 1); if (pour > 0.4 && pour < 2.2) for (int i = 0; i < 4; i++) Put("wet" + i, "bits", 4, x - 6 - (2.6 - pour) * 20 - i * 5, floor + th.Lane + 62 - (t * 90 + i * 17) % 46, "land", th.Lane - 1.1); }
                    if (th.Key == "record") f = music > 0 ? 1 + (int)(t * 4) % 2 : 0;
                    if (th.Key == "cocoa") f = (int)(t * 4) % 3;
                    Put(th.Key, th.Art, f, x, floor + th.Lane, "land", th.Flat ? Shore.MaxLane + 1 : th.Key == "bridge" ? th.Lane + 4 : th.Lane, th.Does == "" ? null : th.Does ?? th.Key);
                    if (th.Key == "bridge") Put("rail", "bridge_rail", 0, x, floor + th.Lane, "land", th.Lane - 2);
                }
                foreach (Remains r in remains) if (r.Place == here) Put("left_" + r.At, r.Art, r.Frames[0] + (int)(t * 7) % r.Frames[1], r.X, floor + r.Lane, "land", r.Lane, null, false, Math.Min(1, r.Left / 2));
                if (plan != null && plan.Together)
                    foreach (Family.Prop q in plan.What.Set)
                    {
                        double[] st = q.Steps.Last(z => z[0] <= plan.T || z == q.Steps[0]);
                        Moves.At m = q.Follow ? Moves.Whole(plan.What.Move, plan.T, plan.What.Seconds, plan.Center, s.Width) : default(Moves.At);
                        Put("set_" + q.Art, q.Art, plan.Wrecked ? 4 : (int)st[1] + (int)(plan.T * 8) % (int)st[2], plan.Center + q.X + m.X, floor + plan.Lane + q.Lane + m.Y, "land", plan.Lane + q.Lane, null, m.Right == false);
                    }
                if (plan?.What.Special == "castle" && plan.T > 12.6 && plan.T < 15.6 && !plan.Parts.Exists(p => p.Who.Info.Id == Family.Papa))
                    Put("surf", "surf", (int)(t * 5) % 2, plan.Center, floor - 56 + 52 * Math.Sin((plan.T - 12.6) / 3 * Math.PI), "land", -6);
                if (Puddles && here != WorldPlace.Arctic) for (int i = 0; i < 3; i++) Put("puddle" + i, "puddle", (int)(t * 1.5 + i) % 2, PuddleAt[i] * s.Width, floor + 6, "land", Shore.MaxLane + 1, "puddles", false, Math.Min(1, puddles / 6));
                if (rainbow > 0 && here != WorldPlace.Arctic) Put("rainbow", "rainbow", 0, s.Width * 0.4, floor + 70, "sky", 0, null, false, Math.Min(1, Math.Min(90 - rainbow, rainbow) / 6));
                if (here != WorldPlace.Arctic && !(busy == "balloon" && plan.Together)) Put("balloon_far", "balloon_far", 0, BalloonX(s.Width), s.Height * 0.66 + Math.Sin(t * 0.4) * 10, "sky", 0, "balloon");
                if (star >= 0) { Vec p = StarAt(s); Put("star", "star", (int)(t * 8) % 2, p.X, p.Y, "sky", 0, "star", false, Math.Min(1, Math.Min(star, 7 - star) * 2)); }
            }
            if (here == WorldPlace.Beach && BottleOut && land) Put("bottle", "bottle", (int)(t * 0.8) % 2, s.Width * 0.26 + Math.Sin(t * 0.3) * 14, s.Waterline - 20 + Math.Sin(t * 1.3) * 3, "water", 0, "bottle");
            if (here == WorldPlace.Garden && dark && land)
                for (int i = 0; i < 7; i++) Put("lantern" + i, "lantern", (int)(t * 1.2 + i * 0.7) % 2, (Hash(i, 7) * 0.4 * s.Width + i * s.Width / 7 + t * (3 + Hash(i, 8) * 3)) % (s.Width + 60) - 30, s.Waterline - 14 - Hash(i, 9) * 16 + Math.Sin(t * 1.1 + i) * 2.5, "water");
            if (here == WorldPlace.Arctic && s.Flood > 0)
            {
                double bed = s.Waterline - s.SeaDepth;
                Put("ship", "ship", 0, ShipX(s), bed + 14, "deep");
                Put("chest", "chest", chest > 0 ? 1 : 0, ChestX(s), bed + 26, "deep", 0, "chest");
                for (int i = 0; i < 6; i++) Put("jelly" + i, "jelly" + i % 3, (int)(t * 5 + i * 2) % 6, s.Width * (0.08 + 0.17 * i) + Math.Sin(t * 0.2 + i * 2) * 40, bed + s.SeaDepth * (0.44 + 0.24 * Math.Sin(t * 0.16 + i * 1.7)), "deep");
            }
            if (here == WorldPlace.Garden && s.Flood > 0) { double bed = s.Waterline - s.SeaDepth; Pond.Lay(s, (id, art, f, x, up, layer, click, flip, alpha) => Put(id, art, f, x, bed + up, layer, 0, click, flip, alpha)); }
            foreach (Bit b in bits)
            {
                if (b.Layer == "deep" ? s.Flood <= 0 : !land) continue;
                double k = b.Age / b.Life;
                Put("bit" + b.Id, b.Art, b.Frames > 0 ? Math.Min(b.Frames - 1, (int)(k * b.Frames)) : b.Frame, b.X, b.Y, b.Layer, -8, null, false, b.Frames > 0 || k < 0.6 ? 1 : (1 - k) / 0.4);
            }
        }
    }

    /// <summary>How the ones who ride or glide move, from the middle of where they started. The same sums are in mac/Sources/Wonders.swift.</summary>
    public static class Moves
    {
        /// <summary>K: 0 where they were standing, 1 on their way.</summary>
        public struct At { public double X, Y, Lane, K; public bool? Right; public bool Walk; }
        private static double Ease(double k) { k = MathUtil.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

        /// <summary>The balloon, or the sled.</summary>
        public static At Whole(string move, double t, double secs, double center, double width)
        {
            if (move == "balloon") { double up = Ease((t - 2.5) / 6) * Ease((secs - 1.5 - t) / 6); return new At { X = Math.Sin((t - 2.5) / (secs - 4) * 2 * Math.PI) * 90 * up, Y = up * 190, K = 1 }; }
            if (move == "sled")
            {
                // Out past one side of the screen and back from the other: they turn round where nobody sees it.
                double p = MathUtil.Clamp((t - 2) / (secs - 3.5), 0, 1) * 2 * Math.PI, left = center + 290, right = width - center + 290, sin = Math.Sin(p);
                return new At { X = sin * (sin > 0 ? right : left), Right = Math.Cos(p) >= 0, K = 1 };
            }
            return new At { K = 1 };
        }

        public static At Person(string move, int i, int n, double t, double secs, double center, double width)
        {
            if (move == "skate")
            {
                double a = t * 1.05 + i * 2 * Math.PI / n;
                return new At { X = Math.Sin(a) * 125, Lane = Math.Cos(a) * 11, Right = Math.Cos(a) > 0, K = Ease(t / 1.6) * Ease((secs - t) / 1.6) };
            }
            if (move == "bridge")
            {
                // Up from both ends of the bridge to the middle, and back down the way they came. The deck is an arch, 224 points long.
                double on = Math.Min(t - 0.3, secs - 0.4 - t) / 3.4, side = i == 0 ? -1 : 1, d = 17 + 123 * (1 - MathUtil.Clamp(on, 0, 1)); bool walk = on > 0 && on < 1;
                return new At { X = side * d, Y = d > 112 ? 38 * (140 - d) / 28 : 38 + 36 * Math.Cos(Math.PI * d / 224), K = 1, Walk = walk, Right = walk ? (side < 0) == (t < secs / 2) : (bool?)null };
            }
            At w = Whole(move, t, secs, center, width);
            if (move == "sled") { w.X += (w.Right == true ? -1 : 1) * (112 - i * 34); w.Y = 14; w.K = Ease(t / 0.8); }
            else { w.X += (i - (n - 1) / 2.0) * 38; w.Y += 6; }
            return w;
        }
    }
}
