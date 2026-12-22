using System;
using System.Collections.Generic;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>Pure Cow Conga simulation on a 20x11 grid. Arpa leads a conga line; rescue lost calves to lengthen it.</summary>
    internal sealed class CowCongaSim
    {
        public const string GameId = "cow-conga";
        public const int Cols = 20, Rows = 11, Cell = 32, OriginY = 4, StartLength = 3;

        public enum Phase { Ready, Playing, Finished }

        private readonly List<int> bodyX = new List<int>(), bodyY = new List<int>();   // index 0 = Arpa's head
        private readonly Random rng;
        private int dx = 1, dy = 0, queuedDx, queuedDy;
        private bool hasQueued;
        private double stepTimer;

        public Phase State { get; private set; }
        public int Score { get; private set; }
        public int CalfX { get; private set; }
        public int CalfY { get; private set; }
        public bool FacingRight { get; private set; } = true;
        public int Length => bodyX.Count;
        public int CowX(int i) => bodyX[i];
        public int CowY(int i) => bodyY[i];
        public bool Finished => State == Phase.Finished;

        public CowCongaSim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready; Score = 0; dx = 1; dy = 0; hasQueued = false; FacingRight = true; stepTimer = 0;
            bodyX.Clear(); bodyY.Clear();
            for (int i = 0; i < StartLength; i++) { bodyX.Add(6 - i); bodyY.Add(Rows / 2); }
            PlaceCalf();
        }

        private double StepSeconds => MancadeMath.Lerp(0.22, 0.09, MancadeMath.Smoothstep(Score / 35.0));

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            Turn(input.Pressed);
            if (State == Phase.Ready)
            {
                if ((input.Pressed & ArcadeAction.Primary) != 0 || hasQueued || (input.Held & (ArcadeAction.Up | ArcadeAction.Down | ArcadeAction.Right)) != 0)
                { State = Phase.Playing; stepTimer = StepSeconds; }
                else return;
            }
            stepTimer -= dt;
            while (stepTimer <= 0 && State == Phase.Playing) { Step(); stepTimer += StepSeconds; }
        }

        private void Turn(ArcadeAction a)
        {
            int ndx = 0, ndy = 0;
            if ((a & ArcadeAction.Up) != 0) ndy = -1;
            else if ((a & ArcadeAction.Down) != 0) ndy = 1;
            else if ((a & ArcadeAction.Left) != 0) ndx = -1;
            else if ((a & ArcadeAction.Right) != 0) ndx = 1;
            else return;
            int cx = hasQueued ? queuedDx : dx, cy = hasQueued ? queuedDy : dy;
            if (ndx == -cx && ndy == -cy) return;      // no U-turns through your own line
            if (ndx == cx && ndy == cy) return;
            queuedDx = ndx; queuedDy = ndy; hasQueued = true;
        }

        private void Step()
        {
            if (hasQueued) { dx = queuedDx; dy = queuedDy; hasQueued = false; }
            if (dx != 0) FacingRight = dx > 0;
            int nx = bodyX[0] + dx, ny = bodyY[0] + dy;
            if (nx < 0 || ny < 0 || nx >= Cols || ny >= Rows) { State = Phase.Finished; return; }
            bool grow = nx == CalfX && ny == CalfY;
            int last = bodyX.Count - (grow ? 0 : 1);              // the tail cell is vacated this step unless we grow
            for (int i = 0; i < last; i++)
                if (bodyX[i] == nx && bodyY[i] == ny) { State = Phase.Finished; return; }
            bodyX.Insert(0, nx); bodyY.Insert(0, ny);
            if (grow) { Score++; if (!PlaceCalf()) State = Phase.Finished; }
            else { bodyX.RemoveAt(bodyX.Count - 1); bodyY.RemoveAt(bodyY.Count - 1); }
        }

        private bool PlaceCalf()
        {
            int free = Cols * Rows - bodyX.Count;
            if (free <= 0) return false;
            int pick = rng.Next(free);
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    bool taken = false;
                    for (int i = 0; i < bodyX.Count; i++) if (bodyX[i] == x && bodyY[i] == y) { taken = true; break; }
                    if (taken) continue;
                    if (pick-- == 0) { CalfX = x; CalfY = y; return true; }
                }
            return false;
        }
    }
}
