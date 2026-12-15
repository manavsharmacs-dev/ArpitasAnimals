using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ArpitaApp
{
    /// <summary>
    /// A borderless, per-pixel-transparent window that never takes focus and lets
    /// every click pass straight through. Olly, his rope, bubbles and poop each use one.
    /// Only small windows are redrawn each frame, which keeps CPU use low on older laptops.
    /// </summary>
    internal sealed class LayeredWindow : Form
    {
        private bool clickThrough;
        private bool onTop = true;
        private bool shown;
        private Size lastSize;

        /// <param name="clickThrough">true: every click passes through (decorations).
        /// false: the visible pixels can be clicked; fully transparent pixels still pass through.</param>
        public LayeredWindow(bool clickThrough = true)
        {
            this.clickThrough = clickThrough;
            FormBorderStyle = FormBorderStyle.None;
            // Not ShowInTaskbar = false: that gives the window a hidden owner, and then it can't be put behind
            // the others. WS_EX_TOOLWINDOW (below) already keeps it off the taskbar.
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(-32000, -32000, 1, 1);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
                cp.ExStyle &= ~0x00040000;      // WS_EX_APPWINDOW
                if (clickThrough) cp.ExStyle |= Native.WS_EX_TRANSPARENT;
                if (onTop) cp.ExStyle |= Native.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_NCHITTEST:
                    if (clickThrough)
                    {
                        m.Result = (IntPtr)Native.HTTRANSPARENT;   // clicks go to whatever is underneath
                        return;
                    }
                    break;
                case Native.WM_MOUSEACTIVATE:
                    m.Result = (IntPtr)Native.MA_NOACTIVATE;
                    return;
                case Native.WM_WINDOWPOSCHANGING:
                    // "Behind windows" mode: whenever Windows re-orders us, stay at the bottom
                    // (just above the desktop icons).
                    if (!onTop && !arranging && m.LParam != IntPtr.Zero)
                    {
                        var wp = (Native.WINDOWPOS)Marshal.PtrToStructure(m.LParam, typeof(Native.WINDOWPOS));
                        if ((wp.flags & Native.SWP_NOZORDER) == 0)
                        {
                            wp.hwndInsertAfter = Native.HWND_BOTTOM;
                            Marshal.StructureToPtr(wp, m.LParam, false);
                        }
                    }
                    break;
            }
            base.WndProc(ref m);
        }

        /// <summary>true: above all windows. false: behind all windows, on the desktop.</summary>
        public void SetOnTop(bool value)
        {
            onTop = value;
            if (!IsHandleCreated) return;
            const uint flags = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER;
            if (value)
            {
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, flags);
            }
            else
            {
                Native.SetWindowPos(Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, flags);
                Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, 0, 0, flags);
            }
        }

        /// <summary>Re-asserts the z-order (other topmost apps can push us down).</summary>
        public void ReassertZOrder()
        {
            if (!IsHandleCreated || !Visible) return;
            const uint flags = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER;
            Native.SetWindowPos(Handle, onTop ? Native.HWND_TOPMOST : Native.HWND_BOTTOM, 0, 0, 0, 0, flags);
        }

        /// <summary>Shows `bmp` (32bpp ARGB) at screen pixel position (x, y).</summary>
        public void SetContent(Bitmap bmp, int x, int y, byte opacity = 255)
        {
            if (bmp == null) return;
            EnsureShown();
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));   // premultiplied 32bpp DIB
                oldBitmap = Native.SelectObject(memDc, hBitmap);
                var size = new Native.SIZE(bmp.Width, bmp.Height);
                var src = new Native.POINT(0, 0);
                var dst = new Native.POINT(x, y);
                var blend = new Native.BLENDFUNCTION
                {
                    BlendOp = Native.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = opacity,
                    AlphaFormat = Native.AC_SRC_ALPHA,
                };
                Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
                lastSize = bmp.Size;
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero)
                {
                    Native.SelectObject(memDc, oldBitmap);
                    Native.DeleteObject(hBitmap);
                }
                Native.DeleteDC(memDc);
            }
        }

        /// <summary>Shows a piece of a ready-made picture (no redrawing, just a copy).</summary>
        public void Present(ScreenImage img, Rectangle part, int x, int y, byte opacity = 255)
        {
            if (part.Width <= 0 || part.Height <= 0) { HideWindow(); return; }
            EnsureShown();
            var size = new Native.SIZE(part.Width, part.Height);
            var src = new Native.POINT(part.X, part.Y);
            var dst = new Native.POINT(x, y);
            var blend = new Native.BLENDFUNCTION { BlendOp = Native.AC_SRC_OVER, SourceConstantAlpha = opacity, AlphaFormat = Native.AC_SRC_ALPHA };
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, img.Dc, ref src, 0, ref blend, Native.ULW_ALPHA);
            lastSize = part.Size;
        }

        /// <summary>Lets clicks through to whatever is underneath, or takes them.</summary>
        public void SetClickThrough(bool value)
        {
            if (clickThrough == value) return;
            clickThrough = value;
            if (!IsHandleCreated) return;
            int style = Native.GetWindowLong(Handle, -20);
            Native.SetWindowLong(Handle, -20, value ? style | Native.WS_EX_TRANSPARENT : style & ~Native.WS_EX_TRANSPARENT);
        }

        /// <summary>True while the window is on screen.</summary>
        public bool IsShown => shown && IsHandleCreated && Visible;

        /// <summary>Puts these windows in this order (front first), all above every app or all behind every app.
        /// Only touches anything when the order isn't already right.</summary>
        public static void Arrange(IList<LayeredWindow> front, bool top)
        {
            var list = new List<LayeredWindow>();
            foreach (LayeredWindow w in front) if (w != null && w.IsShown) list.Add(w);
            if (list.Count == 0) return;
            const uint flags = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER;
            bool moved = false;
            foreach (LayeredWindow w in list) if (w.onTop != top) { moved = true; w.onTop = top; }
            arranging = true;
            try
            {
                if (moved)
                {
                    // Going under or coming back up: put the whole stack in its new place.
                    if (!top) foreach (LayeredWindow w in list) Native.SetWindowPos(w.Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, flags);
                    Native.SetWindowPos(list[0].Handle, top ? Native.HWND_TOPMOST : Native.HWND_BOTTOM, 0, 0, 0, 0, flags);
                    for (int i = 1; i < list.Count; i++) Native.SetWindowPos(list[i].Handle, list[i - 1].Handle, 0, 0, 0, 0, flags);
                    return;
                }
                // Otherwise only move whoever is out of place, from the back: each belongs just above the next one.
                var ours = new HashSet<IntPtr>();
                foreach (LayeredWindow w in list) ours.Add(w.Handle);
                for (int i = list.Count - 2; i >= 0; i--)
                {
                    IntPtr above = Native.GetWindow(list[i + 1].Handle, 3 /* GW_HWNDPREV */), h = above;
                    for (int guard = 0; h != IntPtr.Zero && !ours.Contains(h) && guard < 300; guard++) h = Native.GetWindow(h, 3);
                    if (h != list[i].Handle) Native.SetWindowPos(list[i].Handle, above, 0, 0, 0, 0, flags);   // Zero = the very top
                }
            }
            finally { arranging = false; }
        }
        private static bool arranging;

        /// <summary>Moves without redrawing (cheap).</summary>
        public void MoveTo(int x, int y)
        {
            if (!IsHandleCreated || !shown) return;
            Native.SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0,
                Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);
        }

        public Size ContentSize => lastSize;

        private void EnsureShown()
        {
            if (shown) return;
            shown = true;
            if (Visible) return;      // only parked: it kept its place in the order
            Show();
            SetOnTop(onTop);
        }

        /// <summary>Parks the window off-screen. Bubbles, splashes and speech come and go all the time,
        /// and really hiding and showing a window each time is slow.</summary>
        public void HideWindow()
        {
            if (shown) MoveTo(-32000, -32000);
            shown = false;
        }
    }
}
