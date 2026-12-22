using System;
using System.Collections.Generic;
using ArpitaApp.Mancade;

namespace ArpitaCore.Mancade
{
    /// <summary>Pure Memory Paws simulation. Watch the paw pads light up, then repeat the sequence with the arrow keys.</summary>
    internal sealed class MemoryPawsSim
    {
        public const string GameId = "memory-paws";
        public const int LivesStart = 3, PadCount = 4;
        public const double LeadIn = 0.6, InputTimeout = 4.0, FlashSeconds = 0.2, BetweenSeconds = 0.7, WrongSeconds = 0.6;

        public enum Phase { Ready, Showing, Input, Between, Finished }
        public enum Pad { Up = 0, Left = 1, Right = 2, Down = 3 }

        private readonly List<int> sequence = new List<int>();
        private readonly Random rng;
        private int showIndex;
        private double timer, wrongLeft, flashLeft, idleLeft;
        private bool lit;

        public Phase State { get; private set; }
        public int Score { get; private set; }
        public int Lives { get; private set; } = LivesStart;
        public int InputIndex { get; private set; }
        public int SequenceLength => sequence.Count;
        public int LitPad { get; private set; } = -1;
        public bool Wrong => wrongLeft > 0;
        public bool Finished => State == Phase.Finished;
        public int PadAt(int i) => sequence[i];

        public MemoryPawsSim(Random rng = null) { this.rng = rng ?? new Random(); }

        public void Reset()
        {
            State = Phase.Ready; Score = 0; Lives = LivesStart; InputIndex = 0; LitPad = -1;
            sequence.Clear(); wrongLeft = flashLeft = 0;
        }

        private double LitSeconds => MancadeMath.Lerp(0.55, 0.28, Math.Min(1, Score / 12.0));
        private double GapSeconds => MancadeMath.Lerp(0.25, 0.12, Math.Min(1, Score / 12.0));

        private void StartShowing() { State = Phase.Showing; showIndex = 0; timer = LeadIn; lit = false; LitPad = -1; InputIndex = 0; }

        public void Update(double seconds, ArcadeInput input)
        {
            if (State == Phase.Finished) return;
            double dt = Math.Min(MancadeMath.MaxDt, Math.Max(0, seconds));
            if (wrongLeft > 0) wrongLeft = Math.Max(0, wrongLeft - dt);
            if (flashLeft > 0) { flashLeft = Math.Max(0, flashLeft - dt); if (flashLeft == 0 && State == Phase.Input) LitPad = -1; }
            const ArcadeAction dirs = ArcadeAction.Left | ArcadeAction.Right | ArcadeAction.Up | ArcadeAction.Down;
            switch (State)
            {
                case Phase.Ready:
                    if ((input.Pressed & (ArcadeAction.Primary | dirs)) != 0) { sequence.Add(rng.Next(PadCount)); StartShowing(); }
                    return;
                case Phase.Showing:
                    timer -= dt;
                    while (timer <= 0 && State == Phase.Showing)
                    {
                        if (!lit) { LitPad = sequence[showIndex]; lit = true; timer += LitSeconds; }
                        else
                        {
                            LitPad = -1; lit = false; timer += GapSeconds; showIndex++;
                            if (showIndex >= sequence.Count) { State = Phase.Input; InputIndex = 0; idleLeft = InputTimeout; }
                        }
                    }
                    return;
                case Phase.Between:
                    timer -= dt;
                    if (timer <= 0) { sequence.Add(rng.Next(PadCount)); StartShowing(); }
                    return;
                case Phase.Input:
                    if (wrongLeft > 0) return;
                    idleLeft -= dt;
                    int pad = PressedPad(input.Pressed);
                    if (pad < 0 && idleLeft > 0) return;
                    if (pad == sequence[InputIndex])
                    {
                        LitPad = pad; flashLeft = FlashSeconds; idleLeft = InputTimeout; InputIndex++;
                        if (InputIndex >= sequence.Count) { Score++; State = Phase.Between; timer = BetweenSeconds; }
                    }
                    else
                    {
                        Lives--; wrongLeft = WrongSeconds; LitPad = pad;
                        if (Lives <= 0) State = Phase.Finished; else StartShowing();
                    }
                    return;
            }
        }

        private static int PressedPad(ArcadeAction a)
        {
            if ((a & ArcadeAction.Up) != 0) return (int)Pad.Up;
            if ((a & ArcadeAction.Left) != 0) return (int)Pad.Left;
            if ((a & ArcadeAction.Right) != 0) return (int)Pad.Right;
            if ((a & ArcadeAction.Down) != 0) return (int)Pad.Down;
            return -1;
        }
    }
}
