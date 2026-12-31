using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class WhackAPapaGame : IArcadeGame
    {
        private static readonly float[] LaneX = { 70, 260, 450 };
        private static RectangleF LaneBounds(int i) => new RectangleF(LaneX[i] - 8, 100, 136, 190);

        internal static int? LaneAt(PointF point)
        {
            for (int i = 0; i < LaneX.Length; i++)
                if (LaneBounds(i).Contains(point)) return i;
            return null;
        }

        private readonly WhackAPapaSim sim = new WhackAPapaSim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(WhackAPapaSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets)
        {
            this.assets = assets;
            sim.Reset();
        }

        public void Update(double seconds, ArcadeInput input) => sim.Update(seconds, input);

        public void Render(Graphics g)
        {
            Image backdrop = Load("whack-bg");
            if (backdrop != null) g.DrawImage(backdrop, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else
                using (var bg = new SolidBrush(Color.FromArgb(245, 220, 190)))
                    g.FillRectangle(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);

            Image holeBack = Load("hole-back");
            Image holeFront = Load("hole-front");

            for (int i = 0; i < WhackAPapaSim.LaneCount; i++)
            {
                float x = LaneX[i];
                if (holeBack != null) g.DrawImage(holeBack, x, 210, 120, 70);
                else
                {
                    using (var hole = new SolidBrush(Color.FromArgb(70, 50, 40)))
                        g.FillEllipse(hole, x, 210, 120, 70);
                    using (var rim = new Pen(Color.FromArgb(120, 90, 60), 3))
                        g.DrawEllipse(rim, x, 210, 120, 70);
                }

                var lane = sim.LaneAt(i);
                if (lane.Phase != WhackAPapaSim.LanePhase.Hidden)
                    DrawBust(g, x, lane);

                if (holeFront != null) g.DrawImage(holeFront, x, 245, 120, 36);
                else
                {
                    using (var hole = new SolidBrush(Color.FromArgb(70, 50, 40)))
                        g.FillEllipse(hole, x, 228, 120, 52);
                }

                if (i == sim.FocusLane)
                    using (var focus = new Pen(Color.FromArgb(200, 150, 40), 3))
                        g.DrawRectangle(focus, Rectangle.Round(LaneBounds(i)));
            }

            using (var ink = new SolidBrush(Color.FromArgb(50, 30, 20)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            {
                g.DrawString("Score " + sim.Score, font, ink, 12, 10);
                int left = (int)Math.Ceiling(WhackAPapaSim.RoundDuration - sim.Elapsed);
                g.DrawString("Time " + Math.Max(0, left), font, ink, 280, 10);
                g.DrawString("Miss " + sim.PapaMisses + "/" + WhackAPapaSim.MissLimit, font, ink, 480, 10);
            }

            if (sim.State == WhackAPapaSim.Phase.Ready)
                using (var ink = new SolidBrush(Color.FromArgb(50, 30, 20)))
                using (var font = new Font(FontFamily.GenericSansSerif, 14, FontStyle.Bold))
                    g.DrawString("Click Papa or use ← → and Space", font, ink, 160, 60);
        }

        private void DrawBust(Graphics g, float x, WhackAPapaSim.Lane lane)
        {
            float rise = 0;
            if (lane.Phase == WhackAPapaSim.LanePhase.Rising)
                rise = (float)(lane.PhaseT / WhackAPapaSim.RisingDuration);
            else if (lane.Phase == WhackAPapaSim.LanePhase.Falling)
                rise = 1f - (float)(lane.PhaseT / WhackAPapaSim.FallingDuration);
            else if (lane.Phase == WhackAPapaSim.LanePhase.Active || lane.Phase == WhackAPapaSim.LanePhase.Bonked)
                rise = 1f;
            rise = Math.Max(0, Math.Min(1, rise));

            float bodyY = 250 - rise * 105;
            bool mama = lane.Who == WhackAPapaSim.Who.Mama;
            bool bonked = lane.Phase == WhackAPapaSim.LanePhase.Bonked;
            string key = mama ? (bonked ? "mama-bonked" : "mama") : (bonked ? "papa-bonked" : "papa");
            Image img = Load(key);

            GraphicsState saved = g.Save();
            try
            {
                g.SetClip(new RectangleF(0, 0, MancadeMath.LogicW, 245), CombineMode.Intersect);
                if (img != null) g.DrawImage(img, x + 20, bodyY, 80, 100);
                else
                {
                    Color fill = mama ? Color.FromArgb(220, 120, 150) : Color.FromArgb(180, 130, 80);
                    if (bonked) fill = Color.FromArgb(160, 160, 200);
                    using (var b = new SolidBrush(fill))
                        g.FillEllipse(b, x + 25, bodyY, 70, 90);
                    using (var font = new Font(FontFamily.GenericSansSerif, 10, FontStyle.Bold))
                    using (var ink = new SolidBrush(Color.White))
                        g.DrawString(mama ? "Mama" : "Papa", font, ink, x + 40, bodyY + 36);
                }
            }
            finally { g.Restore(saved); }
        }

        private Image Load(string name) => assets != null ? assets.Load(name) : null;

        public void Dispose() { }
    }
}
