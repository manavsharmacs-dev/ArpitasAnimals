using System;
using System.Collections.Generic;
using System.Drawing;

namespace ArpitaApp
{
    /// <summary>A clickable area registered while painting (immediate-mode UI).</summary>
    internal sealed class Hit
    {
        public string Id;
        public RectangleF R;
        public Action Click;
        public bool Enabled = true;
        /// <summary>For sliders: called with the mouse x (logical) while dragging.</summary>
        public Action<float> Drag;
    }

    /// <summary>Hit testing, hover and press tracking for the custom-drawn screens.</summary>
    internal sealed class UiFrame
    {
        private List<Hit> hits = new List<Hit>();
        private List<Hit> building = new List<Hit>();
        private Hit dragging;
        public string HoverId { get; private set; }
        public string PressedId { get; private set; }

        public void BeginPaint() => building = new List<Hit>();
        public void EndPaint() => hits = building;

        public Hit Add(string id, RectangleF r, Action click, bool enabled = true, Action<float> drag = null)
        {
            var h = new Hit { Id = id, R = r, Click = click, Enabled = enabled, Drag = drag };
            building.Add(h);
            return h;
        }

        public bool IsHover(string id) => HoverId == id;
        public bool IsPressed(string id) => PressedId == id && HoverId == id;

        /// <summary>Topmost hit at p (later registrations are on top).</summary>
        public Hit At(PointF p)
        {
            for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].R.Contains(p)) return hits[i];
            return null;
        }

        /// <summary>Returns true if the screen should repaint.</summary>
        public bool MouseMove(PointF p)
        {
            if (dragging != null)
            {
                dragging.Drag?.Invoke(p.X);
                return true;
            }
            string hover = At(p)?.Id;
            if (hover == HoverId) return false;
            HoverId = hover;
            return true;
        }

        public bool MouseDown(PointF p)
        {
            Hit h = At(p);
            PressedId = h?.Id;
            if (h != null && h.Enabled && h.Drag != null)
            {
                dragging = h;
                h.Drag(p.X);
            }
            return true;
        }

        public bool MouseUp(PointF p)
        {
            if (dragging != null)
            {
                dragging = null;
                PressedId = null;
                return true;
            }
            Hit h = At(p);
            string pressed = PressedId;
            PressedId = null;
            if (h != null && h.Id == pressed && h.Click != null) h.Click();
            return true;
        }

        public void MouseLeave()
        {
            HoverId = null;
            if (dragging == null) PressedId = null;
        }

        public bool IsDragging => dragging != null;
    }
}
