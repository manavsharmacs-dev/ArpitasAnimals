using System;

namespace ArpitaApp.Mancade
{
    [Flags]
    internal enum ArcadeAction { None = 0, Up = 1, Down = 2, Left = 4, Right = 8, Primary = 16, Secondary = 32 }

    internal readonly struct ArcadeInput
    {
        public readonly ArcadeAction Held, Pressed;
        public readonly int? PrimaryLane;
        public ArcadeInput(ArcadeAction held, ArcadeAction pressed, int? primaryLane = null)
        {
            Held = held;
            Pressed = pressed;
            PrimaryLane = primaryLane;
        }
    }

    internal sealed class ArcadeInputState
    {
        private ArcadeAction held, pressed;
        private int? primaryLane;

        public void PressLane(int lane)
        {
            primaryLane = lane;
            pressed |= ArcadeAction.Primary;
        }
        public void SetHeld(ArcadeAction next) { pressed |= next & ~held; held = next; }
        public ArcadeInput Consume()
        {
            var input = new ArcadeInput(held, pressed, primaryLane);
            pressed = ArcadeAction.None;
            primaryLane = null;
            return input;
        }
        public void Clear() { held = pressed = ArcadeAction.None; primaryLane = null; }
    }
}
