using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>How the island and the cottage look at one time of year.</summary>
    public sealed class SeasonLook
    {
        /// <summary>"" = plain, as it is with the seasons turned off. Base is the season a holiday falls in.</summary>
        public string Id = "", Base = "", Hat = "", Fall = "";
        /// <summary>Grass: its edge, light, middle, dark. Bush: light, middle, dark. String: what hangs along the roofs.</summary>
        public uint[] Grass, Bush, Flowers, String = new uint[0], FallColors = new uint[0];
        public uint Hill = 0xFF7CBE5C;
        public bool Twinkle;
        /// <summary>Snow that stays on the ground (0..1).</summary>
        public double Snow;
        public string Key => Id + "." + Base;
        public static readonly SeasonLook Plain = new SeasonLook();
    }

    public sealed class Holiday
    {
        public string Id, Say;
        public int Before, After;
        public bool Party;
        public List<DateTime> Days = new List<DateTime>();
    }

    /// <summary>
    /// The seasons and holidays. They follow the computer's date by themselves; the dates (the Hindu festivals move with
    /// the moon) are worked out to 2060 in Art/seasons.json, made by tools/seasons.py. mac/Sources/Seasons.swift is the same.
    /// </summary>
    public static class Seasons
    {
        private static string[] months = new string[0];
        private static List<Holiday> holidays = new List<Holiday>();
        private static Dictionary<string, object> looks = new Dictionary<string, object>();
        private static readonly Dictionary<string, SeasonLook> made = new Dictionary<string, SeasonLook>();
        public static IEnumerable<Holiday> Holidays => holidays;
        public static IEnumerable<string> Ids => looks.Keys;

        public static void Load(string json)
        {
            var o = Json.Obj(Json.Parse(json));
            months = Json.Arr(Json.Get(o, "months")).Select(Json.Str).ToArray();
            looks = Json.Obj(Json.Get(o, "looks"));
            made.Clear();
            holidays = new List<Holiday>();
            foreach (object x in Json.Arr(Json.Get(o, "holidays")))
            {
                var h = Json.Obj(x);
                holidays.Add(new Holiday
                {
                    Id = Json.Str(Json.Get(h, "id")), Say = Json.Str(Json.Get(h, "say")), Before = (int)Json.Num(Json.Get(h, "before")), After = (int)Json.Num(Json.Get(h, "after")), Party = Json.Get(h, "party") is bool b && b,
                    Days = Json.Arr(Json.Get(h, "days")).Select(d => DateTime.ParseExact(Json.Str(d), "yyyy-MM-dd", CultureInfo.InvariantCulture)).ToList(),
                });
            }
        }

        /// <summary>The holiday that's up now: the one whose day is nearest.</summary>
        public static Holiday Up(DateTime t)
        {
            Holiday best = null; int near = int.MaxValue;
            foreach (Holiday h in holidays)
                foreach (DateTime d in h.Days)
                {
                    int left = (d - t.Date).Days;
                    if (left <= h.Before && -left <= h.After && Math.Abs(left) < near) { best = h; near = Math.Abs(left); }
                }
            return best;
        }
        /// <summary>The holiday that is today, if any.</summary>
        public static Holiday Today(DateTime t) { Holiday h = Up(t); return h != null && h.Days.Contains(t.Date) ? h : null; }

        /// <summary>mode: "auto" (the date decides), "off", "on" (always Christmas), or the name of one to keep.</summary>
        public static SeasonLook At(string mode, DateTime t)
        {
            if (mode == "off") return SeasonLook.Plain;
            string season = months.Length == 12 ? months[t.Month - 1] : "";
            return Of(mode == "on" ? "christmas" : mode != "auto" && looks.ContainsKey(mode) ? mode : Up(t)?.Id ?? season, season);
        }

        /// <summary>The look called `id`; whatever it doesn't say for itself comes from the season around it.</summary>
        public static SeasonLook Of(string id, string season = "winter")
        {
            if (string.IsNullOrEmpty(id)) return SeasonLook.Plain;
            if (months.Contains(id)) season = id;
            if (made.TryGetValue(id + "." + season, out SeasonLook l)) return l;
            l = new SeasonLook { Id = id, Base = season };
            foreach (string n in new[] { season, id })
            {
                var o = Json.Obj(Json.Get(looks, n));
                if (o == null) continue;
                uint[] C(string k, uint[] def) => Json.Arr(Json.Get(o, k))?.Select(c => 0xFF000000 | uint.Parse(Json.Str(c), NumberStyles.HexNumber)).ToArray() ?? def;
                l.Grass = C("grass", l.Grass); l.Bush = C("bush", l.Bush); l.Flowers = C("flowers", l.Flowers); l.String = C("string", l.String); l.FallColors = C("fallColors", l.FallColors);
                l.Fall = Json.Str(Json.Get(o, "fall")) ?? l.Fall; l.Hat = Json.Str(Json.Get(o, "hat")) ?? l.Hat; l.Snow = Json.Num(Json.Get(o, "snow")) ?? l.Snow;
                if (Json.Str(Json.Get(o, "hill")) is string h) l.Hill = 0xFF000000 | uint.Parse(h, NumberStyles.HexNumber);
                if (Json.Get(o, "twinkle") is bool b) l.Twinkle = b;
            }
            return made[id + "." + season] = l;
        }
    }
}
