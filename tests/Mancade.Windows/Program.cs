using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using ArpitaApp.Mancade;

internal static class Program
{
    private sealed class Game : IArcadeGame
    {
        public int Updates, Renders, Disposals;
        public bool Finished { get; set; }
        public ArcadeInput LastInput;
        public ArcadeResult Result => new ArcadeResult("test", 42);
        public void Initialize(ArcadeAssets assets)
        {
            Check(assets.Load("../missing") == null, "Asset name validation");
        }
        public void Update(double seconds, ArcadeInput input)
        {
            Check(seconds >= 0 && seconds <= 0.05, "Frame delta");
            Updates++; LastInput = input;
        }
        public void Render(Graphics graphics) { Renders++; graphics.FillRectangle(Brushes.Black, 0, 0, 10, 10); }
        public void Dispose() { Disposals++; }
    }

    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
    }

    private static void PumpUntil(Func<bool> done)
    {
        var clock = Stopwatch.StartNew();
        while (!done())
        {
            if (clock.ElapsedMilliseconds > 6000) throw new TimeoutException();
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    [STAThread]
    private static int Main()
    {
        try
        {
            Game current = null;
            int saves = 0;
            var scores = new ArcadeScores();
            var entries = new[] { new ArcadeEntry("test", "Test", () => current = new Game()) };
            using (var window = new ArcadeWindow(SystemIcons.Application, entries, scores, s => saves++))
            {
                window.Show();
                PumpUntil(() => State(window) == "Menu");
                window.HandleKey(Keys.M); // Keep the smoke test silent.
                window.HandleKey(Keys.Enter);
                Game first = current;
                Check(first != null, "Start");
                window.HandleKey(Keys.Enter); // A held menu key must not trigger gameplay.
                PumpUntil(() => first.Updates > 0);
                Check(first.LastInput.Pressed == ArcadeAction.None, "Menu input isolation");
                window.HandleKey(Keys.Space);
                PumpUntil(() => first.LastInput.Pressed == ArcadeAction.Primary);
                using (var image = new Bitmap(window.Width, window.Height)) window.DrawToBitmap(image, window.ClientRectangle);
                Check(first.Renders > 0, "Render");
                window.HandleKey(Keys.P);
                Check(State(window) == "Paused", "Pause");
                int updates = first.Updates;
                Application.DoEvents();
                Check(first.Updates == updates, "Paused update");
                window.HandleKey(Keys.R);
                Game second = current;
                Check(second != first && first.Disposals == 1, "Restart cleanup");
                typeof(ArcadeWindow).GetMethod("OnDeactivate", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(window, new object[] { EventArgs.Empty });
                Check(State(window) == "Paused", "Focus loss pauses");
                window.HandleKey(Keys.Space);
                Check(State(window) == "Playing", "Resume");
                second.Finished = true;
                PumpUntil(() => State(window) == "Results");
                Check(second.Disposals == 1 && saves == 1 && scores.Best("test") == 42, "Results and score");
                window.HandleKey(Keys.Escape);
                Check(State(window) == "Menu", "Return to selection");
                window.Close();
            }
            Console.WriteLine("Mancade Windows host smoke test passed.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static string State(ArcadeWindow window) => typeof(ArcadeWindow)
        .GetField("state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window).ToString();
}
