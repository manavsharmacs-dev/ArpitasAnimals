using System;
using System.Collections.Generic;
using System.Linq;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>Activities shared by the three new animals. Coordinates are in screen points, y up.</summary>
    public sealed class AnimalPlay
    {
        private sealed class Shot
        {
            public DesktopPet Target;
            public Effect Picture;
            public double X, Y, Age;
        }
        private readonly List<Shot> shots = new List<Shot>();
        private readonly Dictionary<DesktopPet, string> variants = new Dictionary<DesktopPet, string>();
        private DesktopPet trimmer, sheep, mount;
        private double trimTime, inkWait = 10, hideLeft, hideWait = 18, rideLeft, caveLeft, caveWait = 55, inkPose;
        private bool trimming;
        private readonly List<Effect> flies = new List<Effect>();
        private double flyRest;
        private string camo = "default";
        private Vec held;               // where this has put Inky: his swimming would nudge him a little every frame
        private bool holding;
        public double CutAt;
        public Action<double> OnCut;

        private static DesktopPet Find(IList<DesktopPet> pets, string id) => pets.FirstOrDefault(p => !p.Done && p.Info.Id == id);
        public bool Busy(DesktopPet p) => p != null && (p == trimmer || p == sheep);
        private string Wool()
        {
            double age = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - CutAt;
            return CutAt <= 0 || age >= 240 ? "default" : "wool_" + Math.Min(4, (int)(Math.Max(0, age) / 60) + 1);
        }
        /// <summary>The special drawings it has on now: how much wool she has, what he's blending in with.</summary>
        public string VariantOf(DesktopPet p) => variants.TryGetValue(p, out string v) ? v : "default";
        private void Variant(DesktopPet p, string name, Action<DesktopPet, string> apply)
        {
            if (!variants.TryGetValue(p, out string old)) old = "default";
            if (old == name) return;
            variants[p] = name; apply(p, name);
        }
        private void FinishTrim() { trimmer = sheep = null; trimming = false; trimTime = 0; }
        public bool Trim(PetContext ctx, IList<DesktopPet> pets)
        {
            DesktopPet a = Find(pets, "arpita"), b = Find(pets, "boop");
            if (a?.Errand is Adore) a.EndErrand();          // the squishing can wait
            if (b?.Errand is Adored || b?.Errand is Visit) b.EndErrand();
            if (a == null || b == null || Busy(a) || ctx.World.PartyOn || ctx.Shore != null && ctx.Shore.Flood > 0 ||
                Shore.InWater(a) || Shore.InWater(b) || a.Errand != null || b.Errand != null ||
                a.Activity == PetActivity.Leaving || b.Activity == PetActivity.Leaving ||
                a.Activity == PetActivity.Arriving || b.Activity == PetActivity.Arriving) return false;
            trimmer = a; sheep = b; trimTime = 0; trimming = false;
            return true;
        }
        private bool Ink(DesktopPet a, PetContext ctx, IList<DesktopPet> pets)
        {
            if (ctx.Shore == null || !Shore.InWater(a) || shots.Count >= 5 || ctx.Shore.Flood > 0.3) return false;      // deep down there's nobody on land to see
            double x = a.Pos.X, y = a.Pos.Y + a.HeightPt / 2;
            var targets = new List<DesktopPet>();
            foreach (DesktopPet p in pets)
            {
                if (p == a || p.Done || Shore.InWater(p) || p.Errand is Visit v && v.Indoors ||
                    p.Activity == PetActivity.Leaving || p.Activity == PetActivity.Arriving) continue;
                double dx = p.Pos.X - x, dy = p.Pos.Y + p.HeightPt / 2 - y;
                if (dx * dx + dy * dy > 320 * 320 || shots.Exists(s => s.Target == p)) continue;
                targets.Add(p);
            }
            if (targets.Count == 0) return false;
            var e = new Effect { Kind = "ink_splat", X = x, Y = y, Life = 3.65 };
            ctx.World.Effects.Add(e);
            shots.Add(new Shot { Target = targets[Rng.Source.Next(targets.Count)], Picture = e, X = x, Y = y });
            inkWait = Rng.Range(14, 30); inkPose = 1.8; hideLeft = 0;
            return true;
        }
        private bool Latch(DesktopPet a, PetContext ctx, IList<DesktopPet> pets, double dist = 240)
        {
            if (ctx.Shore == null || !Shore.InWater(a)) return false;
            DesktopPet best = null;
            foreach (DesktopPet p in pets)
                if (p != a && !p.Done && Shore.Of(p.Info.Id) == Habitat.Swimmer && Shore.InWater(p) && !(p.Errand is Swim at && at.Inside) &&
                    Math.Abs(p.Pos.X - a.Pos.X) < dist) { best = p; dist = Math.Abs(p.Pos.X - a.Pos.X); }
            if (best == null) return false;
            mount = best; rideLeft = 9; hideLeft = caveLeft = 0;
            return true;
        }
        private void Hide(DesktopPet a, PetContext ctx, IList<Dictionary<string, object>> decor)
        {
            if (ctx.Shore == null || !Shore.InWater(a)) return;
            string choice = "camo_rock";
            double best = 180;
            if (decor != null)
                foreach (var d in decor)
                {
                    if (!d.ContainsKey("x") || !d.ContainsKey("y") || !d.ContainsKey("kind")) continue;
                    double x = Convert.ToDouble(d["x"]) / 1280 * ctx.Shore.Width;
                    double up = 8 + (650 - Convert.ToDouble(d["y"])) * 1.5;
                    double dx = x - a.Pos.X, dy = ctx.Shore.Waterline - ctx.Shore.SeaDepth + up - (a.Pos.Y + a.HeightPt / 2);
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist < best) { best = dist; choice = (d["kind"] as string) == "coral" ? "camo_coral" : "camo_kelp"; }
                }
            if (best == 180 && a.Pos.Y < ctx.Shore.Waterline - ctx.Shore.SeaDepth + Shore.Seabed + 130) choice = "camo_sand";
            camo = choice; hideLeft = 10; rideLeft = caveLeft = 0; mount = null;
        }
        public bool Click(DesktopPet p, PetContext ctx, IList<DesktopPet> pets)
        {
            if (p.Info.Id == "boop") return Trim(ctx, pets);
            if (p.Info.Id == "inky" && hideLeft > 0) { hideLeft = 0; p.Say("Peek!", 1.5); return true; }
            if (p.Info.Id == "teddy" && ctx.World.IsNight) { Fireflies(p, ctx, 9); flyRest = 10; return true; }
            return false;
        }
        public bool Command(string id, string key, PetContext ctx, IList<DesktopPet> pets, IList<Dictionary<string, object>> decor)
        {
            if (id == "boop" && key == "trim")
            {
                if (!Trim(ctx, pets)) Find(pets, id)?.Say("Where's Arpita?", 2);
                return true;
            }
            DesktopPet p = Find(pets, id);
            if (p == null) return false;
            if (id == "inky")
            {
                switch (key)
                {
                    case "ink": if (!Ink(p, ctx, pets)) p.Say("Nobody close enough!", 2); return true;
                    case "camouflage": Hide(p, ctx, decor); return true;
                    case "latch": if (!Latch(p, ctx, pets, 1e9)) p.Say("No swimmer nearby!", 2); return true;
                    case "cave": caveLeft = 14; hideLeft = rideLeft = 0; mount = null; return true;
                }
            }
            if (id == "teddy" && key == "fireflies") { Fireflies(p, ctx, 9); flyRest = 10; return true; }
            if (id == "teddy" && key == "ride")
            {
                if (!Arpita.Start("deer", Find(pets, Arpita.Id), ctx, pets)) p.Say("Where's Arpita?", 2);
                return true;
            }
            if (id == "teddy" && key == "greet") { p.Say("Oh, hello!", 2); (p as GraphPet)?.Trigger("greet"); return true; }
            return false;
        }
        private static void Fireflies(DesktopPet p, PetContext ctx, int n)
        {
            for (int i = 0; i < n; i++)
                ctx.World.Puff("firefly", p.Pos.X + (p.FacingRight ? 36 : -36) + Rng.Range(-18, 18), p.Pos.Y + Rng.Range(78, 102),
                    Rng.Range(-35, 35), Rng.Range(12, 38), Rng.Range(2, 4));
        }
        public void Update(double dt, PetContext ctx, IList<DesktopPet> pets, IList<Dictionary<string, object>> decor,
                           Action<DesktopPet, string> apply)
        {
            foreach (DesktopPet p in new List<DesktopPet>(variants.Keys)) if (p.Done || !pets.Contains(p)) variants.Remove(p);
            DesktopPet b = Find(pets, "boop");
            if (b != null) Variant(b, Wool(), apply);
            if (trimmer != null)
            {
                if (b != sheep || !pets.Contains(trimmer) || trimmer.Done || sheep.Done || trimmer.Errand != null ||
                    sheep.Errand != null || ctx.World.PartyOn || ctx.Shore != null && ctx.Shore.Flood > 0) FinishTrim();
                else
                {
                    trimTime += dt;
                    double dx = sheep.Pos.X + (trimmer.Pos.X < sheep.Pos.X ? -56 : 56) - trimmer.Pos.X;
                    double dl = sheep.Lane - trimmer.Lane;
                    trimmer.FacingRight = dx > 0;
                    if (!trimming)
                    {
                        trimmer.Pose("walk", dt);
                        trimmer.Lane += MathUtil.Clamp(dl, -50 * dt, 50 * dt); trimmer.LaneTarget = trimmer.Lane;
                        double y = ctx.Shore == null ? ctx.FloorY : ctx.Shore.LandY + trimmer.Lane;
                        trimmer.Pos = new Vec(trimmer.Pos.X + MathUtil.Clamp(dx, -75 * dt, 75 * dt), y);
                        if (Math.Abs(dx) < 4 && Math.Abs(dl) < 3) { trimming = true; trimTime = 0; }
                        else if (trimTime > 25) FinishTrim();
                    }
                    else
                    {
                        trimmer.FacingRight = sheep.Pos.X > trimmer.Pos.X; trimmer.Pose("pet", dt); sheep.Pose("trim", dt);
                        if (trimTime >= 3) { CutAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); OnCut?.Invoke(CutAt); FinishTrim(); }
                    }
                }
            }
            DesktopPet ink = Find(pets, "inky");
            if (ink != null && ctx.Shore != null && Shore.InWater(ink))
            {
                inkWait -= dt; hideWait -= dt; caveWait -= dt; inkPose -= dt;
                bool atIt = rideLeft > 0 || caveLeft > 0 || ink.Errand is Swim c && c.Inside;         // one thing at a time
                if (atIt) { inkWait = Math.Max(inkWait, 2); hideWait = Math.Max(hideWait, 4); }
                if (inkWait <= 0 && !Ink(ink, ctx, pets)) inkWait = 3;
                if (hideWait <= 0) { Hide(ink, ctx, decor); hideWait = Rng.Range(22, 45); }
                if (!atIt && hideLeft <= 0 && Rng.Chance(dt / 80)) Latch(ink, ctx, pets);
                if (caveWait <= 0 && ctx.Shore.Underwater && ctx.Shore.Flood > 0.99 && !atIt)
                { caveLeft = 14; caveWait = Rng.Range(65, 110); }
                hideLeft = Math.Max(0, hideLeft - dt); rideLeft = Math.Max(0, rideLeft - dt); caveLeft = Math.Max(0, caveLeft - dt);
                Variant(ink, hideLeft > 0 ? camo : "default", apply);
                bool hold = rideLeft > 0 || caveLeft > 0 && ctx.Shore.Underwater || hideLeft > 0 && ctx.Shore.Underwater;
                if (hold && !holding) held = ink.Pos;
                holding = hold;
                if (rideLeft > 0 && mount != null && pets.Contains(mount) && !mount.Done && Shore.InWater(mount))
                {
                    // Over to them, and then he holds on to their back.
                    double dx = mount.Pos.X - (mount.FacingRight ? 12 : -12) - held.X, dy = mount.Pos.Y + Shore.Middle(mount, mount.CurrentClip) + 2 - held.Y, far = Math.Sqrt(dx * dx + dy * dy);
                    bool on = far < 26; double go = on ? 1 : Math.Min(1, 280 * dt / far);
                    ink.Pos = held = new Vec(held.X + dx * go, held.Y + dy * go);
                    if (!on) rideLeft = Math.Max(rideLeft, 7);
                    ink.FacingRight = on ? mount.FacingRight : dx > 0; ink.Pose(on ? "latch" : "swim", dt);
                    (ink.Errand as Swim)?.PlaceAt(ink, ctx.Shore);
                }
                else if (caveLeft > 0 && ctx.Shore.Underwater)
                {
                    double x = ClubRoom.CaveX(ctx.Shore.Width), y = ctx.Shore.Waterline - ctx.Shore.SeaDepth + ClubRoom.CaveUp + 4;
                    double k = Math.Min(1, dt * 1.8);
                    ink.Pos = held = new Vec(held.X + (x - held.X) * k, held.Y + (y - held.Y) * k);
                    bool home = Math.Abs(x - held.X) + Math.Abs(y - held.Y) < 12;
                    if (!home) ink.FacingRight = x > held.X;
                    ink.Pose(home ? "sleep" : "swim", dt); (ink.Errand as Swim)?.PlaceAt(ink, ctx.Shore);
                }
                else if (hideLeft > 0) { ink.Pose("camouflage", dt); if (holding) { ink.Pos = held; (ink.Errand as Swim)?.PlaceAt(ink, ctx.Shore); } }      // and not a muscle moves
                else if (inkPose > 0) ink.Pose("ink", dt);
            }
            else { hideLeft = rideLeft = caveLeft = 0; mount = null; if (ink != null) Variant(ink, "default", apply); }
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot s = shots[i]; s.Age += dt;
                if (!pets.Contains(s.Target) || s.Target.Done || Shore.InWater(s.Target) || s.Age >= 3.65 || ctx.Shore != null && ctx.Shore.Flood > 0.3)
                { ctx.World.Effects.Remove(s.Picture); shots.RemoveAt(i); continue; }
                double k = Math.Min(1, s.Age / 0.65), x = s.Target.Pos.X, y = s.Target.Pos.Y + s.Target.HeightPt * 0.55;
                s.Picture.X = s.X + (x - s.X) * k; s.Picture.Y = s.Y + (y - s.Y) * k + Math.Sin(k * Math.PI) * 30;
                if (ink != null && s.Age >= 0.65 && s.Age < 0.65 + dt)
                {
                    Errand reaction = Reactions.Sprayed(s.Target, ink);
                    if (reaction != null && s.Target.Errand == null && !Busy(s.Target)) s.Target.Give(reaction);
                }
            }
            flies.RemoveAll(e => !ctx.World.Effects.Contains(e));
            DesktopPet teddy = Find(pets, "teddy");
            flyRest = Math.Max(0, flyRest - dt);
            if (teddy != null && !Shore.InWater(teddy) && !(ctx.Shore != null && ctx.Shore.Flood > 0.1) && ctx.World.IsNight && flyRest == 0)
            {
                if (flies.Count == 0)
                    for (int i = 0; i < 3; i++)
                    {
                        var e = new Effect { Kind = "firefly", Life = 2 };
                        flies.Add(e); ctx.World.Effects.Add(e);
                    }
                for (int i = 0; i < flies.Count; i++)
                {
                    double phase = ctx.World.Now * 2 + i * 2.1;
                    Effect e = flies[i]; e.Age = 0; e.Vx = e.Vy = 0;
                    e.X = teddy.Pos.X + (teddy.FacingRight ? 36 : -36) + (i - 1) * 20 + Math.Sin(phase) * 7;
                    e.Y = teddy.Pos.Y + 100 + Math.Cos(phase) * 6;
                }
            }
            else
            {
                foreach (Effect e in flies) ctx.World.Effects.Remove(e);
                flies.Clear();
            }
        }
    }
}
