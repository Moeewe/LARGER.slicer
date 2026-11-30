using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace LARGERslicer.Types
{
    /// <summary>
    /// All cutters the plug-in knows: the built-in Zünd bits and the cutters of one's own, saved as small text
    /// files (*.cutter) in Documents/LARGER/Cutters, the same way machines are saved. A saved cutter with the
    /// name of a built-in one replaces it. Shared by Grasshopper 1 and 2.
    /// </summary>
    public static class CutterLibrary
    {
        public const string Extension = ".cutter";

        /// <summary>The folder of one's own cutters (Documents/LARGER/Cutters unless set).</summary>
        public static string Folder
        {
            get => _folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "LARGER", "Cutters");
            set => _folder = string.IsNullOrWhiteSpace(value) ? null : value;
        }
        private static string _folder;

        /// <summary>The built-in cutters (Zünd bits and ball cutters), without the old placeholders "Fräser 1-4".</summary>
        public static List<Cutter> BuiltIn() => Cutter.GetDefaultCutters().Where(c => !c.Name.StartsWith("Fräser ", StringComparison.Ordinal)).ToList();

        /// <summary>The cutters of one's own, from the folder, by name.</summary>
        public static List<Cutter> Saved(List<string> log = null)
        {
            var list = new List<Cutter>();
            try
            {
                if (!Directory.Exists(Folder)) return list;
                foreach (string file in Directory.GetFiles(Folder, "*" + Extension).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    var c = Parse(File.ReadAllLines(file), out string error);
                    if (c != null) list.Add(c); else log?.Add(Path.GetFileName(file) + ": " + error);
                }
            }
            catch (Exception ex) { log?.Add("The cutters folder could not be read: " + ex.Message); }
            return list;
        }

        /// <summary>Built-in and saved cutters; a saved one replaces the built-in one of the same name.</summary>
        public static List<Cutter> All(List<string> log = null)
        {
            var saved = Saved(log);
            var list = BuiltIn().Where(b => !saved.Any(s => Same(s.Name, b.Name))).ToList();
            list.AddRange(saved);
            return list;
        }

        public static Cutter Find(string name, List<string> log = null)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var all = All(log);
            return all.FirstOrDefault(c => Same(c.Name, name))?.Copy()
                ?? all.FirstOrDefault(c => !string.IsNullOrEmpty(c.Article) && c.Article == name.Trim())?.Copy();
        }

        public static bool IsSaved(string name) => Saved().Any(c => Same(c.Name, name));

        private static bool Same(string a, string b) => string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

        /// <summary>A file name from a cutter name: letters, digits, - and _ kept.</summary>
        public static string FileOf(string name)
        {
            var chars = (name ?? "").Trim().Select(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_').ToArray();
            string n = new string(chars).Trim('_');
            return Path.Combine(Folder, (n.Length == 0 ? "cutter" : n) + Extension);
        }

        /// <summary>Saves a cutter under its name. Returns the file, or null with an error.</summary>
        public static string Save(Cutter c, bool overwrite, out string error)
        {
            error = null;
            if (c == null || string.IsNullOrWhiteSpace(c.Name)) { error = "The cutter needs a name."; return null; }
            if (!(c.Diameter > 0)) { error = "The cutter needs a diameter."; return null; }
            string file = FileOf(c.Name);
            try
            {
                if (File.Exists(file) && !overwrite) { error = "A cutter named '" + c.Name + "' is saved already (" + file + "). Set Overwrite to replace it."; return null; }
                Directory.CreateDirectory(Folder);
                File.WriteAllLines(file, ToText(c));
                return file;
            }
            catch (Exception ex) { error = "Could not save: " + ex.Message; return null; }
        }

        private static string Num(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        public static List<string> ToText(Cutter c) => new List<string>
        {
            "# LARGER.slicer cutter. Lies in " + Folder + "; change the values here or save it again from Grasshopper.",
            "name = " + c.Name,
            "shape = " + (c.Shape == Cutter.Ball ? "ball" : c.Shape == Cutter.V ? "v" : "flat"),
            "diameter = " + Num(c.Diameter),
            "cutting length = " + Num(c.CuttingLength),
            "max depth = " + Num(c.MaxSurfaceDepth),
            "angle = " + Num(c.Angle),
            "flutes = " + c.Flutes.ToString(CultureInfo.InvariantCulture),
            "overall length = " + Num(c.OverallLength),
            "shank = " + Num(c.ShankDiameter),
            "feed = " + Num(c.Feed),
            "spindle speed = " + Num(c.SpindleSpeed),
            "step down = " + Num(c.StepDown),
            "stepover = " + Num(c.Stepover),
            "special = " + (c.Special ? "yes" : "no"),
            "article = " + (c.Article ?? ""),
            "purpose = " + (c.Purpose ?? ""),
            "description = " + (c.Description ?? ""),
        };

        public static Cutter Parse(IEnumerable<string> lines, out string error)
        {
            error = null;
            var v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in lines)
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#", StringComparison.Ordinal)) continue;
                int k = l.IndexOf('=');
                if (k <= 0) continue;
                v[l.Substring(0, k).Trim()] = l.Substring(k + 1).Trim();
            }
            Func<string, double, double> D = (key, def) => v.TryGetValue(key, out string s) && double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : def;
            Func<string, string> S = key => v.TryGetValue(key, out string s) ? s : "";
            string name = S("name");
            if (name.Length == 0) { error = "no name"; return null; }
            double dia = D("diameter", 0);
            if (!(dia > 0)) { error = "no diameter"; return null; }
            string shape = S("shape").ToLowerInvariant();
            double max = D("max depth", 0), len = D("cutting length", 0);
            var c = new Cutter(name, 31, dia, max > 0 ? max : (len > 0 ? len : 20), max > 0 ? max : (len > 0 ? len : 20), S("description"))
            {
                Shape = shape.StartsWith("b") ? Cutter.Ball : shape.StartsWith("v") ? Cutter.V : Cutter.Flat,
                CuttingLength = len, Angle = D("angle", 0), Flutes = (int)D("flutes", 0), OverallLength = D("overall length", 0),
                ShankDiameter = D("shank", 6), Feed = D("feed", 0), SpindleSpeed = D("spindle speed", 0),
                StepDown = D("step down", 0), Stepover = D("stepover", 0),
                Special = S("special").StartsWith("y", StringComparison.OrdinalIgnoreCase) || S("special") == "1",
                Article = S("article"), Purpose = S("purpose"),
            };
            if (c.Feed <= 0) c.Feed = 40;
            if (c.SpindleSpeed <= 0) c.SpindleSpeed = 30000;
            return c;
        }

        /// <summary>One line per cutter, for the Info outputs.</summary>
        public static string Line(Cutter c) =>
            string.Format(CultureInfo.InvariantCulture, "{0}: {1} {2:0.##} mm{3}{4}{5}{6}",
                c.Name, c.ShapeText, c.Diameter,
                c.CuttingLength > 0 ? string.Format(CultureInfo.InvariantCulture, ", cutting length {0:0.##} mm", c.CuttingLength) : "",
                c.Flutes > 0 ? ", " + c.Flutes + " flute(s)" : "",
                c.Special ? ", specialty holder" : "",
                string.IsNullOrEmpty(c.Purpose) ? "" : " (" + c.Purpose + ")");
    }
}
