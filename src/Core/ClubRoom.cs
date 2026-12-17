using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>
    /// Inside the big Club Arpita on the seabed: where the opening is, and the spots people dance on. The pictures are
    /// homes/club_big.png (the shell and the room) and homes/club_front.png (the rim, the DJ desk and the ropes, drawn in
    /// front of whoever's inside); both come from tools/homes_art.py. Same numbers as mac/Sources/Club.swift.
    /// </summary>
    public static class ClubRoom
    {
        /// <summary>Size of the pictures, in pixels of Scale points.</summary>
        public const int W = 270, H = 158, Left = 36, Top = 46, Right = 233, Floor = 139;
        public const double Scale = 2;
        /// <summary>The club stands on the sand, this far up from the bottom of the sea (points).</summary>
        public const double Up = 66;

        /// <summary>Spots: how far from the middle, and how high above the floor (points). The first is behind the DJ desk;
        /// the last two float above the others.</summary>
        public static readonly double[][] Spots = { new[] { 0.0, 0 }, new[] { -112.0, 0 }, new[] { 112.0, 0 }, new[] { -64.0, 66 }, new[] { 66.0, 72 } };
        private const double DeskTop = (136 - 117) * Scale;

        public static double CenterX(double width) => Math.Max(W * Scale / 2 + 16, width * 0.37);

        /// <summary>Inky's cave: past the end of the club, or as near to it as the screen allows. And how far up it stands.</summary>
        public static double CaveX(double width) => Math.Min(width - 100, CenterX(width) + W * Scale / 2 + 110);
        public const double CaveUp = Shore.Seabed - 26;

        /// <summary>Is this pixel of the picture inside the room?</summary>
        public static bool Open(double x, double y)
        {
            if (x < Left || x > Right || y > Floor) return false;
            if (y >= Top + 60) return true;
            double dx = (x - (Left + Right) / 2.0) / ((Right - Left) / 2.0), dy = (y - (Top + 60)) / 60.0;
            return dx * dx + dy * dy <= 1;
        }

        /// <summary>Where the middle of this body goes when it's on a spot: x, and depth relative to the surface.</summary>
        public static Vec Place(int spot, double clubX, double seaDepth, double bodyHeight)
        {
            double floor = -seaDepth + Up + (H - 136) * Scale, feet = Spots[spot][1];
            if (spot == 0) feet = Math.Max(0, DeskTop - Math.Min(bodyHeight * 0.42, 40));      // the short ones stand on a box to see over the desk
            return new Vec(clubX + Spots[spot][0], floor + feet + bodyHeight / 2);
        }

        /// <summary>A free spot, or -1 when it's full. The tall ones never get the floating spots.</summary>
        public static int FreeSpot(ICollection<int> taken, bool tall)
        {
            var can = new List<int>();
            for (int i = 0; i < 3; i++) if (!taken.Contains(i)) can.Add(i);
            if (can.Count == 0 && !tall) for (int i = 3; i < Spots.Length; i++) if (!taken.Contains(i)) can.Add(i);
            return can.Count == 0 ? -1 : can[Rng.Source.Next(can.Count)];
        }
    }
}
