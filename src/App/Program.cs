using System;
using System.Threading;
using System.Windows.Forms;

namespace ArpitaApp
{
    internal static class Program
    {
        private const string MutexName = @"Local\ArpitasAnimals.Single";
        private const string ShowEventName = @"Local\ArpitasAnimals.Show";

        [STAThread]
        private static int Main(string[] args)
        {
            SpriteLibrary.LoadRegistry();   // the roster needs the new companions before anything reads saved state

            // Developer mode: render the UI screens to PNGs (used by CI and for previews).
            if (args.Length >= 2 && args[0] == "--screenshots")
            {
                Screenshots.Render(args[1]);
                return 0;
            }
            bool startup = Array.IndexOf(args, "--startup") >= 0;

            using (var mutex = new Mutex(true, MutexName, out bool first))
            using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
            {
                if (!first)
                {
                    // Already running: just bring the window up in the running copy.
                    if (!startup) showEvent.Set();
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) => Log.Write("UI error: " + e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Fatal: " + e.ExceptionObject);

                var app = new AppController(startup);

                // Listen for "show yourself" from a second launch (e.g. double-clicking the exe again).
                var ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
                var listener = new Thread(() =>
                {
                    while (true)
                    {
                        showEvent.WaitOne();
                        ui.Post(_ => app.ShowMain(null), null);
                    }
                }) { IsBackground = true, Name = "ShowListener" };
                listener.Start();

                Application.Run(app);
                GC.KeepAlive(mutex);
            }
            return 0;
        }
    }
}
