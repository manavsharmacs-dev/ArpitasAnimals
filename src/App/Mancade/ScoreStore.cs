using System;
using System.IO;
using System.Text;

namespace ArpitaApp.Mancade
{
    internal static class ScoreStore
    {
        private static string Pathname => Path.Combine(Store.Dir, "mancade-scores.json");
        public static ArcadeScores Load()
        {
            try
            {
                var f = new FileInfo(Pathname);
                return f.Exists && f.Length <= 16384 ? ArcadeScores.Read(File.ReadAllText(f.FullName, Encoding.UTF8)) : new ArcadeScores();
            }
            catch (Exception ex) { Log.Write("Mancade scores could not be read: " + ex.GetType().Name); return new ArcadeScores(); }
        }
        public static void Save(ArcadeScores scores)
        {
            try
            {
                string path = Pathname, tmp = path + ".tmp";
                File.WriteAllText(tmp, scores.Write(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(tmp, path, path + ".bak");
                else File.Move(tmp, path);
            }
            catch (Exception ex) { Log.Write("Mancade scores could not be saved: " + ex.GetType().Name); }
        }
    }
}
