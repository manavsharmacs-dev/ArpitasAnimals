using System;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>Something has come to take them home (the bus, the rocket): it has them now, wherever they are.</summary>
    public interface IRideHome { }

    /// <summary>
    /// When Arpit is called back, his girlfriend comes for him in the flying school bus with her family in the back: down comes the
    /// hook, up he goes, and off they fly with him dangling. This is the only time the bus appears. His side of it, and where the bus
    /// is (points, y up); src/App/BusView.cs draws it, mac/Sources/BusReturn.swift is the same for the Mac.
    /// </summary>
    public sealed class BusRide : Errand, IRideHome
    {
        /// <summary>The picture of the bus, and where on it the winch is (from its left and its top).</summary>
        public const double W = 361, H = 154, WinchX = 171.5, WinchY = 121;
        public const double HookW = 22, HookH = 31;
        /// <summary>His hand when he hangs on (from the middle of his feet).</summary>
        private const double HandX = 15, HandY = 85;
        private const double Arrive = 2.1, Lower = 1.0, Lift = 1.7;
        private readonly double screenW, screenH;
        private double from = double.NaN, feet;
        public double Left { get; private set; } = -1000;
        public double Top { get; private set; }
        /// <summary>How far the hook is down, from the winch to the top of the hook.</summary>
        public double Rope { get; private set; } = 2;
        public bool Waved;
        public BusRide(double screenW, double screenH) { this.screenW = screenW; this.screenH = screenH; Kind = "bus"; Priority = 20; EndsOnClick = false; }
        public override PetActivity Activity => PetActivity.Coming;
        private static double Smooth(double k) { k = MathUtil.Clamp(k, 0, 1); return k * k * (3 - 2 * k); }

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            if (double.IsNaN(from)) { from = p.Pos.X; feet = p.Pos.Y; p.Hush(); p.Pitch = 0; ctx.World.Voice.Speak(p, "ride_home"); }
            T += dt;
            double s = p.Scale, hang = 46, stop = from + HandX * s - WinchX, bob = Math.Sin(T * 2.6) * 3;
            Top = Math.Min(screenH - 8, feet + HandY * s + HookH - 5 + hang + WinchY) + bob;
            double up = Smooth((T - Arrive - Lower) / Lift), away = Math.Max(0, T - Arrive - Lower - Lift), reach = Math.Max(4, Top - WinchY - (feet + HandY * s + HookH - 5));
            Left = T < Arrive ? stop - (stop + W + 30) * Math.Pow(1 - T / Arrive, 2.2) : stop + 60 * away + 420 * away * away;
            Rope = T < Arrive ? 3 : T < Arrive + Lower ? 3 + (reach - 3) * Smooth((T - Arrive) / Lower) : reach + (8 - reach) * up;
            if (T < Arrive + Lower) { p.Show(T < Arrive ? "laugh" : "idle"); p.FacingRight = T >= Arrive - 0.5 || Left + W / 2 > from; p.Pos = new Vec(from, feet); return true; }
            double sway = Math.Min(26, away * 30);                                 // he trails behind as it speeds up
            p.FacingRight = true; p.Show("hang", "laugh");
            p.Pos = new Vec(Left + WinchX - HandX * s - sway * 0.5, Top - WinchY - Rope - HookH + 5 - HandY * s + sway * 0.25);
            if (away > 0.2 && away - dt <= 0.2) { p.Hush(); p.Say("AAAAAH!!", 2); }
            if (Left > screenW + 30) { p.Vanish(); return false; }
            return true;
        }
    }
}
