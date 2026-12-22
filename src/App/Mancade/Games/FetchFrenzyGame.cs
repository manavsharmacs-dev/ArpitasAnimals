using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class FetchFrenzyGame : IArcadeGame
    {
        private readonly FetchFrenzySim sim = new FetchFrenzySim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(FetchFrenzySim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets) { this.assets = assets; sim.Reset(); }
        public void Update(double seconds, ArcadeInput input) { sim.Update(seconds, input); }

        public void Render(Graphics g)
        {
            Image bg = assets != null ? assets.Load("fetch-bg") : null;
            if (bg != null) g.DrawImage(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else using (var b = new SolidBrush(Color.FromArgb(130, 200, 120))) g.FillRectangle(b, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);

            Image ball = assets != null ? assets.Load("fetch-ball") : null;
            for (int i = 0; i < sim.BallCount; i++)
            {
                var b = sim.BallAt(i);
                if (!b.Alive) continue;
                double left = b.Life - b.Age;
                if (left < 0.8 && ((int)(left * 10) & 1) == 0) continue;          // blink when about to be lost
                float r = (float)FetchFrenzySim.BallR;
                if (ball != null) g.DrawImage(ball, (float)b.X - r, (float)b.Y - r, r * 2, r * 2);
                else using (var br = new SolidBrush(Color.FromArgb(220, 240, 60))) g.FillEllipse(br, (float)b.X - r, (float)b.Y - r, r * 2, r * 2);
                using (var pen = new Pen(Color.FromArgb(220, 255, 247, 234), 3))
                    g.DrawArc(pen, (float)b.X - r - 5, (float)b.Y - r - 5, r * 2 + 10, r * 2 + 10, -90, (float)(360 * left / b.Life));
            }

            Image dog = assets != null ? assets.Load(sim.CarryLeft > 0 ? "fetch-bruno-carry" : "fetch-bruno") : null;
            float dx = (float)sim.DogX - 39, dy = (float)sim.DogY - 32;
            if (dog != null)
            {
                if (sim.FacingRight) g.DrawImage(dog, dx, dy, 78, 50);
                else g.DrawImage(dog, new[] { new PointF(dx + 78, dy), new PointF(dx, dy), new PointF(dx + 78, dy + 50) });
            }
            else using (var br = new SolidBrush(Color.FromArgb(40, 40, 50))) g.FillEllipse(br, dx, dy + 10, 78, 36);

            using (var ink = new SolidBrush(Color.FromArgb(30, 50, 30)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            {
                g.DrawString("Score " + sim.Score, font, ink, 12, 10);
                g.DrawString("Misses " + sim.Misses + "/" + FetchFrenzySim.MissLimit, font, ink, 455, 10);
                g.DrawString(sim.DashCooldownLeft > 0 ? "Dash …" : "Dash ready", font, ink, 270, 10);
                if (sim.State == FetchFrenzySim.Phase.Ready)
                    g.DrawString("Arrows move   •   Space dashes   •   fetch the balls", font, ink, 100, 150);
            }
        }

        public void Dispose() { }
    }
}
