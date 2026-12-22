using System;

namespace ArpitaCore.Mancade
{
    /// <summary>Axis-aligned box helpers for Mancade sims (y-down logical space).</summary>
    internal static class MancadeMath
    {
        public const int LogicW = 640, LogicH = 400, PlayH = 360, HudH = 40;
        public const double MaxDt = 0.05;

        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Smoothstep(double t)
        {
            t = Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
        }

        public static bool Overlaps(double ax, double ay, double aw, double ah, double bx, double by, double bw, double bh)
            => ax < bx + bw && ax + aw > bx && ay < by + bh && ay + ah > by;

        public static bool CircleAabb(double cx, double cy, double r, double x, double y, double w, double h)
        {
            double nx = Clamp(cx, x, x + w), ny = Clamp(cy, y, y + h);
            double dx = cx - nx, dy = cy - ny;
            return dx * dx + dy * dy <= r * r;
        }
    }
}
