using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Everything the animals share: the day/night clock (20 minutes of day, 20 of night), the snow,
    /// their homes on the taskbar, treats she drops, parades and the little effects (hearts, confetti).
    /// Pure data + rules; the app draws it and the Director turns it into errands.
    /// Units: points, y up, like everything else in Core.
    /// </summary>
    public sealed class World
    {
        // ================= Day and night =================

        /// <summary>Seconds of day, then the same of night.</summary>
        public const double HalfCycle = 20 * 60;

        public bool DayNightOn = true;
        /// <summary>The garden, the bonfire, the balloon, the bridge…</summary>
        public readonly Wonders Wonders = new Wonders();
        /// <summary>Seconds into the 40-minute cycle (0 = sunrise, HalfCycle = sunset).</summary>
        public double Clock;

        /// <summary>The moon is out.</summary>
        public bool MoonUp => DayNightOn && Clock >= HalfCycle;
        /// <summary>Set when the sky follows the real time: whether it's bedtime (the winter sun sets long before that).</summary>
        public bool? Bedtime;
        /// <summary>Time for the animals to be sleepy.</summary>
        public bool IsNight => DayNightOn && (Bedtime ?? Clock >= HalfCycle);

        /// <summary>"real" (the sky follows the real time of day), "fast" (20 minutes each) or "off".</summary>
        public void SetTime(DateTime t, string mode)
        {
            DayNightOn = mode != "off";      // anything else ("on", from before there was a choice) is the real time
            if (mode == "fast") { Clock = ClockAt(t); Bedtime = null; return; }
            double hour = t.TimeOfDay.TotalHours;
            Clock = Weather.SkyClock(hour, Outside?.Sunrise ?? Weather.DefaultSunrise, Outside?.Sunset ?? Weather.DefaultSunset);
            Bedtime = Weather.Bedtime(hour);
        }

        // ================= The real weather =================

        /// <summary>The weather in her town, or null when she hasn't said where, or we can't get it.</summary>
        public Weather Outside;
        /// <summary>The signpost with the time and weather.</summary>
        public bool SignOn = true;
        /// <summary>It comes and goes in showers, so a wet day isn't hard on her battery. (The sign always says.)</summary>
        public bool Shower = true;
        public bool Raining => Shower && Outside != null && (Outside.Kind == "rain" || Outside.Kind == "storm");
        /// <summary>Snow in the air: a Christmas shower (everyone runs for shelter) or the real thing (they get on with their day).</summary>
        public bool Flakes => Snowing || Flurries || Shower && Outside != null && Outside.Kind == "snow";
        /// <summary>Light snow that is only for looking at (always falling in the Arctic): nobody runs for shelter.</summary>
        public bool Flurries;
        public bool Cloudy => Outside != null && Outside.Kind != "clear";
        /// <summary>0 → 1 across the current day (or the current night).</summary>
        public double Progress => (Clock % HalfCycle) / HalfCycle;

        /// <summary>The cycle follows the real clock, so it carries on where it was after a restart.</summary>
        public static double ClockAt(DateTime t)
        {
            double s = (t - new DateTime(2026, 1, 1)).TotalSeconds;
            double c = s % (2 * HalfCycle);
            return c < 0 ? c + 2 * HalfCycle : c;
        }

        /// <summary>Where the sun (by day) or the moon (by night) is: 0..1 across the screen, and 0..1 up its arc.</summary>
        public void SkyPosition(out double across, out double up)
        {
            across = Progress;
            up = Math.Sin(Math.PI * Progress);
        }

        // ================= Christmas and snow =================

        /// <summary>"auto" (the seasons follow the date), "off", "on" (always Christmas), or the name of one look (Seasons.cs).</summary>
        public string SeasonMode = "auto";
        /// <summary>How the island looks now: the season, or the holiday that's up.</summary>
        public SeasonLook Look = SeasonLook.Plain;
        public bool Christmas { get => Look.Id == "christmas"; set => Look = value ? Seasons.Of("christmas") : SeasonLook.Plain; }
        /// <summary>Petals, leaves, fireflies or fireworks are about. Like the rain, only for a few minutes at a time.</summary>
        public bool Drifting;
        public static bool DriftingAt(DateTime t, SeasonLook look, bool night) =>
            look.Fall != "" && t.Minute % 10 < 3 && (night || look.Fall != "firefly" && look.Fall != "firework" && look.Fall != "spark");
        /// <summary>Snow that stays all winter, on the island.</summary>
        public double SnowFloor;
        public bool Snowing;
        /// <summary>0..1: how much snow has settled on the taskbar (grows while it snows, melts after).</summary>
        public double SnowDepth;

        /// <summary>Snow showers: about 5 minutes of snow out of every 9 (when it's Christmas time).</summary>
        public static bool SnowingAt(DateTime t, bool christmas)
        {
            if (!christmas) return false;
            long minutes = (long)Math.Floor((t - new DateTime(2026, 1, 1)).TotalMinutes);
            long m = ((minutes % 9) + 9) % 9;
            return m < 5;
        }

        /// <summary>Stretches of the taskbar with a roof over them (open windows, taskbar app icons).
        /// Set by the app every so often while it snows.</summary>
        public List<Span> Shelters = new List<Span>();

        // ================= Homes =================

        public bool HomesOn = true;
        public List<Home> Homes = new List<Home>();

        /// <summary>Which wall of Arpita's house the birdhouse hangs on: "right", "left" or "off".</summary>
        public string BirdhouseSide = "right";
        /// <summary>Where she dragged the doggie bed to (null = wherever there's room).</summary>
        public double? BedX;
        /// <summary>Arpita's house, when it's out (only with the land and water).</summary>
        public Home Cottage => Homes.Find(h => h.Kind.Kind == "cottage");

        /// <summary>The kind of home this animal uses: Quacky moves into the birdhouse when it's up.</summary>
        public string KindFor(string petId) =>
            petId == "quacky" && Homes.Exists(h => h.Kind.Kind == "birdhouse") ? "birdhouse" : HomeKinds.KindFor(petId);

        public Home HomeOf(string petId)
        {
            string kind = KindFor(petId);
            if (kind == null) return null;
            foreach (Home h in Homes) if (h.Kind.Kind == kind && !h.Underwater) return h;      // the club on the seabed is somewhere to dance, not to go home to
            return null;
        }

        // ================= Treats, parties, effects =================

        public List<Treat> Treats = new List<Treat>();
        private int nextTreatId = 1;

        /// <summary>Drops a treat at (x, y); it falls to the taskbar and the animals come running.</summary>
        public Treat DropTreat(string food, double x, double y)
        {
            var t = new Treat { Id = nextTreatId++, Food = food, X = x, Y = y };
            Treats.Add(t);
            return t;
        }

        /// <summary>Set when she presses Party!; the Director lines everyone up.</summary>
        public bool PartyRequested;
        public bool PartyOn;
        public double PartyTime;

        /// <summary>Zorro and Bruno's toys, play fights and potty breaks.</summary>
        public readonly Pack Pack = new Pack();

        /// <summary>She pressed "Beam me up".</summary>
        public bool UfoWanted;

        /// <summary>The lights on Club Arpita (and what they're dancing to).</summary>
        public readonly ClubLights Lights = new ClubLights();

        public List<Effect> Effects = new List<Effect>();
        public readonly AnimalPlay Animals = new AnimalPlay();

        /// <summary>A little drifting picture: "dust", "z" or "sparkle".</summary>
        public void Puff(string kind, double x, double y, double vx, double vy, double life) =>
            Effects.Add(new Effect { Kind = kind, X = x, Y = y, Vx = vx, Vy = vy, Life = life });

        /// <summary>A drop of Bruno's drool, falling to the ground at `ground` and leaving a little puddle.</summary>
        public void Drool(double x, double y, double ground) =>
            Effects.Add(new Effect { Kind = "drop", X = x, Y = y, Vy = -10, Gravity = 500, Life = 4, Ground = ground });

        public void Hearts(double x, double y, int n, double spread = 1)
        {
            for (int i = 0; i < n; i++)
                Effects.Add(new Effect
                {
                    Kind = "heart", X = x + Rng.Range(-6, 6), Y = y, Vx = Rng.Range(-30, 30) * spread, Vy = Rng.Range(60, 110),
                    Life = Rng.Range(1.0, 1.6), Gravity = 40,
                });
        }

        /// <summary>Manny's blowhole spray: water hearts arcing from (x, y) toward tx.</summary>
        public void Spray(double x, double y, double tx)
        {
            double vx = (tx - x) / 0.9;
            for (int i = 0; i < 3; i++)
                Effects.Add(new Effect
                {
                    Kind = "water_heart", X = x + Rng.Range(-3, 3), Y = y, Vx = vx * Rng.Range(0.85, 1.1), Vy = Rng.Range(150, 190),
                    Life = 1.1, Gravity = 330,
                });
        }

        public void Confetti(double x0, double x1, double y, int n)
        {
            for (int i = 0; i < n; i++)
                Effects.Add(new Effect
                {
                    Kind = "confetti", X = Rng.Range(x0, x1), Y = y, Vx = Rng.Range(-25, 25), Vy = Rng.Range(-10, 30),
                    Life = Rng.Range(2.5, 4.0), Gravity = 45, Hue = Rng.Source.Next(5),
                });
        }

        // ================= The tick =================

        public double Now;

        /// <summary>Moves everything that moves on its own (clock, settling snow, falling treats, effects).</summary>
        /// <summary>What the animals say, to her and to each other.</summary>
        public readonly Personality Voice = new Personality();

        public void Update(double dt, PetContext ctx)
        {
            Now += dt;
            SnowDepth = SnowDepth < SnowFloor ? Math.Min(SnowFloor, SnowDepth + dt / 20) : MathUtil.Clamp(SnowDepth + (Flakes ? dt / 180 : -dt / 120), SnowFloor, 1);

            foreach (Treat t in Treats)
            {
                if (t.Landed) continue;
                t.Vy -= 900 * dt;
                t.Y += t.Vy * dt;
                double ground = ctx.FloorY + (ctx.Shore != null ? Shore.TreatLane : 0);
                if (t.Y <= ground) { t.Y = ground; t.Landed = true; }
            }
            Treats.RemoveAll(t => t.Eaten);

            double low = ctx.Shore != null ? ctx.Shore.SurfaceY : ctx.FloorY;   // hearts may drift down over the water
            for (int i = Effects.Count - 1; i >= 0; i--)
            {
                Effect e = Effects[i];
                e.Age += dt;
                e.Vy -= e.Gravity * dt;
                e.X += e.Vx * dt;
                e.Y += e.Vy * dt;
                if (e.Kind == "confetti") e.Vx += Math.Sin(e.Age * 5 + e.Hue) * 40 * dt;
                if (e.Kind == "drop" && e.Y <= e.Ground) { e.Kind = "puddle"; e.Y = e.Ground + 2; e.Vy = e.Gravity = 0; e.Age = 0; e.Life = 7; }
                if (e.Age >= e.Life || e.Y < low - 4 && e.Kind != "ink_splat") Effects.RemoveAt(i);
            }
            if (Effects.Count > 400) Effects.RemoveRange(0, Effects.Count - 400);
        }

        /// <summary>Is x under a roof (a window, a taskbar icon)?</summary>
        public bool Sheltered(double x)
        {
            foreach (Span s in Shelters) if (x >= s.X1 && x <= s.X2) return true;
            return false;
        }
    }

    public sealed class Span
    {
        public double X1, X2;
        public string Kind;   // "window" or "icon"
        public double Mid => (X1 + X2) / 2;
    }

    public sealed class Treat
    {
        public int Id;
        public string Food;
        public double X, Y, Vy;
        public bool Landed, Eaten;
        /// <summary>The animal on its way to eat it.</summary>
        public DesktopPet ClaimedBy;
    }

    public sealed class Effect
    {
        public string Kind;
        public double X, Y, Vx, Vy, Age, Life, Gravity, Ground;
        public int Hue;
    }

    /// <summary>A home on the taskbar (a doggie bed, Twix's cat tree, Club Arpita...).</summary>
    public sealed class Home
    {
        public HomeKind Kind;
        /// <summary>Centre of its base, in points.</summary>
        public double X;
        /// <summary>Hung up this high above the ground (the birdhouse on the wall), and mirrored (its left wall).</summary>
        public double Lift;
        public bool Flip;
        /// <summary>Stands on the seabed (Club Arpita, with the land and water).</summary>
        public bool Underwater;
        public double WidthPt => Kind.W * Kind.Scale;
        public double HeightPt => Kind.H * Kind.Scale;
        /// <summary>Room it needs along the taskbar, including its residents' spots (swimmers float beside the club).</summary>
        public double FootprintPt
        {
            get
            {
                if (Kind.Kind == "cottage") return Kind.W * Kind.Scale + 2 * 34;   // room for the birdhouse either side
                int reach = 0;
                foreach (int s in Kind.Slots) reach = Math.Max(reach, Math.Abs(s));
                return Math.Max(Kind.W, 2 * reach + 44) * Kind.Scale;
            }
        }

        /// <summary>Where an animal sits at this home: x and the height it rests at (above the taskbar).</summary>
        public double SlotX(int i) => X + (Flip ? -1 : 1) * Kind.Slots[((i % Kind.Slots.Length) + Kind.Slots.Length) % Kind.Slots.Length] * Kind.Scale;
        public double PerchPt => Kind.PerchY * Kind.Scale + Lift;
    }

    public sealed class HomeKind
    {
        public string Kind, Name;
        /// <summary>Size of the art, in art pixels (drawn at Scale points per pixel).</summary>
        public int W, H;
        /// <summary>How high above the taskbar the animals sit on it, in art pixels.</summary>
        public int PerchY;
        /// <summary>Spots for each resident, as x offsets from the centre in art pixels.</summary>
        public int[] Slots;
        public string[] Members;
        /// <summary>What they do there: by day and when they sleep there.</summary>
        public string[] DayClips, NightClips;
        /// <summary>Points per art pixel: the animals' homes match the animals, the cottage matches Arpita herself.</summary>
        public double Scale = HomeKinds.Scale;
    }

    public static class HomeKinds
    {
        public const double Scale = 1.5;

        public static readonly List<HomeKind> All = new List<HomeKind>
        {
            new HomeKind { Kind = "dog_bed", Name = "Doggie bed", W = 76, H = 16, PerchY = 4, Slots = new[] { -19, 19 }, Members = new[] { "zorro", "bruno" },
                DayClips = new[] { "lie", "sit" }, NightClips = new[] { "sleep", "lie" } },
            new HomeKind { Kind = "cat_tree", Name = "Cat tree", W = 34, H = 60, PerchY = 52, Slots = new[] { 3 }, Members = new[] { "mochi" },
                DayClips = new[] { "loaf", "sit" }, NightClips = new[] { "sleep", "loaf" } },
            new HomeKind { Kind = "club", Name = "Club Arpita", Scale = 2, W = 70, H = 50, PerchY = 0, Slots = new[] { -34, 34, -12, 14 }, Members = new[] { "bubbles", "clover", "gilly", "pudding", "inky" },
                DayClips = new[] { "float", "happy", "idle" }, NightClips = new[] { "sleep", "rest", "float" } },
            new HomeKind { Kind = "hot_spring", Name = "Hot spring", W = 56, H = 16, PerchY = 0, Slots = new[] { 0 }, Members = new[] { "tater" },
                DayClips = new[] { "soak" }, NightClips = new[] { "soak" } },
            new HomeKind { Kind = "igloo", Name = "Igloo", W = 46, H = 28, PerchY = 0, Slots = new[] { 17 }, Members = new[] { "pebble" },
                DayClips = new[] { "flap", "idle" }, NightClips = new[] { "sleep" } },
            new HomeKind { Kind = "sunny_rock", Name = "Sunny rock", W = 50, H = 13, PerchY = 11, Slots = new[] { -9, 9 }, Members = new[] { "sheldon", "noodle" },
                DayClips = new[] { "coil", "idle" }, NightClips = new[] { "sleep", "hidden" } },
            new HomeKind { Kind = "lily_pond", Name = "Lily pond", W = 42, H = 9, PerchY = 3, Slots = new[] { 0 }, Members = new[] { "sprout" },
                DayClips = new[] { "croak", "idle" }, NightClips = new[] { "sleep" } },
            new HomeKind { Kind = "trash_can", Name = "Trash can", W = 24, H = 30, PerchY = 29, Slots = new[] { 0 }, Members = new[] { "bandit" },
                DayClips = new[] { "peek", "idle" }, NightClips = new[] { "sleep" } },
            new HomeKind { Kind = "hammock", Name = "Hammock", W = 66, H = 36, PerchY = 10, Slots = new[] { 0 }, Members = new[] { "olly" },
                DayClips = new[] { "sit", "idle" }, NightClips = new[] { "sleep" } },
            new HomeKind { Kind = "nest", Name = "Nest", W = 32, H = 10, PerchY = 4, Slots = new[] { 0 }, Members = new[] { "quacky" },
                DayClips = new[] { "sit", "idle" }, NightClips = new[] { "sleep" } },
            new HomeKind { Kind = "hay", Name = "Straw bed", W = 70, H = 22, PerchY = 4, Slots = new[] { 0 }, Members = new[] { "boop" },
                DayClips = new[] { "idle", "graze" }, NightClips = new[] { "sleep" } },
            new HomeKind { Kind = "glade", Name = "Mossy glade", W = 78, H = 24, PerchY = 4, Slots = new[] { -2 }, Members = new[] { "teddy" },
                DayClips = new[] { "idle", "graze" }, NightClips = new[] { "sleep" } },
            // Arpita's own house, and the birdhouse on its wall (with the land and water only).
            new HomeKind { Kind = "cottage", Name = "Arpita's cottage", Scale = 2, W = 132, H = 104, PerchY = 0, Slots = new[] { 0 }, Members = new string[0],
                DayClips = new[] { "idle" }, NightClips = new[] { "sleep" } },
            new HomeKind { Kind = "sign", Name = "The time and weather", Scale = 2, W = 58, H = 47, PerchY = 0, Slots = new[] { 0 }, Members = new string[0],
                DayClips = new[] { "idle" }, NightClips = new[] { "idle" } },
            new HomeKind { Kind = "birdhouse", Name = "Birdhouse", W = 30, H = 34, PerchY = 8, Slots = new[] { 4 }, Members = new string[0],
                DayClips = new[] { "sit", "idle" }, NightClips = new[] { "sleep" } },
        };

        public static HomeKind Find(string kind)
        {
            foreach (HomeKind k in All) if (k.Kind == kind) return k;
            return null;
        }

        /// <summary>The home this animal lives in (null for Atlas, who perches on windows).</summary>
        public static string KindFor(string petId)
        {
            foreach (HomeKind k in All) if (Array.IndexOf(k.Members, petId) >= 0) return k.Kind;
            return null;
        }

        /// <summary>Which of its home's spots this animal uses.</summary>
        public static int SlotFor(string petId)
        {
            HomeKind k = Find(KindFor(petId));
            return k == null ? 0 : Math.Max(0, Array.IndexOf(k.Members, petId));
        }
    }

    /// <summary>Treats and who loves which.</summary>
    public static class TreatBook
    {
        public static readonly string[] Foods = { "bone", "fish", "banana", "strawberry", "lettuce", "cookie" };

        public static readonly Dictionary<string, string> Favorite = new Dictionary<string, string>
        {
            ["zorro"] = "bone", ["bruno"] = "bone",
            ["mochi"] = "fish", ["pudding"] = "fish", ["pebble"] = "fish", ["bubbles"] = "fish",
            ["olly"] = "banana",
            ["quacky"] = "strawberry", ["bandit"] = "strawberry",
            ["sheldon"] = "lettuce", ["tater"] = "lettuce", ["clover"] = "lettuce",
            ["atlas"] = "cookie", ["sprout"] = "cookie", ["noodle"] = "cookie", ["gilly"] = "cookie",
            ["inky"] = "fish", ["boop"] = "lettuce", ["teddy"] = "strawberry",
        };

        public static bool Loves(string petId, string food) => Favorite.TryGetValue(petId, out string f) && f == food;

        public static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            ["bone"] = "Bone", ["fish"] = "Fish", ["banana"] = "Banana", ["strawberry"] = "Strawberry", ["lettuce"] = "Lettuce", ["cookie"] = "Cookie",
        };
    }
}
