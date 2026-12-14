using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ArpitaApp
{
    internal static class NativeExtra
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        /// <summary>True when the foreground app covers a whole monitor (video, game, slideshow).
        /// (Same check as Quacky.)</summary>
        public static bool ForegroundIsFullscreen()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || fg == GetShellWindow() || fg == GetDesktopWindow()) return false;
                string cls = Native.ClassName(fg);
                if (cls == "Progman" || cls == "WorkerW") return false;
                if (!GetWindowRect(fg, out RECT r)) return false;
                var screen = Screen.FromHandle(fg).Bounds;
                return r.Left <= screen.Left && r.Top <= screen.Top && r.Right >= screen.Right && r.Bottom >= screen.Bottom;
            }
            catch { return false; }
        }

        /// <summary>Windows 11: rounded corners on our borderless windows (ignored on Windows 10).</summary>
        public static void RoundCorners(IntPtr hwnd)
        {
            try
            {
                int round = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
            }
            catch { }
        }

        /// <summary>Lets the user drag a borderless window by a custom title bar.</summary>
        public static void BeginWindowDrag(IntPtr hwnd)
        {
            ReleaseCapture();
            SendMessage(hwnd, 0xA1 /* WM_NCLBUTTONDOWN */, (IntPtr)2 /* HTCAPTION */, IntPtr.Zero);
        }
    }
}
