using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>
    /// Finds the tops of her open app windows for Atlas to perch on (adapted from Quacky's
    /// window tracker). Reads window positions only: never titles or anything inside them.
    /// Only runs while Atlas is out, about once a second; his own window is re-measured every
    /// frame so he rides along smoothly while she drags it.
    /// </summary>
    internal sealed class Perches
    {
        private readonly uint ownPid = (uint)Process.GetCurrentProcess().Id;
        private List<Surface> last = new List<Surface>();
        private readonly Dictionary<long, Rectangle> rects = new Dictionary<long, Rectangle>();

        private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow",
            "Windows.UI.Core.CoreWindow", "ApplicationFrameInputSinkWindow", "Xaml_WindowedPopupClass",
            "TopLevelWindowForOverflowXamlIsland", "ForegroundStaging", "MultitaskingViewFrame",
        };

        public IReadOnlyList<Surface> Current => last;

        /// <summary>Every app window found by the last scan (screen pixels), front to back.</summary>
        public List<Rectangle> Windows { get; private set; } = new List<Rectangle>();

        /// <summary>Full scan: every visible app window, in z-order; covered parts of each top edge are cut out.</summary>
        public void Refresh(Rectangle primary, double dpi)
        {
            var wins = new List<KeyValuePair<long, Rectangle>>();
            var sb = new StringBuilder(256);
            try
            {
                EnumWindows((h, _) =>
                {
                    try
                    {
                        if (!IsWindowVisible(h) || IsIconic(h)) return true;
                        GetWindowThreadProcessId(h, out uint pid);
                        if (pid == ownPid) return true;
                        long ex = GetWindowLongPtr(h, GWL_EXSTYLE).ToInt64();
                        if ((ex & WS_EX_TOOLWINDOW) != 0) return true;
                        if ((ex & WS_EX_TRANSPARENT) != 0 && (ex & WS_EX_LAYERED) != 0) return true;
                        if (GetWindowTextLength(h) == 0) return true;
                        sb.Clear();
                        GetClassName(h, sb, sb.Capacity);
                        if (Ignored.Contains(sb.ToString())) return true;
                        if (IsCloaked(h)) return true;
                        if (!Bounds(h, out Rectangle r) || r.Width < 150 || r.Height < 80) return true;
                        wins.Add(new KeyValuePair<long, Rectangle>(h.ToInt64(), r));
                    }
                    catch { }
                    return true;
                }, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                Log.Write("Perch scan failed: " + ex.Message);
            }

            rects.Clear();
            var all = new List<Rectangle>();
            foreach (var w in wins) all.Add(w.Value);
            Windows = all;
            var list = new List<Surface>();
            for (int i = 0; i < wins.Count; i++)
            {
                Rectangle r = wins[i].Value;
                rects[wins[i].Key] = r;
                // Needs room above it for an owl, and must be on the main screen above the taskbar.
                if (r.Top < primary.Top + 70 || r.Top > primary.Bottom - 120) continue;
                // Start with the whole top edge, then cut out parts hidden by windows in front.
                var pieces = new List<KeyValuePair<int, int>> { new KeyValuePair<int, int>(Math.Max(r.Left, primary.Left), Math.Min(r.Right, primary.Right)) };
                for (int j = 0; j < i && pieces.Count > 0; j++)
                {
                    Rectangle f = wins[j].Value;
                    // A window in front covers this edge (or the space just above it, where Atlas sits).
                    if (f.Top > r.Top || f.Bottom < r.Top - 40) continue;
                    pieces = Cut(pieces, f.Left, f.Right);
                }
                foreach (var p in pieces)
                {
                    if (p.Value - p.Key < 60) continue;
                    list.Add(new Surface
                    {
                        Id = wins[i].Key,
                        Left = (r.Left - primary.X) / dpi,
                        X1 = (p.Key - primary.X) / dpi,
                        X2 = (p.Value - primary.X) / dpi,
                        Y = (primary.Bottom - r.Top) / dpi,
                    });
                }
            }
            last = list;
        }

        /// <summary>Re-measures one window (the one Atlas is sitting on) and moves its edge pieces with it.</summary>
        public void Follow(long id, Rectangle primary, double dpi)
        {
            if (id == 0 || !rects.TryGetValue(id, out Rectangle old)) return;
            var h = new IntPtr(id);
            if (!IsWindow(h) || !IsWindowVisible(h) || IsIconic(h))
            {
                last = last.FindAll(s => s.Id != id);
                rects.Remove(id);
                return;
            }
            if (!Bounds(h, out Rectangle r) || r == old) return;
            double dx = (r.Left - old.Left) / dpi, dy = (old.Top - r.Top) / dpi;
            rects[id] = r;
            foreach (Surface s in last)
            {
                if (s.Id != id) continue;
                s.Left += dx; s.X1 += dx; s.X2 += dx; s.Y += dy;
            }
        }

        private static List<KeyValuePair<int, int>> Cut(List<KeyValuePair<int, int>> pieces, int a, int b)
        {
            var result = new List<KeyValuePair<int, int>>();
            foreach (var p in pieces)
            {
                if (b <= p.Key || a >= p.Value) { result.Add(p); continue; }
                if (a > p.Key) result.Add(new KeyValuePair<int, int>(p.Key, a));
                if (b < p.Value) result.Add(new KeyValuePair<int, int>(b, p.Value));
            }
            return result;
        }

        private static bool IsCloaked(IntPtr h)
        {
            try { return DwmGetWindowAttribute(h, 14, out int c, sizeof(int)) == 0 && c != 0; }
            catch { return false; }
        }

        /// <summary>The visible frame (DWM bounds leave out Windows' invisible resize borders).</summary>
        private static bool Bounds(IntPtr h, out Rectangle rect)
        {
            RECT r;
            bool ok;
            try { ok = DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT))) == 0; }
            catch { ok = false; r = default(RECT); }
            if (!ok) ok = GetWindowRect(h, out r);
            rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            return ok && rect.Width > 0 && rect.Height > 0;
        }

        // ---------- Win32 ----------
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TOOLWINDOW = 0x80, WS_EX_TRANSPARENT = 0x20, WS_EX_LAYERED = 0x80000;
        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
        private delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr64(IntPtr h, int i);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern IntPtr GetWindowLong32(IntPtr h, int i);
        private static IntPtr GetWindowLongPtr(IntPtr h, int i) => IntPtr.Size == 8 ? GetWindowLongPtr64(h, i) : GetWindowLong32(h, i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
    }
}
