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
        private const int BustW = 80, BustH = 100, BustArtW = 40, BustArtH = 50;
        private const float HoleY = 210, HoleH = 70;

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
            using (var bg = new SolidBrush(Color.FromArgb(245, 220, 190)))
                g.FillRectangle(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);

            for (int i = 0; i < WhackAPapaSim.LaneCount; i++)
            {
                float x = LaneX[i];
                DrawHole(g, x, back: true);

                var lane = sim.LaneAt(i);
                if (lane.Phase != WhackAPapaSim.LanePhase.Hidden)
                    DrawBust(g, x, lane);

                DrawHole(g, x, back: false);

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

            float bodyY = 230 - rise * 110;
            if (lane.Phase == WhackAPapaSim.LanePhase.Bonked) bodyY += 8;

            bool mama = lane.Who == WhackAPapaSim.Who.Mama;
            Image img = assets != null ? assets.Load(mama ? "mama" : "papa") : null;
            var dest = new Rectangle((int)Math.Round(x + 20), (int)Math.Round(bodyY), BustW, BustH);

            GraphicsState saved = g.Save();
            try
            {
                // Clip the flat bust edge to the hole so the character reads as popping out.
                g.SetClip(new RectangleF(x, 0, 120, HoleY + HoleH * 0.55f), CombineMode.Intersect);
                if (img != null)
                    ArcadeSprite.Draw(g, img, dest, 0, BustArtW, BustArtH);
                else
                {
                    Color fill = mama ? Color.FromArgb(220, 120, 150) : Color.FromArgb(180, 130, 80);
                    if (lane.Phase == WhackAPapaSim.LanePhase.Bonked) fill = Color.FromArgb(160, 160, 200);
                    using (var b = new SolidBrush(fill))
                        g.FillEllipse(b, dest.X + 5, dest.Y, dest.Width - 10, dest.Height - 10);
                    using (var font = new Font(FontFamily.GenericSansSerif, 10, FontStyle.Bold))
                    using (var ink = new SolidBrush(Color.White))
                        g.DrawString(mama ? "Mama" : "Papa", font, ink, dest.X + 20, dest.Y + 36);
                }
            }
            finally { g.Restore(saved); }
        }

        private static void DrawHole(Graphics g, float x, bool back)
        {
            GraphicsState saved = g.Save();
            try
            {
                float mid = HoleY + HoleH * 0.5f;
                if (back) g.SetClip(new RectangleF(x - 2, HoleY - 2, 124, HoleH * 0.5f + 4), CombineMode.Intersect);
                else g.SetClip(new RectangleF(x - 2, mid, 124, HoleH * 0.5f + 4), CombineMode.Intersect);
                using (var hole = new SolidBrush(Color.FromArgb(70, 50, 40)))
                    g.FillEllipse(hole, x, HoleY, 120, HoleH);
                using (var rim = new Pen(Color.FromArgb(120, 90, 60), 3))
                    g.DrawEllipse(rim, x, HoleY, 120, HoleH);
            }
            finally { g.Restore(saved); }
        }

        public void Dispose() { }
    }
}
