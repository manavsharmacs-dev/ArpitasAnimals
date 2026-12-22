using System;
using System.Collections.Generic;
using System.Drawing;

namespace ArpitaApp.Mancade
{
    [Flags]
    internal enum ArcadeAction { None = 0, Up = 1, Down = 2, Left = 4, Right = 8, Primary = 16, Secondary = 32 }

    internal readonly struct ArcadeInput
    {
        public readonly ArcadeAction Held, Pressed;
        public ArcadeInput(ArcadeAction held, ArcadeAction pressed) { Held = held; Pressed = pressed; }
    }

    internal readonly struct ArcadeResult
    {
        public readonly string GameId;
        public readonly int Score;
        public ArcadeResult(string gameId, int score) { GameId = gameId; Score = Math.Max(0, score); }
    }

    // Games draw in logical coordinates; the host owns timing, pause and the Graphics.
    internal interface IArcadeGame : IDisposable
    {
        void Initialize();
        void Update(double seconds, ArcadeInput input);
        void Render(Graphics graphics);
        bool Finished { get; }
        ArcadeResult Result { get; }
    }

    internal sealed class ArcadeEntry
    {
        public readonly string Id, Name;
        public readonly Func<IArcadeGame> Create;
        public ArcadeEntry(string id, string name, Func<IArcadeGame> create = null)
        { Id = id; Name = name; Create = create; }
    }

    internal static class ArcadeCatalog
    {
        public static IReadOnlyList<ArcadeEntry> Entries { get; } = new[]
        {
            new ArcadeEntry("flappy-quacky", "Flappy Quacky"),
            new ArcadeEntry("banana-drop", "Banana Drop"),
            new ArcadeEntry("whack-a-papa", "Whack-a-Papa")
        };
    }
}
