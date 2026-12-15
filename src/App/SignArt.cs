using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaApp
{
    /// <summary>Writes the time and the weather on the island's signpost. Letters and icons come from Art/weather.json.</summary>
    internal static class SignArt
    {
        private static readonly bool Hours24 = CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains("H");

        /// <summary>Changes whenever the sign needs repainting.</summary>
        public static string Key(World w, DateTime t) => t.ToString("ddHHmm") + w.Outside?.Kind + w.Outside?.Degrees + w.MoonUp;

        private static int Text(uint[] px, int W, string s, int x, int y, int k, uint c)
        {
            foreach (char ch in s)
            {
                if (ch == ' ') { x += 3 * k; continue; }
                List<object> rows = Json.Arr(Json.Get(Weather.Section("glyphs"), ch.ToString()));
                if (rows == null) continue;
                for (int r = 0; r < rows.Count; r++)
                    for (int q = 0; q < 3; q++)
                        if (((string)rows[r])[q] == '1') for (int a = 0; a < k * k; a++) { int i = (y + r * k + a / k) * W + x + q * k + a % k; if (i < px.Length) px[i] = c; }
                x += ch == ':' ? 3 * k : 4 * k;
            }
            return x;
        }
        private static int Wide(string s, int k) { int n = 0; foreach (char c in s) n += c == ' ' || c == ':' ? 3 * k : 4 * k; return n - k; }

        public static Frame Draw(Frame board, World w, DateTime t)
        {
            if (board == null) return null;
            const uint Ink = 0xFF5A2A35, Soft = 0xFF9A1730;
            var px = (uint[])board.Px.Clone();
            int W = board.W;
            Weather.ClockText(t, Hours24, out string time, out string half);
            int wide = Wide(time, 2) + (half == "" ? 0 : 2 + Wide(half, 1)), x = (W - wide) / 2;
            x = Text(px, W, time, x, 6, 2, Ink);
            if (half != "") Text(px, W, half, x, 11, 1, Soft);
            Weather o = w.Outside;
            if (o == null)
            {
                string day = t.ToString("MMM d", CultureInfo.InvariantCulture).ToUpperInvariant();
                Text(px, W, day, (W - Wide(day, 2)) / 2, 19, 2, Soft);
                return new Frame(W, board.H, px);
            }
            string temp = o.Degrees + "°";
            x = (W - (9 + 4 + Wide(temp, 2))) / 2;
            string icon = o.Kind == "clear" && w.MoonUp ? "night" : o.Kind;
            List<object> rows = Json.Arr(Json.Get(Weather.Section("icons"), icon));
            for (int r = 0; rows != null && r < rows.Count; r++)
            {
                string row = (string)rows[r];
                for (int q = 0; q < row.Length; q++)
                    if (Json.Str(Json.Get(Weather.Section("colors"), row[q].ToString())) is string hex) px[(19 + r) * W + x + q] = 0xFF000000 | Convert.ToUInt32(hex, 16);
            }
            Text(px, W, temp, x + 13, 19, 2, Ink);
            return new Frame(W, board.H, px);
        }
    }

    /// <summary>Asks which town the weather is for.</summary>
    internal static class TownPrompt
    {
        /// <summary>What she typed ("" to stop showing the weather), or null if she changed her mind.</summary>
        public static string Ask(string now)
        {
            using (var f = new Form { Text = "Arpita's Animals", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterScreen, MinimizeBox = false, MaximizeBox = false, ClientSize = new Size(380, 150), BackColor = Theme.Cream, TopMost = true, Font = new Font("Segoe UI", 10f) })
            {
                var l = new Label { Text = "Which town should the island's sign show the weather for?\r\nLike DeKalb, IL. Leave it empty for just the time.", Left = 18, Top = 14, Width = 350, Height = 44 };
                var box = new TextBox { Left = 20, Top = 64, Width = 340, Text = now ?? "", MaxLength = 80 };
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 184, Top = 104, Width = 84, Height = 30 };
                var no = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 276, Top = 104, Width = 84, Height = 30 };
                f.Controls.AddRange(new Control[] { l, box, ok, no });
                f.AcceptButton = ok; f.CancelButton = no;
                return f.ShowDialog() == DialogResult.OK ? box.Text.Trim() : null;
            }
        }
    }
}
