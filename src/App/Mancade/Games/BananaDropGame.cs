using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class BananaDropGame : IArcadeGame
    {
        // Manifest draw sizes. Collision radii/boxes are unchanged.
        private const int OllyW = 56, OllyH = 64, OllyArtW = 28, OllyArtH = 32;
        private const int BananaArt = 16, CoconutArt = 18;

        private readonly BananaDropSim sim = new BananaDropSim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(BananaDropSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets)
        {
            this.assets = assets;
            sim.Reset();
        }

        public void Update(double seconds, ArcadeInput input) => sim.Update(seconds, input);

        public void Render(Graphics g)
        {
            using (var bg = new SolidBrush(Color.FromArgb(210, 170, 95)))
                g.FillRectangle(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);

            // Plant Olly's feet (OllyY+8) without moving the simulation or hit boxes.
            float groundY = (float)(sim.OllyY + 8);
            using (var ground = new SolidBrush(Color.FromArgb(120, 90, 50)))
                g.FillRectangle(ground, 0, groundY, MancadeMath.LogicW, MancadeMath.PlayH - groundY);

            for (int i = 0; i < sim.ObjectCount; i++)
            {
                var o = sim.ObjectAt(i);
                if (!o.Alive) continue;
                bool banana = o.Kind == BananaDropSim.Kind.Banana;
                float r = (float)(banana ? BananaDropSim.BananaR : BananaDropSim.CoconutR);
                int size = (int)(r * 2);
                Image img = assets != null ? assets.Load(banana ? "banana" : "coconut") : null;
                var dest = new Rectangle((int)Math.Round(o.X - r), (int)Math.Round(o.Y - r), size, size);
                if (img != null)
                    ArcadeSprite.Draw(g, img, dest, 0, banana ? BananaArt : CoconutArt, banana ? BananaArt : CoconutArt);
                else
                {
                    Color c = banana ? Color.FromArgb(240, 200, 40) : Color.FromArgb(110, 70, 40);
                    using (var b = new SolidBrush(c))
                        g.FillEllipse(b, dest);
                }
            }

            int ox = (int)Math.Round(sim.OllyX - OllyW * 0.5);
            int oy = (int)Math.Round(sim.OllyY - OllyH + 8);
            Image olly = assets != null ? assets.Load("olly") : null;
            if (olly != null)
                ArcadeSprite.Draw(g, olly, new Rectangle(ox, oy, OllyW, OllyH), 0, OllyArtW, OllyArtH);
            else
            {
                using (var b = new SolidBrush(Color.FromArgb(200, 110, 40)))
                    g.FillEllipse(b, ox, oy, OllyW, OllyH);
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
