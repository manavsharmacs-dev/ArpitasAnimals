using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class CowCongaGame : IArcadeGame
    {
        private readonly CowCongaSim sim = new CowCongaSim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(CowCongaSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets) { this.assets = assets; sim.Reset(); }
        public void Update(double seconds, ArcadeInput input) { sim.Update(seconds, input); }

        private void DrawCow(Graphics g, Image img, int cx, int cy, bool right, Color fallback)
        {
            float x = cx * CowCongaSim.Cell, y = CowCongaSim.OriginY + cy * CowCongaSim.Cell + 3, w = CowCongaSim.Cell, h = 27;
            if (img == null) { using (var b = new SolidBrush(fallback)) g.FillRectangle(b, x + 2, y + 2, w - 4, h - 4); return; }
            if (right) g.DrawImage(img, x, y, w, h);
            else g.DrawImage(img, new[] { new PointF(x + w, y), new PointF(x, y), new PointF(x + w, y + h) });
        }

        public void Render(Graphics g)
        {
            Image bg = assets != null ? assets.Load("conga-bg") : null;
            if (bg != null) g.DrawImage(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else using (var b = new SolidBrush(Color.FromArgb(130, 200, 120))) g.FillRectangle(b, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);

            Image calf = assets != null ? assets.Load("conga-calf") : null;
            float calfX = sim.CalfX * CowCongaSim.Cell, calfY = CowCongaSim.OriginY + sim.CalfY * CowCongaSim.Cell;
            if (calf != null) g.DrawImage(calf, calfX, calfY + 2, 32, 28);
            else using (var b = new SolidBrush(Color.Gold)) g.FillEllipse(b, calfX + 6, calfY + 6, 20, 20);

            Image cow = assets != null ? assets.Load("conga-cow") : null;
            bool facing = sim.FacingRight;
            for (int i = sim.Length - 1; i >= 1; i--)
            {
                int d = sim.CowX(i - 1) - sim.CowX(i);
                if (d != 0) facing = d > 0;
                DrawCow(g, cow, sim.CowX(i), sim.CowY(i), facing, Color.FromArgb(200, 140, 90));
            }
            DrawCow(g, assets != null ? assets.Load("arpa") : null, sim.CowX(0), sim.CowY(0), sim.FacingRight, Color.FromArgb(230, 225, 215));

            using (var ink = new SolidBrush(Color.FromArgb(30, 50, 30)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            {
                g.DrawString("Score " + sim.Score, font, ink, 12, 8);
                if (sim.State == CowCongaSim.Phase.Ready) g.DrawString("Arrows steer Arpa   •   rescue the calves", font, ink, 130, 170);
            }
        }

        public void Dispose() { }
    }
}
