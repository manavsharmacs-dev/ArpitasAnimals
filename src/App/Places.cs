using System;
using System.Collections.Generic;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>
    /// What the worlds beside the beach look like (src/Core/Places.cs): the Arctic and the cherry blossom garden.
    /// The same pictures as mac/Sources/Places.swift, pixel for pixel where the two painters agree.
    /// </summary>
    internal static partial class Scenery
    {
        private sealed class PlaceLook
        {
            public Rgb[] Grass, Bush, Flowers, Shore;          // shore: light, mid, wet
            public double[] SeaAt = { 0, 0.14, 0.45, 0.8, 1 };
            public Rgb[] Sea;
            public Rgb Bed, BedTop, Far, Front;
            public double Beam;
            public Rgb Top0, Top1;
            public Rgb[] Weed;
            public Rgb[][] Fish;          // body, markings
        }

        private static PlaceLook Look(WorldPlace p)
        {
            switch (p)
            {
                case WorldPlace.Arctic:          // a dark, icy sea along the edge of the ice
                    return new PlaceLook
                    {
                        Grass = new[] { C(160, 182, 214), C(255, 255, 255), C(236, 244, 252), C(214, 228, 244) }, Bush = new[] { C(44, 84, 70), C(30, 64, 56), C(20, 46, 42) },
                        Flowers = new[] { C(255, 255, 255), C(214, 228, 244), C(190, 208, 232), C(236, 244, 252) }, Shore = new[] { C(196, 232, 248), C(160, 212, 238), C(124, 186, 224) },
                        Sea = new[] { C(150, 206, 226), C(96, 164, 204), C(56, 112, 166), C(30, 70, 124), C(18, 44, 88) }, Bed = C(120, 128, 140), BedTop = C(160, 170, 184), Far = C(30, 64, 110), Beam = 0.14,
                        Top0 = C(150, 206, 226), Top1 = C(178, 224, 238), Front = C(84, 150, 190), Weed = new[] { C(40, 56, 36), C(86, 100, 48), C(134, 140, 70) },
                        Fish = new[] { new[] { C(176, 190, 200), C(246, 130, 100) }, new[] { C(130, 140, 110), C(200, 210, 170) }, new[] { C(110, 150, 200), C(230, 240, 255) } },
                    };
                case WorldPlace.Garden:          // a clear jade koi pond with a pebble edge
                    return new PlaceLook
                    {
                        Grass = new[] { C(46, 98, 54), C(156, 206, 108), C(126, 186, 92), C(100, 162, 78) }, Bush = new[] { C(110, 170, 92), C(70, 132, 74), C(44, 96, 58) },
                        Flowers = new[] { C(255, 190, 210), C(255, 150, 186), C(255, 255, 255), C(186, 160, 236) }, Shore = new[] { C(214, 212, 204), C(186, 184, 176), C(150, 150, 146) },
                        Sea = new[] { C(110, 206, 184), C(76, 178, 162), C(46, 136, 132), C(28, 96, 104), C(20, 72, 86) }, Bed = C(170, 168, 156), BedTop = C(204, 202, 190), Far = C(34, 104, 110), Beam = 0.2,
                        Top0 = C(112, 208, 188), Top1 = C(138, 222, 202), Front = C(66, 168, 153), Weed = new[] { C(26, 86, 58), C(52, 140, 80), C(120, 196, 110) },
                        Fish = new[] { new[] { C(255, 140, 40), C(255, 255, 255) }, new[] { C(255, 255, 255), C(230, 60, 50) }, new[] { C(255, 200, 60), C(255, 150, 40) } },
                    };
                default:
                    return new PlaceLook
                    {
                        Grass = new[] { C(38, 84, 44), C(138, 190, 84), C(108, 168, 72), C(86, 146, 62) }, Bush = new[] { C(126, 184, 86), C(86, 146, 66), C(58, 112, 54) },
                        Flowers = new[] { C(255, 255, 255), C(255, 160, 188), C(255, 214, 92), C(190, 150, 236) }, Shore = new[] { C(244, 220, 160), C(230, 200, 138), C(196, 160, 104) },
                        Sea = new[] { C(86, 196, 214), C(54, 166, 200), C(30, 116, 170), C(18, 76, 132), C(14, 58, 108) }, Bed = C(214, 196, 146), BedTop = C(236, 224, 178), Far = C(30, 92, 132), Beam = 0.17,
                        Top0 = C(96, 204, 218), Top1 = C(120, 218, 226), Front = C(51, 168, 194), Weed = new[] { C(20, 78, 66), C(38, 130, 84), C(96, 184, 104) },
                        Fish = new[] { new[] { C(255, 170, 70), C(255, 255, 255) }, new[] { C(250, 226, 96), C(255, 255, 255) }, new[] { C(130, 214, 236), C(255, 255, 255) } },
                    };
            }
        }

        /// <summary>On the riverbed (sunken logs and stones) or the bottom of the pond (pebbles, lotus stems up to the pads).</summary>
        private static void PaintBed(Canvas c, WorldPlace place, int w, int h, int bed)
        {
            if (place == WorldPlace.Arctic)          // blue-grey boulders and chunks of sunken ice
                for (int i = 0; i < w / 40; i++)
                {
                    int x = (int)((i + Hash(i, 380)) * 40), y = h - bed + 10 + (int)(Hash(i, 381) * 16), r = 3 + (int)(Hash(i, 382) * 6);
                    if (Hash(i, 383) < 0.7) Blob(c, x, y, r, r * 2 / 3, C(140, 150, 166), C(104, 114, 132), C(76, 84, 104), C(44, 50, 70));
                    else Blob(c, x, y, r, r / 2, C(230, 246, 255), C(180, 220, 240), C(130, 186, 222), C(90, 140, 190));
                }
            else if (place == WorldPlace.Garden)
            {
                for (int i = 0; i < w / 9; i++)
                {
                    int x = (int)(Hash(i, 390) * w), y = h - bed + 6 + (int)(Hash(i, 391) * (bed - 10)), r = 1 + (int)(Hash(i, 392) * 3);
                    bool light = Hash(i, 393) < 0.5;
                    Blob(c, x, y, r + 1, r, light ? C(236, 234, 226) : C(170, 170, 166), light ? C(206, 204, 196) : C(140, 140, 138), light ? C(170, 168, 160) : C(110, 110, 110), C(90, 96, 96));
                }
                for (int i = 0; i < w / 90; i++)
                {
                    int x = (int)((i + Hash(i, 394)) * 90);
                    for (int y = 0; y < h - bed + 6; y++) Set(c, x + (int)(Math.Sin(y * 0.05 + i) * 2), y, C(70, 140, 90), 0.4 + 0.4 * y / h);
                }
            }
        }

        /// <summary>Lily pads (and lotus flowers in the garden) on the top of the water; repeats every 64 pixels like the top itself.</summary>
        private static void PaintPads(Canvas c, WorldPlace place, int y0)
        {
            if (place == WorldPlace.Beach) return;
            if (place == WorldPlace.Arctic)          // ice floes
            {
                for (int i = 0; i < 2; i++)
                {
                    int x0 = (int)(Hash(i, 403) * 44) + 10, y = y0 + 3 + (int)(Hash(i, 404) * Math.Max(1, c.H - y0 - 8)), r = 7 + (int)(Hash(i, 405) * 4);
                    for (int k = 0; k < c.W; k += 64) Blob(c, k + x0, y, r, Math.Max(1, r / 4), C(255, 255, 255), C(236, 246, 252), C(190, 220, 240), C(120, 170, 210));
                }
                return;
            }
            Rgb[] pad = { C(60, 120, 56), C(90, 156, 70), C(36, 84, 40) };
            for (int i = 0; i < (place == WorldPlace.Garden ? 3 : 2); i++)
            {
                int x0 = (int)(Hash(i, 400) * 50) + 6, y = y0 + 3 + (int)(Hash(i, 401) * Math.Max(1, c.H - y0 - 8)), r = 4 + (int)(Hash(i, 402) * 2);
                for (int k = 0; k < c.W; k += 64)
                {
                    Blob(c, k + x0, y, r, Math.Max(1, r / 3), pad[1], pad[0], pad[2], pad[2]);
                    Set(c, k + x0 + r / 2, y, C(20, 40, 24));
                    if (place == WorldPlace.Garden && i == 0) Blob(c, k + x0 - 1, y - 2, 2, 1, C(255, 226, 236), C(250, 170, 200), C(220, 110, 150), C(160, 70, 100));
                }
            }
        }
    }
}
