using System;
using System.Collections.Generic;
using System.Drawing;

namespace ArpitaApp.Mancade
{
    internal readonly struct ArcadeResult
    {
        public readonly string GameId;
        public readonly int Score;
        public ArcadeResult(string gameId, int score) { GameId = gameId; Score = Math.Max(0, score); }
    }

    // Games draw in logical coordinates; the host owns timing, pause and the Graphics.
    internal interface IArcadeGame : IDisposable
    {
        void Initialize(ArcadeAssets assets);
        void Update(double seconds, ArcadeInput input);
        void Render(Graphics graphics);
        bool Finished { get; }
        ArcadeResult Result { get; }
    }

    internal sealed class ArcadeEntry
    {
        public readonly string Id, Name;
        public readonly Func<IArcadeGame> Create;
        /// <summary>A game that lives on the web and opens in her browser instead of inside the arcade.</summary>
        public readonly string Url;
        public ArcadeEntry(string id, string name, Func<IArcadeGame> create = null, string url = null)
        { Id = id; Name = name; Create = create; Url = url; }
    }

    internal static class ArcadeCatalog
    {
        public static IReadOnlyList<ArcadeEntry> Entries { get; } = new[]
        {
            new ArcadeEntry("flappy-quacky", "Floppy Cow", () => new FloppyCowGame()),
            new ArcadeEntry("banana-drop", "Banana Drop", () => new BananaDropGame()),
            new ArcadeEntry("whack-a-papa", "Whack-a-Papa", () => new WhackAPapaGame()),
            new ArcadeEntry("fetch-frenzy", "Fetch Frenzy", () => new FetchFrenzyGame()),
            new ArcadeEntry("memory-paws", "Memory Paws", () => new MemoryPawsGame()),
            new ArcadeEntry("cow-conga", "Cow Conga", () => new CowCongaGame()),
            // Plays without wifi too, once it has been opened with it.
            new ArcadeEntry("arpadrive", "ArpaDrive", url: "https://arpadrive.chuchobay-racers.workers.dev")
        };
    }
}
