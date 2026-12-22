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
        public double Bpm { get; set; } = 108;
        public double Energy => 0.6;
        public double BeatAt(double now) => now * Bpm / 60;
    }

    /// <summary>The glowing lights on Club Arpita: bulbs chasing round the sign, the dance floor
    /// pulsing on the beat, sparkles off the disco ball, and beams sweeping the room and the water. Positions are in the club picture's pixels.</summary>
    public sealed class ClubLights
    {
        public IMusic Music = new HouseGroove();

        public sealed class Glow { public double X, Y, R, Strength; public uint Color; /// <summary>Only shines inside the room.</summary>
            public bool Room; }
        public sealed class Beam { public double X, Y, Angle, Length, Strength; public uint Color; public bool Room; }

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
            for (int i = 0; i < 30; i++)
            {
                bool top = i < 15;
                bool lit = ((i - step) % 3 + 3) % 3 == 0;
                list.Add(new Glow { X = 76 + (top ? i : 29 - i) * 8.4, Y = top ? 2 : 23, R = lit ? 4 : 1.6, Strength = lit ? 0.95 : 0.4, Color = ColorAt(0, i) });
            }
            list.Add(new Glow { X = 135, Y = 12, R = 52, Strength = 0.16 + 0.2 * pulse * lively, Color = 0xFF5FA2 });       // the neon sign
            // The dance floor, changing colour on the beat, and the speakers thumping.
            for (int i = 0; i < 5; i++) list.Add(new Glow { X = 55 + i * 40, Y = 130, R = 30, Strength = 0.12 + 0.5 * pulse * lively, Color = ColorAt(beat, i), Room = true });
            list.Add(new Glow { X = 106, Y = 111, R = 9, Strength = 0.7 * pulse * lively, Color = 0xFFD1F0, Room = true });
            list.Add(new Glow { X = 164, Y = 111, R = 9, Strength = 0.7 * pulse * lively, Color = 0xFFD1F0, Room = true });
            // Sparkles thrown round the room by the disco ball.
            for (int i = 0; i < 16; i++)
            {
                double a = beat * 0.22 + i * 2.399, r = 22 + (i * 37 % 64);
                list.Add(new Glow { X = 135 + Math.Cos(a) * r * 1.3, Y = 80 + Math.Sin(a) * r * 0.5, R = 2.4, Strength = 0.75, Color = i % 2 == 0 ? 0xFFFFFFu : ColorAt(0, i), Room = true });
            }
            return list;
        }

        public List<Beam> Beams(double now)
        {
            var list = new List<Beam>();
            double beat = Music.Playing ? Music.BeatAt(now) : now * 0.4;
            double strength = Music.Playing ? 0.16 + 0.2 * Music.Energy : 0.08;
            // Out through the water from the sign...
            for (int i = 0; i < 4; i++)
                list.Add(new Beam { X = 84 + i * 34, Y = 4, Angle = Math.PI / 2 + Math.Sin(beat * 0.4 + i * 1.7) * 0.62 + (1.5 - i) * 0.16, Length = 46, Strength = strength, Color = ColorAt(beat / 4, i) });
            // ...and down onto the dance floor from the disco ball.
            for (int i = 0; i < 4; i++)
                list.Add(new Beam { X = 135, Y = 64, Angle = -Math.PI / 2 + (i - 1.5) * 0.5 + Math.Sin(beat * 0.5 + i) * 0.3, Length = 100, Strength = strength * 1.2, Color = ColorAt(beat / 2, i + 1), Room = true });
            return list;
        }
    }
}
