using System;
using System.Collections.Generic;
using System.Drawing;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>Draws Tierra's rocketship (Core/RocketRide.cs) and its countdown.</summary>
    internal sealed class RocketView : IDisposable
    {
        private readonly LayeredWindow ship = new LayeredWindow { Text = "Rocket" }, bubble = new LayeredWindow { Text = "Countdown" };
        private readonly Bitmap[] body = new Bitmap[4];
        private Bitmap speech;
        private string said;
        private double made;
        private int shownFrame = -1;
        public bool Shown { get; private set; }

        /// <summary>One of its pictures: standing, or the flames.</summary>
        public static Frame Picture(int i)
        {
            Frame strip = SpriteLibrary.ReadPng("Art.bus.rocket.png");
            if (strip == null) return null;
            int w = strip.W / 4; var f = new Frame(w, strip.H, new uint[w * strip.H]);
            for (int y = 0; y < strip.H; y++) Array.Copy(strip.Px, y * strip.W + i * w, f.Px, y * w, w);
            return f;
        }

        public void Render(RocketRide r, Rectangle screen, double dpi)
        {
            if (r == null || r.Bottom < -990) { Hide(); return; }
            if (made != dpi) { Clear(); made = dpi; for (int i = 0; i < 4; i++) { Frame f = Picture(i); if (f != null) body[i] = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, dpi); } }
            if (body[0] == null) return;
            int frame = r.Burning ? 1 + (int)(r.Clock * 14) % 3 : 0, left = screen.Left + (int)Math.Round((r.X - RocketRide.W / 2) * dpi), top = screen.Bottom - (int)Math.Round((r.Bottom + RocketRide.Body) * dpi);
            if (frame != shownFrame || !Shown) { shownFrame = frame; ship.SetContent(body[frame], left, top); } else ship.MoveTo(left, top);
            if (r.Call != said) { said = r.Call; speech?.Dispose(); speech = said == null ? null : Bubble.Render("", said, dpi, true); }
            if (speech == null) bubble.HideWindow();
            else bubble.SetContent(speech, Math.Max(screen.Left + 4, Math.Min(screen.Right - speech.Width - 4, left + (body[0].Width - speech.Width) / 2)), Math.Max(screen.Top, top - speech.Height - (int)(2 * dpi)));
            Shown = true;
        }

        public void AddTo(List<LayeredWindow> order) { order.Add(bubble); order.Add(ship); }
        public void Hide() { if (!Shown) return; Shown = false; shownFrame = -1; ship.HideWindow(); bubble.HideWindow(); }
        private void Clear() { for (int i = 0; i < 4; i++) { body[i]?.Dispose(); body[i] = null; } speech?.Dispose(); speech = null; said = null; shownFrame = -1; }
        public void Dispose() { Clear(); ship.Dispose(); bubble.Dispose(); }
    }
}
