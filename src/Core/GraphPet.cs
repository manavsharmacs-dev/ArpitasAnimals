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
        private readonly CompanionSpec spec;
        private readonly Graph graph;
        private GraphNode node;
        private double left;            // seconds left in this state
        private double clipLen;         // one-shot clip length
        private double targetX;
        private double arriveT;
        private bool arriving = true, leaving;
        private double nextBlink;
        private double hopT = -1;
        private double startleCooldown;

        public GraphPet(PetInfo info, SpriteSet sprites, Func<double> size, double startX, CompanionSpec spec) : base(info, sprites, size)
        {
            this.spec = spec;
            graph = spec.Graph ?? throw new ArgumentException(spec.Id + " has no behaviour graph");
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
            // Coming out of his shell first if he's hiding.
            if (graph.Nodes.ContainsKey("walk")) Enter("walk", keepTarget: true, secs: 60);
        }

        public override void Leave(PetContext ctx)
        {
            leaving = true;
            double half = WidthPt / 2;
            targetX = Pos.X < (ctx.Screen.MinX + ctx.Screen.MaxX) / 2 ? ctx.Screen.MinX - half - 10 : ctx.Screen.MaxX + half + 10;
            Play(Sprites.Has("walk") ? "walk" : "idle");
        }

        // ================= States =================

        private void Enter(string name, bool keepTarget = false, double secs = -1)
        {
            if (!graph.Nodes.TryGetValue(name, out GraphNode n)) n = graph.Nodes[graph.Start];
            node = n;
            Play(n.Clip);
            ClipTime = 0;
            clipLen = Sprites.Has(n.Clip) ? Sprites.Get(n.Clip).Frames.Length * Sprites.Get(n.Clip).SecondsPerFrame : 0.5;
            left = secs > 0 ? secs : n.Once ? clipLen : Rng.Range(n.MinSecs, Math.Max(n.MinSecs, n.MaxSecs));
            if (n.Move == "wander" && !keepTarget) targetX = double.NaN;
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
                Play(Sprites.Has("walk") ? "walk" : "idle");
                if (Step(targetX, Info.RunSpeed, dt)) Done = true;
                Pos = new Vec(Pos.X, ctx.FloorY);
                return;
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
            if (node.Move == "wander")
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

            Pos = new Vec(MathUtil.Clamp(Pos.X, minX, maxX), ctx.FloorY + lift);
        }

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
