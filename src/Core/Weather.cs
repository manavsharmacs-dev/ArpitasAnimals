using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// The real weather where she is: shown on the island's signpost, and it happens on the island too (rain, snow,
    /// clouds over the sun). She types her town in; the app never looks up where she is. From open-meteo.com (free, no
    /// key). Words, letters and icons are in Art/weather.json, shared with mac/Sources/Weather.swift.
    /// </summary>
    public sealed class Weather
    {
        /// <summary>"clear", "cloud", "fog", "rain", "snow" or "storm".</summary>
        public string Kind = "clear";
        public int Degrees;
        /// <summary>Hours of the day, e.g. 7.25.</summary>
        public double Sunrise = DefaultSunrise, Sunset = DefaultSunset;
        public string Town;
        public DateTime AtUtc;
        public const double DefaultSunrise = 7, DefaultSunset = 18;

        public sealed class Place { public string Name; public double Lat, Lon; }

        public static string KindOf(int code) =>
            code >= 95 ? "storm" : code >= 71 && code <= 77 || code == 85 || code == 86 ? "snow" : code >= 51 ? "rain" : code >= 45 ? "fog" : code >= 2 ? "cloud" : "clear";

        // ---------- Words (Art/weather.json) ----------

        private static Dictionary<string, object> data = new Dictionary<string, object>();
        public static void Load(string json) { data = Json.Obj(Json.TryParse(json ?? "")) ?? new Dictionary<string, object>(); }
        public static Dictionary<string, object> Section(string key) => Json.Obj(Json.Get(data, key)) ?? new Dictionary<string, object>();

        /// <summary>Sprout's forecast.</summary>
        public string Say()
        {
            List<object> lines = Json.Arr(Json.Get(Section("say"), Kind));
            return lines == null || lines.Count == 0 ? null : ((string)lines[Rng.Source.Next(lines.Count)]).Replace("{t}", Degrees.ToString(CultureInfo.InvariantCulture)).Replace("{town}", Town ?? "town");
        }

        // ---------- Asking ----------

        private static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        public static string ForecastUrl(Place p, bool metric) =>
            "https://api.open-meteo.com/v1/forecast?latitude=" + N(p.Lat) + "&longitude=" + N(p.Lon) + "&current=temperature_2m,weather_code&daily=sunrise,sunset&timezone=auto&forecast_days=1&temperature_unit=" + (metric ? "celsius" : "fahrenheit");
        /// <summary>"DeKalb, IL" is asked as "DeKalb"; the part after the comma picks the right one.</summary>
        public static string PlaceUrl(string typed) =>
            "https://geocoding-api.open-meteo.com/v1/search?count=10&name=" + Uri.EscapeDataString(typed.Split(',')[0].Trim());

        public static Place ParsePlace(string typed, string json)
        {
            var all = (Json.Arr(Json.Get(Json.Obj(Json.TryParse(json ?? "")), "results")) ?? new List<object>()).Select(Json.Obj).Where(o => o != null).ToList();
            string rest = typed.Contains(",") ? typed.Substring(typed.IndexOf(',') + 1).Split(',')[0].Trim() : "";
            if (Json.Get(Section("states"), rest.ToUpperInvariant()) is string state) rest = state;
            bool Is(Dictionary<string, object> d, string k) => string.Equals(Json.Str(Json.Get(d, k)), rest, StringComparison.OrdinalIgnoreCase);
            Dictionary<string, object> hit = rest == "" ? all.FirstOrDefault() : all.FirstOrDefault(d => Is(d, "admin1") || Is(d, "country") || Is(d, "country_code") || Is(d, "admin2"));
            double? lat = Json.Num(Json.Get(hit ?? new Dictionary<string, object>(), "latitude")), lon = Json.Num(Json.Get(hit ?? new Dictionary<string, object>(), "longitude"));
            return lat == null || lon == null ? null : new Place { Name = Json.Str(Json.Get(hit, "name")), Lat = lat.Value, Lon = lon.Value };
        }

        public static Weather Parse(string json, string town, DateTime utcNow)
        {
            object root = Json.TryParse(json ?? "");
            double? t = Json.Num(Json.Path(root, "current", "temperature_2m")), code = Json.Num(Json.Path(root, "current", "weather_code"));
            if (t == null || code == null) return null;
            double Hour(string key, double or)
            {
                string s = (Json.Arr(Json.Path(root, "daily", key)) ?? new List<object>()).FirstOrDefault() as string;
                return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d.TimeOfDay.TotalHours : or;
            }
            var w = new Weather { Degrees = (int)Math.Round(t.Value), Kind = KindOf((int)code.Value), Town = town, AtUtc = utcNow, Sunrise = Hour("sunrise", DefaultSunrise), Sunset = Hour("sunset", DefaultSunset) };
            if (w.Sunset - w.Sunrise < 1) { w.Sunrise = DefaultSunrise; w.Sunset = DefaultSunset; }      // far north: no real sunrise
            return w;
        }

        /// <summary>Where that town is, or null. Safe on a background thread.</summary>
        public static async Task<Place> FindPlace(string typed) => string.IsNullOrWhiteSpace(typed) ? null : ParsePlace(typed, await Http.Get(PlaceUrl(typed), null));
        public static async Task<Weather> Ask(Place p, bool metric) => Parse(await Http.Get(ForecastUrl(p, metric), null), p.Name, DateTime.UtcNow);

        // ---------- The time ----------

        /// <summary>The sky's clock at a real time of day: 0 at sunrise, HalfCycle at sunset, 2 × HalfCycle at the next sunrise.</summary>
        public static double SkyClock(double hour, double sunrise, double sunset)
        {
            double day = sunset - sunrise, into = ((hour - sunrise) % 24 + 24) % 24;
            return into < day ? into / day * World.HalfCycle : World.HalfCycle * (1 + (into - day) / (24 - day));
        }
        /// <summary>When the animals go to bed, whatever the sun is doing.</summary>
        public static bool Bedtime(double hour) => hour >= 22 || hour < 6;

        /// <summary>"11:42" and "AM" (or "23:05" and nothing).</summary>
        public static void ClockText(DateTime t, bool hours24, out string time, out string half)
        {
            int h = hours24 ? t.Hour : (t.Hour + 11) % 12 + 1;
            time = h + ":" + t.Minute.ToString("00"); half = hours24 ? "" : t.Hour < 12 ? "AM" : "PM";
        }
    }
}
