using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class FlappyQuackyGame : IArcadeGame
    {
        // Manifest: 24x20 art drawn at 48x40, centered on QuackyX/Y. Hitbox stays 36x28.
        private const int SpriteW = 48, SpriteH = 40, ArtW = 24, ArtH = 20;

        private readonly FlappyQuackySim sim = new FlappyQuackySim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(FlappyQuackySim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets)
        {
            this.assets = assets;
            sim.Reset();
        }

        public void Update(double seconds, ArcadeInput input) => sim.Update(seconds, input);

        public void Render(Graphics g)
        {
            using (var sky = new SolidBrush(Color.FromArgb(120, 190, 230)))
                g.FillRectangle(sky, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            using (var water = new SolidBrush(Color.FromArgb(70, 150, 190)))
                g.FillRectangle(water, 0, MancadeMath.PlayH - 36, MancadeMath.LogicW, 36);

            using (var reed = new SolidBrush(Color.FromArgb(40, 110, 55)))
            using (var reedEdge = new Pen(Color.FromArgb(25, 70, 35), 2))
            {
                for (int i = 0; i < sim.PairCount; i++)
                {
                    var p = sim.PairAt(i);
                    float gapTop = (float)(p.GapCenterY - p.GapHeight * 0.5);
                    float gapBot = (float)(p.GapCenterY + p.GapHeight * 0.5);
                    float x = (float)p.X, w = (float)FlappyQuackySim.ReedW;
                    g.FillRectangle(reed, x, 0, w, gapTop);
                    g.DrawRectangle(reedEdge, x, 0, w, gapTop);
                    g.FillRectangle(reed, x, gapBot, w, (float)MancadeMath.PlayH - gapBot);
                    g.DrawRectangle(reedEdge, x, gapBot, w, (float)MancadeMath.PlayH - gapBot);
                }
            }

            int qx = (int)Math.Round(sim.QuackyX - SpriteW * 0.5);
            int qy = (int)Math.Round(sim.QuackyY - SpriteH * 0.5);
            Image quacky = assets != null ? assets.Load("quacky") : null;
            if (quacky != null)
                ArcadeSprite.Draw(g, quacky, new Rectangle(qx, qy, SpriteW, SpriteH), 0, ArtW, ArtH);
            else
            {
                float hx = (float)(sim.QuackyX - FlappyQuackySim.HitW * 0.5);
                float hy = (float)(sim.QuackyY - FlappyQuackySim.HitH * 0.5);
                using (var duck = new SolidBrush(Color.FromArgb(250, 210, 60)))
                    g.FillEllipse(duck, hx, hy, (float)FlappyQuackySim.HitW, (float)FlappyQuackySim.HitH);
            }

            using (var ink = new SolidBrush(Color.FromArgb(30, 20, 40)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
                g.DrawString("Score " + sim.Score, font, ink, 12, 10);

            if (sim.State == FlappyQuackySim.Phase.Ready)
                using (var ink = new SolidBrush(Color.FromArgb(30, 20, 40)))
                using (var font = new Font(FontFamily.GenericSansSerif, 14, FontStyle.Bold))
                    g.DrawString("Space / Enter to flap", font, ink, 210, 150);
        }

        public void Dispose() { }
    }
}
