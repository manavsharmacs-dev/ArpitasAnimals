using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using ArpitaCore;
using OllyCore;

namespace ArpitaApp
{
    /// <summary>Draws the flying school bus (Core/BusRide.cs): the bus with everybody in it, the hook, and what his girlfriend calls out of the window.</summary>
    internal sealed class BusView : IDisposable
    {
        public const string Greeting = "Hi Arpita!";
        private const int Frames = 4;
        private readonly LayeredWindow bus = new LayeredWindow { Text = "Bus" }, hook = new LayeredWindow { Text = "Hook" }, rope = new LayeredWindow { Text = "Rope" }, bubble = new LayeredWindow { Text = "Hi" };
        private readonly Bitmap[] body = new Bitmap[Frames];
        private Bitmap hookPic, speech, line;
        private double made;
        private int shownFrame = -1, lineH = -1;
        private BusRide greeted;
        public bool Shown { get; private set; }

        private bool Make(double dpi)
        {
            if (made == dpi) return body[0] != null;
            Clear(); made = dpi; shownFrame = -1;
            Frame strip = SpriteLibrary.ReadPng("Art.bus.body.png"), h = SpriteLibrary.ReadPng("Art.bus.hook.png");
            if (strip == null || h == null) return false;
            int w = strip.W / Frames;
            for (int i = 0; i < Frames; i++)
            {
                var px = new uint[w * strip.H];
                for (int y = 0; y < strip.H; y++) Array.Copy(strip.Px, y * strip.W + i * w, px, y * w, w);
                body[i] = SpriteLibrary.ToBitmap(px, w, strip.H, dpi);
            }
            hookPic = SpriteLibrary.ToBitmap(h.Px, h.W, h.H, dpi);
            speech = Bubble.Render("", Greeting, dpi, true);
            return true;
        }

        public void Render(BusRide r, Rectangle screen, double dpi, double now)
        {
            if (r == null || r.Left < -990) { Hide(); return; }
            if (!Make(dpi)) return;
            if (greeted != r) { greeted = r; Speech.Say(Greeting); }
            int X(double x) => screen.Left + (int)Math.Round(x * dpi);
            int Y(double y) => screen.Bottom - (int)Math.Round(y * dpi);
            int frame = (int)(now * 9) % Frames, left = X(r.Left), top = Y(r.Top);
            if (frame != shownFrame || !Shown) { shownFrame = frame; bus.SetContent(body[frame], left, top); } else bus.MoveTo(left, top);
            int winch = X(r.Left + BusRide.WinchX), from = Y(r.Top - BusRide.WinchY), len = Math.Max(2, (int)Math.Round(r.Rope * dpi) + 2), thick = Math.Max(2, (int)Math.Round(2 * dpi));
            if (len != lineH)
            {
                line?.Dispose(); line = new Bitmap(thick, len, PixelFormat.Format32bppArgb); lineH = len;
                using (Graphics g = Graphics.FromImage(line)) g.Clear(Color.FromArgb(255, 48, 36, 40));
                rope.SetContent(line, winch - thick / 2, from);
            }
            else rope.MoveTo(winch - thick / 2, from);
            hook.SetContent(hookPic, winch - hookPic.Width / 2, from + len - 2);
            int sx = Math.Max(screen.Left + 4, Math.Min(screen.Right - speech.Width - 4, X(r.Left + 290) - speech.Width / 2)), sy = Math.Max(screen.Top, top + (int)(20 * dpi) - speech.Height);
            if (r.Left + BusRide.W > 60) bubble.SetContent(speech, sx, sy); else bubble.HideWindow();
            Shown = true;
        }

        /// <summary>Front to back; he goes between the hook and the bus.</summary>
        public void AddTo(List<LayeredWindow> order, Action him) { if (!Shown) return; order.Add(bubble); order.Add(hook); him(); order.Add(bus); order.Add(rope); }
        public void Hide() { if (!Shown) return; Shown = false; lineH = -1; shownFrame = -1; foreach (LayeredWindow w in new[] { bus, hook, rope, bubble }) w.HideWindow(); }
        private void Clear() { for (int i = 0; i < Frames; i++) { body[i]?.Dispose(); body[i] = null; } hookPic?.Dispose(); speech?.Dispose(); line?.Dispose(); line = null; lineH = -1; }
        public void Dispose() { Clear(); foreach (LayeredWindow w in new[] { bus, hook, rope, bubble }) w.Dispose(); }
    }

    /// <summary>Windows' own voice, when it has one. Never waits for it, and never minds if it isn't there.</summary>
    internal static class Speech
    {
        private static object voice;
        public static void Say(string text)
        {
            try
            {
                if (voice == null) { Type t = Type.GetTypeFromProgID("SAPI.SpVoice"); if (t == null) return; voice = Activator.CreateInstance(t); }
                voice.GetType().InvokeMember("Speak", System.Reflection.BindingFlags.InvokeMethod, null, voice, new object[] { text, 1 | 2 });      // straight away, and only this
            }
            catch (Exception ex) { Log.Write("No voice: " + ex.Message); }
        }
    }
}
