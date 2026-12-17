using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>One photo for the frame: the picture, and the day it was taken (null if the photo doesn't say).</summary>
    public sealed class CottagePhoto { public byte[] Jpeg; public DateTime? Taken; }

    /// <summary>A day that comes back every year: an anniversary, a birthday.</summary>
    public sealed class SpecialDay
    {
        public string Kind, Name; public DateTime Date;

        /// <summary>The next time it comes round (today counts). February 29 is kept on the 28th in short years.</summary>
        public DateTime Next(DateTime today)
        {
            DateTime In(int y) => new DateTime(y, Date.Month, Math.Min(Date.Day, DateTime.DaysInMonth(y, Date.Month)));
            DateTime d = In(today.Year);
            return d < today.Date ? In(today.Year + 1) : d;
        }
        public int DaysLeft(DateTime today) => (Next(today) - today.Date).Days;
        public int Years(DateTime today) => Next(today).Year - Date.Year;
        public bool Birthday => Kind != null && Kind.StartsWith("birthday");

        /// <summary>"1 year", "27 years", "3 years ago".</summary>
        private static string Count(int n) => n + (n == 1 ? " year" : " years");
        /// <summary>What the app says on the day.</summary>
        public string Greeting(DateTime today)
        {
            int n = Years(today);
            switch (Kind)
            {
                case "anniversary": return "Happy anniversary!" + (n > 0 ? " " + Count(n) + " of us." : "");
                case "met": return n > 0 ? "We met " + Count(n) + " ago today!" : "We met today!";
                case "birthday-her": return "Happy birthday, Arpita!";
                case "birthday-him": return "It's Manav's birthday today!";
                default: return Name + " is today!";
            }
        }
    }

    /// <summary>
    /// What's kept in Arpita's cottage: photos, a letter and the days that matter. It's locked with a phrase only she
    /// knows (Art/cottage.bin; the app's code and files are public, the phrase is in neither). Made by
    /// tools/cottage-maker; mac/Sources/Cottage.swift reads and writes the same format:
    ///   "AACOTT1\n", rounds (4 bytes, big end first), salt 16, iv 16, AES-256-CBC data, HMAC-SHA256 of all that 32.
    ///   key = PBKDF2-SHA256(phrase, salt, rounds); the two keys used are HMAC(key, "enc") and HMAC(key, "mac").
    ///   data = length of the json (4 bytes), the json {letter, days, lines, photos:[{taken, size}]}, the photos one after another.
    /// </summary>
    public sealed class CottagePack
    {
        public readonly List<CottagePhoto> Photos = new List<CottagePhoto>();
        public readonly List<SpecialDay> Days = new List<SpecialDay>();
        public string Letter = "";
        /// <summary>Lines only she should see, by who says them (Quacky's, from his first app).</summary>
        public readonly Dictionary<string, List<string>> Lines = new Dictionary<string, List<string>>();

        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("AACOTT1\n");
        public const int Rounds = 600000;

        /// <summary>How she types it doesn't matter: capitals, extra spaces and punctuation are ignored.</summary>
        public static string Tidy(string phrase)
        {
            var s = new StringBuilder();
            foreach (char c in (phrase ?? "").ToLowerInvariant()) s.Append(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' ? c : c == '\'' || c == '’' ? '\0' : ' ');
            return string.Join(" ", s.ToString().Replace("\0", "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static bool IsPack(byte[] b) => b != null && b.Length > 92 && Magic.SequenceEqual(b.Take(8));
        private static int Int(byte[] b, int at) => b[at] << 24 | b[at + 1] << 16 | b[at + 2] << 8 | b[at + 3];
        private static byte[] Sub(byte[] b, int at, int n) { var r = new byte[n]; Buffer.BlockCopy(b, at, r, 0, n); return r; }
        private static byte[] Mac(byte[] key, byte[] data) { using (var h = new HMACSHA256(key)) return h.ComputeHash(data); }

        /// <summary>The key for this pack from her phrase. Slow on purpose (a second or so).</summary>
        public static byte[] KeyFor(byte[] pack, string phrase)
        {
            if (!IsPack(pack)) return null;
            int rounds = Int(pack, 8);
            if (rounds < 1 || rounds > 5000000) return null;
            using (var k = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(Tidy(phrase)), Sub(pack, 12, 16), rounds, HashAlgorithmName.SHA256)) return k.GetBytes(32);
        }

        /// <summary>What's inside, or null if that's not the key.</summary>
        public static CottagePack Open(byte[] pack, byte[] key)
        {
            if (!IsPack(pack) || key == null || key.Length != 32) return null;
            byte[] mac = Mac(Mac(key, Encoding.ASCII.GetBytes("mac")), Sub(pack, 0, pack.Length - 32));
            int wrong = 0;
            for (int i = 0; i < 32; i++) wrong |= mac[i] ^ pack[pack.Length - 32 + i];
            if (wrong != 0) return null;
            try
            {
                byte[] data;
                using (Aes aes = Aes.Create())
                {
                    aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7; aes.Key = Mac(key, Encoding.ASCII.GetBytes("enc")); aes.IV = Sub(pack, 28, 16);
                    using (ICryptoTransform t = aes.CreateDecryptor()) data = t.TransformFinalBlock(pack, 44, pack.Length - 76);
                }
                int n = Int(data, 0), at = 4 + n;
                var o = Json.Obj(Json.Parse(Encoding.UTF8.GetString(data, 4, n)));
                var p = new CottagePack { Letter = Json.Str(Json.Get(o, "letter")) ?? "" };
                foreach (var who in Json.Obj(Json.Get(o, "lines")) ?? new Dictionary<string, object>()) p.Lines[who.Key] = Json.Arr(who.Value).Select(Json.Str).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                foreach (object d in Json.Arr(Json.Get(o, "days")) ?? new List<object>())
                    if (Day(Json.Str(Json.Get(Json.Obj(d), "date"))) is DateTime when) p.Days.Add(new SpecialDay { Kind = Json.Str(Json.Get(Json.Obj(d), "kind")), Name = Json.Str(Json.Get(Json.Obj(d), "name")), Date = when });
                foreach (object f in Json.Arr(Json.Get(o, "photos")) ?? new List<object>())
                {
                    int size = (int)(Json.Num(Json.Get(Json.Obj(f), "size")) ?? 0);
                    p.Photos.Add(new CottagePhoto { Jpeg = Sub(data, at, size), Taken = Day(Json.Str(Json.Get(Json.Obj(f), "taken"))) });
                    at += size;
                }
                return p;
            }
            catch (Exception) { return null; }
        }

        private static DateTime? Day(string s) => DateTime.TryParseExact(s ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d : (DateTime?)null;
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        /// <summary>"August 21, 2025", for the plate under the photo.</summary>
        public static string Label(DateTime? d) => d?.ToString("MMMM d, yyyy", En) ?? "";

        /// <summary>The days, the soonest first.</summary>
        public List<SpecialDay> Coming(DateTime today) => Days.OrderBy(d => d.DaysLeft(today)).ToList();
        /// <summary>The ones that are today.</summary>
        public List<SpecialDay> On(DateTime today) => Days.Where(d => d.DaysLeft(today) == 0).ToList();
    }
}
