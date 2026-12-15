using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ArpitaApp
{
    /// <summary>
    /// Keeps her DeepSeek key: encrypted by Windows for her account only, in its own file. Copying the file to another
    /// computer or account gives nothing. It's never put in state.json or the log.
    /// </summary>
    internal static class KeyVault
    {
        private static readonly byte[] Salt = Encoding.UTF8.GetBytes("ArpitasAnimals.chat");
        private static string FilePath => Path.Combine(Store.Dir, "chat.key");

        public static string Load()
        {
            try { return File.Exists(FilePath) ? Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FilePath), Salt, DataProtectionScope.CurrentUser)) : null; }
            catch (Exception ex) { Log.Write("Couldn't read the chat key: " + ex.GetType().Name); return null; }
        }

        public static bool Save(string key)
        {
            try { File.WriteAllBytes(FilePath, ProtectedData.Protect(Encoding.UTF8.GetBytes(key), Salt, DataProtectionScope.CurrentUser)); return true; }
            catch (Exception ex) { Log.Write("Couldn't save the chat key: " + ex.GetType().Name); return false; }
        }

        public static void Remove() { try { File.Delete(FilePath); } catch (Exception ex) { Log.Write("Couldn't remove the chat key: " + ex.GetType().Name); } }
    }
}
