using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace LargerDxrViewer
{
    /// <summary>
    /// A Weber .dxr program (or plain G-code) read into line segments. The same reader as the Mac viewer
    /// (tools/dxr-viewer-macos/Shared/DXRProgram.swift): N numbers, G0 to G3, G90 / G91 word by word (so
    /// "X.. Y.. Z.. G91 XE=[..*P1] G90" keeps X Y Z absolute and XE relative), XE=[v*P1] and E=IC(v) as
    /// relative extrusion, E with M82 / M83 / G92, the layer marker V.E.GLOBAL[27] = n, the role
    /// subprograms L wall_sub.nc ..., the temperature variables and the ; header of the DXR generator.
    /// </summary>
    public sealed class DxrProgram
    {
        public string Name = "", Format = "G-code", Machine = "";
        public readonly List<float> AX = new List<float>(), AY = new List<float>(), AZ = new List<float>();
        public readonly List<float> BX = new List<float>(), BY = new List<float>(), BZ = new List<float>();
        public readonly List<bool> IsPrint = new List<bool>();
        public readonly List<int> Layer = new List<int>();
        public int LayerCount;
        public float[] LayerTop = new float[0];
        public float MinX, MinY, MinZ, MaxX, MaxY, MaxZ;
        public int Lines, Moves, PrintMoves, BadNumbers, BelowZero, LfOnlyLines, NonAsciiBytes;
        public double PrintLength, TravelLength, Seconds, ETotal;
        public double? FileSeconds, NozzleTemp, BedTemp, Fan;
        public int? HeaderLayers;
        public bool Tilted;
        public int Count => AX.Count;

        public static DxrProgram Load(string path)
        {
            byte[] b = File.ReadAllBytes(path);
            var p = new DxrProgram { Name = Path.GetFileName(path) };
            var r = new Reader(p);
            r.Run(b);
            byte prev = 0;
            foreach (byte c in b) { if (c == 10 && prev != 13) p.LfOnlyLines++; else if (c > 126) p.NonAsciiBytes++; prev = c; }
            p.Finish(r.MarkerCount);
            if (Path.GetExtension(path).Equals(".dxr", StringComparison.OrdinalIgnoreCase)) p.Format = "Weber DXR";
            return p;
        }

        /// <summary>What the Weber control would refuse (learned at the machine, 30.11.2026); empty = fine.</summary>
        public List<string> WeberProblems()
        {
            var r = new List<string>();
            if (!Name.EndsWith(".dxr", StringComparison.OrdinalIgnoreCase)) return r;
            if (Name.Length > 45) r.Add(L.T($"Name has {Name.Length} characters: the Weber control cuts at 50 and stops. Use at most 45.", $"Name hat {Name.Length} Zeichen: die Weber-Steuerung kürzt bei 50 und bricht ab. Höchstens 45."));
            if (Regex.IsMatch(Path.GetFileNameWithoutExtension(Name), "[^A-Za-z0-9_-]")) r.Add(L.T("Name has spaces, umlauts, dots or other signs: use only A-Z 0-9 _ -.", "Name enthält Leerzeichen, Umlaute, Punkte oder andere Zeichen: nur A-Z 0-9 _ - verwenden."));
            if (LfOnlyLines > 0) r.Add(L.T("Mac line ends (LF): the Weber control needs Windows line ends (CR LF).", "Mac-Zeilenenden (LF): die Weber-Steuerung braucht Windows-Zeilenenden (CR LF)."));
            if (NonAsciiBytes > 0) r.Add(L.T($"{NonAsciiBytes} characters are not plain ASCII (umlauts, °).", $"{NonAsciiBytes} Zeichen sind kein reines ASCII (Umlaute, °)."));
            return r;
        }

        private void Finish(int markers)
        {
            if (markers == 0)
            {
                int idx = 0; float top = float.MinValue; bool started = false;
                for (int i = 0; i < Count; i++)
                {
                    if (IsPrint[i])
                    {
                        float z = Math.Max(AZ[i], BZ[i]);
                        if (!started) { started = true; top = z; }
                        else if (z > top + 0.05f) { idx++; top = z; }
                    }
                    Layer[i] = idx;
                }
            }
            int maxLayer = -1;
            foreach (int l in Layer) if (l > maxLayer) maxLayer = l;
            LayerCount = maxLayer + 1;
            LayerTop = Enumerable.Repeat(float.MinValue, Math.Max(LayerCount, 0)).ToArray();
            bool any = false;
            MinX = MinY = MinZ = float.MaxValue; MaxX = MaxY = MaxZ = float.MinValue;
            for (int pass = 0; pass < 2 && !any; pass++)
                for (int i = 0; i < Count; i++)
                {
                    if (pass == 0 && !IsPrint[i]) continue;
                    any = true;
                    MinX = Math.Min(MinX, Math.Min(AX[i], BX[i])); MaxX = Math.Max(MaxX, Math.Max(AX[i], BX[i]));
                    MinY = Math.Min(MinY, Math.Min(AY[i], BY[i])); MaxY = Math.Max(MaxY, Math.Max(AY[i], BY[i]));
                    MinZ = Math.Min(MinZ, Math.Min(AZ[i], BZ[i])); MaxZ = Math.Max(MaxZ, Math.Max(AZ[i], BZ[i]));
                    if (pass == 0) LayerTop[Layer[i]] = Math.Max(LayerTop[Layer[i]], Math.Max(AZ[i], BZ[i]));
                }
            if (!any) { MinX = MinY = MinZ = MaxX = MaxY = MaxZ = 0; }
            float last = MinZ;
            for (int i = 0; i < LayerTop.Length; i++) { if (LayerTop[i] == float.MinValue) LayerTop[i] = last; else last = LayerTop[i]; }
        }

        private sealed class Reader
        {
            private readonly DxrProgram p;
            private double cx, cy, cz;
            private bool absolute = true, relativeE, known;
            private double lastE, feed = 1800;
            private int motion = 1, markerIndex = -1, lastMarker = int.MinValue;
            public int MarkerCount;
            private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

            public Reader(DxrProgram p) { this.p = p; }

            public void Run(byte[] b)
            {
                int n = b.Length, i = 0;
                while (i < n)
                {
                    int j = i;
                    while (j < n && b[j] != 10) j++;
                    Line(b, i, j);
                    i = j + 1;
                }
            }

            private static bool Space(byte c) => c == 32 || c == 9 || c == 13;
            private static bool Letter(byte c) => (c >= 65 && c <= 90) || (c >= 97 && c <= 122);
            private static bool Digit(byte c) => c >= 48 && c <= 57;
            private static string Text(byte[] b, int s, int e) => Encoding.UTF8.GetString(b, s, Math.Max(0, e - s));

            private void Line(byte[] b, int s, int e)
            {
                while (s < e && Space(b[s])) s++;
                while (e > s && Space(b[e - 1])) e--;
                if (s >= e) return;
                p.Lines++;
                if (b[s] == 59) { Comment(Text(b, s + 1, e)); return; }
                int ce = s;
                while (ce < e && b[ce] != 59) ce++;
                if (ce < e) Comment(Text(b, ce + 1, e));
                Code(b, s, ce);
            }

            private static double? BracketNumber(string t)
            {
                int eq = t.IndexOfAny(new[] { '=', ':' });
                if (eq < 0) return null;
                var digits = new string(t.Substring(eq + 1).Where(c => "0123456789.-".IndexOf(c) >= 0).ToArray());
                return double.TryParse(digits, NumberStyles.Float, Ci, out double v) ? v : (double?)null;
            }

            private void Comment(string c)
            {
                string t = c.Trim(), low = t.ToLowerInvariant();
                if (low.StartsWith("progruntimetotal") || low.StartsWith("time:")) p.FileSeconds = BracketNumber(t);
                else if (low.StartsWith("number of layers")) { var v = BracketNumber(t); if (v.HasValue) p.HeaderLayers = (int)v.Value; }
                else if (low.StartsWith("machine_type")) { int o = t.IndexOf('['), cl = t.IndexOf(']'); if (o >= 0 && cl > o) p.Machine = t.Substring(o + 1, cl - o - 1); }
                else if (low.StartsWith("layer:")) { var v = BracketNumber(t); if (v.HasValue) Marker((int)v.Value); }
                else if (low.StartsWith("layer_change")) Marker(MarkerCount + 1);
            }

            private void Marker(int value)
            {
                if (value != lastMarker) { lastMarker = value; markerIndex++; MarkerCount++; }
            }

            private void Variable(string v)
            {
                int eq = v.IndexOf('=');
                if (eq < 0) return;
                string name = v.Substring(0, eq).Trim().ToUpperInvariant();
                bool ok = double.TryParse(v.Substring(eq + 1).Trim(), NumberStyles.Float, Ci, out double x);
                if (!ok) return;
                if (name == "V.E.GLOBAL[27]") Marker((int)x);
                else if (name == "V.P.VAR_EXTRUDERTEMP" && x > 0 && p.NozzleTemp == null) p.NozzleTemp = x;
                else if (name == "V.P.VAR_HEATBEDTEMP" && x > 0 && p.BedTemp == null) p.BedTemp = x;
                else if (name == "V.P.VAR_FAN" && x > 0 && p.Fan == null) p.Fan = x;
            }

            private static double? Number(byte[] b, ref int k, int e)
            {
                int i = k; bool neg = false;
                if (i < e && (b[i] == 45 || b[i] == 43)) { neg = b[i] == 45; i++; }
                double v = 0; int digits = 0;
                while (i < e && Digit(b[i])) { v = v * 10 + (b[i] - 48); i++; digits++; }
                if (i < e && (b[i] == 46 || b[i] == 44) && i + 1 < e && Digit(b[i + 1]))
                {
                    i++; double f = 0.1;
                    while (i < e && Digit(b[i])) { v += (b[i] - 48) * f; f *= 0.1; i++; digits++; }
                }
                if (digits == 0) return null;
                if (i < e && (b[i] == 101 || b[i] == 69))
                {
                    int j = i + 1, ev = 0, ed = 0; bool en = false;
                    if (j < e && (b[j] == 45 || b[j] == 43)) { en = b[j] == 45; j++; }
                    while (j < e && Digit(b[j])) { ev = ev * 10 + (b[j] - 48); j++; ed++; }
                    if (ed > 0) { v *= Math.Pow(10, en ? -ev : ev); i = j; }
                }
                k = i;
                return neg ? -v : v;
            }

            private void Code(byte[] b, int s, int e)
            {
                if (b[s] == 86 && s + 1 < e && b[s + 1] == 46) { Variable(Text(b, s, e)); return; }
                if ((b[s] == 76 || b[s] == 108) && s + 1 < e && b[s + 1] == 32) return;   // L name.nc
                double tx = cx, ty = cy, tz = cz, ext = 0;
                bool hasXyz = false, g92 = false;
                int pendingM = -1, k = s;
                while (k < e)
                {
                    byte c = b[k];
                    if (!Letter(c)) { k++; continue; }
                    if (c == 86 && k + 1 < e && b[k + 1] == 46) { Variable(Text(b, k, e)); return; }
                    if ((c == 76 || c == 108) && k + 2 < e && b[k + 1] == 32 && Letter(b[k + 2])) return;
                    int kb = k; var key = new StringBuilder();
                    while (kb < e && Letter(b[kb])) { key.Append((char)(b[kb] & 0xDF)); kb++; }
                    int m = kb;
                    while (m < e && (Space(b[m]) || b[m] == 61)) m++;
                    if (m + 2 < e && (b[m] == 73 || b[m] == 65) && b[m + 1] == 67 && b[m + 2] == 40) m += 3;
                    while (m < e && (b[m] == 91 || b[m] == 40)) m++;
                    int q = m;
                    double? value = Number(b, ref q, e);
                    string kk = key.ToString();
                    if (value == null)
                    {
                        bool word = kk == "X" || kk == "Y" || kk == "Z" || kk == "E" || kk == "F" || kk == "XE";
                        if (word && m + 2 < e && ((b[m] | 0x20) == 110 || (b[m] | 0x20) == 105) && ((b[m + 1] | 0x20) == 97 || (b[m + 1] | 0x20) == 110)) p.BadNumbers++;
                        k = kb; continue;
                    }
                    if (q < e && b[q] == 42) { q++; while (q < e && (Letter(b[q]) || Digit(b[q]) || b[q] == 46)) q++; }
                    while (q < e && (b[q] == 93 || b[q] == 41)) q++;
                    k = Math.Max(q, kb);
                    double v = value.Value;
                    switch (kk)
                    {
                        case "G":
                            int gi = (int)Math.Round(v);
                            if (gi >= 0 && gi <= 3) motion = gi;
                            else if (gi == 90) absolute = true;
                            else if (gi == 91) absolute = false;
                            else if (gi == 92) g92 = true;
                            break;
                        case "M":
                            int mi = (int)Math.Round(v);
                            if (mi == 82) relativeE = false; else if (mi == 83) relativeE = true; else pendingM = mi;
                            break;
                        case "S":
                            if ((pendingM == 104 || pendingM == 109) && v > 0 && p.NozzleTemp == null) p.NozzleTemp = v;
                            if ((pendingM == 140 || pendingM == 190) && v > 0 && p.BedTemp == null) p.BedTemp = v;
                            if (pendingM == 106 && v > 0 && p.Fan == null) p.Fan = v;
                            break;
                        case "X": tx = absolute ? v : tx + v; hasXyz = true; break;
                        case "Y": ty = absolute ? v : ty + v; hasXyz = true; break;
                        case "Z": tz = absolute ? v : tz + v; hasXyz = true; break;
                        case "A": case "B": case "C": if (Math.Abs(v) > 0.01) p.Tilted = true; break;
                        case "E":
                            if (g92) lastE = v;
                            else if (relativeE || !absolute) ext += v;
                            else { ext += v - lastE; lastE = v; }
                            break;
                        case "XE": ext += v; p.Format = "Weber DXR"; break;
                        case "F": if (v > 0) feed = v; break;
                    }
                }
                if (g92) { if (hasXyz) { cx = tx; cy = ty; cz = tz; } return; }
                if (!hasXyz || motion > 3) return;
                Move(tx, ty, tz, ext);
            }

            private void Move(double x, double y, double z, double e)
            {
                double dx = x - cx, dy = y - cy, dz = z - cz;
                double len = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (!known) { known = true; cx = x; cy = y; cz = z; if (len < 1e-9) return; }
                if (len < 1e-9) return;
                bool pr = e > 1e-9;
                p.AX.Add((float)cx); p.AY.Add((float)cy); p.AZ.Add((float)cz);
                p.BX.Add((float)x); p.BY.Add((float)y); p.BZ.Add((float)z);
                p.IsPrint.Add(pr);
                p.Layer.Add(Math.Max(markerIndex, 0));
                p.Moves++;
                if (pr) { p.PrintMoves++; p.PrintLength += len; p.ETotal += e; if (z < -0.001) p.BelowZero++; }
                else p.TravelLength += len;
                p.Seconds += len / Math.Max(feed, 1) * 60;
                cx = x; cy = y; cz = z;
            }
        }
    }

    /// <summary>English or German, as Windows is set.</summary>
    public static class L
    {
        public static readonly bool German = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
        public static string T(string en, string de) => German ? de : en;
        public static string N(double v, int digits = 1) => v.ToString("0." + new string('#', digits), CultureInfo.CurrentCulture);
        public static string Time(double s)
        {
            int t = (int)Math.Round(s), h = t / 3600, m = (t % 3600) / 60, sec = t % 60;
            return h > 0 ? $"{h}:{m:00}:{sec:00} h" : $"{m}:{sec:00} min";
        }
        public static string Length(double mm) => mm >= 1000 ? N(mm / 1000, 1) + " m" : N(mm, 0) + " mm";
    }
}
