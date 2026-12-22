using System;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>Pure Fetch Frenzy simulation. Bruno chases balls that pop up around the yard; five that time out end the round.</summary>
    internal sealed class FetchFrenzySim
    {
        public const string GameId = "fetch-frenzy";
        public const int MissLimit = 5, MaxBalls = 3;
        public const double Speed = 210, DashMul = 2.1, DashDuration = 0.22, DashCooldown = 1.0;
        public const double DogR = 22, BallR = 12, QuickSeconds = 1.5, CarryPose = 0.4;
        public const double MinX = 30, MaxX = 610, MinY = 50, MaxY = 340;

        public enum Phase { Ready, Playing, Finished }

        public struct Ball { public double X, Y, Age, Life; public bool Alive; }

        private readonly Ball[] balls = new Ball[MaxBalls];
        private readonly Random rng;
        private double spawnTimer, elapsed, dashLeft;

        public Phase State { get; private set; }
        public double DogX { get; private set; } = MancadeMath.LogicW * 0.5;
        public double DogY { get; private set; } = MancadeMath.PlayH * 0.5;
        public bool FacingRight { get; private set; } = true;
        public int Score { get; private set; }
        public int Misses { get; private set; }
        public double DashCooldownLeft { get; private set; }
        public double CarryLeft { get; private set; }
        public bool Dashing => dashLeft > 0;
        public bool Finished => State == Phase.Finished;
        public int BallCount => balls.Length;
        public Ball BallAt(int i) => balls[i];
        public int LiveBalls { get { int n = 0; foreach (var b in balls) if (b.Alive) n++; return n; } }

        public FetchFrenzySim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready; DogX = MancadeMath.LogicW * 0.5; DogY = MancadeMath.PlayH * 0.5; FacingRight = true;
            Score = Misses = 0; spawnTimer = 0.4; elapsed = dashLeft = 0; DashCooldownLeft = CarryLeft = 0;
            for (int i = 0; i < balls.Length; i++) balls[i] = default(Ball);
        }

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            const ArcadeAction dirs = ArcadeAction.Left | ArcadeAction.Right | ArcadeAction.Up | ArcadeAction.Down;
            if (State == Phase.Ready)
            {
                if ((input.Pressed & ArcadeAction.Primary) != 0 || (input.Held & dirs) != 0) State = Phase.Playing;
                else return;
            }
            elapsed += dt;
            double t = MancadeMath.Smoothstep(Math.Max(elapsed / 90.0, Score / 45.0));

            if (DashCooldownLeft > 0) DashCooldownLeft = Math.Max(0, DashCooldownLeft - dt);
            if (dashLeft > 0) dashLeft = Math.Max(0, dashLeft - dt);
            if ((input.Pressed & ArcadeAction.Primary) != 0 && DashCooldownLeft <= 0 && dashLeft <= 0)
            { dashLeft = DashDuration; DashCooldownLeft = DashCooldown; }
            if (CarryLeft > 0) CarryLeft = Math.Max(0, CarryLeft - dt);

            double mx = 0, my = 0;
            if ((input.Held & ArcadeAction.Left) != 0) mx -= 1;
            if ((input.Held & ArcadeAction.Right) != 0) mx += 1;
            if ((input.Held & ArcadeAction.Up) != 0) my -= 1;
            if ((input.Held & ArcadeAction.Down) != 0) my += 1;
            if (mx != 0) FacingRight = mx > 0;
            double len = Math.Sqrt(mx * mx + my * my);
            if (len > 0)
            {
                double v = Speed * (dashLeft > 0 ? DashMul : 1) * dt / len;
                DogX = MancadeMath.Clamp(DogX + mx * v, MinX, MaxX);
                DogY = MancadeMath.Clamp(DogY + my * v, MinY, MaxY);
            }

            spawnTimer -= dt;
            if (spawnTimer <= 0 && LiveBalls < Math.Round(MancadeMath.Lerp(1, MaxBalls, t)))
            {
                Spawn(t);
                spawnTimer = MancadeMath.Lerp(1.5, 0.7, t);
            }

            for (int i = 0; i < balls.Length; i++)
            {
                if (!balls[i].Alive) continue;
                balls[i].Age += dt;
                double dx = balls[i].X - DogX, dy = balls[i].Y - DogY, reach = DogR + BallR;
                if (dx * dx + dy * dy <= reach * reach)
                {
                    Score += balls[i].Age < QuickSeconds ? 2 : 1;
                    balls[i].Alive = false; CarryLeft = CarryPose;
                }
                else if (balls[i].Age >= balls[i].Life)
                {
                    balls[i].Alive = false; Misses++;
                }
            }
            if (Misses >= MissLimit) State = Phase.Finished;
        }

        private void Spawn(double t)
        {
            for (int i = 0; i < balls.Length; i++)
            {
                if (balls[i].Alive) continue;
                double x = 0, y = 0;
                for (int tries = 0; tries < 12; tries++)
                {
                    x = MancadeMath.Lerp(48, 592, rng.NextDouble()); y = MancadeMath.Lerp(70, 330, rng.NextDouble());
                    if ((x - DogX) * (x - DogX) + (y - DogY) * (y - DogY) >= 80 * 80) break;
                }
                balls[i] = new Ball { X = x, Y = y, Age = 0, Life = MancadeMath.Lerp(4.0, 2.6, t), Alive = true };
                return;
            }
        }
    }
}
