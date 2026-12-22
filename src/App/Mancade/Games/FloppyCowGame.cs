using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class FloppyCowGame : IArcadeGame
    {
        private const int SpriteW = 48, SpriteH = 40;
        private const float ReedTileH = 16, CapW = 64, CapH = 20;

        private readonly FloppyCowSim sim = new FloppyCowSim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(FloppyCowSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets)
        {
            this.assets = assets;
            sim.Reset();
        }

        public void Update(double seconds, ArcadeInput input) => sim.Update(seconds, input);

        public void Render(Graphics g)
        {
            Image backdrop = Load("floppy-bg");
            if (backdrop != null) g.DrawImage(backdrop, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else
            {
                using (var sky = new SolidBrush(Color.FromArgb(120, 190, 230)))
                    g.FillRectangle(sky, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
                using (var water = new SolidBrush(Color.FromArgb(70, 150, 190)))
                    g.FillRectangle(water, 0, MancadeMath.PlayH - 36, MancadeMath.LogicW, 36);
            }

            Image body = Load("reed-body");
            Image capTop = Load("reed-cap-top");
            Image capBot = Load("reed-cap-bottom");
            using (var reed = new SolidBrush(Color.FromArgb(40, 110, 55)))
            using (var reedEdge = new Pen(Color.FromArgb(25, 70, 35), 2))
            {
                for (int i = 0; i < sim.PairCount; i++)
                {
                    var p = sim.PairAt(i);
                    float gapTop = (float)(p.GapCenterY - p.GapHeight * 0.5);
                    float gapBot = (float)(p.GapCenterY + p.GapHeight * 0.5);
                    float x = (float)p.X, w = (float)FloppyCowSim.ReedW;
                    if (body != null && capTop != null && capBot != null)
                    {
                        TileBody(g, body, x, 0, Math.Max(0, gapTop - CapH));
                        g.DrawImage(capTop, x - 2, gapTop - CapH, CapW, CapH);
                        g.DrawImage(capBot, x - 2, gapBot, CapW, CapH);
                        TileBody(g, body, x, gapBot + CapH, MancadeMath.PlayH);
                    }
                    else
                    {
                        g.FillRectangle(reed, x, 0, w, gapTop);
                        g.DrawRectangle(reedEdge, x, 0, w, gapTop);
                        g.FillRectangle(reed, x, gapBot, w, (float)MancadeMath.PlayH - gapBot);
                        g.DrawRectangle(reedEdge, x, gapBot, w, (float)MancadeMath.PlayH - gapBot);
                    }
                }
            }

            string pose = sim.Finished ? "arpa-hit"
                : (sim.State == FloppyCowSim.Phase.Ready || sim.Vy < 0) ? "arpa"
                : "arpa-down";
            Image cow = Load(pose);
            float sx = (float)(sim.CowX - SpriteW * 0.5);
            float sy = (float)(sim.CowY - SpriteH * 0.5);
            if (cow != null) g.DrawImage(cow, sx, sy, SpriteW, SpriteH);
            else
            {
                float hx = (float)(sim.CowX - FloppyCowSim.HitW * 0.5);
                float hy = (float)(sim.CowY - FloppyCowSim.HitH * 0.5);
                using (var fill = new SolidBrush(Color.FromArgb(230, 220, 210)))
                    g.FillEllipse(fill, hx, hy, (float)FloppyCowSim.HitW, (float)FloppyCowSim.HitH);
            }

            using (var ink = new SolidBrush(Color.FromArgb(30, 20, 40)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
                g.DrawString("Score " + sim.Score, font, ink, 12, 10);

            if (sim.State == FloppyCowSim.Phase.Ready)
                using (var ink = new SolidBrush(Color.FromArgb(30, 20, 40)))
                using (var font = new Font(FontFamily.GenericSansSerif, 14, FontStyle.Bold))
                    g.DrawString("Space / Enter to flap", font, ink, 210, 150);
        }

        private Image Load(string name) => assets != null ? assets.Load(name) : null;

        private static void TileBody(Graphics g, Image body, float x, float y0, float y1)
        {
            for (float y = y0; y < y1 - 0.5f; y += ReedTileH)
            {
                float h = Math.Min(ReedTileH, y1 - y);
                // crop the last tile instead of squashing it
                g.DrawImage(body, new RectangleF(x, y, (float)FloppyCowSim.ReedW, h),
                    new RectangleF(0, 0, body.Width, body.Height * h / ReedTileH), GraphicsUnit.Pixel);
            }
        }

        public void Dispose() { }
    }
}
