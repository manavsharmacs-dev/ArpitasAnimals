using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class CowCongaGame : IArcadeGame
    {
        private static readonly string[] Who = { "bruno", "zorro", "olly", "quacky", "papa", "mama", "gilly", "sheldon", "bubbles", "bandit", "atlas" };
        private readonly CowCongaSim sim = new CowCongaSim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(CowCongaSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets) { this.assets = assets; sim.Reset(); }
        public void Update(double seconds, ArcadeInput input) { sim.Update(seconds, input); }

        private void Draw(Graphics g, Image img, int cx, int cy, bool right, float w, float h, float bob, Color fallback)
        {
            float x = cx * CowCongaSim.Cell + (CowCongaSim.Cell - w) / 2, y = CowCongaSim.OriginY + cy * CowCongaSim.Cell + CowCongaSim.Cell - h - 1 + bob;
            if (img == null) { using (var b = new SolidBrush(fallback)) g.FillRectangle(b, x + 2, y + 2, w - 4, h - 4); return; }
            if (right) g.DrawImage(img, x, y, w, h);
            else g.DrawImage(img, new[] { new PointF(x + w, y), new PointF(x, y), new PointF(x + w, y + h) });
        }

        public void Render(Graphics g)
        {
            Image bg = assets != null ? assets.Load("conga-bg") : null;
            if (bg != null) g.DrawImage(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else using (var b = new SolidBrush(Color.FromArgb(130, 200, 120))) g.FillRectangle(b, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);

            float px = sim.PickupX * CowCongaSim.Cell, py = CowCongaSim.OriginY + sim.PickupY * CowCongaSim.Cell;
            using (var pen = new Pen(Color.FromArgb(220, 255, 214, 90), 3)) g.DrawEllipse(pen, px + 1, py + 1, CowCongaSim.Cell - 2, CowCongaSim.Cell - 2);   // "collect me" ring
            Draw(g, Face(Who[sim.PickupWho]), sim.PickupX, sim.PickupY, true, 30, 30, 0, Color.Gold);

            bool facing = sim.FacingRight;
            for (int i = sim.Length - 1; i >= 1; i--)
            {
                int d = sim.CowX(i - 1) - sim.CowX(i);
                if (d != 0) facing = d > 0;
                float bob = (float)Math.Sin(sim.Clock * 9 + i * 0.9) * 2;                    // the line dances along
                Draw(g, Face(Who[sim.WhoAt(i)]), sim.CowX(i), sim.CowY(i), facing, 30, 30, bob, Color.FromArgb(200, 140, 90));
            }
            Draw(g, assets != null ? assets.Load("arpa") : null, sim.CowX(0), sim.CowY(0), sim.FacingRight, 32, 27, 0, Color.FromArgb(230, 225, 215));

            using (var ink = new SolidBrush(Color.FromArgb(30, 50, 30)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            {
                g.DrawString("Score " + sim.Score, font, ink, 12, 8);
                if (sim.State == CowCongaSim.Phase.Ready) g.DrawString("Arrows steer Arpa   •   collect the pets and family", font, ink, 110, 190);
            }
        }

        private Image Face(string name) { return assets != null ? assets.Load("face-" + name) : null; }

        public void Dispose() { }
    }
}
