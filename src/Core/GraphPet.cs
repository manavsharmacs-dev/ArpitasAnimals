using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// The shared companion engine for the new animals: plays clips with the registry's timings and
    /// moves between states using the animal's behaviour graph from characters.json (its configurable
    /// personality: which states, how long, how likely). Ground controller for now; the flight, water,
    /// climb and hop controllers plug in here as the other animals are added.
    ///
    /// Sheldon's graph, for example:  idle → walk / sleep / nibble / retract;
    /// retract → hidden → peek (→ hidden or emerge) or emerge → idle.
    /// </summary>
    public sealed class GraphPet : DesktopPet
    {
        private readonly bool amphibious;
        private readonly Graph graph;
        private readonly bool aquatic;
        private GraphNode node;
        private double left;            // seconds left in this state
        private double clipLen;         // one-shot clip length
        private double targetX;
        private double arriveT;
        private bool arriving = true, leaving;
        private double nextBlink;
        private double hopT = -1;
        private double startleCooldown;
        private double friendCooldown;

        /// <summary>Seconds since the current state began (friends use it to react to a fresh leap).</summary>
        public double StateTime { get; private set; }
        private double motionT;
        private double targetY;
        private double slideSpeed;

        public GraphPet(PetInfo info, SpriteSet sprites, Func<double> size, double startX, CompanionSpec spec) : base(info, sprites, size)
        {
            graph = spec.Graph ?? throw new ArgumentException(spec.Id + " has no behaviour graph");
            aquatic = HasController(spec, "aquatic");
            amphibious = aquatic && HasController(spec, "ground");
            Pos = new Vec(startX, 0);
            FacingRight = Rng.Bool();
            Enter(graph.Start);
        }

        public string State => node.Name;

        public override bool Swims => aquatic && !amphibious;
        public override double RestY(PetContext ctx) => !Swims ? base.RestY(ctx) : ctx.Shore != null ? ctx.Shore.FloatY(this) : ctx.FloorY + 34;

        protected override void Settle()
        {
            if (!leaving) Enter(graph.Start);
        }

        protected override PetActivity OwnActivity
        {
            get
            {
                if (leaving) return PetActivity.Leaving;
                if (arriving) return PetActivity.Arriving;
                if (node.Move != null) return PetActivity.Walking;
                return node.Clip == "sleep" ? PetActivity.Sleeping : PetActivity.Idle;
            }
        }

        public override bool WantsFastTicks => arriving || leaving || hopT >= 0 || node.Move != null || Ufo != null;

        /// <summary>The animal's own panel settings (toggles like Arpa's "ufo_mode"); set by the app.</summary>
        public Func<string, string, string> Setting = (key, fallback) => fallback;

        /// <summary>A UFO hovering over this animal (Arpa's UFO mode), for the app to draw; null when none.
        /// Points, y up: saucer centre, whether the tractor beam is on, and where the beam ends.</summary>
        public sealed class UfoInfo { public double X, Y, BeamTo; public bool Beam; public double Time; }
        public UfoInfo Ufo { get; private set; }
        private double ufoLift, ufoX0, ufoFall, ufoDur;
        private bool ufoLeaving;

        // ================= Commands =================

        /// <summary>Jump to a state if the graph has it (panel buttons like "Hide in his shell").</summary>
        public bool Trigger(string state)
        {
            if (leaving || !graph.Nodes.ContainsKey(state)) return false;
            Enter(state);
            asked = true;        // she pressed the button: let Bandit climb
            return true;
        }

        /// <summary>Runs an event through the graph ("click", "startled").</summary>
        public bool Fire(string evt)
        {
            string to = graph.OnEvent(evt, node.Name);
            if (to == null || leaving) return false;
            if (to != node.Name) Enter(to);
            return true;
        }

        public override void Hop()
        {
            if (Fire("click")) return;
            if (hopT < 0) hopT = 0;
        }

        public override void CallTo(double x)
        {
            if (leaving) return;
            targetX = x;
            foreach (GraphNode candidate in graph.Nodes.Values)
                if (candidate.Move == "wander" || candidate.Move == "swim")
                {
                    Enter(candidate.Name, keepTarget: true, secs: 60);
                    return;
                }
            if (graph.Nodes.ContainsKey("hop")) Enter("hop", keepTarget: true);
        }

        public override void Leave(PetContext ctx)
        {
            leaving = true;
            double half = WidthPt / 2;
            targetX = Pos.X < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? ctx.Screen.MinX - half - 10 : ctx.Screen.MaxX + half + 10;
            Play(Sprites.Has("walk") ? "walk" : Sprites.Has("swim") ? "swim" : "idle");
        }

        /// <summary>How high a leap is: they crouch, push off, and land before the clip is over (see "hop" in tools/new_animals.py).</summary>
        public static double Bound(double k, double peak) { double u = MathUtil.Clamp((k - 0.15) / 0.68, 0, 1); return 4 * u * (1 - u) * peak; }

        // ================= States =================

        private void Enter(string name, bool keepTarget = false, double secs = -1)
        {
            asked = false;
            if (!graph.Nodes.TryGetValue(name, out GraphNode n)) n = graph.Nodes[graph.Start];
            bool wasClimbing = node != null && node.Move == "climb";
            node = n;
            StateTime = 0;
            Play(n.Clip);
            ClipTime = 0;
            motionT = 0;
            if (n.Move == "slide") targetX = double.NaN;
            clipLen = Sprites.Has(n.Clip) ? Sprites.Get(n.Clip).Frames.Length * Sprites.Get(n.Clip).SecondsPerFrame : 0.5;
            left = secs > 0 ? secs : n.Once ? clipLen : Rng.Range(n.MinSecs, Math.Max(n.MinSecs, n.MaxSecs));
            if (n.Move == "ufo") { ufoDur = left; ufoX0 = Pos.X; ufoLift = 0; ufoLeaving = false; }
            if (n.Move == "drop") ufoFall = 0;
            if (n.Move != "wander" && IsAquaticMove(n.Move) && !keepTarget) targetX = double.NaN;
            if (n.Move == "wander" && !keepTarget) targetX = double.NaN;
            if ((n.Move == "climb" || n.Move == "hop") && !keepTarget && !wasClimbing) { targetX = double.NaN; targetY = double.NaN; }
            nextBlink = Rng.Range(2.5, 6);
        }

        private void Advance()
        {
            double total = 0;
            foreach (var kv in node.Next) total += Math.Max(0, kv.Value);
            if (total <= 0) { Enter(graph.Start); return; }
            // States behind a switched-off toggle (e.g. UFO mode off) are skipped.
            var allowed = new List<KeyValuePair<string, double>>();
            foreach (var kv in node.Next)
            {
                if (graph.Nodes.TryGetValue(kv.Key, out GraphNode target) && target.Requires != null
                    && Setting(target.Requires, "on") == "off") continue;
                if (onShore && !Swims && target != null && NeedsMoreThanLand(target)) continue;
                allowed.Add(kv);
            }
            if (allowed.Count != node.Next.Count)
            {
                total = 0;
                foreach (var kv in allowed) total += Math.Max(0, kv.Value);
                if (total <= 0) { Enter(graph.Start); return; }
                double rr = Rng.Source.NextDouble() * total;
                foreach (var kv in allowed)
                {
                    rr -= Math.Max(0, kv.Value);
                    if (rr <= 0) { Enter(kv.Key); return; }
                }
                Enter(allowed[allowed.Count - 1].Key);
                return;
            }
            double r = Rng.Source.NextDouble() * total;
            foreach (var kv in node.Next)
            {
                r -= Math.Max(0, kv.Value);
                if (r <= 0) { Enter(kv.Key); return; }
            }
            Enter(node.Next[node.Next.Count - 1].Key);
        }

        // ================= The loop =================

        public override void Update(double dt, PetContext ctx)
        {
            if (Done) return;
            ClipTime += dt;
            double half = WidthPt / 2;
            double minX = ctx.Screen.MinX + half, maxX = Math.Max(minX, ctx.Screen.MaxX - half);
            onShore = ctx.Shore != null;
            if (onShore && !Swims && !leaving && NeedsMoreThanLand(node) && !asked) Enter(graph.Start);
            bool inWater = aquatic && (!amphibious || IsAquaticMove(node.Move) || node.Clip == "splash");
            double floorY = Swims ? RestY(ctx) : inWater && !onShore ? ctx.FloorY + 34 : ctx.FloorY;

            double lift = 0;
            if (arriving)
            {
                // Drops in just above the taskbar, like the others.
                arriveT += dt;
                double fall = Math.Max(0, 1 - arriveT / 0.35);
                lift = 60 * fall * fall;
                if (arriveT >= 0.35) arriving = false;
            }
            if (hopT >= 0)
            {
                hopT += dt;
                double k = hopT / 0.4;
                if (k >= 1) hopT = -1; else lift += 4 * k * (1 - k) * 10 * Scale / 2;
            }

            if (leaving)
            {
                Play(Sprites.Has("walk") ? "walk" : Sprites.Has("swim") ? "swim" : "idle");
                if (Step(targetX, Info.RunSpeed, dt)) Done = true;
                Pos = new Vec(Pos.X, floorY);
                return;
            }

            StateTime += dt;

            // Leaping together: when a swimming friend nearby has just leapt or flipped, join in
            // (graph event "friend_leap"; the cow and Bubbles do this with each other).
            friendCooldown -= dt;
            if (aquatic && friendCooldown <= 0 && graph.Events.ContainsKey("friend_leap"))
                foreach (DesktopPet p in ctx.Pets)
                {
                    if (p == this || p.Done || !(p is GraphPet friend) || !friend.Info.HasTag("aquatic")) continue;
                    if ((friend.State == "leap" || friend.State == "flip") && friend.StateTime < 0.25 && Math.Abs(friend.Pos.X - Pos.X) < 320)
                    {
                        if (Fire("friend_leap")) { targetX = friend.Pos.X + (Pos.X < friend.Pos.X ? -50 : 50); friendCooldown = 3; }
                        break;
                    }
                }

            // Startled when another animal races past close by (dogs chasing, Quacky fleeing).
            startleCooldown -= dt;
            if (startleCooldown <= 0)
                foreach (DesktopPet p in ctx.Pets)
                {
                    if (p == this || p.Done) continue;
                    var a = p.Activity;
                    if ((a == PetActivity.Chasing || a == PetActivity.Fleeing) && Math.Abs(p.Pos.X - Pos.X) < 110)
                    {
                        Fire("startled");
                        startleCooldown = 6;
                        break;
                    }
                }

            left -= dt;
            double motionLift = 0;
            if (aquatic && node.Move == "swim")
            {
                if (double.IsNaN(targetX))
                {
                    double span = 120 + 260 * Info.Stats[0] / 5.0;
                    targetX = MathUtil.Clamp(Pos.X + Rng.Range(-span, span), minX, maxX);
                    // "follow": usually swim over to hang out near a friend (the cow near Bubbles)
                    if (node.Follow != null && Rng.Chance(0.7))
                        foreach (DesktopPet p in ctx.Pets)
                            if (p != this && !p.Done && p.Info.HasTag(node.Follow))
                            {
                                targetX = MathUtil.Clamp(p.Pos.X + Rng.Range(-90, 90), minX, maxX);
                                break;
                            }
                }
                motionLift = Math.Sin(ctx.Now * 4.0) * 2.0;
                if (Step(MathUtil.Clamp(targetX, minX, maxX), Info.WalkSpeed, dt) || left <= 0)
                {
                    targetX = double.NaN;
                    Advance();
                }
            }
            else if (aquatic && (node.Move == "leap" || node.Move == "flip"))
            {
                if (double.IsNaN(targetX))
                {
                    double span = 100 + 180 * Info.Stats[0] / 5.0;
                    targetX = MathUtil.Clamp(Pos.X + Rng.Range(-span, span), minX, maxX);
                }
                if (motionT <= 0) ctx.Shore?.Splash(Pos.X, 8);
                motionT += dt;
                double k = Math.Min(1, motionT / Math.Max(0.35, onShore ? 1.0 : clipLen));
                if (onShore) { ShowFrame(Math.Min(FrameCount - 1, (int)(k * FrameCount))); left = 1; }   // out of real water: higher and slower
                motionLift = 4 * k * (1 - k) * (onShore ? 112 : 28) + (node.Move == "flip" ? Math.Sin(k * Math.PI) * 4 : 0);
                Step(MathUtil.Clamp(targetX, minX, maxX), Info.RunSpeed * 0.55, dt);
                if (k >= 1 || left <= 0) { if (onShore) ctx.Shore.Splash(Pos.X, 10); targetX = double.NaN; Advance(); }
            }
            else if (node.Move == "ufo")
            {
                // Saucer glides in, beam switches on, she floats up and drifts around in the beam.
                motionT += dt;
                double hover = Math.Min(floorY + 200, ctx.Screen.MaxY - 30);
                double arrive = Math.Min(1, motionT / 1.4);
                double rise = MathUtil.Clamp((motionT - 1.4) / 2.4, 0, 1);
                double e = rise * rise * (3 - 2 * rise);
                double top = hover - floorY - 70;                       // how high she floats (below the saucer)
                ufoLift = Math.Max(0, top) * e;
                double drift = motionT > 3.8 ? Math.Sin((motionT - 3.8) * 0.8) * 70 : 0;
                double x = MathUtil.Clamp(ufoX0 + drift, minX, maxX);
                Pos = new Vec(x, Pos.Y);
                if (motionT > 3.8) FacingRight = Math.Cos((motionT - 3.8) * 0.8) >= 0;   // face the way she drifts
                motionLift = ufoLift + (rise >= 1 ? Math.Sin(motionT * 2.2) * 3 : 0);
                double saucerY = ctx.Screen.MaxY + 40 + (hover - ctx.Screen.MaxY - 40) * (1 - (1 - arrive) * (1 - arrive));
                bool flicker = left < 0.7 && ((int)(left * 12)) % 2 == 0;
                Ufo = new UfoInfo { X = x, Y = saucerY, Beam = motionT > 1.1 && !flicker, BeamTo = floorY + motionLift + 6 * Scale, Time = motionT };
                if (left <= 0) Advance();
            }
            else if (node.Move == "drop")
            {
                // Beam off: she drops back into the water (gravity), and the saucer zooms away.
                motionT += dt;
                ufoFall += 900 * dt;
                ufoLift = Math.Max(0, ufoLift - ufoFall * dt);
                motionLift = ufoLift;
                ufoLeaving = true;
                if (ufoLift <= 0) Advance();
            }
            else if (aquatic && (node.Move == "dive" || node.Move == "surface"))
            {
                motionT += dt;
                double k = Math.Min(1, motionT / Math.Max(0.3, clipLen));
                motionLift = node.Move == "dive" ? 10 * (1 - k) : -10 * (1 - k);
                if (k >= 1 || left <= 0) Advance();
            }
            else if (!aquatic && node.Move == "climb")
            {
                if (double.IsNaN(targetX))
                    targetX = Pos.X < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? minX : maxX;
                if (double.IsNaN(targetY))
                    targetY = Math.Max(floorY + 70, ctx.Screen.MaxY - HeightPt - 34);
                bool atEdge = Step(targetX, Info.RunSpeed, dt);
                if (atEdge)
                {
                    double climbSpeed = Math.Max(24, Info.WalkSpeed * 1.2);
                    Pos = new Vec(Pos.X, Math.Min(targetY, Pos.Y + climbSpeed * dt));
                }
                if (left <= 0) Advance();
            }
            else if (!aquatic && node.Move == "hop")
            {
                bool bounder = Info.Id == "boop" || Info.Id == "teddy";
                if (double.IsNaN(targetX))
                {
                    double way = Pos.X < minX + 60 ? 1 : Pos.X > maxX - 60 ? -1 : (FacingRight ? 1 : -1) * (Rng.Chance(0.9) ? 1 : -1);      // they keep going the way they were
                    targetX = MathUtil.Clamp(Pos.X + (bounder ? way * 120 : Rng.Range(-120, 120)), minX, maxX);
                }
                motionT += dt;
                double k = Math.Min(1, motionT / Math.Max(0.35, clipLen));
                motionLift = bounder ? Bound(k, Info.Id == "teddy" ? 24 : 15) : 4 * k * (1 - k) * 22;
                Step(targetX, Info.RunSpeed * 0.55, dt);
                if (k >= 1 || left <= 0) { targetX = double.NaN; Advance(); }
            }
            else if (!aquatic && node.Move == "slide")
            {
                if (double.IsNaN(targetX))
                {
                    double span = 180 + 140 * Info.Stats[0] / 5.0;
                    targetX = MathUtil.Clamp(Pos.X + (Rng.Bool() ? span : -span), minX, maxX);
                    slideSpeed = Math.Max(Info.RunSpeed * 1.55, 52);
                }
                bool arrived = Step(targetX, Math.Max(8, slideSpeed), dt);
                slideSpeed = Math.Max(0, slideSpeed - 70 * dt);
                if (arrived || slideSpeed <= 8 || left <= 0) { targetX = double.NaN; Advance(); }
            }
            else if (node.Move == "wander")
            {
                if (double.IsNaN(targetX))
                {
                    double span = 80 + 220 * Info.Stats[0] / 5.0;
                    targetX = MathUtil.Clamp(Pos.X + Rng.Range(-span, span), minX, maxX);
                }
                if (Step(MathUtil.Clamp(targetX, minX, maxX), Info.WalkSpeed, dt) || left <= 0)
                {
                    targetX = double.NaN;
                    Advance();
                }
            }
            else if (left <= 0) Advance();

            // Blinking while idle (the registry's "blink" clip), every few seconds.
            if (node.Blink && Sprites.Has("blink"))
            {
                nextBlink -= dt;
                if (nextBlink <= 0)
                {
                    Clip blink = Sprites.Get("blink");
                    if (CurrentClip != "blink") Play("blink");
                    if (nextBlink <= -blink.Frames.Length * blink.SecondsPerFrame) { Play(node.Clip); nextBlink = Rng.Range(2.5, 6); }
                }
            }

            // The saucer leaves on its own once the beam is off.
            if (ufoLeaving && Ufo != null)
            {
                Ufo = new UfoInfo { X = Ufo.X + 260 * dt, Y = Ufo.Y + 220 * dt, Beam = false, BeamTo = Ufo.BeamTo, Time = Ufo.Time + dt };
                if (Ufo.Y > ctx.Screen.MaxY + 80) { Ufo = null; ufoLeaving = false; }
            }

            double nextY = floorY + lift + motionLift;
            if (!aquatic && node.Move == "climb") nextY = Math.Max(floorY, Math.Min(targetY, Pos.Y));
            Pos = new Vec(MathUtil.Clamp(Pos.X, minX, maxX), nextY);
        }

        private static bool HasController(CompanionSpec s, string wanted)
        {
            foreach (string c in s.Controllers) if (c == wanted) return true;
            return false;
        }

        // On the land and water (Shore) this engine only runs land animals on the land: whatever their
        // graph does in the water, or up the edge of the screen, is skipped. Swim does the swimming.
        private bool onShore, asked;
        private static bool NeedsMoreThanLand(GraphNode n) => IsAquaticMove(n.Move) || n.Move == "climb" || n.Clip == "splash";

        private static bool IsAquaticMove(string move) =>
            move == "swim" || move == "leap" || move == "flip" || move == "dive" || move == "surface";

        private bool Step(double x, double speed, double dt)
        {
            double d = x - Pos.X;
            if (Math.Abs(d) <= 1.5) return true;
            FacingRight = d > 0;
            Pos = new Vec(Pos.X + Math.Sign(d) * Math.Min(Math.Abs(d), speed * dt), Pos.Y);
            return Math.Abs(x - Pos.X) <= 1.5;
        }
    }
}
