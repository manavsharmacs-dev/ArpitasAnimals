using System;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// When Tierra is put away, a rocketship comes down for her; she waves from the window, it counts down, and off she goes.
    /// Where it is (points, y up); src/App/RocketView.cs draws it, mac/Sources/RocketLaunch.swift is the same for the Mac.
    /// </summary>
    public sealed class RocketRide : Errand, IRideHome
    {
        /// <summary>The picture, and how much of it is the ship (the rest is flames).</summary>
        public const double W = 96, H = 220, Body = 160;
        public const double Land = 1.5, Fire = 4.3;
        private readonly double screenH;
        private double feet = double.NaN, smoke;
        public double X { get; private set; }
        public double Bottom { get; private set; } = -1000;
        /// <summary>Counting down once she's aboard: 3, 2, 1, then off.</summary>
        public string Call => T < Land ? null : T < Land + 0.9 ? "3..." : T < Land + 1.8 ? "2..." : T < Fire ? "1..." : T < Fire + 1.4 ? "BLAST OFF!" : null;
        public bool Burning => T < Land || T > Fire - 0.5;
        public double Clock => T;
        public RocketRide(double screenH) { this.screenH = screenH; Kind = "rocket"; Priority = 20; EndsOnClick = false; }
        public override PetActivity Activity => PetActivity.Coming;
        public override bool Hides => T > Land - 0.12;
        /// <summary>How high it is above where she stood: down it comes, slower and slower; then up, faster and faster.</summary>
        public static double Height(double t, double screenH) => t < Land ? (screenH + 40) * Math.Pow(1 - t / Land, 2.4) : t < Fire ? 0 : 26 * (t - Fire) + 210 * Math.Pow(t - Fire, 2.3);

        public override bool Step(DesktopPet p, double dt, PetContext ctx)
        {
            if (double.IsNaN(feet)) { feet = p.Pos.Y; X = p.Pos.X; p.Hush(); p.Pitch = 0; ctx.World.Voice.Speak(p, "ride_home"); }
            T += dt;
            Bottom = feet + Height(T, screenH);
            p.Show("laugh"); p.Pos = new Vec(X, feet);
            smoke -= dt;
            if (smoke <= 0 && (T > Land - 0.45 && T < Land + 0.35 || T > Fire - 0.5 && T < Fire + 0.9))
            {
                smoke = 0.05;
                for (int i = -1; i <= 1; i += 2) ctx.World.Puff("dust", X + i * Rng.Range(4, 34), feet + Rng.Range(0, 12), i * Rng.Range(20, 80), Rng.Range(4, 26), 0.9);
            }
            if (T > Fire && Bottom > screenH + 80) { p.Vanish(); return false; }
            return true;
        }
    }
}
