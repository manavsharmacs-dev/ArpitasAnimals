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
    /// <summary>One fact ready to show: the line above it, and the fact itself.</summary>
    public sealed class Fact
    {
        public string LeadIn;
        public string Text;
        public string Source;   // "atlas", "owl", "onthisday", "trivia"
    }

    /// <summary>
    /// Where Atlas's facts come from, so he never runs out:
    ///  1. His own library (works offline; owl facts are his favourites).
    ///  2. Wikipedia's "on this day": people born and things that happened on today's date,
    ///     which changes every day of the year. Fetched once a day.
    ///  3. A free random-trivia service, a few at a time.
    /// Everything is filtered (nothing grim, nothing political, short enough for his bubble),
    /// remembered so it isn't repeated, and queued ahead of time so there's always one ready,
    /// even offline. Network use is tiny: a few small requests a day.
    /// </summary>
    public sealed class FunFacts
    {
        public const int SeenCap = 5000;
        public const int QueueLow = 6;
        public const int QueueCap = 40;
        public const int MaxLength = 190;

        private readonly Dictionary<string, object> store;   // AppState.SettingsFor("atlas")
        private readonly List<string> queue;                 // encoded "source|text"
        private readonly List<string> seen;                  // short hashes, oldest first
        private readonly HashSet<string> seenSet;

        public FunFacts(Dictionary<string, object> store)
        {
            this.store = store ?? new Dictionary<string, object>();
            queue = Strings("queue");
            seen = Strings("seen");
            seenSet = new HashSet<string>(seen);
        }

        public int Queued => queue.Count;
        public int SeenCount => seen.Count;
        public bool WantsMore => queue.Count < QueueLow;

        private List<string> Strings(string key)
        {
            var list = new List<string>();
            if (store.TryGetValue(key, out object v) && v is List<object> arr)
                foreach (object o in arr) if (o is string s) list.Add(s);
            store[key] = list.Cast<object>().ToList();
            return list;
        }

        private void Save()
        {
            store["queue"] = queue.Cast<object>().ToList();
            store["seen"] = seen.Cast<object>().ToList();
        }

        private int Counter
        {
            get => store.TryGetValue("count", out object v) && v is double d ? (int)d : 0;
            set => store["count"] = (double)value;
        }

        /// <summary>Today's date already fetched from "on this day" (e.g. "12-14").</summary>
        public string FetchedDay
        {
            get => store.TryGetValue("day", out object v) ? v as string : null;
            set => store["day"] = value;
        }

        // ================= Taking a fact =================

        /// <summary>Always returns a fact. Alternates between Atlas's own facts and new ones from
        /// online; if one side has run dry it uses the other, and if everything has been seen
        /// (only possible offline for a long time) it starts his library over.</summary>
        public Fact Next()
        {
            int n = Counter;
            Counter = n + 1;
            bool wantOnline = n % 2 == 1;

            Fact f = wantOnline ? FromQueue() ?? FromLibrary(n) : FromLibrary(n) ?? FromQueue();
            if (f == null)
            {
                // Offline for ages and every library fact seen: forget the library ones and go again.
                ForgetLibrary();
                f = FromLibrary(n);
            }
            Remember(f.Text);
            Save();
            f.LeadIn = LeadInFor(f, n);
            return f;
        }

        private Fact FromQueue()
        {
            while (queue.Count > 0)
            {
                string e = queue[0];
                queue.RemoveAt(0);
                int bar = e.IndexOf('|');
                string src = bar > 0 ? e.Substring(0, bar) : "trivia";
                string text = bar > 0 ? e.Substring(bar + 1) : e;
                if (!IsSeen(text)) return new Fact { Source = src, Text = text };
            }
            return null;
        }

        private Fact FromLibrary(int n)
        {
            // About a third of his own facts are owl facts, while he has unseen ones left.
            bool owl = n % 3 == 0;
            string pick = PickUnseen(owl ? FactLibrary.Owls : FactLibrary.General)
                       ?? PickUnseen(owl ? FactLibrary.General : FactLibrary.Owls);
            if (pick == null) return null;
            bool isOwl = Array.IndexOf(FactLibrary.Owls, pick) >= 0;
            return new Fact { Source = isOwl ? "owl" : "atlas", Text = pick };
        }

        private string PickUnseen(string[] list)
        {
            var fresh = list.Where(t => !IsSeen(t)).ToList();
            return fresh.Count == 0 ? null : fresh[Rng.Source.Next(fresh.Count)];
        }

        private void ForgetLibrary()
        {
            var lib = new HashSet<string>(FactLibrary.Owls.Concat(FactLibrary.General).Select(Hash));
            seen.RemoveAll(lib.Contains);
            seenSet.ExceptWith(lib);
        }

        private static string LeadInFor(Fact f, int n)
        {
            switch (f.Source)
            {
                case "owl": return n % 2 == 0 ? "Owl fact!" : "A fact about us owls:";
                case "onthisday": return "On this day...";
                default: return FactLibrary.LeadIns[Rng.Source.Next(FactLibrary.LeadIns.Length)];
            }
        }

        // ================= Remembering what's been said =================

        public bool IsSeen(string text) => seenSet.Contains(Hash(text));

        private void Remember(string text)
        {
            string h = Hash(text);
            if (!seenSet.Add(h)) return;
            seen.Add(h);
            if (seen.Count > SeenCap)
            {
                int drop = seen.Count - SeenCap;
                for (int i = 0; i < drop; i++) seenSet.Remove(seen[i]);
                seen.RemoveRange(0, drop);
            }
        }

        /// <summary>Short, stable fingerprint of a fact (ignores case, spaces and punctuation).</summary>
        public static string Hash(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in (text ?? "").ToLowerInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c);
            uint h = 2166136261;
            foreach (char c in sb.ToString()) { h ^= c; h *= 16777619; }
            uint h2 = 5381;
            foreach (char c in sb.ToString()) h2 = h2 * 33 + c;
            return h.ToString("x8") + (h2 & 0xFFFF).ToString("x4");
        }

        // ================= Getting more from online =================

        /// <summary>Adds facts fetched in the background (call on the UI thread).</summary>
        public int Accept(IEnumerable<Fact> facts, string fetchedDay = null)
        {
            int added = 0;
            var have = new HashSet<string>(queue.Select(e => Hash(e.Substring(e.IndexOf('|') + 1))));
            foreach (Fact f in facts)
            {
                if (queue.Count >= QueueCap) break;
                string h = Hash(f.Text);
                if (seenSet.Contains(h) || !have.Add(h)) continue;
                // Mix new facts in randomly so sources alternate.
                queue.Insert(Rng.Source.Next(queue.Count + 1), f.Source + "|" + f.Text);
                added++;
            }
            if (fetchedDay != null) FetchedDay = fetchedDay;
            Save();
            return added;
        }

        public static string DayKey(DateTime d) => d.ToString("MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Fetches a batch of new facts. Safe to run on a background thread; touches no state.
        /// Uses "on this day" once per date, otherwise the trivia service.</summary>
        public static async Task<List<Fact>> FetchAsync(DateTime today, bool needOnThisDay)
        {
            var result = new List<Fact>();
            if (needOnThisDay)
            {
                string mm = today.Month.ToString("00"), dd = today.Day.ToString("00");
                string births = await Http.Get("https://api.wikimedia.org/feed/v1/wikipedia/en/onthisday/births/" + mm + "/" + dd, Headers);
                string selected = await Http.Get("https://api.wikimedia.org/feed/v1/wikipedia/en/onthisday/selected/" + mm + "/" + dd, Headers);
                var otd = new List<Fact>();
                otd.AddRange(ParseOnThisDay(births, "births", today.Year));
                otd.AddRange(ParseOnThisDay(selected, "selected", today.Year));
                Shuffle(otd);
                result.AddRange(otd.Take(10));   // a handful per day; the rest of the mix is trivia
            }
            for (int i = 0; i < 4; i++)
            {
                Fact f = ParseTrivia(await Http.Get("https://uselessfacts.jsph.pl/api/v2/facts/random?language=en", Headers));
                if (f != null) result.Add(f);
            }
            return result;
        }

        private static readonly Dictionary<string, string> Headers = new Dictionary<string, string>
        {
            ["User-Agent"] = "ArpitasAnimals/1.0 (https://github.com/manavsharmacs-dev/ArpitasAnimals)",
            ["Accept"] = "application/json",
        };

        // ================= Parsing & filtering =================

        /// <summary>Words that mean a fact isn't cheerful (or is political); those are skipped.</summary>
        private static readonly string[] Grim =
        {
            "kill", "dead", "death", "die", "died", "dies", "dying", "murder", "stab", "shoot", "shot", "gun", "massacre",
            "war", "wars", "bomb", "attack", "terror", "execut", "assassin", "crash", "disaster", "earthquake", "tsunami",
            "flood", "hurricane", "explosion", "explod", "genocide", "invasion", "invade", "battle", "troops", "army",
            "military", "riot", "hostage", "sank", "sink", "famine", "plague", "pandemic", "abuse", "rape", "sex", "nude",
            "naked", "slave", "nazi", "holocaust", "coup", "siege", "prison", "arrest", "injur", "victim", "wound", "fatal",
            "suicide", "drown", "poison", "drug", "cocaine", "heroin", "alcohol", "beer", "vodka", "drunk", "blood",
            "corpse", "body parts", "cancer", "disease", "hitler", "stalin", "weapon", "nuclear", "missile", "crime",
            "criminal", "police", "violence", "violent", "fire", "burn", "accident", "president", "election", "elected",
            "prime minister", "parliament", "senate", "congress", "impeach", "protest", "politic", "party", "religio",
            "god", "church", "islam", "christian", "jewish", "hindu", "muslim", "porn", "breast", "penis", "vagina",
            "fart", "toilet", "urine", "poop", "vomit", "cigarette", "smok", "fight", "hate", "racis",
            "hang", "kidnap", "uprising", "revolution", "rebel", "naval", "navy", "defence", "defense", "soldier",
            "wwi", "infantic", "regime", "dictator", "occupation", "colonial", "slaughter", "behead", "torture",
            "lynch", "eskimo", "intelligent people", "only bird",
        };

        private static readonly Regex GrimRegex = new Regex(
            @"\b(" + string.Join("|", Grim.Select(Regex.Escape)) + ")",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>False if any word starts with a grim stem ("kill" catches "killed", "war" catches
        /// "warrior"; "award" is fine). Over-cautious on purpose: a skipped fact costs nothing.</summary>
        public static bool IsGentle(string text) => !GrimRegex.IsMatch(text ?? "");

        /// <summary>Professions worth a "born on this day" (so it's not obscure athletes).</summary>
        private static readonly string[] Interesting =
        {
            "scientist", "physicist", "chemist", "biologist", "mathematician", "astronomer", "inventor", "engineer",
            "explorer", "astronaut", "cosmonaut", "author", "writer", "novelist", "poet", "playwright", "painter",
            "artist", "composer", "musician", "singer", "songwriter", "actor", "actress", "director", "filmmaker",
            "animator", "architect", "philosopher", "chef", "designer", "photographer", "cartoonist", "illustrator",
            "comedian", "dancer", "pianist", "violinist", "naturalist", "zoologist", "botanist", "physician",
            "nurse", "geologist", "aviator", "pilot", "entrepreneur", "sculptor", "economist", "psychologist",
        };

        public static IEnumerable<Fact> ParseOnThisDay(string json, string key, int currentYear)
        {
            var items = Json.Arr(Json.Get(Json.Obj(Json.TryParse(json ?? "")), key));
            if (items == null) yield break;
            foreach (object o in items)
            {
                var d = Json.Obj(o);
                string text = Clean(Json.Str(Json.Get(d, "text")));
                double? yearD = Json.Num(Json.Get(d, "year"));
                if (text == null || yearD == null) continue;
                int year = (int)yearD.Value;
                if (year > currentYear - (key == "births" ? 26 : 10)) continue;   // skip recent news / very young celebs
                string line;
                if (key == "births")
                {
                    int comma = text.IndexOf(',');
                    if (comma <= 0) continue;
                    string name = text.Substring(0, comma).Trim();
                    string what = Regex.Replace(text.Substring(comma + 1), @"\s*\((d\.|died|born)[^)]*\)", "").Trim();
                    string lower = what.ToLowerInvariant();
                    if (!Interesting.Any(lower.Contains) || year < 1400) continue;
                    line = "Born on this day in " + Year(year) + ": " + name + ", " + what + ".";
                }
                else
                {
                    line = "On this day in " + Year(year) + ": " + text;
                    if (!line.EndsWith(".") && !line.EndsWith("!")) line += ".";
                }
                line = line.Replace("..", ".");
                if (line.Length > MaxLength || !IsGentle(line)) continue;
                yield return new Fact { Source = "onthisday", Text = line };
            }
        }

        private static string Year(int y) => y < 0 ? (-y) + " BC" : y.ToString(CultureInfo.InvariantCulture);

        public static Fact ParseTrivia(string json)
        {
            string text = Clean(Json.Str(Json.Get(Json.Obj(Json.TryParse(json ?? "")), "text")));
            if (text == null || text.Length < 20 || text.Length > MaxLength) return null;
            if (text.Contains("`") || text.Contains("http") || text.Contains("Ex:")) return null;
            if (!IsGentle(text)) return null;
            if (!(text.EndsWith(".") || text.EndsWith("!") || text.EndsWith("?"))) text += ".";
            return new Fact { Source = "trivia", Text = text };
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = Regex.Replace(s, @"\s*\([^)]*pictured[^)]*\)", "");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            s = s.Replace("’", "'").Replace("‘", "'").Replace("“", "\"").Replace("”", "\"").Replace("–", "-").Replace("—", " - ");
            return s;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Source.Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }
    }
}
