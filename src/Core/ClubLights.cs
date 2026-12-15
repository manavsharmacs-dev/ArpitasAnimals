using System;
using System.Collections.Generic;

namespace ArpitaCore
{
    /// <summary>
    /// What Club Arpita dances to. The lights only ever ask for this, so a Spotify connection is one new
    /// class: implement IMusic from the "currently playing" answer (Playing, Track, and Bpm if known) and
    /// set ClubLights.Music to it. Until then the club plays its own imaginary beat.
    /// </summary>
    public interface IMusic
    {
        bool Playing { get; }
        /// <summary>Song and artist for the sign, or null.</summary>
        string Track { get; }
        double Bpm { get; }
        /// <summary>0 (calm) to 1 (wild).</summary>
        double Energy { get; }
        /// <summary>Beats since the music began, at this moment (the fraction is how far into the beat).</summary>
        double BeatAt(double now);
    }

    /// <summary>The club's own steady groove, for when nothing is connected.</summary>
    public sealed class HouseGroove : IMusic
    {
        public bool Playing => true;
        public string Track => null;
        public double Bpm => 108;
        public double Energy => 0.6;
        public double BeatAt(double now) => now * Bpm / 60;
    }

    /// <summary>The glowing lights on Club Arpita: bulbs chasing round the sign, portholes and the door
    /// pulsing on the beat, and beams sweeping through the water. Positions are in the club picture's pixels.</summary>
    public sealed class ClubLights
    {
        public IMusic Music = new HouseGroove();

        public sealed class Glow { public double X, Y, R, Strength; public uint Color; }
        public sealed class Beam { public double X, Y, Angle, Length, Strength; public uint Color; }

        private static readonly uint[] Colors = { 0xFF5FA2, 0x5FC8FF, 0xFFD34A, 0x7CFFB2, 0xB98CFF };
        public static uint ColorAt(double beat, int offset) => Colors[(((int)Math.Floor(beat) + offset) % Colors.Length + Colors.Length) % Colors.Length];

        /// <summary>1 on the beat, fading to 0 before the next.</summary>
        public static double Pulse(double beat) { double f = beat - Math.Floor(beat); return (1 - f) * (1 - f); }

        public List<Glow> Glows(double now)
        {
            var list = new List<Glow>();
            double beat = Music.Playing ? Music.BeatAt(now) : now * 0.4, lively = Music.Playing ? 0.35 + 0.65 * Music.Energy : 0.25, pulse = Pulse(beat);
            // Bulbs round the sign, every third one bright, moving along twice a beat.
            int step = (int)Math.Floor(beat * 2);
            for (int i = 0; i < 18; i++)
            {
                bool top = i < 9;
                double x = 14 + (top ? i : 17 - i) * 5.2, y = top ? 0 : 11;
                bool lit = ((i - step) % 3 + 3) % 3 == 0;
                list.Add(new Glow { X = x, Y = y, R = lit ? 3.2 : 1.2, Strength = lit ? 0.95 : 0.4, Color = ColorAt(0, i) });
            }
            list.Add(new Glow { X = 35, Y = 5.5, R = 22, Strength = 0.22 + 0.25 * pulse * lively, Color = 0xFF5FA2 });       // the neon sign
            list.Add(new Glow { X = 18, Y = 31, R = 11, Strength = 0.3 + 0.5 * pulse * lively, Color = ColorAt(beat, 0) });   // portholes
            list.Add(new Glow { X = 52, Y = 31, R = 11, Strength = 0.3 + 0.5 * pulse * lively, Color = ColorAt(beat, 2) });
            list.Add(new Glow { X = 35, Y = 37, R = 14, Strength = 0.25 + 0.55 * pulse * lively, Color = ColorAt(beat, 1) }); // the door
            return list;
        }

        public List<Beam> Beams(double now)
        {
            var list = new List<Beam>();
            double beat = Music.Playing ? Music.BeatAt(now) : now * 0.4;
            double strength = Music.Playing ? 0.16 + 0.2 * Music.Energy : 0.08;
            for (int i = 0; i < 4; i++)
                list.Add(new Beam { X = 16 + i * 12.6, Y = 1, Angle = Math.PI / 2 + Math.Sin(beat * 0.4 + i * 1.7) * 0.62 + (1.5 - i) * 0.16, Length = 46, Strength = strength, Color = ColorAt(beat / 4, i) });
            return list;
        }
    }
}
