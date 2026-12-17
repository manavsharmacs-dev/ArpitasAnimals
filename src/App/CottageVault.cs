using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>What's locked in the cottage. Once she has typed the phrase it's remembered, encrypted by Windows for her
    /// account only, so she types it once (and a newer pack with the same phrase opens by itself).</summary>
    internal static class CottageVault
    {
        private static readonly byte[] Salt = Encoding.UTF8.GetBytes("ArpitasAnimals.cottage");
        private static string FilePath => Path.Combine(Store.Dir, "cottage.key");
        private static byte[] pack;
        private static bool looked;

        private static CottagePack opened;
        public static CottagePack Opened
        {
            get => opened;
            private set { opened = value; if (value != null) foreach (var who in value.Lines) Personality.SetOwn(who.Key, who.Value); }
        }
        public static bool HasPack => Pack != null;
        private static byte[] Pack
        {
            get
            {
                if (looked) return pack;
                looked = true;
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ArpitasAnimals.Art.cottage.bin"))
                    if (s != null) using (var m = new MemoryStream()) { s.CopyTo(m); pack = m.ToArray(); }
                return pack;
            }
        }

        /// <summary>Tries her phrase; true if the door opened.</summary>
        public static async Task<bool> TryPhrase(string phrase)
        {
            byte[] key = null;
            CottagePack p = await Task.Run(() => CottagePack.Open(Pack, key = CottagePack.KeyFor(Pack, phrase)));
            if (p == null) return false;
            Opened = p;
            try { File.WriteAllBytes(FilePath, ProtectedData.Protect(Encoding.UTF8.GetBytes(Convert.ToBase64String(key) + "\n" + CottagePack.Tidy(phrase)), Salt, DataProtectionScope.CurrentUser)); }
            catch (Exception ex) { Log.Write("Couldn't remember the cottage phrase: " + ex.GetType().Name); }
            return true;
        }

        /// <summary>Opens it with what she typed another day, in the background.</summary>
        public static async void OpenRemembered()
        {
            if (!HasPack || !File.Exists(FilePath)) return;
            try
            {
                string[] kept = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FilePath), Salt, DataProtectionScope.CurrentUser)).Split('\n');
                Opened = await Task.Run(() => CottagePack.Open(Pack, Convert.FromBase64String(kept[0])));
                if (Opened == null && kept.Length > 1) await TryPhrase(kept[1]);
            }
            catch (Exception ex) { Log.Write("Couldn't open the cottage by itself: " + ex.GetType().Name); }
        }
    }
}
