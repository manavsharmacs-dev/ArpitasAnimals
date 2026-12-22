using System;

namespace ArpitaApp.Mancade
{
    [Flags]
    internal enum ArcadeAction { None = 0, Up = 1, Down = 2, Left = 4, Right = 8, Primary = 16, Secondary = 32 }

    internal readonly struct ArcadeInput
    {
        public readonly ArcadeAction Held, Pressed;
        public ArcadeInput(ArcadeAction held, ArcadeAction pressed) { Held = held; Pressed = pressed; }
    }

    internal sealed class ArcadeInputState
    {
        private ArcadeAction held, pressed;
        public void SetHeld(ArcadeAction next) { pressed |= next & ~held; held = next; }
        public ArcadeInput Consume() { var input = new ArcadeInput(held, pressed); pressed = ArcadeAction.None; return input; }
        public void Clear() { held = pressed = ArcadeAction.None; }
    }
}
