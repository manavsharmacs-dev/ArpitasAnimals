using System;
using System.Drawing;
using System.Windows.Forms;

namespace ArpitaApp.Mancade
{
    internal sealed partial class ArcadeWindow
    {
        private static RectangleF Card(int i) => new RectangleF(40 + i % 3 * 192, 60 + i / 3 * 120, 176, 104);
        private static readonly RectangleF MotionBox = new RectangleF(252, 360, 188, 32);
        private static readonly RectangleF Panel = new RectangleF(120, 70, 400, 220);
        private static RectangleF Choice(int i) => new RectangleF(184, 152 + 42 * i, 272, 36);
        private int overlayFocus;
        private bool newBest;
        private double pressLeft, nopeLeft, celebration;
        private readonly ArcadePreferences preferences;

        private void SelectCard()
        {
            if (pressLeft > 0) return;
            message = null;
            if (entries[selected].Create == null)
            {
                message = "Coming soon";
                if (!muted) System.Media.SystemSounds.Hand.Play();
                nopeLeft = preferences.Reduced ? 0 : 0.15;
                if (nopeLeft > 0) StartAnimation();
            }
            else
            {
                if (!muted) System.Media.SystemSounds.Beep.Play();
                if (preferences.Reduced) ShowInstructionsOrStart();
                else { pressLeft = 0.12; StartAnimation(); }
            }
            Invalidate();
        }

        private void StartAnimation() { last = clock.Elapsed.TotalSeconds; timer.Start(); }

        private void ShowInstructionsOrStart()
        {
            if (preferences.Enabled("seen-" + entries[selected].Id)) StartGame();
            else { state = ScreenState.Help; timer.Stop(); overlayFocus = 0; }
        }

        private void AcceptHelp()
        {
            preferences.Set("seen-" + entries[selected].Id, true);
            if (game == null) StartGame();
            else { state = ScreenState.Paused; TogglePause(); }
        }

        private bool Overlay => state == ScreenState.Help || state == ScreenState.Paused || state == ScreenState.Results;
        private int ChoiceCount => state == ScreenState.Help ? 1 : state == ScreenState.Results ? 2 : 3;
        private void Choose(int i)
        {
            if (state == ScreenState.Help) AcceptHelp();
            else if (state == ScreenState.Paused && i == 0) TogglePause();
            else if (i == 1) StartGame();
            else ReturnToMenu();
        }

        private static void Label(Graphics g, string s, RectangleF r, float size, Color color)
            => Theme.TextCentered(g, s, Theme.F(size), color, r);

        private void IconAt(Graphics g, string key, RectangleF box)
        {
            Image image = assets.Load(key);
            if (image != null) g.DrawImage(image, box);
        }

        private void NineSlice(Graphics g, RectangleF r, int variant)
        {
            Image sheet = assets.Load("card-9slice");
            if (sheet == null) { Box(g, r, "", variant == 1 || variant == 2); return; }
            // Keep the corners at 2x. Stretch only the middle row and column.
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                {
                    float left = x == 2 ? r.Right - 16 : r.X + 16 * x;
                    float top = y == 2 ? r.Bottom - 16 : r.Y + 16 * y;
                    var dest = new RectangleF(left, top, x == 1 ? r.Width - 32 : 16, y == 1 ? r.Height - 32 : 16);
                    g.DrawImage(sheet, dest, new RectangleF(variant * 24 + x * 8, y * 8, 8, 8), GraphicsUnit.Pixel);
                }
        }

