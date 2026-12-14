using System;
using System.IO;
using System.Text;
using ArpitaCore;

namespace ArpitaApp
{
    /// <summary>Saves and loads state.json in %APPDATA%\ArpitasAnimals. Writes are atomic,
    /// so a crash or power cut mid-save can't leave a broken file.</summary>
    internal static class Store
    {
        public static string Dir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ArpitasAnimals");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        private static string FilePath => Path.Combine(Dir, "state.json");

        public static AppState Load()
        {
            try
            {
                if (File.Exists(FilePath)) return AppState.FromJson(File.ReadAllText(FilePath, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                Log.Write("Couldn't read state, starting fresh: " + ex.Message);
                try { File.Copy(FilePath, FilePath + ".broken", true); } catch { }
            }
            return new AppState();
        }

        public static void Save(AppState state)
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, state.ToJson(), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch (Exception ex)
            {
                Log.Write("Couldn't save state: " + ex.Message);
            }
        }
    }

    /// <summary>A small log file next to the state, kept under 256 KB.</summary>
    internal static class Log
    {
        private static readonly object Gate = new object();

        public static void Write(string line)
        {
            try
            {
                lock (Gate)
                {
                    string path = Path.Combine(Store.Dir, "log.txt");
                    if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024)
                        File.Copy(path, path + ".old", true);
                    if (File.Exists(path + ".old") && File.Exists(path) && new FileInfo(path).Length > 256 * 1024)
                        File.Delete(path);
                    File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + line + Environment.NewLine);
                }
            }
            catch { }
        }
    }
}
