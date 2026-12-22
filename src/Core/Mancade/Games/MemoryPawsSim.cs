using System;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>
    /// Pure Memory Paws simulation: a calm card-matching game. Pick a grid (4x3, 4x4, 6x4) and untimed or timed,
    /// then flip cards to find the pairs of Arpita's animals and family.
    /// </summary>
    internal sealed class MemoryPawsSim
    {
        public const string GameId = "memory-paws";
        public const int RosterSize = 12;
        public const double MismatchSeconds = 0.8, MatchSeconds = 0.35, FlipSpeed = 8;
        private static readonly int[] ColsFor = { 4, 4, 6 }, RowsFor = { 3, 4, 4 }, TimeFor = { 75, 100, 180 };

        public enum Phase { Setup, Playing, Finished }
        public enum CardState { Down, Up, Matched }

        private readonly Random rng;
        private int[] faces = new int[0];
        private CardState[] states = new CardState[0];
        private double[] flip = new double[0], bounce = new double[0];
        private int first = -1, second = -1;
        private double resolveLeft;

        public Phase State { get; private set; }
        public int Difficulty { get; private set; }                 // 0 easy 4x3, 1 medium 4x4, 2 hard 6x4
        public bool Timed { get; private set; }
        public int Cols => ColsFor[Difficulty];
        public int Rows => RowsFor[Difficulty];
        public int CardCount => faces.Length;
        public int Pairs => Cols * Rows / 2;
        public int Cursor { get; private set; }
        public int Moves { get; private set; }
        public int PairsFound { get; private set; }
        public double TimeLeft { get; private set; }
        public bool Finished => State == Phase.Finished;
        public bool Cleared => PairsFound == Pairs && Pairs > 0;
        public int FaceAt(int i) => faces[i];
        public CardState StateAt(int i) => states[i];
        public double FlipAt(int i) => flip[i];
        public double BounceAt(int i) => bounce[i];
        public int Score
        {
            get
            {
                int s = PairsFound * 100 - Math.Max(0, Moves - PairsFound) * 10;
                if (Cleared && Timed) s += (int)(TimeLeft * 2);
                return Math.Max(0, s);
            }
        }

        public MemoryPawsSim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset() { State = Phase.Setup; Difficulty = 0; Timed = false; faces = new int[0]; states = new CardState[0]; flip = bounce = new double[0]; }

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            var p = input.Pressed;
            if (State == Phase.Setup)
            {
                if ((p & ArcadeAction.Up) != 0) Difficulty = Math.Max(0, Difficulty - 1);
                if ((p & ArcadeAction.Down) != 0) Difficulty = Math.Min(2, Difficulty + 1);
                if ((p & (ArcadeAction.Left | ArcadeAction.Right)) != 0) Timed = !Timed;
                if ((p & ArcadeAction.Primary) != 0) Deal();
                return;
            }
            for (int i = 0; i < faces.Length; i++)
            {
                double target = states[i] == CardState.Down ? 0 : 1;
                flip[i] = flip[i] < target ? Math.Min(target, flip[i] + FlipSpeed * dt) : Math.Max(target, flip[i] - FlipSpeed * dt);
                if (bounce[i] > 0) bounce[i] = Math.Max(0, bounce[i] - dt);
            }
            if (Timed)
            {
                TimeLeft = Math.Max(0, TimeLeft - dt);
                if (TimeLeft <= 0) { State = Phase.Finished; return; }
            }
            if (resolveLeft > 0)
            {
                resolveLeft -= dt;
                if (resolveLeft <= 0) Resolve();
            }
            int c = Cursor % Cols, r = Cursor / Cols;
            if ((p & ArcadeAction.Left) != 0) c = Math.Max(0, c - 1);
            if ((p & ArcadeAction.Right) != 0) c = Math.Min(Cols - 1, c + 1);
            if ((p & ArcadeAction.Up) != 0) r = Math.Max(0, r - 1);
            if ((p & ArcadeAction.Down) != 0) r = Math.Min(Rows - 1, r + 1);
            Cursor = r * Cols + c;
            if ((p & ArcadeAction.Primary) != 0 && resolveLeft <= 0 && State == Phase.Playing && states[Cursor] == CardState.Down) Flip(Cursor);
        }

        public void ClickCard(int index) { if (State == Phase.Playing && resolveLeft <= 0 && index >= 0 && index < faces.Length) { Cursor = index; if (states[index] == CardState.Down) Flip(index); } }

        private void Deal()
        {
            int n = Cols * Rows;
            var roster = new int[RosterSize]; for (int i = 0; i < roster.Length; i++) roster[i] = i;
            Shuffle(roster);
            faces = new int[n]; states = new CardState[n]; flip = new double[n]; bounce = new double[n];
            for (int i = 0; i < n / 2; i++) { faces[2 * i] = roster[i]; faces[2 * i + 1] = roster[i]; }
            Shuffle(faces);
            Cursor = 0; Moves = 0; PairsFound = 0; first = second = -1; resolveLeft = 0;
            TimeLeft = Timed ? TimeFor[Difficulty] : 0;
            State = Phase.Playing;
        }

        private void Flip(int i)
        {
            states[i] = CardState.Up;
            if (first < 0) { first = i; return; }
            second = i; Moves++;
            resolveLeft = faces[first] == faces[second] ? MatchedDelay() : MismatchSeconds;
        }

        private static double MatchedDelay() => MatchSeconds;

        private void Resolve()
        {
            if (faces[first] == faces[second])
            {
                states[first] = states[second] = CardState.Matched; bounce[first] = bounce[second] = 0.6; PairsFound++;
                if (PairsFound == Pairs) State = Phase.Finished;
            }
            else { states[first] = states[second] = CardState.Down; }
            first = second = -1;
        }

        private void Shuffle(int[] a)
        {
            for (int i = a.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = a[i]; a[i] = a[j]; a[j] = t; }
        }
    }
}
