using System;
using System.Collections.Generic;
using OllyCore;

namespace ArpitaApp.Mancade
{
    internal sealed class ArcadeScores
    {
        private readonly Dictionary<string, int> best = new Dictionary<string, int>();
        private static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 64) return false;
            foreach (char c in id) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-') return false;
            return true;
        }
        public int Best(string id) => id != null && best.TryGetValue(id, out int n) ? n : 0;
        public bool Record(string id, int score)
        {
            if (!ValidId(id) || score <= Best(id) || best.Count >= 100 && !best.ContainsKey(id)) return false;
            best[id] = score;
            return true;
        }
        public static ArcadeScores Read(string json)
        {
            var scores = new ArcadeScores();
            if (json == null || json.Length > 16384) return scores;
            if (Json.TryParse(json) is Dictionary<string, object> values)
                foreach (var pair in values)
                    if (pair.Value is double n && n >= 0 && n <= int.MaxValue && n == Math.Floor(n)) scores.Record(pair.Key, (int)n);
            return scores;
        }
        public string Write()
        {
            var values = new Dictionary<string, object>();
            foreach (var pair in best) values[pair.Key] = pair.Value;
            return Json.Serialize(values);
        }
    }
}
