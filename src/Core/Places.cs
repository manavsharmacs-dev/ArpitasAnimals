using System;
using System.Collections.Generic;

namespace ArpitaCore
{
    /// <summary>
    /// The worlds beside the beach: the Arctic, under the northern lights, to the left, a cherry blossom garden to the right. Everyone travels together
    /// (the arrows on the dock), and each world has its own land, shore, water and fish (src/App/Places.cs paints them). Her cottage,
    /// Club Arpita and the seabed decorations stay on the beach. The Mac app has the same in mac/Sources/Places.swift.
    /// </summary>
    public enum WorldPlace { Arctic, Beach, Garden }

    public static class Places
    {
        /// <summary>The world to the left (-1) or right (+1); null at the end.</summary>
        public static WorldPlace? Next(WorldPlace p, int dir) { int i = (int)p + dir; return i < 0 || i > 2 ? (WorldPlace?)null : (WorldPlace)i; }
        public static string Title(WorldPlace p) => p == WorldPlace.Arctic ? "the Arctic" : p == WorldPlace.Beach ? "the beach" : "the cherry blossom garden";
        public static string Key(WorldPlace p) => p.ToString().ToLowerInvariant();
        public static WorldPlace Parse(string s) => s == "arctic" ? WorldPlace.Arctic : s == "garden" ? WorldPlace.Garden : WorldPlace.Beach;
        public static bool Snows(WorldPlace p) => true;
        /// <summary>Light snow is always falling in the Arctic.</summary>
        public static bool AlwaysSnowing(WorldPlace p) => p == WorldPlace.Arctic;
    }
}
