using System;
using System.Collections.Generic;

namespace ArpitaCore
{
    /// <summary>Everything the character select screen and the platform need to know about an animal.</summary>
    public sealed class PetInfo
    {
        public string Id;
        public string Name;
        public string Species;
        public string Bio;
        /// <summary>Card background colour (0xAARRGGBB).</summary>
        public uint Accent;
        /// <summary>1-5 for each of Roster.StatNames.</summary>
        public int[] Stats;
        /// <summary>What kind of animal this is, so others can react to it ("dog", "bird", "primate").</summary>
        public string[] Tags;
        /// <summary>Animals with these tags get chased (e.g. dogs chase "bird").</summary>
        public string[] Chases = new string[0];
        /// <summary>Animals with these tags make this one run away.</summary>
        public string[] FleesFrom = new string[0];
        /// <summary>Screen points per sprite pixel at size 1.0.</summary>
        public double DesktopScale = 2;
        /// <summary>Walking speed in screen points per second.</summary>
        public double WalkSpeed = 40;
        public double RunSpeed = 140;
        /// <summary>Hint under "Come here!" in the control panel (null = "Runs over to your mouse").</summary>
        public string CallHint;

        /// <summary>People have their own page on the picker: give them the tag "human" and they're on it.</summary>
        public bool IsPerson => HasTag("human");

        public bool HasTag(string tag)
        {
            foreach (string t in Tags) if (t == tag) return true;
            return false;
        }
    }

    public static class Roster
    {
        /// <summary>Always at least this many open spots for animals still to come.</summary>
        public const int OpenSlots = 4;
        /// <summary>And exactly this many on the People page. Same numbers as mac/Sources/Picker.swift.</summary>
        public const int OpenPeople = 4;
        /// <summary>Slots on a page of the character select screen for this many: everyone, plus the open spots, in full rows.</summary>
        public const int Columns = 6;
        public static int SlotsFor(int count, bool people = false) => people ? count + OpenPeople : (count + OpenSlots + Columns - 1) / Columns * Columns;      // people: exactly four open places

        public static readonly string[] StatNames = { "Energy", "Cuddles", "Mischief", "Chatty", "Sleepy" };

        /// <summary>The animals, in their default order. Add new ones to the end.</summary>
        public static readonly List<PetInfo> All = new List<PetInfo>
        {
            new PetInfo
            {
                Id = "olly", Name = "Olly", Species = "Bornean Orangutan",
                Bio = "Swings from his rope, steals your cursor, and has terrible aim with poop.",
                Accent = 0xFFFFD4A8, Stats = new[] { 4, 3, 5, 4, 2 },
                Tags = new[] { "primate" }, DesktopScale = 1.5, WalkSpeed = 36, RunSpeed = 120,
            },
            new PetInfo
            {
                Id = "quacky", Name = "Quacky", Species = "Mallard Duck",
                Bio = "Flies around, naps on your windows, and tells you how proud he is of you.",
                Accent = 0xFFB6E6C8, Stats = new[] { 3, 4, 2, 5, 3 },
                Tags = new[] { "bird" }, FleesFrom = new[] { "dog" }, DesktopScale = 2.5, WalkSpeed = 28, RunSpeed = 170,
            },
            new PetInfo
            {
                Id = "zorro", Name = "Zorro", Species = "Little White Pup",
                Bio = "Zoomies! Steals Bruno's toys, starts play fights, and lives for belly rubs.",
                Accent = 0xFFFFF2C8, Stats = new[] { 5, 4, 5, 3, 1 },
                Tags = new[] { "dog" }, DesktopScale = 1.5, WalkSpeed = 55, RunSpeed = 210,
                // Zorro chases everyone who walks or swims (they each get away in their own style).
                Chases = new[] { "bird", "cat", "raccoon", "penguin", "frog", "capybara", "turtle", "snake", "seal", "primate", "dolphin", "cow", "axolotl" },
            },
            new PetInfo
            {
                Id = "bruno", Name = "Bruno", Species = "Great Dane",
                Bio = "Gentle giant. Sleeps a lot, drools more, and barks until you scratch him.",
                Accent = 0xFFC4C6DA, Stats = new[] { 1, 5, 1, 2, 5 },
                Tags = new[] { "dog" }, Chases = new[] { "bird" }, DesktopScale = 1.5, WalkSpeed = 30, RunSpeed = 120,
            },
            new PetInfo
            {
                Id = "atlas", Name = "Atlas", Species = "Bookish Owl",
                Bio = "Calm, curious and well-read. Perches on your windows and always has a fun fact ready.",
                Accent = 0xFFF6DFC2, Stats = new[] { 2, 3, 2, 5, 3 },
                // "owl", not "bird": the dogs leave him alone (he's friends with everyone).
                Tags = new[] { "owl", "flier" }, DesktopScale = 1.5, WalkSpeed = 26, RunSpeed = 240,
            },
        };

        public static PetInfo Find(string id)
        {
            foreach (PetInfo p in All) if (p.Id == id) return p;
            return null;
        }
    }
}
