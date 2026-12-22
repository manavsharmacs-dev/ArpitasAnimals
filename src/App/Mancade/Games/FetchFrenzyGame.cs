using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class FetchFrenzyGame : IArcadeGame
    {
        private const float DogScale = 1.2f;
        private readonly FetchFrenzySim sim = new FetchFrenzySim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(FetchFrenzySim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets) { this.assets = assets; sim.Reset(); }
        public void Update(double seconds, ArcadeInput input) { sim.Update(seconds, input); }

        private Image Art(string name) { return assets != null ? assets.Load(name) : null; }

        public void Render(Graphics g)
        {
            Image bg = Art("fetch-bg");
            if (bg != null) g.DrawImage(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else using (var b = new SolidBrush(Color.FromArgb(232, 214, 160))) g.FillRectangle(b, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            using (var dash = new SolidBrush(Color.FromArgb(70, 160, 130, 70)))      // sand specks slide past to show speed
                for (int i = 0; i < 16; i++)
                {
                    double x = ((i * 97.0 - sim.Distance * 1.1) % 700 + 700) % 700 - 30;
                    g.FillRectangle(dash, (float)x, 312 + (i * 13) % 40, 14, 2);
                }

            Image crab = Art("fetch-crab"), castle = Art("fetch-castle"), arch = Art("fetch-arch"), ball = Art("fetch-ball");
            for (int i = 0; i < sim.ItemCount; i++)
            {
                var it = sim.ItemAt(i);
                if (!it.Alive) continue;
                float x = (float)it.X, ground = (float)FetchFrenzySim.GroundY;
                switch (it.Kind)
                {
                    case FetchFrenzySim.Kind.Crab:
                        if (crab != null) g.DrawImage(crab, new RectangleF(x - 2, ground - 20, 32, 20), new RectangleF(((int)(sim.RunTime * 6) & 1) * 16, 0, 16, 10), GraphicsUnit.Pixel);
                        else using (var b = new SolidBrush(Color.IndianRed)) g.FillRectangle(b, x, ground - 16, 28, 16);
                        break;
                    case FetchFrenzySim.Kind.Castle:
                        if (castle != null) g.DrawImage(castle, x - 2, ground - 36, 40, 36);
                        else using (var b = new SolidBrush(Color.Tan)) g.FillRectangle(b, x, ground - 32, 36, 32);
                        break;
                    case FetchFrenzySim.Kind.Arch:
                        if (arch != null) g.DrawImage(arch, x, ground - 60, 56, 60);
                        else using (var b = new SolidBrush(Color.SaddleBrown)) g.FillRectangle(b, x, ground - 60, 56, 16);
                        break;
                    default:
                        if (ball != null) g.DrawImage(ball, x - 12, (float)it.Y - 12, 24, 24);
                        else using (var b = new SolidBrush(Color.GreenYellow)) g.FillEllipse(b, x - 12, (float)it.Y - 12, 24, 24);
                        break;
                }
            }

            bool bruno = sim.Active == FetchFrenzySim.Dog.Bruno;
            Image run = Art(bruno ? "fetch-bruno-run" : "fetch-zorro-run");
            bool blink = sim.IFrames > 0 && ((int)(sim.IFrames * 12) & 1) == 0;
            if (run != null && !blink)
            {
                int cw = run.Width / 4, ch = run.Height, frame = sim.OnGround ? ((int)(sim.RunTime * 12) & 3) : 0;
                float w = cw * DogScale, h = ch * DogScale;
                g.DrawImage(run, new RectangleF((float)FetchFrenzySim.DogX - w / 2, (float)sim.FeetY - h + 2, w, h), new RectangleF(frame * cw, 0, cw, ch), GraphicsUnit.Pixel);
            }
            else if (run == null)
                using (var b = new SolidBrush(bruno ? Color.FromArgb(40, 40, 50) : Color.FromArgb(240, 230, 200)))
                    g.FillRectangle(b, (float)(FetchFrenzySim.DogX - sim.HitW / 2), (float)(sim.FeetY - sim.HitH), (float)sim.HitW, (float)sim.HitH);

            using (var ink = new SolidBrush(Color.FromArgb(70, 50, 30)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            {
                g.DrawString("Score " + sim.Score, font, ink, 12, 10);
                g.DrawString("Lives " + sim.Lives, font, ink, 520, 10);
                g.DrawString((bruno ? "Bruno" : "Zorro") + (sim.SwitchLeft > 0 ? "" : "  (X switch)"), font, ink, 250, 10);
                if (sim.State == FetchFrenzySim.Phase.Ready)
                    g.DrawString("Space / ↑ jump   •   X / ↓ switch dogs", font, ink, 140, 120);
            }
        }

        public void Dispose() { }
    }
}
