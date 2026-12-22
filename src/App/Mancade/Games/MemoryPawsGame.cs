using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class MemoryPawsGame : IArcadeGame
    {
        private static readonly string[] Names = { "up", "left", "right", "down" };
        private static readonly PointF[] Centers = { new PointF(320, 95), new PointF(215, 190), new PointF(425, 190), new PointF(320, 285) };
        private readonly MemoryPawsSim sim = new MemoryPawsSim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(MemoryPawsSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets) { this.assets = assets; sim.Reset(); }
        public void Update(double seconds, ArcadeInput input) { sim.Update(seconds, input); }

        public void Render(Graphics g)
        {
            Image bg = assets != null ? assets.Load("memory-bg") : null;
            if (bg != null) g.DrawImage(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else using (var b = new SolidBrush(Color.FromArgb(48, 28, 56))) g.FillRectangle(b, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);

            for (int i = 0; i < 4; i++)
            {
                bool lit = sim.LitPad == i;
                Image pad = assets != null ? assets.Load("pad-" + Names[i] + (lit ? "-lit" : "")) : null;
                var c = Centers[i]; float s = lit ? 88 : 80;
                if (pad != null) g.DrawImage(pad, c.X - s / 2, c.Y - s / 2, s, s);
                else using (var b = new SolidBrush(lit ? Color.FromArgb(240, 180, 90) : Color.FromArgb(100, 60, 90))) g.FillEllipse(b, c.X - s / 2, c.Y - s / 2, s, s);
            }

            string status = sim.Wrong ? "Oops! Watch again" : sim.State == MemoryPawsSim.Phase.Showing ? "Watch the paws…" :
                sim.State == MemoryPawsSim.Phase.Input ? "Your turn!  " + sim.InputIndex + "/" + sim.SequenceLength :
                sim.State == MemoryPawsSim.Phase.Between ? "Nice!" : "Press any arrow to start";
            using (var ink = new SolidBrush(Color.FromArgb(255, 236, 214)))
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center })
            {
                g.DrawString("Score " + sim.Score, font, ink, 12, 10);
                g.DrawString("Lives " + sim.Lives, font, ink, 520, 10);
                g.DrawString(status, font, sim.Wrong ? Brushes.Salmon : ink, new RectangleF(120, 330, 400, 26), fmt);
            }
        }

        public void Dispose() { }
    }
}
