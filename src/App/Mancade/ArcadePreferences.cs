using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ArpitaApp.Mancade
{
    internal sealed class ArcadePreferences
    {
        private readonly Dictionary<string, object> values;
        private readonly Action save;
        public ArcadePreferences(Dictionary<string, object> values = null, Action save = null)
        {
            this.values = values ?? new Dictionary<string, object>();
            this.save = save;
        }
        internal bool Enabled(string key) => values.TryGetValue(key, out object value) && value is bool on && on;
        internal void Set(string key, bool value) { values[key] = value; save?.Invoke(); }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SystemParametersInfo(uint action, uint param, out int value, uint flags);
        internal bool SystemReduced => SystemParametersInfo(0x1042, 0, out int animated, 0) && animated == 0; // SPI_GETCLIENTAREAANIMATION
        internal bool Reduced => Enabled("reducedMotion") || SystemReduced;
    }
}