        private void DrawMenu(Graphics g)
        {
            Label(g, "MANCADE", new RectangleF(0, 6, W, 48), 32, Theme.Gold);
            IconAt(g, "heart-full", new RectangleF(202, 22, 16, 16));
            IconAt(g, "heart-full", new RectangleF(422, 22, 16, 16));
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var r = Card(i);
                bool locked = entry.Create == null, focused = i == selected;
                if (focused) r.Y -= 2;
                if (focused && pressLeft > 0) r.Inflate(-2, -2);
                if (focused && nopeLeft > 0) r.X += (float)Math.Sin(nopeLeft / 0.15 * Math.PI * 2) * 4;
                NineSlice(g, r, locked ? 3 : !focused ? 0 : pressLeft > 0 ? 2 : 1);
                if (focused && locked) using (var pen = new Pen(Theme.Crimson, 3)) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
                string key = locked ? "padlock" : entry.Id == "banana-drop" ? "banana" : entry.Id == "whack-a-papa" ? "papa" : "arpa";
                Image card = locked ? null : assets.Load(ThumbFor(entry.Id));
                Image thumbnail = card != null ? null : assets.Load(key);
                if (card != null) g.DrawImage(card, new RectangleF(r.X + 8, r.Y + 4, 160, 60));
                else if (thumbnail != null)
                {
                    float scale = Math.Min(2, 48f / thumbnail.Height);
                    float w = thumbnail.Width * scale, h = thumbnail.Height * scale;
                    g.DrawImage(thumbnail, new RectangleF(r.X + (r.Width - w) / 2, r.Y + 32 - h / 2, w, h));
                }
                if (locked) Label(g, "COMING SOON", new RectangleF(r.X, r.Y + 46, r.Width, 20), 12, Theme.LockedText);
                Label(g, entry.Name, new RectangleF(r.X, r.Y + 68, r.Width, 28), 17, locked ? Theme.Ink : Theme.Cream);
            }
            Label(g, message ?? "Arrows move   Enter plays   Esc exits", new RectangleF(20, 300, 390, 40), 16, Theme.CreamText);
            if (entries[selected].Create != null)
                Label(g, "Best  " + scores.Best(entries[selected].Id), new RectangleF(420, 300, 180, 40), 18, Theme.Gold);
        }

        private static string ThumbFor(string id)
        {
            switch (id)
            {
                case "banana-drop": return "thumb-banana-drop";
                case "whack-a-papa": return "thumb-whack-a-papa";
                case "fetch-frenzy": return "thumb-fetch-frenzy";
                case "memory-paws": return "thumb-memory-paws";
                case "cow-conga": return "thumb-cow-conga";
                default: return "thumb-floppy-cow";
            }
        }

        private static string HintFor(string id)
        {
            switch (id)
            {
                case "banana-drop": return "← →  Catch bananas and dodge coconuts";
                case "whack-a-papa": return "← → + Space or click Papa’s lane";
                case "fetch-frenzy": return "Run Bruno and Zorro: jump crabs, grab balls";
                case "memory-paws": return "Flip cards and match the pairs";
                case "cow-conga": return "Lead Arpa’s conga line, avoid walls and the line";
                default: return "Space or Enter to fly Arpa through the reeds";
            }
        }

        private void DrawOverlay(Graphics g)
        {
            using (var shade = new SolidBrush(Color.FromArgb(140, 30, 14, 38))) g.FillRectangle(shade, 0, 0, W, 360);
            using (var bg = new SolidBrush(Color.FromArgb(235, 42, 24, 48))) g.FillRectangle(bg, Panel);
            using (var border = new Pen(Theme.Cream, 3)) g.DrawRectangle(border, Panel.X, Panel.Y, Panel.Width, Panel.Height);
            using (var bar = new SolidBrush(Theme.Crimson)) g.FillRectangle(bar, Panel.X+2, Panel.Y+2, Panel.Width-4, 44);
            string title = state == ScreenState.Help ? entries[selected].Name : state == ScreenState.Paused ? "PAUSED" : newBest ? "NEW BEST!" : "GAME OVER";
            Label(g, title, new RectangleF(120, 70, 400, 44), 24, newBest && state == ScreenState.Results ? Theme.Gold : Theme.Cream);
            if (state == ScreenState.Help)
            {
                string hint = HintFor(entries[selected].Id);
                Label(g, hint, new RectangleF(122, 117, 396, 34), 16, Theme.Cream);
            }
            if (state == ScreenState.Results)
            {
                int displayed = (int)Math.Round(result.Score * (1 - celebration / 0.6));
                Label(g, "Score  " + displayed + "      Best  " + scores.Best(result.GameId), new RectangleF(124, 116, 392, 34), 18, Theme.Cream);
                for (int i = 0; i < 8; i++)
                    IconAt(g, newBest ? "heart-full" : "heart-empty", new RectangleF(238+i*21, 259+(float)(celebration*16), 16, 16));
            }
            for (int i = 0; i < ChoiceCount; i++)
            {
                string label = state == ScreenState.Help ? "Press Enter to play" : i == 1 ? "Restart" :
                    i == 0 && state == ScreenState.Paused ? "Resume" : "Back to menu";
                Box(g, Choice(i), label, i == overlayFocus);
            }
        }
    }
}
