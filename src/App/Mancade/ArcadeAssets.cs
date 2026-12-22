using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace ArpitaApp.Mancade
{
    // The host owns the cache; games borrow images for the duration of the window.
    internal sealed class ArcadeAssets : IDisposable
    {
        private readonly Dictionary<string, Image> images = new Dictionary<string, Image>();
        public Image Load(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 64) return null;
            foreach (char c in name) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-' && c != '_') return null;
            if (images.TryGetValue(name, out Image image)) return image;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ArpitasAnimals.Art.mancade." + name + ".png"))
                {
                    if (s == null) return null;
                    using (Image source = Image.FromStream(s)) image = new Bitmap(source);
                }
                images[name] = image;
                return image;
            }
            catch (Exception ex) { Log.Write("Mancade asset could not be loaded: " + ex.GetType().Name); return null; }
        }
        public void Dispose() { foreach (Image image in images.Values) image.Dispose(); images.Clear(); }
    }
}
