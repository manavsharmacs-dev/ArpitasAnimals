using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using ArpitaCore;
using OllyCore;

static class Export
{
    static void Main(string[] args)
    {
        string outDir = args[0];
        using (var r = new StreamReader(typeof(Export).Assembly.GetManifestResourceStream("ArpitasAnimals.characters.json"))) { Registry.Load(r.ReadToEnd()); Registry.AddToRoster(); }
        Roster2.Dump(Path.Combine(outDir, "roster.json"));
        foreach (var kv in new Dictionary<string, SpriteSet> { ["olly"] = Art.Olly(), ["quacky"] = Art.Quacky() })
        {
            SpriteSet set = kv.Value;
            var f = typeof(SpriteSet).GetField("clips", BindingFlags.NonPublic | BindingFlags.Instance);
            var clips = (Dictionary<string, Clip>)f.GetValue(set);
            Directory.CreateDirectory(Path.Combine(outDir, kv.Key));
            int cw = 0, ch = 0;
            foreach (var c in clips.Values) foreach (var fr in c.Frames) { cw = Math.Max(cw, fr.W); ch = Math.Max(ch, fr.H); }
            var anims = new List<string>();
            foreach (var c in clips)
            {
                int n = c.Value.Frames.Length;
                using (var bmp = new Bitmap(cw * n, ch, PixelFormat.Format32bppArgb))
                {
                    for (int i = 0; i < n; i++)
                    {
                        Frame fr = c.Value.Frames[i];
                        for (int y = 0; y < fr.H; y++) for (int x = 0; x < fr.W; x++)
                            bmp.SetPixel(i * cw + x, y, Color.FromArgb(unchecked((int)fr.Px[y * fr.W + x])));
                    }
                    bmp.Save(Path.Combine(outDir, kv.Key, c.Key + ".png"), ImageFormat.Png);
                }
                anims.Add(string.Format("\"{0}\": {{\"frames\": {1}, \"seconds\": {2}}}", c.Key, n, c.Value.SecondsPerFrame.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }
            double anchor = double.IsNaN(set.AnchorX) ? cw / 2.0 : set.AnchorX;
            File.WriteAllText(Path.Combine(outDir, kv.Key + ".json"),
                string.Format("{{\"cellW\": {0}, \"cellH\": {1}, \"groundY\": {2}, \"anchorX\": {3}, \"anims\": {{{4}}}}}", cw, ch, set.GroundRow, anchor.ToString(System.Globalization.CultureInfo.InvariantCulture), string.Join(", ", anims)));
            Console.WriteLine(kv.Key + " " + cw + "x" + ch + " ground " + set.GroundRow + " clips " + clips.Count);
        }
    }
}
static class Roster2
{
    public static void Dump(string path)
    {
        var sb = new System.Text.StringBuilder("[\n");
        bool first = true;
        foreach (PetInfo p in Roster.All)
        {
            if (!first) sb.Append(",\n");
            first = false;
            Func<string[], string> arr = a => "[" + string.Join(",", Array.ConvertAll(a ?? new string[0], x => Json.Serialize(x))) + "]";
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            sb.Append(string.Format(inv, "{{\"id\":{0},\"name\":{1},\"species\":{2},\"bio\":{3},\"accent\":\"{4:X8}\",\"stats\":[{5}],\"tags\":{6},\"chases\":{7},\"fleesFrom\":{8},\"scale\":{9},\"walk\":{10},\"run\":{11},\"implemented\":{12}}}",
                Json.Serialize(p.Id), Json.Serialize(p.Name), Json.Serialize(p.Species), Json.Serialize(p.Bio), p.Accent, string.Join(",", p.Stats),
                arr(p.Tags), arr(p.Chases), arr(p.FleesFrom), p.DesktopScale, p.WalkSpeed, p.RunSpeed,
                (Registry.Find(p.Id) == null || Registry.Find(p.Id).Implemented) ? "true" : "false"));
        }
        sb.Append("\n]\n");
        File.WriteAllText(path, sb.ToString());
    }
}
