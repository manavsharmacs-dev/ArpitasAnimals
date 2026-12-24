using System;
using System.Collections.Generic;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// The bottom of the koi pond in the Japanese garden: feeding the koi, diving for pearls, the sunken gate with its bell, the water dragon, the
    /// turtle taxi, the koi race, the tea party and the lanterns. She clicks the thing itself. Whoever is swimming is told where to go (Part, read by
    /// Swim); lines are in Art/wonders.json ("pond"), pictures come from tools/pond_art.py. The Mac app has the same, with the same numbers, in
    /// mac/Sources/Pond.swift. Heights ("Up") are in points from the bottom of the water.
    /// </summary>
    public sealed class Pond
    {
        /// <summary>Where somebody in the water should be. Held: carried along (on the dragon or the turtle).</summary>
        public sealed class Part { public DesktopPet Who; public double X, Up; public string Clip = "swim"; public bool? Right; public bool Held, There; public int Fish = -1; }
        public sealed class Koi { public double X, Up, Vx, Vy, Tx, Ty, Rest; public int Kind; public bool Right = true; }
        private sealed class Flake { public int Id; public double X, Up, Age; }
        private sealed class Oyster { public double Open, Rest; public bool Pink; }

        public const double Floor = 116;                       // the top of the stones, above the bottom bar
        public static readonly double[] OysterAt = { 0.065, 0.30, 0.57, 0.95 }, LampAt = { 0.025, 0.26, 0.355, 0.51, 0.61, 0.705, 0.91 };
        public const double GateAt = 0.17, TableAt = 0.43, FlagsAt = 0.655, TurtleAt = 0.80;
        public const int AllLamps = 127;

        private static Dictionary<string, object> words = new Dictionary<string, object>();
        public static List<string[]> ToDo = new List<string[]>();
        public static string[] KoiNames = { "", "", "", "" };
        internal static void Load(Dictionary<string, object> root)
        {
            words = Json.Obj(Json.Get(root, "pond")) ?? words;
            ToDo = (Json.Arr(Json.Get(words, "todo")) ?? new List<object>()).Select(o => Json.Arr(o).Select(Json.Str).ToArray()).ToList();
            KoiNames = (Json.Arr(Json.Get(words, "koi")) ?? new List<object> { "", "", "", "" }).Select(Json.Str).ToArray();
        }
        public static bool Is(string key) => key != null && key.StartsWith("pond_");
        private static string Line(string k, object with = null)
        {
            object o = Json.Get(words, k); var a = Json.Arr(o); string s = a == null ? Json.Str(o) : Json.Str(a[Rng.Source.Next(a.Count)]);
            return s?.Replace("{0}", with?.ToString() ?? "");
        }

        // What's kept: her pearls and the lanterns she has lit.
        public int Pearls, Pinks, SincePink, Lamps;
        public Action Changed;
        public string Saved
        {
            get => Pearls + "|" + Pinks + "|" + SincePink + "|" + Lamps;
            set { int[] n = (value ?? "").Split('|').Select(x => int.TryParse(x, out int i) && i >= 0 ? i : 0).ToArray(); if (n.Length == 4) { Pearls = n[0]; Pinks = n[1]; SincePink = n[2]; Lamps = n[3] & AllLamps; } }
        }

        public readonly List<Koi> Fish = new List<Koi>();
        private readonly List<Flake> flakes = new List<Flake>();
        private readonly Oyster[] oysters = { new Oyster(), new Oyster(), new Oyster(), new Oyster() };
        /// <summary>What's going on (a "pond_" key), who is in it, and its clock: below zero while they get into place.</summary>
        public string Now { get; private set; }
        public readonly List<Part> Cast = new List<Part>();
        public double T { get; private set; } = -1;
        public int Winner { get; private set; } = -1;
        private Part diver; private int diving = -1; private double diveFor;
        private double t, wait, secs, center, up, rest = 25, flakeIn, wonAt, glow, floating = -1, pearlX, pearlUp; private bool floatPink;
        private int said, flakeIds; private string fortune;
        private double dragonX = -200, dragonUp, turtleX, turtleUp; private bool dragonRight = true, turtleRight = true, placed;
        private readonly double[] pace = new double[4];

        private static bool Open(Shore s) => s != null && s.Place == WorldPlace.Garden && s.Underwater && s.Flood >= 1;
        private static bool Free(DesktopPet p) => !p.Done && p.Errand is Swim w && w.Submerged && w.Spot < 0 && w.Guide == null && Shore.Of(p.Info.Id) == Habitat.Diver;
        private static double Ease(double k) { k = MathUtil.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

        private bool Give(DesktopPet p, Part part) { if (!(p.Errand is Swim w)) return false; part.Who = p; w.Guide = part; return true; }
        private static void Release(Part a) { if (a?.Who?.Errand is Swim w && w.Guide == a) w.Let(); }
        private static bool Lost(Part a) => a.Who.Done || !(a.Who.Errand is Swim w) || w.Guide != a;
        public void End() { foreach (Part a in Cast) Release(a); Cast.Clear(); Now = null; T = -1; Winner = -1; flakes.Clear(); fortune = null; rest = Rng.Range(45, 90); }
        private void EndDive() { Release(diver); diver = null; diving = -1; }
        private static void Say(DesktopPet p, string line, double s = 3.2) { if (p != null && p.Info.IsPerson && !string.IsNullOrEmpty(line)) { p.Hush(); p.Say(line, s); } }

        private static int Most(string what) => what == "pond_race" ? 6 : what == "pond_tea" ? 4 : what == "pond_feed" ? 1 : 2;

        /// <summary>She clicked something down here (or one of the buttons; asked: whose).</summary>
        public void Click(string what, PetContext ctx, IList<DesktopPet> pets, DesktopPet asked = null)
        {
            Shore s = ctx.Shore; if (!Open(s)) { Say(asked, "When we're down in the pond!"); return; }
            DesktopPet near = asked ?? pets.Where(p => p.Info.IsPerson && !p.Done && Shore.InWater(p)).OrderBy(p => p.Info.Id == "arpita" ? 0 : 1).FirstOrDefault();
            if (what.StartsWith("pond_lamp"))
            {
                int i = what.Length > 9 ? what[9] - '0' : Enumerable.Range(0, 7).Where(k => (Lamps >> k & 1) == 0).DefaultIfEmpty(-1).First();
                if (i < 0) { Say(near, Line("lampson")); return; }
                Lamps ^= 1 << i; Changed?.Invoke();
                if ((Lamps >> i & 1) == 0) return;
                spark(LampAt[i] * s.Width, Floor + 60, 8, 0);
                if (Lamps == AllLamps) { glow = 6; for (int k = 0; k < 7; k++) spark(LampAt[k] * s.Width, Floor + 70, 5, k % 2); Say(near, Line("alllamps"), 4); }
                else if (Rng.Chance(0.5)) Say(near, Line("lamp"));
                return;
            }
            if (what.StartsWith("pond_pearl"))
            {
                int i = what.Length > 10 ? what[10] - '0' : Enumerable.Range(0, 4).Where(k => oysters[k].Rest <= 0).OrderBy(k => Math.Abs(OysterAt[k] * s.Width - (near?.Pos.X ?? 0))).DefaultIfEmpty(-1).First();
                if (i < 0) { Say(near, Line("none")); return; }
                if (diving == i || oysters[i].Open > 0) return;
                if (oysters[i].Rest > 0) { Say(near, Line("empty")); return; }
                EndDive(); diving = i; diveFor = 0;
                DesktopPet p = asked != null && Free(asked) ? asked : pets.Where(q => q.Info.IsPerson && Free(q)).OrderBy(q => q.Info.Id == "arpita" ? 0 : 1).ThenBy(q => Math.Abs(q.Pos.X - OysterAt[i] * s.Width)).FirstOrDefault();
                double ox = OysterAt[i] * s.Width, side = ox < 120 || p != null && p.Pos.X > ox && ox < s.Width - 120 ? 46 : -46;
                if (p == null || !Give(p, diver = new Part { X = ox + side, Up = Floor + 50, Right = side < 0 })) { diver = null; Collect(i, s, null); diving = -1; }
                return;
            }
            Start(what, ctx, pets, asked);
        }

        /// <summary>Starts one of the six that people do together. False if nobody can.</summary>
        public bool Start(string what, PetContext ctx, IList<DesktopPet> pets, DesktopPet asked = null)
        {
            Shore s = ctx.Shore; if (!Open(s) || Now == what || ctx.World.PartyOn) return false;
            if (Now != null) End();                                             // something else, then
            if (asked != null && diver?.Who == asked) EndDive();
            var can = pets.Where(Free).OrderBy(p => p == asked ? -2 : p.Info.Id == "arpita" ? -1 : p.Info.IsPerson ? Rng.Range(0, 1) : 5 + Rng.Range(0, 1)).ToList();
            var cast = can.Where(p => p.Info.IsPerson).Take(Most(what)).ToList();
            // Nobody else down here? Then one of the animals comes along on the rides.
            if ((what == "pond_dragon" || what == "pond_turtle") && cast.Count < 2) cast.AddRange(can.Where(p => !p.Info.IsPerson).Take(2 - cast.Count));
            if (cast.Count == 0) { if (what != "pond_feed") return false; }
            Now = what; T = -1; wait = 0; said = 0; Winner = -1; wonAt = 0; flakeIn = 0; flakes.Clear();
            secs = what == "pond_feed" ? 13 : what == "pond_shrine" ? 13 : what == "pond_dragon" ? 25 : what == "pond_turtle" ? 30 : what == "pond_race" ? 60 : 25;
            double w = s.Width;
            cast = cast.OrderBy(p => p.Pos.X).ToList(); int n = cast.Count;
            center = what == "pond_shrine" ? GateAt * w : what == "pond_tea" ? TableAt * w : what == "pond_turtle" ? turtleX : what == "pond_dragon" ? MathUtil.Clamp(dragonX, 300, w - 300)
                : what == "pond_race" ? w * 0.58 : n > 0 ? MathUtil.Clamp(cast[0].Pos.X, 170, w - 170) : MathUtil.Clamp(Fish.Average(f => f.X), 170, w - 170);
            up = what == "pond_feed" ? n > 0 ? MathUtil.Clamp(cast[0].Pos.Y + 45 - s.Waterline + s.SeaDepth, 270, s.SeaDepth - 170) : s.SeaDepth * 0.5 : what == "pond_dragon" ? MathUtil.Clamp(dragonUp, 270, s.SeaDepth - 260) : Floor;
            for (int i = 0; i < n; i++) { var a = new Part(); if (Give(cast[i], a)) { Cast.Add(a); Aim(a, i, s); } }
            if (what == "pond_race")
            {
                var kinds = Enumerable.Range(0, 4).OrderBy(k => Rng.Range(0, 1)).ToArray();
                for (int i = 0; i < Cast.Count; i++) Cast[i].Fish = kinds[i % 4];
                for (int i = 0; i < 4; i++) pace[i] = Rng.Range(0, 6.28);
            }
            return true;
        }

        private static readonly double[][] Seats = { new[] { 0.0 }, new[] { -72.0, 72 }, new[] { -112.0, 0, 112 }, new[] { -124.0, -44, 44, 124 } };
        /// <summary>Where the i-th of them belongs at this moment.</summary>
        private void Aim(Part a, int i, Shore s)
        {
            int n = Math.Max(1, Cast.Count); a.Clip = "swim"; a.Held = false; a.Right = null;
            switch (Now)
            {
                case "pond_feed": a.X = center; a.Up = up; a.Right = (int)(T / 3) % 2 == 0; if (T > 0) a.Clip = T < 7 ? "pet" : "laugh"; break;
                case "pond_shrine":
                    // Up beside the bell, and on through the gate at the end.
                    double through = Ease((T - 9.5) / 3); bool two = i == 1;
                    a.X = center + (two ? 102 : -50) + (two ? 110 : 230) * through; a.Up = Floor + 62; a.Right = through > 0 || !two;
                    a.Clip = T > 0.4 && T < 2.4 && i == 0 ? "pet" : T > 3 && T < 9 ? "laugh" : "swim"; break;
                case "pond_dragon": a.X = dragonX + (dragonRight ? 1 : -1) * (i == 0 && n > 1 ? -58 : 8); a.Up = dragonUp + (i == 0 && n > 1 ? 98 : 106); a.Right = dragonRight; a.Held = T >= 0; a.Clip = "ride"; break;
                case "pond_turtle": a.X = turtleX + (turtleRight ? 1 : -1) * (i == 0 && n > 1 ? -64 : 4); a.Up = turtleUp + 122; a.Right = turtleRight; a.Held = T >= 0; a.Clip = "ride"; break;
                case "pond_race":
                    a.X = center + (i - (n - 1) / 2.0) * 92; a.Up = Floor + 50; Koi mine = Fish[Math.Max(0, a.Fish)];
                    a.Right = mine.X > a.X; a.Clip = Winner >= 0 ? Winner == a.Fish ? "laugh" : "idle" : T > 4.5 ? "laugh" : "swim"; if (Winner >= 0 && Winner == a.Fish) a.Up += Math.Abs(Math.Sin(t * 6)) * 12; break;
                default: a.X = center + Seats[n - 1][Math.Min(i, n - 1)]; a.Up = Floor + 52; a.Right = a.X < center; a.Clip = T < 0 ? "swim" : (int)(T / 4) % n == i ? "laugh" : "idle"; break;
            }
        }

        private readonly List<double[]> sparks = new List<double[]>();
        private void spark(double x, double y, int n, params int[] frames) { foreach (int f in frames) sparks.Add(new[] { x, y, n, f }); }
        internal List<double[]> TakeSparks() { var l = sparks.ToList(); sparks.Clear(); return l; }

        private void Collect(int i, Shore s, DesktopPet by)
        {
            Oyster o = oysters[i];
            o.Pink = SincePink >= 14 || Rng.Chance(0.08); o.Open = 6; o.Rest = Rng.Range(150, 260);
            Pearls++; if (o.Pink) { Pinks++; SincePink = 0; } else SincePink++;
            floating = 0; floatPink = o.Pink; pearlX = OysterAt[i] * s.Width; pearlUp = Floor + 26;
            spark(pearlX, Floor + 40, o.Pink ? 10 : 6, o.Pink ? new[] { 0, 1 } : new[] { 0 });
            Changed?.Invoke();
            Say(by, o.Pink ? Line("pink") : Pearls == 1 ? Line("first") : Line("pearl", Pearls), 4);
        }

        public void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            t += dt; Shore s = ctx.Shore;
            if (s == null || s.Place != WorldPlace.Garden) { if (Now != null || diver != null) { End(); EndDive(); } return; }
            foreach (Oyster o in oysters) { o.Open -= dt; o.Rest -= dt; }
            if (s.Flood <= 0) { if (Now != null) End(); EndDive(); return; }
            double w = s.Width, deep = s.SeaDepth;
            if (Fish.Count == 0) for (int i = 0; i < 8; i++) Fish.Add(new Koi { Kind = i % 4, X = Rng.Range(80, w - 80), Up = Rng.Range(200, deep - 120), Tx = w / 2, Ty = 300 });
            if (!placed) { placed = true; dragonX = w * 0.55; dragonUp = deep * 0.52; }
            if (!Open(s) || ctx.World.PartyOn) { if (Now != null) End(); EndDive(); }
            if (Cast.Exists(Lost)) End();
            if (diver != null && Lost(diver)) EndDive();
            glow -= dt;
            if (floating >= 0 && (floating += dt) > 3.4) floating = -1;
            if (diving >= 0 && diver != null) { diveFor += dt; if (diver.There || diveFor > 14) { DesktopPet who = diver.Who; Collect(diving, s, who); diving = -1; diver.Clip = "laugh"; diveFor = -4; } }
            else if (diver != null && (diveFor += dt) > 0) EndDive();

            Mounts(dt, s);
            if (Now != null) Run(dt, ctx, s);
            else if (Open(s) && !ctx.World.PartyOn && (rest -= dt) <= 0)
            {
                rest = Rng.Range(45, 90); int people = pets.Count(p => p.Info.IsPerson && Free(p));
                string[] may = people == 0 ? null : people == 1 ? new[] { "pond_feed", "pond_shrine", "pond_dragon", "pond_turtle" } : new[] { "pond_feed", "pond_shrine", "pond_dragon", "pond_turtle", "pond_race", "pond_tea" };
                if (may != null) Start(may[Rng.Source.Next(may.Length)], ctx, pets);
            }
            Swimming(dt, s);
        }

        private void Run(double dt, PetContext ctx, Shore s)
        {
            if (T < 0)
            {
                wait += dt;
                bool ready = Cast.TrueForAll(a => a.There) && (Now != "pond_dragon" || Math.Abs(dragonX - center) < 3) && (Now != "pond_race" || Enumerable.Range(0, 4).All(k => Math.Abs(Fish[k].X - 70) < 14));
                if (ready || wait > 16) { T = 0; foreach (Part a in Cast) a.Who.Hush(); }
            }
            else T += dt;
            for (int i = 0; i < Cast.Count; i++) Aim(Cast[i], i, s);
            if (T < 0) return;
            DesktopPet One() => Cast.Count == 0 ? null : Cast[Rng.Source.Next(Cast.Count)].Who;
            var say = Json.Arr(Json.Get(Json.Obj(Json.Get(words, "say")), Now));
            while (say != null && said < say.Count && T >= (Json.Num(Json.Arr(say[said])[0]) ?? 0)) { string[] any = Json.Str(Json.Arr(say[said++])[1]).Split('|'); Say(One(), any[Rng.Source.Next(any.Length)], 3); }
            bool At(double x) => T >= x && T - dt < x;
            if (Now == "pond_feed")
            {
                if (T < 8 && (flakeIn -= dt) <= 0 && flakes.Count < 18) { flakeIn = 0.22; flakeIds++; flakes.Add(new Flake { Id = Enumerable.Range(0, 24).First(k => !flakes.Exists(f => f.Id == k)), X = center + Rng.Range(-80, 80), Up = up + Rng.Range(50, 80) }); }
            }
            else if (Now == "pond_shrine")
            {
                if (At(1)) spark(center, Floor + 130, 8, 0, 5);
                if (At(2.8)) { fortune = Line("fortune"); Say(Cast[0].Who, fortune, 7); }
                if (T > 9.5) fortune = null;
            }
            else if (Now == "pond_dragon" || Now == "pond_turtle") { if (Rng.Chance(dt * 2)) spark((Now == "pond_dragon" ? dragonX : turtleX) + Rng.Range(-90, 90), (Now == "pond_dragon" ? dragonUp : turtleUp) + Rng.Range(20, 90), 1, 0); }
            else if (Now == "pond_tea") { if (At(12)) spark(center, Floor + 90, 4, 1); }
            else if (Now == "pond_race")
            {
                for (int i = 0; i < Cast.Count; i++) if (At(0.2 + i * 0.5)) Say(Cast[i].Who, Line("pick", KoiNames[Cast[i].Fish]), 2.4);
                if (At(3.6)) Say(Cast[0].Who, Line("go"), 1.6);
                if (Winner < 0 && (At(7) || At(10) || At(13))) { Part a = Cast[Rng.Source.Next(Cast.Count)]; Say(a.Who, Line("cheer", KoiNames[a.Fish]), 2); }
                if (Winner < 0 && T > 4.5)
                {
                    int first = Enumerable.Range(0, 4).OrderByDescending(k => Fish[k].X).First();
                    if (Fish[first].X >= s.Width - 90 || T > 40)
                    {
                        Winner = first; wonAt = T; secs = T + 6; spark(Fish[first].X, Fish[first].Up, 10, 0, 2);
                        foreach (Part a in Cast) Say(a.Who, a.Fish == first ? Line("won", KoiNames[a.Fish]) : Rng.Chance(0.6) ? Line("lost", KoiNames[a.Fish]) : null, 4);
                    }
                }
            }
            if (T > secs) End();
        }

        /// <summary>The dragon and the turtle, by themselves or with somebody on their backs. A ride goes out past the right and comes back in from the left: right round the pond.</summary>
        private void Mounts(double dt, Shore s)
        {
            double w = s.Width, drift = s.SeaDepth * 0.52 + Math.Sin(t * 0.35) * 26, margin = 200;
            double Ride(double from, double secs, int laps) { double k = MathUtil.Clamp((T - 0.8) / (secs - 1.6), 0, 1), far = laps * (w + 2 * margin) * (k - 0.8 * Math.Sin(2 * Math.PI * k) / (2 * Math.PI)); return (from + margin + far) % (w + 2 * margin) - margin; }
            if (Now == "pond_dragon")
            {
                if (T < 0) { double d = center - dragonX; dragonX += MathUtil.Clamp(d, -170 * dt, 170 * dt); if (Math.Abs(d) > 3) dragonRight = d > 0; else dragonRight = true; dragonUp += (up - dragonUp) * Math.Min(1, dt * 2); }
                else { dragonX = Ride(center, 25, 2); dragonRight = true; dragonUp = up + Math.Sin(MathUtil.Clamp((T - 0.8) / 23.4, 0, 1) * 6 * Math.PI) * Math.Min(60, (s.SeaDepth - 480) / 2); }
            }
            else { dragonRight = true; dragonX += 15 * dt; if (dragonX > w + 200) dragonX = -200; dragonUp += (drift - dragonUp) * Math.Min(1, dt * 0.8); }
            double home = TurtleAt * w;
            if (Now == "pond_turtle" && T >= 0) { turtleX = Ride(home, 30, 1); turtleRight = true; turtleUp = Floor - 14 + (130 + Math.Sin(T * 1.2) * 14) * Ease(T / 4) * Ease((30 - T) / 4); }
            else
            {
                // Back to where it sleeps (it was let go in the middle of a ride, or nothing at all has happened).
                turtleRight = Math.Abs(turtleX - home) < 4 || turtleX < home; if (turtleX == 0) { turtleX = home; turtleUp = Floor - 14; }
                turtleX += MathUtil.Clamp(home - turtleX, -90 * dt, 90 * dt); turtleUp += MathUtil.Clamp(Floor - 14 - turtleUp, -50 * dt, 50 * dt);
            }
        }

        private void Swimming(double dt, Shore s)
        {
            double w = s.Width;
            foreach (Flake f in flakes) { f.Age += dt; f.Up -= 24 * dt; f.X += Math.Sin(f.Age * 3 + f.Id) * 10 * dt; }
            flakes.RemoveAll(f => f.Up < Floor || f.Age > 12);
            for (int i = 0; i < Fish.Count; i++)
            {
                Koi k = Fish[i]; double fast = 46; bool race = Now == "pond_race" && i < 4;
                if (race)
                {
                    double lane = Floor + 150 + i * Math.Min(46, (s.SeaDepth - Floor - 260) / 4);
                    if (T < 4.5) { k.Tx = 70; k.Ty = lane; fast = 260; }
                    else if (Winner < 0)
                    {
                        // Each gets tired and gets going again in its own time; nobody knows who will win.
                        double go = (w - 160) / 9.5 * (1 + 0.42 * Math.Sin(T * 1.3 + pace[i]) + 0.22 * Math.Sin(T * 2.9 + pace[i] * 2)) * Math.Min(1, (T - 4.5) / 0.5);
                        k.X = Math.Min(w - 90, k.X + go * dt); k.Up += (lane + Math.Sin(T * 5 + i) * 4 - k.Up) * Math.Min(1, dt * 4); k.Vx = go; k.Vy = 0; k.Right = true; continue;
                    }
                    else if (i == Winner) { double a = (T - wonAt) * 2.2; k.Tx = w - 210 + Math.Cos(a) * 60; k.Ty = lane + Math.Sin(a) * 40; fast = 200; }
                }
                if (Now == "pond_feed" && T >= -1)
                {
                    Flake eat = flakes.Count == 0 ? null : flakes.OrderBy(f => Math.Abs(f.X - k.X) + Math.Abs(f.Up - k.Up) + (f.Id + i) % 4 * 30).First(); fast = 150;
                    if (eat != null && i % 2 == flakeIds % 2 | flakes.Count > 5) { k.Tx = eat.X; k.Ty = eat.Up; if (Math.Abs(k.X - eat.X) < 24 && Math.Abs(k.Up - eat.Up) < 14) { flakes.Remove(eat); if (Rng.Chance(0.12)) spark(k.X, k.Up + 14, 1, 1); } }
                    else { double a = t * 0.9 + i * Math.PI / 4; k.Tx = center + Math.Cos(a) * (96 + i % 3 * 18); k.Ty = up + Math.Sin(a) * 74; }
                }
                else if (!race && ((k.Rest -= dt) <= 0 || Math.Abs(k.X - k.Tx) + Math.Abs(k.Up - k.Ty) < 20)) { k.Rest = Rng.Range(5, 13); k.Tx = Rng.Range(50, w - 50); k.Ty = Rng.Range(210, Math.Max(240, s.SeaDepth - 110)); }
                double dx = k.Tx - k.X, dy = k.Ty - k.Up, dist = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), want = Math.Min(fast, dist * 2), q = Math.Min(1, dt * 3);
                k.Vx += (dx / dist * want - k.Vx) * q; k.Vy += (dy / dist * want * 0.7 - k.Vy) * q; k.X += k.Vx * dt; k.Up += k.Vy * dt;
                if (Math.Abs(k.Vx) > 6) k.Right = k.Vx > 0;
                if (race && T < 4.5 && Math.Abs(k.X - 70) < 20) k.Right = true;
            }
        }

        /// <summary>What there is to draw: id, art, frame, x, up, layer (deep: behind the swimmers; water: in front of them), what it does.</summary>
        internal void Lay(Shore s, Action<string, string, int, double, double, string, string, bool, double> put)
        {
            double w = s.Width; bool dr = Now == "pond_dragon" && Cast.Count > 0, tu = Now == "pond_turtle" && Cast.Count > 0 && T >= 0;
            int Turn(double rate, int n) => (int)(t * rate) % n;
            for (int i = 0; i < 7; i++) put("p_lamp" + i, "lamp", (Lamps >> i & 1) == 0 ? 0 : 1 + (int)(t * 1.3 + i * 0.6) % 2, LampAt[i] * w, Floor - 8 + (glow > 0 ? Math.Abs(Math.Sin(t * 5 + i)) * 4 : 0), "deep", "pond_lamp" + i, false, 1);
            put("p_flags", "flags", Turn(3, 3), FlagsAt * w, Floor - 6, "deep", "pond_race", false, 1);
            put("p_gate", "torii", 0, GateAt * w, Floor - 10, "deep", "pond_shrine", false, 1);
            bool ringing = Now == "pond_shrine" && T > 0.8 && T < 3.4;
            put("p_bell", "bell", ringing ? 1 + Turn(6, 2) : 0, GateAt * w, Floor + 58, "deep", "pond_shrine", false, 1);
            put("p_post", "torii_post", 0, GateAt * w, Floor - 10, "water", null, false, 1);
            for (int i = 0; i < 4; i++) { Oyster o = oysters[i]; put("p_oyster" + i, "oyster", o.Open > 0 ? o.Open > 5.4 ? o.Pink ? 3 : 2 : 4 : o.Rest > 0 ? 0 : 1, OysterAt[i] * w, Floor - 12, "deep", "pond_pearl" + i, false, 1); }
            bool tea = Now == "pond_tea" && T >= 0; double table = TableAt * w; string where = tea ? "water" : "deep";
            put("p_table", "tea_table", 0, table, Floor - 10, where, "pond_tea", false, 1);
            // The pot goes round and fills each cup, and the cups float up to them.
            int n = tea ? Cast.Count : 4; double round = tea ? T % (n * 2.0) / 2.0 : 0; int pour = (int)round;
            for (int i = 0; i < n; i++)
            {
                double x = table + (tea ? Seats[n - 1][i] * 0.62 : (i - 1.5) * 34 + (i > 1 ? 8 : -8)), y = Floor + 34 + Math.Sin(t * 1.4 + i * 1.7) * 3, sip = tea && T > 9 ? Math.Max(0, Math.Sin(T * 0.8 + i * 1.6)) : 0;
                put("p_cup" + i, "cup", (int)(t * 2 + i) % 2, x + (tea ? Seats[n - 1][i] * 0.26 * sip : 0), y + sip * 34, where, "pond_tea", false, 1);
            }
            bool pouring = tea && T < 9;
            put("p_pot", "teapot", pouring && round - pour > 0.35 ? 1 : 0, pouring ? table + Seats[n - 1][Math.Min(pour, n - 1)] * 0.62 + 34 : table, Floor + (pouring ? 74 : 40) + Math.Sin(t * 1.1) * 4, where, "pond_tea", false, 1);
            if (tu || turtleUp > Floor - 10) put("p_turtle", "turtle", 1 + Turn(5, 4), turtleX, turtleUp, tu ? "water" : "deep", "pond_turtle", !turtleRight, 1);
            else put("p_turtle", "turtle", 0, turtleX, turtleUp, "deep", "pond_turtle", false, 1);
            if (dragonX > -190 && dragonX < w + 190) put("p_dragon", "dragon", Turn(dr && T >= 0 ? 10 : 6, 6), dragonX, dragonUp, dr && T >= 0 ? "water" : "deep", "pond_dragon", !dragonRight, 1);
            if (Now == "pond_race") put("p_finish", "finish", 0, w - 62, Floor + 120, "deep", null, false, 1);
            for (int i = 0; i < Fish.Count; i++) { Koi k = Fish[i]; put("p_koi" + i, "pond_koi", k.Kind * 4 + (int)(t * (Math.Abs(k.Vx) > 90 ? 12 : 6) + i) % 4, k.X, k.Up - 19, "deep", "pond_feed", !k.Right, 1); }
            foreach (Flake f in flakes) put("p_flake" + f.Id, "flake", 0, f.X, f.Up, "deep", null, false, 1);
            if (fortune != null && Cast.Count > 0) put("p_fortune", "fortune", 0, GateAt * w, Floor + 10 + 8 * Ease((T - 2.8) / 1), "water", null, false, Ease((T - 2.8) / 0.6));
            if (floating >= 0) put("p_pearl", "pearl", floatPink ? 1 : 0, pearlX, pearlUp + 70 * Ease(floating / 2), "water", null, false, Math.Min(1, (3.4 - floating) / 0.8));
        }
    }
}
