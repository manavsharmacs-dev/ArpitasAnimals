using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Everything Arpita's Animals remembers between runs. Saved as JSON
    /// (%APPDATA%\ArpitasAnimals\state.json on Windows).
    /// </summary>
    public sealed class AppState
    {
        /// <summary>Most animals that can be out on the desktop at once.</summary>
        public const int MaxOut = 5;
        /// <summary>People have places of their own: the whole family, her best friends, Arpita and Manav.</summary>
        public const int MaxPeople = 8;
        private static bool Person(string id) => Roster.Find(id)?.IsPerson == true;
        public bool IsFull(bool people) => Out.FindAll(id => Person(id) == people).Count >= (people ? MaxPeople : MaxOut);
        public const double MinSize = 0.6, MaxSize = 1.8;

        /// <summary>False until the first launch has happened (that launch brings everyone out and says hi).</summary>
        public bool Welcomed;
        /// <summary>Animals currently out on the desktop, in the order they came out.</summary>
        public List<string> Out = new List<string>();
        public List<string> Favorites = new List<string>();
        /// <summary>Decorations on the seabed (kind, and x, y on a 1280x760 canvas: y 590..650 is back to front).</summary>
        public List<Dictionary<string, object>> OceanDecorations = new List<Dictionary<string, object>>();
        /// <summary>Which world they were last in (Places.cs).</summary>
        public string Place = "beach";
        public bool FavoritesOnly;
        public string Selected = "olly";

        public bool AlwaysOnTop = true;
        public bool HideInFullscreen = true;
        public bool BatterySaver;
        public bool ShowDock = true;
        public bool StartWithWindows = true;
        /// <summary>Dock position (screen pixels, top-left), or null for the default spot.</summary>
        public int? DockX, DockY;

        /// <summary>Per-animal size multiplier (1 = normal).</summary>
        public Dictionary<string, double> Sizes = new Dictionary<string, double>();

        /// <summary>Per-animal settings for their own features (e.g. Olly's hang spots).
        /// Free-form JSON objects so each animal can store what it needs.</summary>
        public Dictionary<string, Dictionary<string, object>> PetSettings = new Dictionary<string, Dictionary<string, object>>();

        public double SizeOf(string id) => Sizes.TryGetValue(id, out double s) ? s : 1.0;
        public bool IsOut(string id) => Out.Contains(id);
        public bool IsFavorite(string id) => Favorites.Contains(id);

        public Dictionary<string, object> SettingsFor(string id)
        {
            if (!PetSettings.TryGetValue(id, out var d))
            {
                d = new Dictionary<string, object>();
                PetSettings[id] = d;
            }
            return d;
        }

        /// <summary>Drops unknown animals, duplicates and bad values (protects against a hand-edited file).</summary>
        public void Sanitize()
        {
            Out = Clean(Out);
            int animals = 0, people = 0;
            Out.RemoveAll(id => Person(id) ? ++people > MaxPeople : ++animals > MaxOut);
            Favorites = Clean(Favorites);
            if (Selected == null || Roster.Find(Selected) == null) Selected = Roster.All[0].Id;
            var sizes = new Dictionary<string, double>();
            foreach (var kv in Sizes ?? new Dictionary<string, double>())
                if (Roster.Find(kv.Key) != null && !double.IsNaN(kv.Value))
                    sizes[kv.Key] = MathUtil.Clamp(kv.Value, MinSize, MaxSize);
            Sizes = sizes;
            if (PetSettings == null) PetSettings = new Dictionary<string, Dictionary<string, object>>();
        }

        private static List<string> Clean(List<string> ids)
        {
            var result = new List<string>();
            if (ids == null) return result;
            foreach (string id in ids)
                if (id != null && Roster.Find(id) != null && !result.Contains(id)) result.Add(id);
            return result;
        }

        public string ToJson()
        {
            var sizes = new Dictionary<string, object>();
            foreach (var kv in Sizes) sizes[kv.Key] = kv.Value;
            var pets = new Dictionary<string, object>();
            foreach (var kv in PetSettings) pets[kv.Key] = kv.Value;
            var d = new Dictionary<string, object>
            {
                ["welcomed"] = Welcomed,
                ["out"] = new List<object>(Out),
                ["favorites"] = new List<object>(Favorites),
                ["oceanDecorations"] = OceanDecorations,
                ["place"] = Place,
                ["favoritesOnly"] = FavoritesOnly,
                ["selected"] = Selected,
                ["alwaysOnTop"] = AlwaysOnTop,
                ["hideInFullscreen"] = HideInFullscreen,
                ["batterySaver"] = BatterySaver,
                ["showDock"] = ShowDock,
                ["startWithWindows"] = StartWithWindows,
                ["dockX"] = DockX.HasValue ? (object)DockX.Value : null,
                ["dockY"] = DockY.HasValue ? (object)DockY.Value : null,
                ["sizes"] = sizes,
                ["pets"] = pets,
            };
            return Json.Serialize(d);
        }

        public static AppState FromJson(string json)
        {
            var s = new AppState();
            var d = Json.Obj(Json.TryParse(json ?? ""));
            if (d == null) { s.Sanitize(); return s; }
            s.Welcomed = Json.Bool(Json.Get(d, "welcomed")) ?? false;
            s.Out = Strings(Json.Get(d, "out"));
            s.Favorites = Strings(Json.Get(d, "favorites"));
            var ocean = Json.Arr(Json.Get(d, "oceanDecorations"));
            if (ocean != null)
                foreach (object item in ocean)
                {
                    var decoration = Json.Obj(item);
                    if (decoration == null) continue;
                    string kind = Json.Str(Json.Get(decoration, "kind"));
                    double? x = Json.Num(Json.Get(decoration, "x")), y = Json.Num(Json.Get(decoration, "y"));
                    if ((kind == "coral" || kind == "kelp" || kind == "shell" || kind == "grass") && x.HasValue && y.HasValue)
                        s.OceanDecorations.Add(new Dictionary<string, object> { ["kind"] = kind, ["x"] = MathUtil.Clamp(x.Value, 32, 1248), ["y"] = MathUtil.Clamp(y.Value, 590, 650) });
                }
            s.Place = Json.Str(Json.Get(d, "place")) ?? "beach";
            s.FavoritesOnly = Json.Bool(Json.Get(d, "favoritesOnly")) ?? false;
            s.Selected = Json.Str(Json.Get(d, "selected")) ?? s.Selected;
            s.AlwaysOnTop = Json.Bool(Json.Get(d, "alwaysOnTop")) ?? true;
            s.HideInFullscreen = Json.Bool(Json.Get(d, "hideInFullscreen")) ?? true;
            s.BatterySaver = Json.Bool(Json.Get(d, "batterySaver")) ?? false;
            s.ShowDock = Json.Bool(Json.Get(d, "showDock")) ?? true;
            s.StartWithWindows = Json.Bool(Json.Get(d, "startWithWindows")) ?? true;
            double? dx = Json.Num(Json.Get(d, "dockX")), dy = Json.Num(Json.Get(d, "dockY"));
            if (dx.HasValue && dy.HasValue) { s.DockX = (int)dx.Value; s.DockY = (int)dy.Value; }
            var sizes = Json.Obj(Json.Get(d, "sizes"));
            if (sizes != null)
                foreach (var kv in sizes)
                {
                    double? v = Json.Num(kv.Value);
                    if (v.HasValue) s.Sizes[kv.Key] = v.Value;
                }
            var pets = Json.Obj(Json.Get(d, "pets"));
            if (pets != null)
                foreach (var kv in pets)
                {
                    var obj = Json.Obj(kv.Value);
                    if (obj != null) s.PetSettings[kv.Key] = obj;
                }
            s.Sanitize();
            return s;
        }

        private static List<string> Strings(object o)
        {
            var list = new List<string>();
            var a = Json.Arr(o);
            if (a != null) foreach (object x in a) if (x is string str) list.Add(str);
            return list;
        }
    }
}
