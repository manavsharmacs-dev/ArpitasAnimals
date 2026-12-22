using System;
using System.Collections.Generic;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Watches the world and the animals and hands out errands: bedtime at night, running for
    /// shelter when it snows, treats, parades, best-friend moments (the dogs napping together,
    /// Gilly riding on Sheldon, Quacky on floating Arpa) and the mischief between them
    /// (Manny's heart spray, Twix swiping at the dogs, everyone running from Zorro).
    /// </summary>
    public sealed class Director
    {
        // How often things happen (chances per second while the animals involved are free).
        public double NightBedtimeRate = 1 / 70.0, DayVisitRate = 1 / 420.0;
        /// <summary>People stay out this long after they're brought out, and go inside a quarter as often as the animals go home.</summary>
        public const double PeopleSettle = 180, PeopleHomeRate = 0.25;
        public double DogNapRate = 1 / 200.0, GillyRideRate = 1 / 150.0, QuackyRideRate = 1 / 8.0;
        public double SprayRate = 1 / 45.0, TwixScareRate = 1 / 40.0, TaterSoakRate = 1 / 120.0;

        private readonly Dictionary<DesktopPet, double> cooldown = new Dictionary<DesktopPet, double>();
        private ParadePlan parade;
        private double confettiT;

        public void Update(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            World w = ctx.World;
            w.Update(dt, ctx);
            w.Pack.Update(dt, ctx, pets);
            var keys = new List<DesktopPet>(cooldown.Keys);
            foreach (DesktopPet k in keys) { cooldown[k] -= dt; if (k.Done || cooldown[k] <= -600) cooldown.Remove(k); }

            LayoutHomes(ctx, pets);
            Party(dt, ctx, pets);
            Treats(ctx, pets);
            Chases(ctx, pets);
            Snow(dt, ctx, pets);
            Routines(dt, ctx, pets);
            Arpita.Update(dt, ctx, pets);
            Manav.Update(dt, ctx, pets);
            Family.Update(dt, ctx, pets);
            w.Wonders.Update(dt, ctx, pets);
            Ufo(ctx, pets);
            w.Voice.Update(dt, ctx, pets);
        }

        // ================= Who's free =================

        private static bool OnGround(DesktopPet p, PetContext ctx) => Math.Abs(p.Pos.Y - p.RestY(ctx)) < 3;

        /// <summary>Free for an errand of this priority (not leaving, not on something more important,
        /// and for Atlas only when he's down on the taskbar).</summary>
        public static bool Free(DesktopPet p, PetContext ctx, int priority = 1)
        {
            if (p.Done || ctx.World.Animals.Busy(p)) return false;
            PetActivity own = p.Errand == null ? p.Activity : PetActivity.Idle;
            if (own == PetActivity.Leaving || own == PetActivity.Arriving || p.Busy) return false;
            if (p.Errand != null && p.Errand.Priority >= priority) return false;
            if (p is AtlasPet && (p.Errand == null && (!OnGround(p, ctx) || p.Activity == PetActivity.Flying))) return false;
            if (p is GraphPet g && g.Ufo != null) return false;   // Arpa is busy being abducted
            return true;
        }

        private bool Ready(DesktopPet p) => !cooldown.TryGetValue(p, out double c) || c <= 0;
        private void Rest(DesktopPet p, double secs) => cooldown[p] = secs;

        private static DesktopPet Find(IList<DesktopPet> pets, string id)
        {
            foreach (DesktopPet p in pets) if (p.Info.Id == id && !p.Done && p.Activity != PetActivity.Leaving) return p;
            return null;
        }

        // ================= Homes =================

        private void LayoutHomes(PetContext ctx, IList<DesktopPet> pets)
        {
            World w = ctx.World;
            if (!w.HomesOn) { w.Homes.Clear(); return; }
            if (ctx.Shore != null && ctx.Shore.Place != WorldPlace.Beach)
            {
                // The homes, the cottage and the club are at the beach; only the signpost comes along.
                w.Homes.RemoveAll(h => h.Kind.Kind != "sign" || !w.SignOn);
                if (w.SignOn && w.Homes.Count == 0) w.Homes.Add(new Home { Kind = HomeKinds.Find("sign"), X = ctx.Screen.MinX + (ctx.Screen.MaxX - ctx.Screen.MinX) * 0.86 });
                return;
            }
            var needed = new List<string>();
            ArpitasHouse(ctx);
            if (ctx.Shore != null && w.SignOn) needed.Add("sign");      // first, so the homes keep clear of it
            foreach (DesktopPet p in pets)
            {
                if (p.Done || p.Activity == PetActivity.Leaving) continue;
                string k = w.KindFor(p.Info.Id);
                if (k != null && k != "birdhouse" && !needed.Contains(k)) needed.Add(k);
            }
            if (ctx.Shore != null && !needed.Contains("club")) needed.Add("club");      // Club Arpita never closes
            w.Homes.RemoveAll(h => !needed.Contains(h.Kind.Kind) && h.Kind.Kind != "cottage" && h.Kind.Kind != "birdhouse");
            double width = ctx.Screen.MaxX - ctx.Screen.MinX;
            foreach (Home h in w.Homes)
                if (h.Underwater) h.X = ctx.Screen.MinX + ClubRoom.CenterX(width);
                else if (h.Kind.Kind != "birdhouse") h.X = MathUtil.Clamp(h.X, ctx.Screen.MinX + h.FootprintPt / 2, ctx.Screen.MaxX - h.FootprintPt / 2);
            foreach (string k in needed)
            {
                Home there = w.Homes.Find(h => h.Kind.Kind == k);
                if (there != null) { there.Underwater = k == "club" && ctx.Shore != null; continue; }
                var home = new Home { Kind = HomeKinds.Find(k), Underwater = k == "club" && ctx.Shore != null };
                if (k == "dog_bed" && w.BedX.HasValue) { home.X = MathUtil.Clamp(w.BedX.Value, ctx.Screen.MinX + home.FootprintPt / 2, ctx.Screen.MaxX - home.FootprintPt / 2); w.Homes.Add(home); continue; }
                if (home.Underwater) { home.X = ctx.Screen.MinX + ClubRoom.CenterX(width); w.Homes.Add(home); continue; }   // Club Arpita is down on the seabed
                if (k == "sign") { home.X = ctx.Screen.MinX + width * 0.86; w.Homes.Add(home); continue; }
                // Spread out along the taskbar (keeping clear of the dock at the right).
                double[] spots = { 0.12, 0.34, 0.56, 0.23, 0.45, 0.67, 0.06, 0.78, 0.29, 0.51, 0.17, 0.62, 0.40, 0.72, 0.02, 0.86 };
                home.X = ctx.Screen.MinX + width * spots[0];
                foreach (double f in spots)
                {
                    double x = MathUtil.Clamp(ctx.Screen.MinX + width * f, ctx.Screen.MinX + home.FootprintPt / 2, ctx.Screen.MaxX - home.FootprintPt / 2);
                    bool clear = true;
                    foreach (Home o in w.Homes)
                        if (!o.Underwater && o.Kind.Kind != "birdhouse" && Math.Abs(o.X - x) < (o.FootprintPt + home.FootprintPt) / 2 + 16) { clear = false; break; }
                    if (clear) { home.X = x; goto placed; }
                }
                // No clear spot: the most open one.
                {
                    double bestGap = -1;
                    for (double x = ctx.Screen.MinX + home.FootprintPt / 2; x <= ctx.Screen.MaxX - home.FootprintPt / 2; x += 10)
                    {
                        double gap = double.MaxValue;
                        foreach (Home o in w.Homes) if (!o.Underwater && o.Kind.Kind != "birdhouse") gap = Math.Min(gap, Math.Abs(o.X - x) - (o.FootprintPt + home.FootprintPt) / 2);
                        if (gap > bestGap) { bestGap = gap; home.X = x; }
                    }
                }
                placed:
                w.Homes.Add(home);
            }
        }

        /// <summary>From the middle of the cottage to the birdhouse on its side wall.</summary>
        public const double BirdhouseOut = 118;

        /// <summary>Arpita's house stands at the back of the land, with the birdhouse on the wall she chose.</summary>
        private static void ArpitasHouse(PetContext ctx)
        {
            World w = ctx.World;
            if (ctx.Shore == null) { w.Homes.RemoveAll(h => h.Kind.Kind == "cottage" || h.Kind.Kind == "birdhouse"); return; }
            Home house = w.Cottage;
            if (house == null)
            {
                house = new Home { Kind = HomeKinds.Find("cottage") };
                house.X = ctx.Screen.MinX + Math.Max(house.FootprintPt / 2, (ctx.Screen.MaxX - ctx.Screen.MinX) * 0.2);
                w.Homes.Insert(0, house);
            }
            Home bird = w.Homes.Find(h => h.Kind.Kind == "birdhouse");
            if (w.BirdhouseSide == "off") { if (bird != null) w.Homes.Remove(bird); return; }
            if (bird == null) w.Homes.Insert(1, bird = new Home { Kind = HomeKinds.Find("birdhouse"), Lift = 66 });
            bird.Flip = w.BirdhouseSide == "left";
            bird.X = house.X + (bird.Flip ? -BirdhouseOut : BirdhouseOut);
        }

        /// <summary>Spends some time at home: sleeping at night, hanging out by day.</summary>
        public static Visit HomeVisit(DesktopPet p, PetContext ctx, bool night, string kind = "home")
        {
            if (Arpita.LivesThere(p.Info.Id) && Arpita.GoInside(ctx, night ? Rng.Range(60, 140) : Rng.Range(15, 32)) is Visit cottage) return cottage;
            Home h = ctx.World.HomeOf(p.Info.Id);
            var v = new Visit { Kind = kind, Priority = kind == "home" ? 1 : 2 };
            if (h != null)
            {
                v.AtHome = true;
                if (h.Kind.Kind == "birdhouse") v.Lane = Shore.CottageLane;
                v.X = h.SlotX(HomeKinds.SlotFor(p.Info.Id));
                v.Perch = h.PerchPt;
                v.Clips = night ? h.Kind.NightClips : h.Kind.DayClips;
                if (h.Kind.Kind == "dog_bed") { v.Clips = new[] { "lie", "sit" }; v.ThenAfter = night ? 3 : 12; v.ThenClips = new[] { "sleep" }; }
            }
            else
            {
                v.X = p.Pos.X;
                v.Clips = night ? new[] { "sleep" } : new[] { "sit", "idle" };
            }
            v.Duration = night ? Rng.Range(60, 140) : Rng.Range(15, 30);
            return v;
        }

        // ================= Arpa's UFO =================

        private bool noticed, beamed;
        /// <summary>Calls it when she asked from underwater (once we're back up), and everyone has something to say about it.</summary>
        private void Ufo(PetContext ctx, IList<DesktopPet> pets)
        {
            World w = ctx.World;
            var cow = Find(pets, "clover") as GraphPet;
            if (cow == null || cow.Done) { w.UfoWanted = beamed = noticed = false; return; }
            if (w.UfoWanted && (ctx.Shore == null || ctx.Shore.Flood <= 0 && !ctx.Shore.Underwater))
            {
                w.UfoWanted = false;
                if (cow.Ufo == null) { cow.EndErrand(); cow.Trigger("ufo"); }
            }
            if (cow.Ufo != null && cow.Ufo.Beam && cow.Ufo.Time > 2.6 && !noticed)
            {
                noticed = beamed = true;
                var can = pets.Where(p => p != cow && !p.Done && p.SpeechLine == null && !(p.Errand is Visit v && v.Indoors) && p.Activity != PetActivity.Sleeping && p.Activity != PetActivity.Arriving && p.Activity != PetActivity.Leaving)
                    .OrderBy(p => (p.Info.IsPerson ? 0 : 1) + Rng.Range(0, 0.9));
                foreach (DesktopPet p in can) if (w.Voice.Speak(p, "ufo")) break;
            }
            if (cow.State == "ufo" || cow.State == "drop") return;
            if (beamed) { beamed = false; if (cow.SpeechLine == null) w.Voice.Speak(cow, "ufo_back"); }
            if (cow.Ufo == null) noticed = false;
        }

        // ================= Party! =================

        private void Party(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            World w = ctx.World;
            if (w.PartyRequested && (ctx.Shore == null || ctx.Shore.Calm(pets)))
            {
                w.PartyRequested = false;
                var marchers = new List<DesktopPet>();
                foreach (DesktopPet p in pets) { (p as DogPet)?.ReadyForParty(); if (Free(p, ctx, 9)) marchers.Add(p); }
                if (marchers.Count > 0)
                {
                    marchers.Sort((a, b) => b.Pos.X.CompareTo(a.Pos.X));   // the rightmost leads
                    double spacing = 95;
                    parade = new ParadePlan
                    {
                        Count = marchers.Count, Spacing = spacing,
                        Left = ctx.Screen.MinX + 70,
                        Right = ctx.Screen.MaxX - 90,
                    };
                    for (int i = 0; i < marchers.Count; i++) marchers[i].Give(new Parade(parade, i));
                    w.PartyOn = true;
                    w.PartyTime = 0;
                }
            }
            if (!w.PartyOn) return;
            w.PartyTime += dt;
            bool anyone = false;
            foreach (DesktopPet p in pets) if (p.Errand is Parade) { anyone = true; break; }
            if (!anyone || w.PartyTime > 60) { w.PartyOn = false; parade = null; return; }
            confettiT -= dt;
            if (confettiT <= 0)
            {
                confettiT = 0.35;
                w.Confetti(ctx.Screen.MinX, ctx.Screen.MaxX, ctx.FloorY + 260, 14);
            }
        }

        // ================= Treats =================

        private void Treats(PetContext ctx, IList<DesktopPet> pets)
        {
            foreach (Treat t in ctx.World.Treats)
            {
                if (t.Eaten) continue;
                if (t.ClaimedBy != null && (t.ClaimedBy.Done || !(t.ClaimedBy.Errand is Eat e && e.Treat == t))) t.ClaimedBy = null;
                if (t.ClaimedBy != null || !t.Landed) continue;
                DesktopPet best = null;
                double bestScore = double.MaxValue;
                foreach (DesktopPet p in pets)
                {
                    if (!Free(p, ctx, 5)) continue;
                    bool loves = TreatBook.Loves(p.Info.Id, t.Food);
                    double d = Math.Abs(p.Pos.X - t.X);
                    if (!loves && d > 700) continue;
                    double score = d - (loves ? 600 : 0);
                    if (score < bestScore) { bestScore = score; best = p; }
                }
                if (best == null) continue;
                t.ClaimedBy = best;
                best.Give(new Eat(t, TreatBook.Loves(best.Info.Id, t.Food)));
            }
        }

        // ================= Zorro's chases =================

        private void Chases(PetContext ctx, IList<DesktopPet> pets)
        {
            foreach (DesktopPet dog in pets)
            {
                if (dog.Errand != null || dog.Activity != PetActivity.Chasing) continue;
                DesktopPet prey = dog.ChaseTarget;
                if (prey == null || prey is StandInPet || Math.Abs(prey.Pos.X - dog.Pos.X) > 240) continue;
                if (!Free(prey, ctx, 6) || prey.Errand is Flee || prey.Errand is Scare) continue;
                if (prey.Info.Id == "mochi" && Rng.Chance(0.5))
                {
                    // Twix stands her ground and swipes back; the dog's the one who runs.
                    prey.Give(new React(new[] { "startled", "swipe", "sit" }, 0.6, 0, "swipe_back"));
                    dog.Give(new Flee(prey, "yelp", new[] { "bark", "idle" }));
                    continue;
                }
                Errand run = Reactions.Chased(prey, dog) ?? new Flee(dog, "run", new[] { "startled" });
                prey.Give(run);
            }
        }

        // ================= Snow =================

        private void Snow(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            World w = ctx.World;
            if (!w.Snowing || ctx.Shore != null && ctx.Shore.Place != WorldPlace.Beach) return;      // nowhere to shelter away from the beach
            var crowd = new Dictionary<double, int>();
            foreach (DesktopPet p in pets)
            {
                if (!Free(p, ctx, 3) || p is AtlasPet || p.Info.IsPerson) continue;      // people like the snow
                if (p.Errand != null && (p.Errand.Kind == "shelter" || p.Errand.Kind == "home" && w.HomeOf(p.Info.Id) != null)) continue;
                if (!Rng.Chance(dt * 1.2)) continue;   // they notice one by one
                p.Give(ShelterFor(p, ctx, crowd));
            }
        }

        /// <summary>Where this animal goes when it snows (and what it does there).</summary>
        public static Errand ShelterFor(DesktopPet p, PetContext ctx, Dictionary<double, int> crowd = null)
        {
            World w = ctx.World;
            string id = p.Info.Id;
            if (id == "pebble" || id == "pudding" && ctx.Shore != null) return new SnowPlay();      // they love it
            if (Arpita.LivesThere(id) && Arpita.GoInside(ctx, 0) is Visit cosy)
            {
                cosy.Kind = "shelter"; cosy.Priority = 3; cosy.Fast = true; cosy.Until = c => !c.World.Snowing;
                return cosy;
            }
            Home home = w.HomeOf(id);
            if (id == "tater")
            {
                // A capybara in a hot spring in the snow.
                var soak = new Visit { AtHome = home != null, Kind = "shelter", Priority = 3, X = home?.SlotX(0) ?? p.Pos.X, Clips = new[] { "soak", "lounge" } };
                soak.Until = c => !c.World.Snowing;
                return soak;
            }

            // Nearest roof: its own home, a window above, or a taskbar app icon.
            double bestX = double.NaN, bestD = double.MaxValue, perch = 0;
            string[] clips = { "sit", "loaf", "lie", "coil", "hidden", "rest", "idle" };
            if (home != null)
            {
                bestX = home.SlotX(HomeKinds.SlotFor(id));
                bestD = Math.Abs(bestX - p.Pos.X) * 0.6;   // home's a bit nicer
                perch = home.PerchPt;
                clips = home.Kind.DayClips;
            }
            double half = p.WidthPt / 2;
            foreach (Span s in w.Shelters)
            {
                double x = s.Kind == "icon" ? s.Mid : MathUtil.Clamp(p.Pos.X, s.X1 + half, s.X2 - half);
                if (s.X2 - s.X1 < half && s.Kind != "icon") continue;
                double d = Math.Abs(x - p.Pos.X);
                if (d < bestD)
                {
                    bestD = d; bestX = x; perch = 0;
                    clips = new[] { "sit", "loaf", "lie", "coil", "hidden", "rest", "idle" };
                }
            }
            if (p.Swims && home == null) bestX = p.Pos.X;    // they're fine in the water
            if (double.IsNaN(bestX)) bestX = p.Pos.X;
            if (crowd != null && perch == 0)
            {
                double key = Math.Round(bestX / 40);
                crowd.TryGetValue(key, out int n);
                crowd[key] = n + 1;
                bestX += (n % 2 == 0 ? 1 : -1) * ((n + 1) / 2) * 34;
            }
            var v = new Visit { AtHome = home != null && w.Shelters.Count == 0, Kind = "shelter", Priority = 3, X = bestX, Perch = perch, Clips = clips, Fast = true };
            v.Until = c => !c.World.Snowing;
            if (id == "mochi")
            {
                // Twix hates snow: puffs up and hisses at the sky first.
                v.Intro = new[] { "startled" };
                v.IntroSecs = 1.0;
            }
            return v;
        }

        // ================= Night, homes, friends, mischief =================

        private void Routines(double dt, PetContext ctx, IList<DesktopPet> pets)
        {
            World w = ctx.World;
            if (w.PartyOn) return;

            foreach (DesktopPet p in pets)
            {
                if (p is AtlasPet || !Free(p, ctx, 1) || p.Errand != null) continue;
                if (p.Activity == PetActivity.Chasing || p.Activity == PetActivity.Fleeing) continue;
                double rate = w.IsNight ? NightBedtimeRate : DayVisitRate;
                if (p.Info.IsPerson) { if (p.OutFor < PeopleSettle) continue; rate *= PeopleHomeRate; }
                if (Rng.Chance(rate * dt)) p.Give(HomeVisit(p, ctx, w.IsNight));
            }

            // The dogs curl up together.
            DesktopPet zorro = Find(pets, "zorro"), bruno = Find(pets, "bruno");
            if (zorro != null && bruno != null && Free(zorro, ctx, 2) && Free(bruno, ctx, 2) && zorro.Errand == null && bruno.Errand == null
                && zorro.Activity != PetActivity.Chasing && Rng.Chance(DogNapRate * (w.IsNight ? 3 : 1) * dt))
                DogNap(zorro, bruno, ctx);

            // Gilly hitches a ride on Sheldon's shell.
            DesktopPet gilly = Find(pets, "gilly"), sheldon = Find(pets, "sheldon");
            if (gilly != null && sheldon != null && gilly.Errand == null && Free(gilly, ctx, 3) && sheldon.Errand == null
                && sheldon.CurrentClip != "hidden" && sheldon.CurrentClip != "retract" && Rng.Chance(GillyRideRate * dt))
                gilly.Give(new Ride(sheldon, Rng.Range(25, 45), new[] { "rest", "happy", "idle" }, false,
                    () => sheldon.Errand == null && sheldon.CurrentClip != "retract" && sheldon.CurrentClip != "hidden"));

            // Quacky hops on Arpa's back while she floats.
            DesktopPet quacky = Find(pets, "quacky");
            if (Find(pets, "clover") is GraphPet arpa && quacky != null && quacky.Errand == null && Free(quacky, ctx, 3)
                && arpa.Errand == null && arpa.State == "float" && Rng.Chance(QuackyRideRate * dt))
                quacky.Give(new Ride(arpa, 50, new[] { "sit", "idle" }, true,
                    () => arpa.Errand == null && (arpa.State == "float" || arpa.State == "swim" || arpa.State == "happy" || arpa.State == "curious")));

            // Manny sprays someone with water hearts.
            DesktopPet manav = Find(pets, "bubbles");
            if (manav != null && manav.Errand == null && Free(manav, ctx, 4) && Ready(manav) && Rng.Chance(SprayRate * dt))
            {
                var targets = new List<DesktopPet>();
                foreach (DesktopPet p in pets)
                    if (p != manav && Free(p, ctx, 4) && p.Errand == null) targets.Add(p);
                if (targets.Count > 0)
                {
                    manav.Give(new Spray(targets[Rng.Source.Next(targets.Count)]));
                    Rest(manav, 25);
                }
            }

            // Twix picks a fight with a dog.
            DesktopPet twix = Find(pets, "mochi");
            if (twix != null && twix.Errand == null && Free(twix, ctx, 4) && Ready(twix) && Rng.Chance(TwixScareRate * dt))
            {
                DesktopPet dog = null;
                foreach (DesktopPet p in pets)
                    if (p.Info.HasTag("dog") && Free(p, ctx, 4) && p.Errand == null && Math.Abs(p.Pos.X - twix.Pos.X) < 450) { dog = p; break; }
                if (dog != null) { twix.Give(new Scare(dog)); Rest(twix, 30); }
            }

            // Tater goes for a soak in his hot spring.
            DesktopPet tater = Find(pets, "tater");
            if (tater != null && tater.Errand == null && Free(tater, ctx, 2) && Ready(tater) && Rng.Chance(TaterSoakRate * dt))
            {
                Home spring = w.HomeOf("tater");
                tater.Give(new Visit { AtHome = spring != null, Kind = "soak", Priority = 2, X = spring?.SlotX(0) ?? tater.Pos.X, Clips = new[] { "soak" }, Duration = Rng.Range(30, 60) });
                Rest(tater, 40);
            }
        }

        public static void DogNap(DesktopPet zorro, DesktopPet bruno, PetContext ctx)
        {
            Home bed = ctx.World.HomeOf("zorro");
            double mid = bed != null ? bed.X : (zorro.Pos.X + bruno.Pos.X) / 2;
            double perch = bed?.PerchPt ?? 0;
            double dur = Rng.Range(30, 60);
            zorro.Give(new Visit { AtHome = true, Kind = "nap", Priority = 2, X = bed != null ? bed.SlotX(0) : mid - 28, Perch = perch, Clips = new[] { "lie" }, ThenAfter = 2.5, ThenClips = new[] { "sleep" }, Duration = dur, Face = true, FaceRight = true });
            bruno.Give(new Visit { AtHome = true, Kind = "nap", Priority = 2, X = bed != null ? bed.SlotX(1) : mid + 28, Perch = perch, Clips = new[] { "lie" }, ThenAfter = 3.5, ThenClips = new[] { "sleep" }, Duration = dur, Face = true, FaceRight = false });
        }
    }
}
