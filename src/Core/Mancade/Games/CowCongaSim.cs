using System;
using System.Collections.Generic;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>Pure Cow Conga simulation on a 20x11 grid. Arpa leads; every pet and family member she collects joins the conga line.</summary>
    internal sealed class CowCongaSim
    {
        public const string GameId = "cow-conga";
        public const int Cols = 20, Rows = 11, Cell = 32, OriginY = 4, RosterSize = 11;

        public enum Phase { Ready, Playing, Finished }

        private readonly List<int> bodyX = new List<int>(), bodyY = new List<int>(), bodyWho = new List<int>();   // index 0 = Arpa
        private readonly List<int> bag = new List<int>();
        private readonly Random rng;
        private int dx = 1, dy = 0;
        private readonly Queue<int[]> turns = new Queue<int[]>();   // up to two buffered turns so quick Up+Left inside one step both land
        private double stepTimer;

        public Phase State { get; private set; }
        public int Score { get; private set; }
        public int PickupX { get; private set; }
        public int PickupY { get; private set; }
        public int PickupWho { get; private set; }
        public bool FacingRight { get; private set; } = true;
        public double Clock { get; private set; }
        public int Length => bodyX.Count;
        public int CowX(int i) => bodyX[i];
        public int CowY(int i) => bodyY[i];
        public int WhoAt(int i) => bodyWho[i];            // -1 for Arpa, else 0..RosterSize-1
        public bool Finished => State == Phase.Finished;

        public CowCongaSim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready; Score = 0; dx = 1; dy = 0; turns.Clear(); FacingRight = true; stepTimer = 0; Clock = 0;
            bodyX.Clear(); bodyY.Clear(); bodyWho.Clear(); bag.Clear();
            bodyX.Add(6); bodyY.Add(Rows / 2); bodyWho.Add(-1);
            PlacePickup();
        }

        private double StepSeconds => MancadeMath.Lerp(0.22, 0.09, MancadeMath.Smoothstep(Score / 35.0));

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            Clock += dt;
            Turn(input.Pressed);
            if (State == Phase.Ready)
            {
                if ((input.Pressed & ArcadeAction.Primary) != 0 || turns.Count > 0 || ((input.Held | input.Pressed) & (ArcadeAction.Up | ArcadeAction.Down | ArcadeAction.Right)) != 0)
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
            int cx = dx, cy = dy;
            foreach (var t in turns) { cx = t[0]; cy = t[1]; }                // compare against the last buffered direction
            if (bodyX.Count > 1 && ndx == -cx && ndy == -cy) return;      // no U-turns through your own line
            if (ndx == cx && ndy == cy) return;
            if (turns.Count < 2) turns.Enqueue(new[] { ndx, ndy });
        }

        private void Step()
        {
            if (turns.Count > 0) { var t = turns.Dequeue(); dx = t[0]; dy = t[1]; }
            if (dx != 0) FacingRight = dx > 0;
            int nx = bodyX[0] + dx, ny = bodyY[0] + dy;
            if (nx < 0 || ny < 0 || nx >= Cols || ny >= Rows) { State = Phase.Finished; return; }
            bool grow = nx == PickupX && ny == PickupY;
            int last = bodyX.Count - (grow ? 0 : 1);              // the tail cell is vacated this step unless the line grows
            for (int i = 0; i < last; i++)
                if (bodyX[i] == nx && bodyY[i] == ny) { State = Phase.Finished; return; }
            bodyX.Insert(0, nx); bodyY.Insert(0, ny);
            if (grow) { bodyWho.Add(PickupWho); Score++; if (!PlacePickup()) State = Phase.Finished; }
            else { bodyX.RemoveAt(bodyX.Count - 1); bodyY.RemoveAt(bodyY.Count - 1); }
        }

        private bool PlacePickup()
        {
            int free = Cols * Rows - bodyX.Count;
            if (free <= 0) return false;
            if (bag.Count == 0)
            {
                for (int i = 0; i < RosterSize; i++) bag.Add(i);
                for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = bag[i]; bag[i] = bag[j]; bag[j] = t; }
            }
            PickupWho = bag[bag.Count - 1]; bag.RemoveAt(bag.Count - 1);
            int pick = rng.Next(free);
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    bool taken = false;
                    for (int i = 0; i < bodyX.Count; i++) if (bodyX[i] == x && bodyY[i] == y) { taken = true; break; }
                    if (taken) continue;
                    if (pick-- == 0) { PickupX = x; PickupY = y; return true; }
                }
            return false;
        }
    }
}
