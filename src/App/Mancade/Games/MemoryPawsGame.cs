using System;
using System.Drawing;
using ArpitaCore.Mancade;

namespace ArpitaApp.Mancade
{
    internal sealed class MemoryPawsGame : IArcadeGame
    {
        internal static readonly string[] Faces = { "bruno", "zorro", "arpa", "olly", "quacky", "papa", "mama", "gilly", "sheldon", "bubbles", "bandit", "atlas" };
        private static readonly string[] Levels = { "Easy   4×3", "Medium   4×4", "Hard   6×4" };
        private readonly MemoryPawsSim sim = new MemoryPawsSim();
        private ArcadeAssets assets;

        public bool Finished => sim.Finished;
        public ArcadeResult Result => new ArcadeResult(MemoryPawsSim.GameId, sim.Score);

        public void Initialize(ArcadeAssets assets) { this.assets = assets; sim.Reset(); }
        public void Update(double seconds, ArcadeInput input) { sim.Update(seconds, input); }

        private Image Art(string name) { return assets != null ? assets.Load(name) : null; }

        private static void Centered(Graphics g, string s, Font f, Brush b, float y)
        {
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center }) g.DrawString(s, f, b, new RectangleF(0, y, MancadeMath.LogicW, 30), fmt);
        }

        public void Render(Graphics g)
        {
            Image bg = Art("memory-bg");
            if (bg != null) g.DrawImage(bg, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            else using (var b = new SolidBrush(Color.FromArgb(48, 28, 56))) g.FillRectangle(b, 0, 0, MancadeMath.LogicW, MancadeMath.PlayH);
            var cream = Brushes.Bisque;
            using (var font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold))
            using (var big = new Font(FontFamily.GenericSansSerif, 22, FontStyle.Bold))
            {
                if (sim.State == MemoryPawsSim.Phase.Setup)
                {
                    Centered(g, "Pick a grid", big, Brushes.Gold, 50);
                    for (int i = 0; i < 3; i++)
                        Centered(g, (i == sim.Difficulty ? "▶  " : "    ") + Levels[i], font, i == sim.Difficulty ? Brushes.Gold : cream, 110 + i * 34);
                    Centered(g, "Timer: " + (sim.Timed ? "On" : "Off") + "   (← → to change)", font, cream, 235);
                    Centered(g, "↑ ↓ choose   •   Space starts   •   arrows + Space flip cards", font, cream, 290);
                    return;
                }
                int cols = sim.Cols, rows = sim.Rows;
                float cw = (600f - (cols - 1) * 8) / cols, chh = (292f - (rows - 1) * 8) / rows;
                float w = Math.Min(cw, chh * 1.25f), h = w / 1.25f;
                float gx = (MancadeMath.LogicW - (cols * w + (cols - 1) * 8)) / 2, gy = 42 + (292 - (rows * h + (rows - 1) * 8)) / 2;
                Image back = Art("card-back"), face = Art("card-face"), match = Art("card-match");
                for (int i = 0; i < sim.CardCount; i++)
                {
                    float x = gx + (i % cols) * (w + 8), y = gy + (i / cols) * (h + 8);
                    var st = sim.StateAt(i);
                    if (st == MemoryPawsSim.CardState.Matched) y -= (float)(Math.Sin(sim.BounceAt(i) / 0.6 * Math.PI) * 8);
                    double f = sim.FlipAt(i);
                    float sx = (float)Math.Abs(Math.Cos(f * Math.PI)), cx = x + w / 2, dw = Math.Max(2, w * sx);
                    bool up = f >= 0.5;
                    Image card = !up ? back : st == MemoryPawsSim.CardState.Matched ? match : face;
                    if (card != null) g.DrawImage(card, cx - dw / 2, y, dw, h);
                    else using (var b = new SolidBrush(up ? Color.Bisque : Color.IndianRed)) g.FillRectangle(b, cx - dw / 2, y, dw, h);
                    if (up)
                    {
                        Image icon = Art("face-" + Faces[sim.FaceAt(i)]);
                        float s = h * 0.72f;
                        if (icon != null) g.DrawImage(icon, cx - s * sx / 2, y + (h - s) / 2 - 2, Math.Max(2, s * sx), s);
                    }
                }
                using (var pen = new Pen(Color.Gold, 3))
                {
                    float x = gx + (sim.Cursor % cols) * (w + 8), y = gy + (sim.Cursor / cols) * (h + 8);
                    g.DrawRectangle(pen, x - 3, y - 3, w + 6, h + 6);
                }
                g.DrawString("Score " + sim.Score, font, cream, 12, 10);
                g.DrawString("Moves " + sim.Moves + "   Pairs " + sim.PairsFound + "/" + sim.Pairs, font, cream, 190, 10);
                if (sim.Timed) g.DrawString("Time " + (int)Math.Ceiling(sim.TimeLeft), font, cream, 540, 10);
            }
        }

        public void Dispose() { }
    }
}
