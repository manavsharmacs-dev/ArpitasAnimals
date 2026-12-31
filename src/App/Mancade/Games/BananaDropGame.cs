using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class BananaDropGame : IArcadeGame
    {
        private const double CatchPoseSeconds = 0.25;

        private readonly BananaDropSim sim = new BananaDropSim();
        private ArcadeAssets assets;
        private int lastScore;
        private double catchLeft;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(BananaDropSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets)
        {
            this.assets = assets;
            sim.Reset();
            lastScore = 0;
            catchLeft = 0;
        }

        public void Update(double seconds, ArcadeInput input)
        {
            sim.Update(seconds, input);
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            if (sim.Score > lastScore) catchLeft = CatchPoseSeconds;
            else if (catchLeft > 0) catchLeft = Math.Max(0, catchLeft - dt);
            lastScore = sim.Score;
        }

        public void Render(Graphics g)
        {
            // Feet end at OllyY+8. Keep OllyY / hit boxes; the backdrop's ground starts at y 318 to meet him.
            Image backdrop = assets != null ? assets.Load("banana-bg") : null;
            if (backdrop != null) g.DrawImage(backdrop, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else
            {
                using (var bg = new SolidBrush(Color.FromArgb(210, 170, 95)))
                    g.FillRectangle(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
                float groundY = (float)(sim.OllyY + 8);
                using (var ground = new SolidBrush(Color.FromArgb(120, 90, 50)))
                    g.FillRectangle(ground, 0, groundY, MancadeMath.LogicW, MancadeMath.PlayH - groundY);
            }

            for (int i = 0; i < sim.ObjectCount; i++)
            {
                var o = sim.ObjectAt(i);
                if (!o.Alive) continue;
                float r = (float)(o.Kind == BananaDropSim.Kind.Banana ? BananaDropSim.BananaR : BananaDropSim.CoconutR);
                Image img = assets != null ? assets.Load(o.Kind == BananaDropSim.Kind.Banana ? "banana" : "coconut") : null;
                if (img != null) g.DrawImage(img, (float)o.X - r, (float)o.Y - r, r * 2, r * 2);
                else
                {
                    Color c = o.Kind == BananaDropSim.Kind.Banana ? Color.FromArgb(240, 200, 40) : Color.FromArgb(110, 70, 40);
                    using (var b = new SolidBrush(c))
                        g.FillEllipse(b, (float)o.X - r, (float)o.Y - r, r * 2, r * 2);
                }
            }

            string pose = sim.IFrames > 0 ? "olly-hurt" : catchLeft > 0 ? "olly-catch" : "olly";
            Image olly = assets != null ? assets.Load(pose) : null;
            float ox = (float)(sim.OllyX - 28), oy = (float)(sim.OllyY - 56);
            if (olly != null) g.DrawImage(olly, ox, oy, 56, 64);
            else
            {
                using (var b = new SolidBrush(Color.FromArgb(200, 110, 40)))
                    g.FillEllipse(b, ox, oy, 56, 64);
            }

            using (var ink = new SolidBrush(Color.FromArgb(40, 25, 15)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            {
                g.DrawString("Score " + sim.Score, font, ink, 12, 10);
                g.DrawString("Lives " + sim.Lives, font, ink, 520, 10);
            }

            if (sim.State == BananaDropSim.Phase.Ready)
                using (var ink = new SolidBrush(Color.FromArgb(40, 25, 15)))
                using (var font = new Font(FontFamily.GenericSansSerif, 14, FontStyle.Bold))
                    g.DrawString("← → move   •   catch bananas", font, ink, 180, 140);
        }

        public void Dispose() { }
    }
}
