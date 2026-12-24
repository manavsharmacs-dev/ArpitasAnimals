using System;
using System.Collections.Generic;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Arpita's family: Arpit (her twin), Antra (her sister), Mama Soni and Papa Soni; and her best friends, Diya and Tierra. What they do together (photos, hugs, bhangra,
    /// arguments, the siblings' tussle, a coin toss) is in Art/family.json; Mama's velna, Papa's pranks and the bus's goodbye are
    /// here. Their words are in personality.json, their pictures come from tools/family_art.py. The Mac app has the same in
    /// mac/Sources/Family.swift.
    /// </summary>
    public static class Family
    {
        public const string Arpit = "arpit", Antra = "antra", Mama = "mama", Papa = "papa", Diya = "diya", Tierra = "tierra";
        public static readonly string[] Ids = { Arpit, Antra, Mama, Papa, Diya, Tierra };
        public static bool Is(string id) => Array.IndexOf(Ids, id) >= 0;
        public static readonly Dictionary<string, string[]> Outfits = new Dictionary<string, string[]>
        {
            [Arpit] = new[] { "default", "navy", "forest" }, [Antra] = new[] { "default", "wine", "sage" }, [Mama] = new[] { "default", "teal", "saffron" }, [Papa] = new[] { "default", "tan", "olive", "denim" },
            [Diya] = new[] { "default", "cream", "denim" }, [Tierra] = new[] { "default", "rose", "sage" },
        };
        /// <summary>Things that float by while they're at it (Art/dogprops): drawn where the effect is.</summary>
        public static readonly HashSet<string> Props = new HashSet<string> { "camera", "phone", "chai", "note", "flash", "coin", "coin_heads", "coin_tails", "tussle", "snap_arpita", "snap_tierra", "snap_both", "camera_hand", "marshmallow", "cocoa", "splash", "snowball" };
        /// <summary>What their first outfit is called.</summary>
        public static string FirstLook(string id) => id == Arpit ? "Maroon" : id == Antra ? "Black" : id == Mama ? "Pink" : id == Diya ? "Brown" : id == Tierra ? "Sky" : "Shuffle";

        /// <summary>The ones that aren't in family.json: whose button, key, button, hint.</summary>
        private static readonly string[][] Own =
        {
            new[] { Mama, "rage", "Make Mama mad", "Run. She has the velna" }, new[] { Mama, "doggies", "Love on the dogs", "Her other babies" },
            new[] { Papa, "prank", "Prank somebody", "He can't help himself" }, new[] { Papa, "outfit", "New outfit", "He needs opinions" }, new[] { Papa, "doggies", "Love on the dogs", "Who's a good boy?" },
        };

        public static void AddToRoster()
        {
            void Add(string id, string name, string what, string hint, string bio, uint accent, int[] stats, double walk, double run)
            {
                if (Roster.Find(id) == null)
                    Roster.All.Add(new PetInfo { Id = id, Name = name, Species = what, CallHint = hint, Bio = bio, Accent = accent, Stats = stats, Tags = new[] { "human", "friend" }, DesktopScale = 1, WalkSpeed = walk, RunSpeed = run });
            }
            Add(Arpit, "Arpit", "Arpita's twin", "He takes his time", "Arpita's twin. Very funny, and he knows exactly how to wind his sisters up.", 0xFFB56A75, new[] { 4, 4, 5, 4, 3 }, 38, 100);
            Add(Antra, "Antra", "Arpita's sister", "She comes over quietly", "Arpita's sister. Quiet and sweet, until Arpita is wrong about something.", 0xFF8C86B8, new[] { 2, 4, 2, 4, 3 }, 36, 95);
            Add(Mama, "Mama Soni", "Arpita's mom", "She's coming, she's coming", "All love, until somebody tests her. She keeps a velna for that.", 0xFFD98AA0, new[] { 4, 4, 4, 5, 2 }, 34, 105);
            Add(Papa, "Papa Soni", "Arpita's dad", "He walks over in style", "Best dressed man on the beach, and behind every prank on it.", 0xFFC99A5B, new[] { 3, 4, 5, 5, 3 }, 36, 92);
            Add(Diya, "Diya", "Arpita's best friend", "On her way, two minutes", "One of Arpita's best friends. Warm smile, cozy scarf, and always up for a story.", 0xFFB08CC4, new[] { 4, 4, 3, 5, 2 }, 37, 98);
            Add(Tierra, "Tierra", "Arpita's best friend", "She's coming, hold on", "One of Arpita's best friends. Big smile, comfy hoodie, and a leopard gecko on her shoulder.", 0xFFE3B565, new[] { 4, 5, 3, 4, 2 }, 36, 96);
        }

        // ================= What they do together (family.json) =================

        public sealed class Doing
        {
            public string Key, Title, Hint, Lead, Middle, Face, Prefer, Special, Then, Call, At, Place, When, Move;
            public string[] Buttons = new string[0], Need = new string[0], From;
            public int Min = 2, Max = 6;
            public double Gap = 34, LeadGap, Seconds = 8, Hop, Weight = 1;
            public bool LeadLast;
            // The little wonders' (wonders.json): any people at all, only in the dark, with the dogs, up in the sky; a gap down the middle, how high they stand, in front of the thing.
            public bool Any, Night, Dogs, Sky, Front;
            public double Split, Lift;
            public readonly List<Prop> Set = new List<Prop>();
            public readonly Dictionary<string, List<KeyValuePair<double, string>>> Clips = new Dictionary<string, List<KeyValuePair<double, string>>>();
            public readonly List<string[]> Say = new List<string[]>();            // second, who, which lines
            public readonly List<Dictionary<string, object>> Fx = new List<Dictionary<string, object>>();
        }
        /// <summary>Something big that's there while they're at it: from which second it shows which frames, and what's left of it afterwards.</summary>
        public sealed class Prop { public string Art; public double X, Lane, Linger; public bool Follow; public int[] Left; public readonly List<double[]> Steps = new List<double[]>(); }
        public static readonly List<Doing> Together = new List<Doing>();
        /// <summary>How the Santa hat sits on somebody whose head is smaller than Arpita's: size, and how far down (fine pixels).</summary>
        public static readonly Dictionary<string, double[]> Hats = new Dictionary<string, double[]>();
        private static string[] twins = new string[0];

        public static void Load(string json)
        {
            Together.Clear();
            var root = Json.Obj(Json.TryParse(json ?? ""));
            string[] Names(object o) => (Json.Arr(o) ?? new List<object>()).OfType<string>().ToArray();
            twins = Names(Json.Get(root, "twins"));
            Hats.Clear();
            foreach (var kv in Json.Obj(Json.Get(root, "hats")) ?? new Dictionary<string, object>()) { var a = Json.Arr(kv.Value); if (a != null && a.Count == 2) Hats[kv.Key] = new[] { Json.Num(a[0]) ?? 1, Json.Num(a[1]) ?? 13 }; }
            Add(root);
        }
        /// <summary>More of them, from another file (wonders.json).</summary>
        internal static void Add(Dictionary<string, object> root)
        {
            string[] Names(object o) => (Json.Arr(o) ?? new List<object>()).OfType<string>().ToArray();
            foreach (object o in Json.Arr(Json.Get(root, "together")) ?? new List<object>())
            {
                var j = Json.Obj(o);
                string S(string k) => Json.Str(Json.Get(j, k));
                double N(string k, double or) => Json.Num(Json.Get(j, k)) ?? or;
                var d = new Doing
                {
                    Key = S("key"), Title = S("title"), Hint = S("hint"), Lead = S("lead"), Middle = S("middle"), Face = S("face") ?? "center", Prefer = S("prefer"), Special = S("special"), Then = S("then"),
                    Buttons = Names(Json.Get(j, "buttons")), Need = Names(Json.Get(j, "need")), From = Json.Get(j, "from") == null ? null : Names(Json.Get(j, "from")),
                    Min = (int)N("min", 2), Max = (int)N("max", 6), Gap = N("gap", 34), LeadGap = N("leadGap", 0), Call = Json.Str(Json.Get(j, "call")), Seconds = N("seconds", 8), Hop = N("hop", 0), Weight = N("weight", 1), LeadLast = Json.Bool(Json.Get(j, "leadLast")) ?? false,
                };
                foreach (var kv in Json.Obj(Json.Get(j, "clips")) ?? new Dictionary<string, object>())
                    d.Clips[kv.Key] = (Json.Arr(kv.Value) ?? new List<object>()).Select(Json.Arr).Select(a => new KeyValuePair<double, string>(Json.Num(a[0]) ?? 0, Json.Str(a[1]))).ToList();
                foreach (object s in Json.Arr(Json.Get(j, "say")) ?? new List<object>()) { var a = Json.Arr(s); d.Say.Add(new[] { (Json.Num(a[0]) ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture), Json.Str(a[1]), Json.Str(a[2]) }); }
                foreach (object f in Json.Arr(Json.Get(j, "fx")) ?? new List<object>()) d.Fx.Add(Json.Obj(f));
                bool B(string k) => Json.Bool(Json.Get(j, k)) == true;
                d.At = S("at"); d.Place = S("place"); d.When = S("when"); d.Move = S("move"); d.Any = B("any"); d.Night = B("night"); d.Dogs = B("dogs"); d.Sky = B("sky"); d.Front = B("front"); d.Split = N("split", 0); d.Lift = N("lift", 0);
                foreach (object q in Json.Arr(Json.Get(j, "set")) ?? new List<object>())
                {
                    var g = Json.Obj(q); double G(string k) => Json.Num(Json.Get(g, k)) ?? 0;
                    var a = new Prop { Art = Json.Str(Json.Get(g, "art")), X = G("x"), Lane = G("lane"), Linger = G("linger"), Follow = Json.Bool(Json.Get(g, "follow")) == true };
                    foreach (object st in Json.Arr(Json.Get(g, "steps")) ?? new List<object>()) a.Steps.Add(Json.Arr(st).Select(v => Json.Num(v) ?? 0).ToArray());
                    var left = Json.Arr(Json.Get(g, "left")); if (left != null) a.Left = left.Select(v => (int)(Json.Num(v) ?? 0)).ToArray();
                    d.Set.Add(a);
                }
                Together.RemoveAll(x => x.Key == d.Key);
                Together.Add(d);
            }
        }

        /// <summary>The buttons somebody has: key, button, hint.</summary>
        public static List<string[]> Things(string id)
        {
            var all = Together.Where(d => d.Buttons.Contains(id)).Select(d => new[] { d.Key, d.Title, d.Hint }).ToList();
            all.InsertRange(0, Own.Where(o => o[0] == id).Select(o => new[] { o[1], o[2], o[3] }));
            if (Is(id)) all.Add(new[] { "home", "Go inside", "Into the cottage" });
            return all;
        }

        internal static DesktopPet Find(IList<DesktopPet> pets, string id) => pets.FirstOrDefault(p => p.Info.Id == id && !p.Done);
        private static bool Land(PetContext ctx) => !ctx.World.PartyOn && !(ctx.Shore != null && (ctx.Shore.Flood > 0.02 || ctx.Shore.Underwater));
        /// <summary>On the land and not in the middle of something (asked: her buttons can interrupt a visit or a cuddle).</summary>
        internal static bool Ready(DesktopPet p, PetContext ctx, bool asked) =>
            p != null && !p.Done && !(p.Errand is Visit v && v.Indoors && !asked) && p.Activity != PetActivity.Leaving && p.Activity != PetActivity.Arriving && !Shore.InWater(p)
            && !(p.Errand is GatherPart) && !(p.Errand is Rage) && !(p.Errand is Dodge) && !(p.Errand is DeerRide) && Director.Free(p, ctx, asked ? 5 : 2);

        /// <summary>Who would be in it right now, left to right; null if it can't happen.</summary>
        private static List<DesktopPet> Cast(Doing d, PetContext ctx, IList<DesktopPet> pets, bool asked, string with)
        {
            if (!Land(ctx) || !Wonders.Can(d, ctx, pets)) return null;
            var free = pets.Where(p => p.Info.IsPerson && Ready(p, ctx, asked) && (d.From == null || p.Info.Id == d.Lead || d.From.Contains(p.Info.Id))).ToList();
            var cast = new List<DesktopPet>();
            foreach (string id in new[] { d.Lead }.Concat(d.Need).Where(i => i != null))
            {
                DesktopPet p = free.Find(x => x.Info.Id == id);
                if (p == null) return null;
                cast.Add(p);
            }
            if (with != null && cast.All(p => p.Info.Id != with)) { DesktopPet w = free.Find(p => p.Info.Id == with); if (w != null) cast.Add(w); }
            foreach (DesktopPet p in free.Where(p => !cast.Contains(p)).OrderBy(p => (p.Info.Id == d.Middle ? -2 : p.Info.Id == d.Prefer && Rng.Chance(0.6) ? -1 : 0) + Rng.Range(0, 0.9)).ToList()) if (cast.Count < d.Max) cast.Add(p);
            if (cast.Count < d.Min || !d.Any && !cast.Exists(p => Is(p.Info.Id))) return null;
            return cast;
        }

        public static bool Start(string key, PetContext ctx, IList<DesktopPet> pets, bool asked = true, string with = null)
        {
            Doing d = Together.Find(x => x.Key == key);
            List<DesktopPet> cast = d == null ? null : Cast(d, ctx, pets, asked, with);
            if (cast == null) return false;
            foreach (DesktopPet p in cast) p.EndErrand();
            var plan = new GatherPlan(d, cast, ctx, d.Special == "twins" || d.Say.Exists(s => s[1] == "same") ? twins : null);
            foreach (GatherPart part in plan.Parts) if (!part.Who.Give(part)) { plan.Over = true; return false; }
            if (d.At != null) ctx.World.Wonders.Began(plan);
            if (d.Call != null && plan.One("lead") is DesktopPet l) { l.Hush(); ctx.World.Voice.Speak(l, d.Call); }          // over here!
            return true;
        }

        /// <summary>Set by the app: changes what somebody's wearing to their next outfit.</summary>
        public static Action<string> NextOutfit;

        /// <summary>One of their buttons. Says why when it can't happen.</summary>
        public static void Do(string action, DesktopPet p, PetContext ctx, IList<DesktopPet> pets)
        {
            string id = p.Info.Id;
            if (action == "home")
            {
                if (p.Errand is Visit v && v.Indoors) { p.EndErrand(); return; }
                Visit go = Shore.InWater(p) ? null : ctx.Shore == null ? null : Arpita.GoInside(ctx, Rng.Range(20, 45));
                if (go == null) { p.Say(Shore.InWater(p) ? "Let me dry off first!" : "The cottage isn't out right now!", 2.5); return; }
                p.EndErrand(); p.Give(go); return;
            }
            bool ok = action == "rage" ? Anger(ctx, pets, null, true) : action == "prank" ? Prank(ctx, pets, true) : action == "outfit" ? NewOutfit(p, ctx) : action == "doggies" ? Doggies(p, ctx, pets, true)
                : Start(action, ctx, pets, true, Together.Find(d => d.Key == action)?.Max == 2 && Together.Find(d => d.Key == action)?.Lead != id ? id : null);
            if (ok) return;
            Doing want = Together.Find(d => d.Key == action);
            string missing = want == null ? null : new[] { want.Lead }.Concat(want.Need).FirstOrDefault(i => i != null && Find(pets, i) == null);
            p.Say(!Land(ctx) || Shore.InWater(p) ? "When we're back on land!" : action == "doggies" ? "Where are my doggies?" : missing != null ? "Where's " + Roster.Find(missing).Name + "?" : pets.Count(x => x.Info.IsPerson && !x.Done) < 2 && action != "outfit" ? "Where is everybody?" : "In a minute!", 2.5);
        }

        // ================= Mama's velna, Papa's pranks, and the dogs =================

        /// <summary>Mama has had enough. Whoever is near had better run; `first` is who started it.</summary>
        public static bool Anger(PetContext ctx, IList<DesktopPet> pets, DesktopPet first, bool asked = false)
        {
            DesktopPet m = Find(pets, Mama);
            if (!Land(ctx) || !Ready(m, ctx, asked)) return false;
            m.EndErrand();
            return m.Give(new Rage(pets, first));
        }

        public static bool Prank(PetContext ctx, IList<DesktopPet> pets, bool asked = false)
        {
            DesktopPet p = Find(pets, Papa);
            if (!Land(ctx) || !Ready(p, ctx, asked)) return false;
            var can = pets.Where(o => o != p && !(o is AtlasPet) && !(o is DogPet) && Ready(o, ctx, asked)).OrderBy(o => (o.Info.IsPerson ? 0 : 1) + Rng.Range(0, 1.4) + Math.Abs(o.Pos.X - p.Pos.X) / 600).ToList();      // someone nearby, usually a person
            if (can.Count == 0) return false;
            p.EndErrand();
            return p.Give(new Boo(can[0], pets));
        }

        /// <summary>Both of them melt when it comes to Zorro and Bruno.</summary>
        public static bool Doggies(DesktopPet p, PetContext ctx, IList<DesktopPet> pets, bool asked = false)
        {
            if (!Land(ctx) || !Ready(p, ctx, asked)) return false;
            var can = pets.Where(o => o is DogPet && Arpita.Can("pet", p, o, ctx)).ToList();
            if (can.Count == 0) return false;
            p.EndErrand();
            return p.Give(new Adore(Rng.Chance(0.35) ? "treat" : "pet", can[Rng.Source.Next(can.Count)]));
        }

        private static bool NewOutfit(DesktopPet p, PetContext ctx)
        {
            if (NextOutfit == null || Shore.InWater(p)) return false;
            for (int i = 0; i < 14; i++) ctx.World.Puff(i % 3 == 0 ? "sparkle" : "dust", p.Pos.X + Rng.Range(-26, 26), p.Pos.Y + Rng.Range(6, 100), Rng.Range(-20, 20), Rng.Range(6, 26), 0.8);
            NextOutfit(p.Info.Id);
            p.Hush(); ctx.World.Voice.Speak(p, "outfit");
            return true;
        }

        /// <summary>Arpit is called back: here comes the bus (for Tierra, her rocketship). False when he should just walk off (he isn't really here yet).</summary>
        public static bool CallBus(DesktopPet p, PetContext ctx, IList<DesktopPet> pets)
        {
            if (p.Info.Id != Arpit && p.Info.Id != Tierra || p.Done || p.Activity == PetActivity.Leaving) return false;
            p.EndErrand();
            if (!p.Give(p.Info.Id == Tierra ? new RocketRide(ctx.Screen.MaxY) : (Errand)new BusRide(ctx.Screen.MaxX, ctx.Screen.MaxY))) return false;
            Goodbye(p.Pos.X, 6, ctx, pets, p.Info.Id == Tierra ? "rocket_wave" : "bus_wave");
            return true;
        }

        /// <summary>The bus has come for Arpit: everybody on the land waves.</summary>
        public static void Goodbye(double x, double secs, PetContext ctx, IList<DesktopPet> pets, string line = "bus_wave")
        {
            if (!Land(ctx)) return;
            int n = 0;
            foreach (DesktopPet p in pets) if (p.Info.IsPerson && !(p.Errand is IRideHome) && (Ready(p, ctx, true) || p.Errand is GatherPart && p.Activity != PetActivity.Leaving)) { p.EndErrand(); p.Give(new Wave(x, secs, 0.6 + n++ * 1.5, line)); }
        }

        private static double rest = 25;
        public static void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            foreach (DesktopPet p in pets) if (Is(p.Info.Id) && p.SpeechLine != null && p.Errand == null && (p.Activity == PetActivity.Idle || p.Activity == PetActivity.Sitting)) p.Show("smile");
            if ((rest -= dt) > 0) return;
            rest = 6;
            if (!Land(ctx) || ctx.World.Snowing || !pets.Any(p => p.Info.IsPerson && !p.Done)) return;
            if (pets.Any(p => !p.Done && (p.Errand is GatherPart || p.Errand is Rage || p.Errand is Boo))) return;
            var can = new List<KeyValuePair<double, Func<bool>>>();
            void Maybe(double w, Func<bool> f) => can.Add(new KeyValuePair<double, Func<bool>>(w, f));
            foreach (Doing d in Together) if (d.Weight > 0 && Cast(d, ctx, pets, false, null) != null) { string k = d.Key; Maybe(d.Weight, () => Start(k, ctx, pets, false)); }
            if (Ready(Find(pets, Mama), ctx, false)) { Maybe(0.8, () => Anger(ctx, pets, null)); Maybe(1.6, () => Doggies(Find(pets, Mama), ctx, pets)); }
            if (Ready(Find(pets, Papa), ctx, false)) { Maybe(1.4, () => Prank(ctx, pets)); Maybe(1.6, () => Doggies(Find(pets, Papa), ctx, pets)); }
            double r = Rng.Range(0, can.Sum(c => c.Key));
            foreach (var c in can) if ((r -= c.Key) <= 0) { if (c.Value()) rest = pets.Any(p => (p.Errand as GatherPart)?.Plan.What.At != null) ? Rng.Range(80, 160) : Rng.Range(30, 60); return; }
        }
    }

    /// <summary>Several people doing something together: each has a part, one clock runs them all, and when one part ends they all do.</summary>
    public sealed class GatherPlan
    {
        public readonly Family.Doing What;
        public readonly List<GatherPart> Parts = new List<GatherPart>();
        public readonly double Center, Lane;
        /// <summary>The sandcastle has been knocked down (by Papa, if he was there, or a wave).</summary>
        public bool Wrecked;
        public bool Finished { get; private set; }
        private double throwIn = 1.2;
        public double T = -1;                  // below zero: still getting into place
        public bool Over;
        public bool Together => T >= 0;
        /// <summary>The siblings are a cloud of dust.</summary>
        public bool Fighting;
        /// <summary>How the coin came down.</summary>
        public bool? Heads;
        internal readonly Dictionary<Dictionary<string, object>, double> Next = new Dictionary<Dictionary<string, object>, double>();
        private readonly string same;
        private int said;
        private double cloud, until;

        public GatherPlan(Family.Doing d, List<DesktopPet> cast, PetContext ctx, string[] twins)
        {
            What = d;
            if (twins != null && twins.Length > 0) same = twins[Rng.Source.Next(twins.Length)];
            // In the order they're standing, so nobody has to cross over; the one who belongs in the middle goes there.
            Wonders.Thing at = ctx.World.Wonders.Spot(d, ctx);
            var row = cast.OrderBy(p => p.Pos.X).ToList();
            DesktopPet mid = row.Find(p => p.Info.Id == d.Middle), lead = row.Find(p => p.Info.Id == d.Lead);
            if (mid != null) { row.Remove(mid); row.Insert((row.Count + 1) / 2, mid); }
            if (d.LeadLast && lead != null) { row.Remove(lead); row.Insert(0, lead); }
            double half = ((row.Count - 1) * d.Gap + d.LeadGap + d.Split) / 2.0, lo = ctx.Screen.MinX + 60 + half, hi = Math.Max(lo, ctx.Screen.MaxX - 60 - half);
            Center = MathUtil.Clamp(at?.X ?? row.Average(p => p.Pos.X), lo, hi);
            Lane = at != null ? MathUtil.Clamp(at.Lane + (at.Flat ? 22 : d.Front ? -8 : 2), 4, Shore.MaxLane - 10) : MathUtil.Clamp(row.Average(p => p.Lane), 8, Shore.MaxLane - 14);
            // Not in the middle of the igloo or the bridge: the whole row stays before it.
            if (ctx.Shore != null && d.Move == null && (d.At == null || d.At == "puddle")) for (double x = Center - half - 20; x <= Center + half + 20; x += 20) Lane = Math.Min(Lane, Wonders.Deepest(ctx.Shore.Place, x, ctx.Shore.Width));
            if (d.At == "balloon") Lane = Math.Min(Lane, Wonders.Deepest(ctx.Shore.Place, Center, ctx.Shore.Width));
            for (int i = 0; i < row.Count; i++) Parts.Add(new GatherPart(this, row[i], Center + i * d.Gap + (i > 0 ? d.LeadGap : 0) + (i >= (row.Count + 1) / 2 ? d.Split : 0) - half, i));
            until = d.Seconds;
            foreach (var f in d.Fx) Next[f] = Json.Num(Json.Get(f, "at")) ?? 0;
            cloud = Rng.Range(3.5, 5.5);
        }

        internal DesktopPet One(string who)
        {
            if (who != null && who.StartsWith("first:")) { foreach (string id in who.Substring(6).Split(',')) if (One(id) is DesktopPet p) return p; return Parts[0].Who; }
            if (who == "lead") return One(What.Lead);
            var rest = Parts.Where(p => p.Who.Info.Id != What.Lead).Select(p => p.Who).ToList();
            if (who == "rest") return rest.Count == 0 ? null : rest[rest.Count > 1 ? Rng.Source.Next(rest.Count) : 0];
            return Parts.Find(p => p.Who.Info.Id == who)?.Who;
        }

        /// <summary>The shared clock: run by whoever is first in the row.</summary>
        internal void Run(double dt, PetContext ctx)
        {
            if (!Together) { if (Parts.All(p => p.Ready)) { T = 0; foreach (GatherPart p in Parts) p.Who.Hush(); } return; }
            T += dt;
            World w = ctx.World;
            while (said < What.Say.Count && T >= double.Parse(What.Say[said][0], System.Globalization.CultureInfo.InvariantCulture))
            {
                string[] s = What.Say[said++];
                if (s[2].StartsWith("!")) { if (One(s[1]) is DesktopPet q) { string[] any = s[2].Substring(1).Split('|'); q.Hush(); q.Say(any[Rng.Source.Next(any.Length)], 3); } }
                else if (s[1] == "same" && same != null) foreach (GatherPart p in Parts) p.Who.Say(same, 2.2);
                else if (One(s[1]) is DesktopPet p) { p.Hush(); w.Voice.Speak(p, s[2]); }
            }
            foreach (var f in What.Fx)
            {
                if (T < Next[f]) continue;
                double? every = Json.Num(Json.Get(f, "every"));
                Next[f] = every.HasValue && T < What.Seconds - 1 ? Next[f] + every.Value : double.MaxValue;
                Effect(f, ctx);
            }
            if (What.Special == "coin") Coin(ctx);
            if (What.Special == "tussle") Tussle(ctx);
            if (What.Special == "castle") Castle(ctx);
            if (What.Special == "snowball" && T < What.Seconds - 3 && (throwIn -= dt) <= 0) Throw(ctx);
            if (T > until) { Over = Finished = true; Finish(ctx); }
        }

        private void Effect(Dictionary<string, object> f, PetContext ctx)
        {
            string kind = Json.Str(Json.Get(f, "kind")), on = Json.Str(Json.Get(f, "on"));
            double y = Json.Num(Json.Get(f, "y")) ?? 60, life = Json.Num(Json.Get(f, "life")) ?? 1, rise = Json.Num(Json.Get(f, "rise")) ?? 0, floor = Parts[0].Who.RestY(ctx);
            void Put(double x, double at) { if (kind == "splash") ctx.World.Effects.Add(new Effect { Kind = kind, X = x + Rng.Range(-14, 14), Y = at + y, Vx = Rng.Range(-50, 50), Vy = rise, Gravity = 330, Life = 0.7 }); else ctx.World.Puff(kind, x, at + y, rise > 0 ? Rng.Range(-12, 12) : 0, rise, life); }
            if (on == "all") foreach (GatherPart p in Parts) Put(p.Who.Pos.X, floor);
            else if (on == "reach") foreach (GatherPart p in Parts) Put(p.Who.Pos.X + (p.Who.FacingRight ? 26 : -26), floor);
            else if (on == "camera") Put(Center, floor - Lane * 0.7);                 // in front of them, nearer to us
            else if (on == "between") Put((Parts[0].Who.Pos.X + Parts[Parts.Count - 1].Who.Pos.X) / 2, floor);
            else if (on == "hand") { DesktopPet l = One("lead") ?? Parts[0].Who; Put(l.Pos.X + (l.FacingRight ? 34 : -34), floor); }
            else { DesktopPet p = on == "random" ? Parts[Rng.Source.Next(Parts.Count)].Who : One(on); if (p != null) Put(p.Pos.X, floor); }
        }

        private void Castle(PetContext ctx)
        {
            if (Wrecked || T < 13.6) return;
            Wrecked = true;
            bool papa = One(Family.Papa) != null; double floor = Parts[0].Who.RestY(ctx);
            for (int i = 0; i < 12; i++) ctx.World.Effects.Add(new Effect { Kind = papa ? "dust" : "splash", X = Center + Rng.Range(-40, 40), Y = floor + Rng.Range(4, 40), Vx = Rng.Range(-60, 60), Vy = Rng.Range(30, 120), Gravity = 260, Life = 0.8 });
            foreach (GatherPart p in Parts) p.Who.Hush();
            if (papa) One(Family.Papa).Say("Oops! It was like that when I got here.", 4);
            DesktopPet o = Parts.Select(p => p.Who).FirstOrDefault(p => p.Info.Id != Family.Papa); o?.Say(papa ? "PAPAAA!" : "Noooo! The WAVE!", 3);
        }

        private void Throw(PetContext ctx)
        {
            throwIn = Rng.Range(0.35, 0.8);
            int half = (Parts.Count + 1) / 2, i = Rng.Source.Next(Parts.Count);
            GatherPart from = Parts[i], to = i < half ? Parts[half + Rng.Source.Next(Parts.Count - half)] : Parts[Rng.Source.Next(half)];
            from.Arm = T; double x = from.Who.Pos.X + (i < half ? 24 : -24), fly = 0.7;
            ctx.World.Effects.Add(new Effect { Kind = "snowball", X = x, Y = from.Who.RestY(ctx) + 62, Vx = (to.Who.Pos.X - x) / fly, Vy = 190, Gravity = 543, Life = fly });
            to.Hit = T + fly;
        }

        private void Coin(PetContext ctx)
        {
            DesktopPet a = One("lead");
            double hand = Parts.Count > 1 ? Center : a.Pos.X + (a.FacingRight ? 30 : -30), floor = a.RestY(ctx);
            if (Heads == null && T > 1.7) { Heads = Rng.Bool(); ctx.World.Effects.Add(new Effect { Kind = "coin", X = hand, Y = floor + 62, Vy = 190, Gravity = 230, Life = 1.7 }); }
            if (Heads != null && cloud > 0 && T > 3.35)
            {
                cloud = 0;
                ctx.World.Puff(Heads.Value ? "coin_heads" : "coin_tails", hand, floor + 56, 0, 0, 5.5);
                for (int i = 0; i < 5; i++) ctx.World.Puff("sparkle", hand + Rng.Range(-18, 18), floor + 56 + Rng.Range(-16, 16), 0, 0, 0.7);
                a.Hush(); a.Say(Heads.Value ? "It's HEADS!" : "It's TAILS!", 5);
            }
        }

        private void Tussle(PetContext ctx)
        {
            bool now = T > 5.2 && T < 5.2 + cloud;
            if (now && !Fighting)
            {
                foreach (GatherPart p in Parts) p.Who.Hush();
                ctx.World.Effects.Add(new Effect { Kind = "tussle", X = Center, Y = Parts[0].Who.RestY(ctx) + 44, Life = cloud });
                until = 5.2 + cloud + 4.2;
            }
            if (!now && Fighting)
            {
                DesktopPet a = One("lead"), b = One("rest"); bool won = Rng.Bool();
                ctx.World.Voice.Speak(a, won ? "tussle_won" : "tussle_lost"); ctx.World.Voice.Speak(b, won ? "tussle_lost" : "tussle_won");
            }
            if (now && Rng.Chance(0.12)) ctx.World.Puff(Rng.Chance(0.4) ? "sparkle" : "dust", Center + Rng.Range(-80, 80), Parts[0].Who.RestY(ctx) + Rng.Range(4, 96), Rng.Range(-40, 40), Rng.Range(10, 50), 0.6);
            Fighting = now;
        }

        private void Finish(PetContext ctx)
        {
            var pets = ctx.Pets as IList<DesktopPet> ?? ctx.Pets.ToList();
            // An argument that a coin has to settle; a fight that Mama heard.
            if (What.Then != null) after = () => Family.Start(What.Then, ctx, pets);
            else if (What.Special == "tussle" && Rng.Chance(0.45)) { DesktopPet a = One("lead"); after = () => Family.Anger(ctx, pets, a); }
        }
        private Action after;
        private int left;
        /// <summary>When the last of them has stopped, what comes of it.</summary>
        internal void Stopped() { if (++left == Parts.Count && after != null) { Action a = after; after = null; a(); } }
    }

    public sealed class GatherPart : Errand
    {
        public readonly GatherPlan Plan;
        public readonly DesktopPet Who;
        private readonly double x;
        private readonly int place;
        internal bool Ready;
        internal double Arm = -9, Hit = -9;
        internal GatherPart(GatherPlan plan, DesktopPet who, double x, int place) { Plan = plan; Who = who; this.x = x; this.place = place; Kind = "family"; Priority = 4; }
        public override PetActivity Activity => Plan.Together ? PetActivity.Sitting : PetActivity.Coming;
        public override bool Hides => Plan.Fighting;

        private string ClipNow()
        {
            var c = Plan.What.Clips;
            if (!c.TryGetValue(Who.Info.Id, out var list) && !c.TryGetValue(Who.Info.Id == Plan.What.Lead ? "lead" : "rest", out list) && !c.TryGetValue("all", out list)) return "idle";
            string now = "idle";
            foreach (var kv in list) if (Plan.T >= kv.Key) now = kv.Value;
            return now;
        }

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt;
            if (!Plan.Over && (ctx.Shore != null && ctx.Shore.Flood > 0.02 || ctx.World.PartyOn || !Plan.Together && T > 34 || T > 0.1 && Plan.Parts.Exists(o => o != this && (o.Who.Done || o.Who.Errand != o)))) Plan.Over = true;
            if (Plan.Over) return false;
            double lane = Plan.Lane - (p.Info.Id == Plan.What.Middle ? 1.5 : 0) - (Plan.What.Special == null && Plan.What.Key == "selfie" && p.Info.Id == Plan.What.Lead ? -1.5 : 0);
            if (p.HasLane) { p.LaneTarget = lane; p.Lane += MathUtil.Clamp(lane - p.Lane, -60 * dt, 60 * dt); }
            if (!Plan.Together)
            {
                p.Show("walk");
                Ready = p.MoveTo(x, Plan.What.At != null ? 120 : 85, dt, ctx, 2) && (!p.HasLane || Math.Abs(p.Lane - lane) < 2);
                if (Ready) { p.Show("idle"); p.FacingRight = x < Plan.Center - 1 || Math.Abs(x - Plan.Center) < 1; }
                Stand(p, ctx);
                if (place == 0) Plan.Run(dt, ctx);
                return true;
            }
            if (place == 0) Plan.Run(dt, ctx);
            if (Plan.Over) return false;
            double beat = ctx.World.Lights.Music.BeatAt(ctx.World.Now), hop = Math.Abs(Math.Sin(beat * Math.PI));
            DesktopPet lead = Plan.What.Lead == null ? null : Plan.One("lead");
            p.FacingRight = Plan.What.Face == "right" || (Plan.What.Face == "beat" ? ((int)Math.Floor(beat / 2) + place) % 2 == 0 : Plan.What.Face == "lead" && lead != null && lead != p ? lead.Pos.X > p.Pos.X : x < Plan.Center - 1 || Math.Abs(x - Plan.Center) < 1);
            string clip = ClipNow();
            double lift = Plan.What.Lift;
            if (Plan.What.Special == "snowball")
            {
                clip = Plan.T - Arm < 0.4 ? "pet" : Plan.T > Hit && Plan.T < Hit + 0.8 ? "laugh" : clip;
                if (Plan.T > Hit && Plan.T < Hit + 0.3) lift += 6;
                if (Plan.T >= Hit && Plan.T - dt < Hit) for (int i = 0; i < 5; i++) ctx.World.Puff("dust", p.Pos.X + Rng.Range(-14, 14), p.RestY(ctx) + Rng.Range(46, 76), Rng.Range(-30, 30), Rng.Range(4, 30), 0.6);
            }
            if (Plan.What.Special == "castle" && p.Info.Id == Family.Papa && Plan.T > 12 && Plan.T < 15.4)      // he can't help himself
            {
                double k = Math.Min(1, Math.Min(Plan.T - 12, 15.4 - Plan.T) / 1.0); clip = k < 1 ? "walk" : "laugh";
                p.Pos = new Vec(x + (Plan.Center - x) * k, p.Pos.Y); if (k >= 1) lift = Math.Abs(Math.Sin(Plan.T * 9)) * 16;
            }
            if (Plan.What.Move != null)
            {
                Moves.At m = Moves.Person(Plan.What.Move, place, Plan.Parts.Count, Plan.T, Plan.What.Seconds, Plan.Center, ctx.Screen.MaxX);
                p.Pos = new Vec(x + (Plan.Center + m.X - x) * m.K, p.Pos.Y); lift += m.Y * m.K; if (p.HasLane) p.Lane = p.LaneTarget = lane + m.Lane * m.K; if (m.Right.HasValue && m.K > 0.5) p.FacingRight = m.Right.Value;
            }
            if (Plan.What.Move == "bridge" && Moves.Person("bridge", place, 2, Plan.T, Plan.What.Seconds, 0, 0).Walk) clip = "walk";
            p.Show(clip, clip == "hug" || clip == "smile" ? "laugh" : "idle");
            Stand(p, ctx, lift + (Plan.What.Hop > 0 ? (place % 2 == 0 ? hop : 1 - hop) * Plan.What.Hop : 0));
            return true;
        }

        public override void End(DesktopPet p, PetContext ctx) => Plan.Stopped();
    }

    /// <summary>Mama, with the velna: she goes for whoever is nearest, they run, and she never quite gets anyone. The dogs are safe, always.</summary>
    public sealed class Rage : Errand
    {
        public const double Reach = 230;
        private readonly IList<DesktopPet> pets;
        private DesktopPet target;
        private double swing = -1, dogRest = 0, patting = -1, lineRest = 3;
        private bool calm;
        public bool Swinging => swing >= 0;
        public Rage(IList<DesktopPet> pets, DesktopPet first) { this.pets = pets; target = first; Kind = "rage"; Priority = 5; EndsOnClick = false; }
        public override PetActivity Activity => PetActivity.Coming;
        public override void Clicked(DesktopPet p, PetContext ctx) { if (T < 12) T = 12; }          // a click calms her down

        private bool CanRun(DesktopPet o, DesktopPet me, PetContext ctx) =>
            o != me && !o.Done && !(o is DogPet) && !(o is AtlasPet) && !Shore.InWater(o) && !(o.Errand is Visit v && v.Indoors) && !(o.Errand is DeerRide) && !(o.Errand is Carrying) && (o.Errand is Dodge || Family.Ready(o, ctx, true) || o.Errand is GatherPart);

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            bool began = T == 0;
            T += dt;
            if (ctx.Shore != null && ctx.Shore.Flood > 0.02 || ctx.World.PartyOn) return false;
            World w = ctx.World;
            if (began) { p.Hush(); w.Voice.Speak(p, "rage"); }
            if (T < 1.5) { if (target != null) p.FacingRight = target.Pos.X > p.Pos.X; p.Show("swing"); Stand(p, ctx, Math.Abs(Math.Sin(T * 24)) * 3); return true; }
            if (T > 13)
            {
                if (!calm) { calm = true; p.Hush(); w.Voice.Speak(p, "rage_over"); w.Hearts(p.Pos.X, p.Pos.Y + 90, 4); }
                p.Show("smile"); Stand(p, ctx);
                return T < 16;
            }
            var near = pets.Where(o => CanRun(o, p, ctx) && Math.Abs(o.Pos.X - p.Pos.X) < Reach).OrderBy(o => Math.Abs(o.Pos.X - p.Pos.X)).ToList();
            foreach (DesktopPet o in near) if (!(o.Errand is Dodge)) { o.EndErrand(); o.Give(new Dodge(p)); }
            if (target == null || !CanRun(target, p, ctx) || Math.Abs(target.Pos.X - p.Pos.X) > Reach * 2.2 || Rng.Chance(dt * 0.25)) target = near.FirstOrDefault() ?? pets.Where(o => CanRun(o, p, ctx)).OrderBy(o => Math.Abs(o.Pos.X - p.Pos.X)).FirstOrDefault();

            // A doggie in the way: she melts for a second.
            dogRest -= dt;
            DesktopPet dog = patting > 0 || dogRest > 0 ? null : pets.FirstOrDefault(o => o is DogPet d && !d.Hidden && !o.Done && !Shore.InWater(o) && Math.Abs(o.Pos.X - p.Pos.X) < 46);
            if (dog != null) { patting = 1.9; dogRest = 7; p.FacingRight = dog.Pos.X > p.Pos.X; p.Hush(); w.Voice.Speak(p, "rage_dog"); w.Hearts(dog.Pos.X, dog.Pos.Y + 40, 4); }
            if ((patting -= dt) > 0) { p.Show("pet"); Stand(p, ctx); return true; }

            if (target == null) { p.Show("mad"); Stand(p, ctx); return true; }
            double dx = target.Pos.X - p.Pos.X;
            if (p.HasLane) { p.LaneTarget = target.Lane; p.Lane += MathUtil.Clamp(p.LaneTarget - p.Lane, -60 * dt, 60 * dt); }
            if (swing < 0 && Math.Abs(dx) < 60) { swing = 0; if (lineRest <= 0) { lineRest = 4; p.Hush(); w.Voice.Speak(p, "rage_swing"); } }
            lineRest -= dt;
            if (swing >= 0)
            {
                swing += dt; p.Show("swing"); p.FacingRight = dx > 0;
                if (swing > 0.18 && swing - dt <= 0.18)
                {
                    for (int i = 0; i < 4; i++) w.Puff("dust", p.Pos.X + (p.FacingRight ? 48 : -48) + Rng.Range(-8, 8), p.Pos.Y + Rng.Range(4, 40), Rng.Range(-20, 20), Rng.Range(8, 26), 0.6);
                    (target.Errand as Dodge)?.Jump();                       // missed!
                }
                if (swing > 0.42) swing = -1;
                Stand(p, ctx); return true;
            }
            p.Show("mad"); p.MoveTo(target.Pos.X, 150, dt, ctx, 30); Stand(p, ctx);
            return true;
        }
    }

    /// <summary>Away from Mama, whichever way there's room; cornered, over the top of her.</summary>
    public sealed class Dodge : Errand
    {
        private static readonly string[] Runs = { "run", "scurry", "hop", "belly_slide", "scoot", "waddle", "slither", "walk", "idle" };
        private readonly DesktopPet mama;
        private double way, jump = -1, turn;
        public Dodge(DesktopPet mama) { this.mama = mama; Kind = "flee"; Priority = 5; }
        public override PetActivity Activity => PetActivity.Fleeing;
        internal void Jump() { if (jump < 0) jump = 0; }

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            bool began = T == 0;
            T += dt; turn -= dt;
            if (!(mama.Errand is Rage r) || r.T > 13 || ctx.Shore != null && ctx.Shore.Flood > 0.02) return false;
            double d = p.Pos.X - mama.Pos.X, lo = ctx.Screen.MinX + 45, hi = ctx.Screen.MaxX - 45;
            if (began) { way = d >= 0 ? 1 : -1; if (p.Info.IsPerson) { p.Hush(); if (ctx.Pets.Count(o => o.SpeechLine != null && o.Errand is Dodge) < 2) ctx.World.Voice.Speak(p, "flee"); } else if (p.SpeechLine == null) p.Say("!!", 1.2); }
            if (turn <= 0 && (p.Pos.X <= lo && way < 0 || p.Pos.X >= hi && way > 0)) { way = -way; turn = 1.6; jump = 0; }      // nowhere left: over she goes
            else if (turn <= 0 && d * way < 0 && Math.Abs(d) > 60) way = -way;
            bool far = Math.Abs(d) > Rage.Reach * 1.3;
            p.FacingRight = far ? d < 0 : way > 0;
            if (far) p.Show("idle");
            else { p.Show(Runs); p.Pos = new Vec(MathUtil.Clamp(p.Pos.X + way * Math.Max(84, Math.Min(135, p.Info.RunSpeed * 1.02)) * (jump >= 0 ? 1.5 : 1) * dt, lo - 1, hi + 1), p.Pos.Y); }
            double up = 0;
            if (jump >= 0) { jump += dt / 0.5; if (jump >= 1) jump = -1; else up = Arc(jump, turn > 0 ? 70 : 34); }
            Stand(p, ctx, up);
            return true;
        }
    }

    /// <summary>Papa tiptoes up behind somebody. If it's Mama, that was a mistake.</summary>
    public sealed class Boo : Errand
    {
        private readonly DesktopPet them;
        private readonly IList<DesktopPet> pets;
        private double t;
        private int part;
        public Boo(DesktopPet them, IList<DesktopPet> pets) { this.them = them; this.pets = pets; Kind = "prank"; Priority = 4; }
        public override PetActivity Activity => part == 0 ? PetActivity.Walking : PetActivity.Coming;

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt; t += dt;
            if (them.Done || Shore.InWater(them) || them.Activity == PetActivity.Leaving || ctx.Shore != null && ctx.Shore.Flood > 0.02) return false;
            bool right = them.Pos.X > p.Pos.X;
            switch (part)
            {
                case 0:          // shhh
                    if (T > 20) return false;
                    if (T - dt <= 0) ctx.World.Voice.Speak(p, "prank");
                    if (p.HasLane) { p.LaneTarget = Math.Max(0, them.Lane - 1); p.Lane += MathUtil.Clamp(p.LaneTarget - p.Lane, -40 * dt, 40 * dt); }
                    p.Show("walk");
                    double behind = them.Pos.X + (right ? -1 : 1) * (them.Info.IsPerson ? 34 : 24 + them.WidthPt * 0.3);
                    if (p.MoveTo(behind, Math.Abs(behind - p.Pos.X) > 140 ? 95 : 46, dt, ctx, 4)) { part = 1; t = 0; p.FacingRight = right; }      // hurries over, tiptoes the last bit
                    Stand(p, ctx);
                    return true;
                case 1:
                    p.Show("idle"); Stand(p, ctx);
                    if (t < 0.7) return true;
                    part = 2; t = 0; p.Hush(); p.Say("BOO!!", 1.2);
                    if (them.Errand != null && them.Errand.Priority < 5) them.EndErrand();
                    them.Hop();
                    for (int i = 0; i < 16; i++) ctx.World.Effects.Add(new Effect { Kind = "confetti", X = them.Pos.X + Rng.Range(-14, 14), Y = them.Pos.Y + 70, Vx = Rng.Range(-70, 70), Vy = Rng.Range(60, 150), Gravity = 190, Life = 1.6, Hue = Rng.Source.Next(5) });
                    if (them.Info.IsPerson) { them.Hush(); ctx.World.Voice.Speak(them, "pranked"); } else them.Say("!!", 1.5);
                    return true;
                default:
                    p.Show("laugh"); Stand(p, ctx);
                    if (t > 1.5 && t - dt <= 1.5)
                    {
                        if (them.Info.Id == Family.Mama) { p.Hush(); ctx.World.Voice.Speak(p, "flee"); } else ctx.World.Voice.Speak(p, "prank_won");
                    }
                    return t < (them.Info.Id == Family.Mama ? 1.9 : 4);
            }
        }
        public override void End(DesktopPet p, PetContext ctx) { if (part == 2 && them.Info.Id == Family.Mama && t > 1.5) Family.Anger(ctx, pets, p); }
    }

    /// <summary>Waving at the bus.</summary>
    public sealed class Wave : Errand
    {
        private readonly double x, secs, say;
        private readonly string line;
        public Wave(double x, double secs, double say, string line = "bus_wave") { this.line = line; this.x = x; this.secs = secs; this.say = say; Kind = "wave"; Priority = 4; }
        public override PetActivity Activity => PetActivity.Sitting;
        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            T += dt; p.FacingRight = x > p.Pos.X; p.Show("laugh"); Stand(p, ctx);
            if (T > say && T - dt <= say) { p.Hush(); ctx.World.Voice.Speak(p, line); }
            return T < secs;
        }
    }
}
