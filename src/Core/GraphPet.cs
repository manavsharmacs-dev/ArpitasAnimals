using System;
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

        public override PetActivity Activity
        {
            get
            {
                if (leaving) return PetActivity.Leaving;
                if (arriving) return PetActivity.Arriving;
                if (node.Move != null) return PetActivity.Walking;
                return node.Clip == "sleep" ? PetActivity.Sleeping : PetActivity.Idle;
            }
        }

        public override bool WantsFastTicks => arriving || leaving || hopT >= 0 || node.Move != null;

        // ================= Commands =================

        /// <summary>Jump to a state if the graph has it (panel buttons like "Hide in his shell").</summary>
        public bool Trigger(string state)
        {
            if (leaving || !graph.Nodes.ContainsKey(state)) return false;
            Enter(state);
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

        // ================= States =================

        private void Enter(string name, bool keepTarget = false, double secs = -1)
        {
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
            bool inWater = aquatic && (!amphibious || IsAquaticMove(node.Move) || node.Clip == "splash");
            double floorY = inWater ? ctx.FloorY + 34 : ctx.FloorY;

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
                motionT += dt;
                double k = Math.Min(1, motionT / Math.Max(0.35, clipLen));
                motionLift = 4 * k * (1 - k) * 28 + (node.Move == "flip" ? Math.Sin(k * Math.PI) * 4 : 0);
                Step(MathUtil.Clamp(targetX, minX, maxX), Info.RunSpeed * 0.55, dt);
                if (k >= 1 || left <= 0) { targetX = double.NaN; Advance(); }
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
                if (double.IsNaN(targetX)) targetX = MathUtil.Clamp(Pos.X + Rng.Range(-120, 120), minX, maxX);
                motionT += dt;
                double k = Math.Min(1, motionT / Math.Max(0.35, clipLen));
                motionLift = 4 * k * (1 - k) * 22;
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

            double nextY = floorY + lift + motionLift;
            if (!aquatic && node.Move == "climb") nextY = Math.Max(floorY, Math.Min(targetY, Pos.Y));
            Pos = new Vec(MathUtil.Clamp(Pos.X, minX, maxX), nextY);
        }

        private static bool HasController(CompanionSpec s, string wanted)
        {
            foreach (string c in s.Controllers) if (c == wanted) return true;
            return false;
        }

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
