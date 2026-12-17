using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>Who each animal is, in words: what it says and when, and who its best friend is.
    /// All of it comes from Art/personality.json, so it can be rewritten without touching the code.</summary>
    public sealed class Persona
    {
        public string Friend;
        public double Chatty = 0.5;
        public readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>();
    }

    /// <summary>
    /// Gives the animals something to say: hello when they come out, remarks now and then, good night, first snow,
    /// thanks for a treat, little conversations with each other, visits to their best friend, and things they
    /// looked up online (see <see cref="Feeds"/>). Never two speaking over each other, and quiet while they sleep.
    /// </summary>
    public sealed class Personality
    {
        public const string ChattySetting = "chatty";
        public static readonly string[] ChattyOptions = { "Quiet", "Sometimes", "Chatty" };

        public static readonly Dictionary<string, Persona> All = new Dictionary<string, Persona>();
        public static readonly List<string[][]> Talks = new List<string[][]>();

        /// <summary>An extra button: says a line, or some lines in turn, or is a timer ('tricks' in personality.json).</summary>
        public sealed class Trick
        {
            public string Key, Title, Hint, Start, End, Stop;
            public string[] Lines = new string[0];
            public List<KeyValuePair<string, double>> Steps = new List<KeyValuePair<string, double>>();
            public double Minutes;
            public bool Again, Hearts, Hush;
        }
        public static readonly Dictionary<string, List<Trick>> Tricks = new Dictionary<string, List<Trick>>();
        public const string TrickPrefix = "trick:";

        private static void LoadTricks(Dictionary<string, object> all)
        {
            Tricks.Clear();
            if (all == null) return;
            foreach (var kv in all)
            {
                var list = Tricks[kv.Key] = new List<Trick>();
                foreach (object o in Json.Arr(kv.Value) ?? new List<object>())
                {
                    var d = Json.Obj(o);
                    var t = new Trick
                    {
                        Key = Json.Str(Json.Get(d, "key")), Title = Json.Str(Json.Get(d, "title")), Hint = Json.Str(Json.Get(d, "hint")), Start = Json.Str(Json.Get(d, "start")), End = Json.Str(Json.Get(d, "end")), Stop = Json.Str(Json.Get(d, "stop")),
                        Minutes = Json.Num(Json.Get(d, "minutes")) ?? 0, Again = Json.Bool(Json.Get(d, "repeat")) ?? false, Hearts = Json.Bool(Json.Get(d, "hearts")) ?? false, Hush = Json.Bool(Json.Get(d, "hush")) ?? false,
                    };
                    if (Json.Arr(Json.Get(d, "lines")) is List<object> l) t.Lines = l.OfType<string>().ToArray();
                    foreach (object s in Json.Arr(Json.Get(d, "steps")) ?? new List<object>()) if (Json.Arr(s) is List<object> a && a.Count == 2) t.Steps.Add(new KeyValuePair<string, double>(a[0] as string, Json.Num(a[1]) ?? 3));
                    list.Add(t);
                }
            }
        }

        private string stepsFor; private Queue<KeyValuePair<string, double>> steps; private double stepT;
        private sealed class Timer { public Trick Trick; public double Left; }
        private readonly Dictionary<string, Timer> timers = new Dictionary<string, Timer>();

        /// <summary>Runs one of its extra buttons. `today`: for the Christmas countdown.</summary>
        public bool RunTrick(DesktopPet p, string key, DateTime today)
        {
            string id = p.Info.Id;
            Trick t = Tricks.TryGetValue(id, out var list) ? list.Find(x => x.Key == key) : null;
            if (t == null) return false;
            if (t.Minutes > 0)
            {
                string line = timers.ContainsKey(id) ? t.Stop : t.Start;
                if (!timers.Remove(id)) timers[id] = new Timer { Trick = t, Left = t.Minutes * 60 };
                p.Say(line, SecondsFor(line));
            }
            else if (t.Steps.Count > 0) { stepsFor = id; steps = new Queue<KeyValuePair<string, double>>(t.Steps); stepT = 0; }
            else if (t.Lines.Length > 0)
            {
                last.TryGetValue(id + key, out string before);
                var fresh = t.Lines.Length > 1 ? t.Lines.Where(l => l != before).ToArray() : t.Lines;
                string line = last[id + key] = fresh[Rng.Source.Next(fresh.Length)];
                DateTime x = new DateTime(today.Year, 12, 25);
                if (x < today.Date) x = x.AddYears(1);
                int days = (x - today.Date).Days;
                line = line.Replace("{christmas}", days == 0 ? "It's CHRISTMAS TODAY" : days == 1 ? "ONE more sleep" : days + " more sleeps");
                p.Say(line, SecondsFor(line) + 1);
            }
            hush = Math.Max(hush, 8);
            return true;
        }

        private void UpdateTricks(double dt, IList<DesktopPet> pets)
        {
            if (steps != null && (stepT -= dt) <= 0)
            {
                DesktopPet p = pets.FirstOrDefault(o => o.Info.Id == stepsFor && !o.Done);
                if (p == null || steps.Count == 0) steps = null;
                else { var n = steps.Dequeue(); p.Say(n.Key, n.Value); stepT = n.Value + 0.15; }
            }
            if (steps != null) hush = Math.Max(hush, 3);
            foreach (var kv in timers.ToList())
            {
                if ((kv.Value.Left -= dt) > 0) continue;
                DesktopPet p = pets.FirstOrDefault(o => o.Info.Id == kv.Key && !o.Done);
                if (p == null) { kv.Value.Left = 1; continue; }
                p.Say(kv.Value.Trick.End, 14); hush = Math.Max(hush, 15);
                if (kv.Value.Trick.Again) kv.Value.Left = kv.Value.Trick.Minutes * 60; else timers.Remove(kv.Key);
            }
        }

        public static void Load(string json)
        {
            All.Clear(); Talks.Clear(); LoadTricks(Json.Obj(Json.Get(Json.Obj(Json.TryParse(json ?? "")), "tricks")));
            var root = Json.Obj(Json.TryParse(json ?? ""));
            var animals = Json.Obj(Json.Get(root, "animals"));
            if (animals == null) return;
            foreach (var kv in animals)
            {
                var d = Json.Obj(kv.Value);
                if (d == null) continue;
                var p = new Persona { Friend = Json.Str(Json.Get(d, "friend")), Chatty = Json.Num(Json.Get(d, "chatty")) ?? 0.5 };
                foreach (var l in d) if (Json.Arr(l.Value) is List<object> list) p.Lines[l.Key] = list.OfType<string>().ToArray();
                All[kv.Key] = p;
            }
            foreach (object t in Json.Arr(Json.Get(root, "talks")) ?? new List<object>())
            {
                var lines = (Json.Arr(t) ?? new List<object>()).OfType<string>().Where(s => s.Contains(": "))
                    .Select(s => new[] { s.Substring(0, s.IndexOf(": ", StringComparison.Ordinal)), s.Substring(s.IndexOf(": ", StringComparison.Ordinal) + 2) }).ToArray();
                if (lines.Length > 1) Talks.Add(lines);
            }
        }

        /// <summary>How talkative she set this animal: 0 (quiet) to 2.</summary>
        public Func<string, string> Setting = id => "Sometimes";
        public Feeds Feeds;

        /// <summary>Average seconds between remarks (all the animals together) and between conversations.</summary>
        public double RemarkEvery = 80, TalkEvery = 240, VisitEvery = 300;

        private readonly HashSet<DesktopPet> greeted = new HashSet<DesktopPet>();
        private readonly Dictionary<string, string> last = new Dictionary<string, string>();
        private double hush = 6;      // seconds until anyone may speak
        private bool wasNight, wasSnowing, started;
        private string[][] talk; private int talkAt; private double talkT;

        public bool Talking => talk != null;

        private double Level(string id)
        {
            string s = Setting(id);
            return s == "Quiet" ? 0 : s == "Chatty" ? 2 : 1;
        }

        private static bool Awake(DesktopPet p) => !p.Done && p.Activity != PetActivity.Sleeping && p.Activity != PetActivity.Leaving && p.Activity != PetActivity.Arriving
            && p.Activity != PetActivity.Fleeing && p.SpeechLine == null && !(p is AtlasPet a && a.SpeechText != null) && !(p.Errand is Parade);

        public static double SecondsFor(string line) => Math.Max(2.2, Math.Min(11, 1.2 + (line ?? "").Length * 0.055));

        // Lines that aren't in the app's files: they come out of the cottage when it's unlocked (CottagePack.Lines).
        private static readonly Dictionary<string, string[]> own = new Dictionary<string, string[]>();
        private static readonly Dictionary<string, Queue<string>> bags = new Dictionary<string, Queue<string>>();
        private static readonly Dictionary<string, string> lastOwn = new Dictionary<string, string>();
        public static void SetOwn(string id, IEnumerable<string> lines)
        {
            string[] l = lines?.Distinct().ToArray() ?? new string[0];
            if (l.Length > 0) own[id] = l; else own.Remove(id);
            bags.Remove(id);
        }
        /// <summary>The next of them, in a shuffled order that goes through every one before it starts again. Null if there are none.</summary>
        public static string NextOwn(string id)
        {
            if (!own.TryGetValue(id, out string[] lines)) return null;
            if (!bags.TryGetValue(id, out Queue<string> bag) || bag.Count == 0)
            {
                var next = lines.OrderBy(_ => Rng.Source.Next()).ToList();
                if (next.Count > 1 && lastOwn.TryGetValue(id, out string before) && next[0] == before) { next.RemoveAt(0); next.Add(before); }
                bags[id] = bag = new Queue<string>(next);
            }
            return lastOwn[id] = bag.Dequeue();
        }

        private string Pick(string id, string kind)
        {
            if (kind == "idle" && Rng.Chance(0.75) && NextOwn(id) is string mine) return mine;
            if (!All.TryGetValue(id, out Persona p) || !p.Lines.TryGetValue(kind, out string[] lines) || lines.Length == 0) return null;
            last.TryGetValue(id + kind, out string before);
            var fresh = lines.Length > 1 ? lines.Where(l => l != before).ToArray() : lines;
            return last[id + kind] = fresh[Rng.Source.Next(fresh.Length)];
        }

        /// <summary>The animal says one of its lines of this kind (hello, idle, click, treat...). False if it has none.</summary>
        /// <summary>In the middle of a conversation, or being quiet while she studies.</summary>
        public bool Busy => talk != null || timers.Values.Any(t => t.Trick.Hush);

        public bool Speak(DesktopPet p, string kind)
        {
            if (Level(p.Info.Id) == 0) return false;
            string line = Pick(p.Info.Id, kind);
            if (line == null) return false;
            double secs = SecondsFor(line);
            p.Say(line, secs);
            hush = Math.Max(hush, secs + 3);
            return true;
        }

        /// <summary>She clicked it. (The dogs and Atlas have their own answers.)</summary>
        public void Clicked(DesktopPet p) { if (!(p is DogPet) && !(p is AtlasPet) && p.SpeechLine == null && Rng.Chance(0.6)) Speak(p, "click"); }

        /// <summary>It finished a treat.</summary>
        public void Ate(DesktopPet p) { if (Rng.Chance(0.7)) Speak(p, "treat"); }

        /// <summary>Tells her something it found online (or one of its own remarks if there's nothing yet).</summary>
        public bool TellFound(DesktopPet p)
        {
            if (NextOwn(p.Info.Id) is string mine) { p.Say(mine, SecondsFor(mine)); hush = Math.Max(hush, SecondsFor(mine) + 3); return true; }
            Fact f = p.Info.Id == "sprout" && Forecast?.Say() is string w ? new Fact { Text = w, LeadIn = "Frog forecast:" } : Feeds?.Take(p.Info.Id);
            if (f == null) { string own = Pick(p.Info.Id, "idle"); if (own == null) return false; p.Say(own, SecondsFor(own)); return true; }
            double secs = SecondsFor(f.Text) + 2;
            p.Say(f.Text, secs, f.LeadIn);
            hush = Math.Max(hush, secs + 4);
            return true;
        }

        private Weather Forecast;
        public void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            if (All.Count == 0) return;
            World w = ctx.World;
            Forecast = w.Outside;
            hush -= dt;
            UpdateTricks(dt, pets);
            if (talk == null && timers.Values.Any(t => t.Trick.Hush)) return;      // quiet, she's studying
            greeted.RemoveWhere(p => p.Done);

            if (Conversation(dt, ctx, pets)) return;
            if (!started) { started = true; wasNight = w.IsNight; wasSnowing = w.Snowing; }
            if (hush > 0 || w.PartyOn) return;

            // Just arrived.
            foreach (DesktopPet p in pets)
                if (!greeted.Contains(p) && Visible(p, ctx) && Awake(p)) { greeted.Add(p); if (Rng.Chance(0.75) && Speak(p, "hello")) return; }

            // The sky changed.
            string mood = w.IsNight != wasNight ? (w.IsNight ? "night" : "morning") : w.Snowing && !wasSnowing ? "snow" : null;
            wasNight = w.IsNight; wasSnowing = w.Snowing;
            if (mood != null && One(ctx, pets) is DesktopPet m) { Speak(m, mood); return; }

            if (Rng.Chance(dt / TalkEvery)) StartTalk(ctx, pets);
            if (Rng.Chance(dt / VisitEvery)) VisitFriend(ctx, pets);
            double out_ = pets.Count(p => Level(p.Info.Id) > 0);
            if (out_ == 0 || !Rng.Chance(dt / RemarkEvery * Math.Min(1.6, 0.6 + out_ * 0.2))) return;
            DesktopPet who = One(ctx, pets);
            if (who == null) return;
            if (!(who is AtlasPet) && (Feeds != null && Feeds.Has(who.Info.Id) || Forecast != null && who.Info.Id == "sprout") && Rng.Chance(0.3)) { TellFound(who); return; }
            if (who is DogPet) return;      // they bark when they feel like it (their own sliders)
            Speak(who, w.Snowing && Rng.Chance(0.4) ? "snow" : w.IsNight && Rng.Chance(0.3) ? "night" : "idle");
        }

        private static bool Visible(DesktopPet p, PetContext ctx) => ctx.Shore == null || ctx.Shore.Flood < 0.5 || Shore.InWater(p);

        private DesktopPet One(PetContext ctx, IList<DesktopPet> pets)
        {
            double total = 0; var can = new List<DesktopPet>();
            foreach (DesktopPet p in pets) if (Awake(p) && Visible(p, ctx) && Weight(p) > 0) { can.Add(p); total += Weight(p); }
            double r = Rng.Range(0, 1) * total;
            foreach (DesktopPet p in can) if ((r -= Weight(p)) <= 0) return p;
            return can.Count > 0 ? can[can.Count - 1] : null;
        }
        private double Weight(DesktopPet p) => (All.TryGetValue(p.Info.Id, out Persona a) ? a.Chatty : 0) * Level(p.Info.Id);

        // ---------- Conversations ----------

        /// <summary>Starts a little conversation between animals that are out. False if nobody fits.</summary>
        public bool StartTalk(PetContext ctx, IList<DesktopPet> pets)
        {
            var can = Talks.Where(t => t.All(l => pets.Any(p => p.Info.Id == l[0] && Awake(p) && Visible(p, ctx) && !p.Busy && Level(l[0]) > 0))).ToList();
            if (can.Count == 0) return false;
            talk = can[Rng.Source.Next(can.Count)]; talkAt = 0; talkT = 0.5;
            return true;
        }

        private bool Conversation(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            if (talk == null) return false;
            if ((talkT -= dt) > 0) return true;
            if (talkAt >= talk.Length) { talk = null; hush = 8; return false; }
            string id = talk[talkAt][0], line = talk[talkAt][1];
            DesktopPet speaker = pets.FirstOrDefault(p => p.Info.Id == id && !p.Done && p.Activity != PetActivity.Leaving);
            if (speaker == null || speaker.Activity == PetActivity.Sleeping || !Visible(speaker, ctx)) { talk = null; hush = 5; return false; }
            DesktopPet other = pets.FirstOrDefault(p => p.Info.Id != id && talk.Any(l => l[0] == p.Info.Id));
            if (other != null && speaker.Errand == null && speaker.Activity == PetActivity.Idle) speaker.FacingRight = other.Pos.X > speaker.Pos.X;
            double secs = SecondsFor(line);
            speaker.Say(line, secs);
            talkT = secs + 0.35; talkAt++;
            return true;
        }

        /// <summary>Someone strolls over to sit with their best friend for a bit.</summary>
        public bool VisitFriend(PetContext ctx, IList<DesktopPet> pets)
        {
            if (ctx.World.IsNight || ctx.World.Snowing) return false;
            var pairs = new List<KeyValuePair<DesktopPet, DesktopPet>>();
            foreach (DesktopPet p in pets)
            {
                if (p is AtlasPet || p.Swims || Shore.InWater(p) || !All.TryGetValue(p.Info.Id, out Persona a) || p.Errand != null || !Director.Free(p, ctx)) continue;
                DesktopPet f = pets.FirstOrDefault(o => o.Info.Id == a.Friend && !o.Done && !o.Swims && !(o is AtlasPet) && !Shore.InWater(o) && Director.Free(o, ctx, 9));
                if (f != null && (p.Activity == PetActivity.Idle || p.Activity == PetActivity.Walking || p.Activity == PetActivity.Sitting)) pairs.Add(new KeyValuePair<DesktopPet, DesktopPet>(p, f));
            }
            if (pairs.Count == 0) return false;
            var pick = pairs[Rng.Source.Next(pairs.Count)];
            double side = pick.Key.Pos.X < pick.Value.Pos.X ? -1 : 1, gap = (pick.Key.WidthPt + pick.Value.WidthPt) * 0.36;
            double x = MathUtil.Clamp(pick.Value.Pos.X + side * gap, ctx.Screen.MinX + 40, ctx.Screen.MaxX - 40);
            pick.Key.Give(new Visit { Kind = "friend", Priority = 1, X = x, Clips = new[] { "sit", "loaf", "lounge", "idle" }, Duration = Rng.Range(8, 18), Face = true, FaceRight = side < 0 });
            return true;
        }
    }

    /// <summary>One online service an animal gets things from (an entry in Art/feeds.json).</summary>
    public sealed class Feed
    {
        public string Id, Pet, Url, Say, Lead, From;
        public double Hours = 24;
        public int Count = 1;
        public bool On = true, Keep = true;
    }

    /// <summary>
    /// Things the animals look up online, all set up in Art/feeds.json: which animal, which address, and which part of
    /// the reply to say. Replies are kept (a few per service) so there's something to say offline, filtered like
    /// Atlas's facts, and asked for rarely. No code is needed to add a service.
    /// </summary>
    public sealed class Feeds
    {
        public const int KeepMax = 12, MaxLength = FunFacts.MaxLength;
        public static readonly List<Feed> All = new List<Feed>();

        public static void Load(string json)
        {
            All.Clear();
            foreach (object o in Json.Arr(Json.Get(Json.Obj(Json.TryParse(json ?? "")), "feeds")) ?? new List<object>())
            {
                var d = Json.Obj(o);
                var f = new Feed
                {
                    Id = Json.Str(Json.Get(d, "id")), Pet = Json.Str(Json.Get(d, "pet")), Url = Json.Str(Json.Get(d, "url")), Say = Json.Str(Json.Get(d, "say")),
                    Lead = Json.Str(Json.Get(d, "lead")), From = Json.Str(Json.Get(d, "from")), Hours = Json.Num(Json.Get(d, "hours")) ?? 24,
                    Count = (int)(Json.Num(Json.Get(d, "count")) ?? 1), On = Json.Bool(Json.Get(d, "on")) ?? true, Keep = Json.Bool(Json.Get(d, "keep")) ?? true,
                };
                if (f.Id != null && f.Pet != null && f.Say != null && f.Url != null && f.Url.StartsWith("https://")) All.Add(f);
            }
        }

        /// <summary>Is any service switched on for this animal?</summary>
        public static bool For(string pet) => All.Any(f => f.On && f.Pet == pet);

        private readonly Dictionary<string, object> store;      // AppState.SettingsFor("feeds")
        public Feeds(Dictionary<string, object> store) { this.store = store ?? new Dictionary<string, object>(); }

        private List<object> Kept(string id)
        {
            if (store.TryGetValue(id, out object v) && v is List<object> l) return l;
            var made = new List<object>(); store[id] = made; return made;
        }
        private static DateTime When(object v) =>
            v is string s && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime t) ? t : DateTime.MinValue;

        public bool Has(string pet) => All.Any(f => f.On && f.Pet == pet && Kept(f.Id).Count > 0);

        /// <summary>The next thing for this animal to say, or null if nothing's been fetched.</summary>
        public Fact Take(string pet)
        {
            var can = All.Where(f => f.On && f.Pet == pet && Kept(f.Id).Count > 0).ToList();
            if (can.Count == 0) return null;
            Feed pick = can[Rng.Source.Next(can.Count)];
            var kept = Kept(pick.Id);
            string text = kept[0] as string;
            kept.RemoveAt(0);
            if (pick.Keep) kept.Add(text);      // goes to the back, so there's always something offline
            return new Fact { Text = text, LeadIn = pick.Lead, Source = pick.Id };
        }

        /// <summary>A service that's due to be asked again for one of these animals (or null).</summary>
        public Feed Due(IEnumerable<string> petsOut, DateTime utcNow)
        {
            var out_ = new HashSet<string>(petsOut);
            return All.Find(f => f.On && out_.Contains(f.Pet) && utcNow - When(store.TryGetValue(f.Id + "At", out object v) ? v : null) > TimeSpan.FromHours(f.Hours));
        }

        /// <summary>Asks one service (safe on a background thread; changes nothing).</summary>
        public static async Task<List<string>> Fetch(Feed f)
        {
            var got = new List<string>();
            var headers = new Dictionary<string, string> { ["User-Agent"] = "ArpitasAnimals/1.0 (https://github.com/manavsharmacs-dev/ArpitasAnimals)", ["Accept"] = "application/json" };
            for (int i = 0; i < Math.Max(1, Math.Min(5, f.Count)); i++)
            {
                string line = Fill(f.Say, await Http.Get(f.Url, headers));
                if (line != null && !got.Contains(line)) got.Add(line);
            }
            return got;
        }

        /// <summary>Stores what came back. Nothing (offline): tries again in half an hour.</summary>
        public void Accept(Feed f, List<string> got, DateTime utcNow)
        {
            if (got.Count == 0) { store[f.Id + "At"] = utcNow.AddHours(-f.Hours).AddMinutes(30).ToString("o", CultureInfo.InvariantCulture); return; }
            store[f.Id + "At"] = utcNow.ToString("o", CultureInfo.InvariantCulture);
            var kept = Kept(f.Id);
            if (!f.Keep) kept.Clear();
            foreach (string g in got) if (!kept.Contains(g)) kept.Insert(0, g);
            while (kept.Count > KeepMax) kept.RemoveAt(kept.Count - 1);
        }

        /// <summary>Puts the reply's fields into the line: "{results.0.title}". Null if a field is missing or it isn't cheerful.</summary>
        public static string Fill(string say, string json)
        {
            object root = Json.TryParse(json ?? "");
            if (root == null) return null;
            bool ok = true;
            string line = Regex.Replace(say, @"\{([^}]+)\}", m =>
            {
                object o = root;
                foreach (string part in m.Groups[1].Value.Split('.'))
                    o = Json.Arr(o) is List<object> l ? (int.TryParse(part, out int i) && i < l.Count ? l[i] : null) : Json.Get(Json.Obj(o), part);
                if (o is string s && s.Trim().Length > 0) return s.Trim();
                if (o is double n) return Math.Round(n).ToString(CultureInfo.InvariantCulture);
                ok = false; return "";
            });
            line = Regex.Replace(line, @"\s+", " ").Replace("’", "'").Trim();
            return ok && line.Length > 2 && line.Length <= MaxLength && FunFacts.IsGentle(line) ? line : null;
        }
    }

    /// <summary>The extra looks every animal has on top of its own palettes (Art/skins.json).</summary>
    public static class Looks
    {
        public static readonly Dictionary<string, List<string>> Extra = new Dictionary<string, List<string>>();

        /// <summary>All the looks of an animal, its own colours ("default") first.</summary>
        public static List<string> Of(string id)
        {
            var all = new List<string> { "default" };
            CompanionSpec spec = Registry.Find(id);
            if (spec != null && spec.Implemented) foreach (string s in spec.Skins) if (!all.Contains(s)) all.Add(s);
            if (Extra.TryGetValue(id, out var more)) foreach (string s in more) if (!all.Contains(s)) all.Add(s);
            return all;
        }
    }
}
