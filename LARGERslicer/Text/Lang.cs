using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace LARGERslicer
{
    /// <summary>
    /// The language of the texts on the canvas: names, descriptions, inputs, outputs and the items of the
    /// setting rows. English is written in the code and is the source; the German texts come from one table,
    /// Text/de.tsv (an embedded resource), keyed by the English text. A text the table does not know stays English.
    ///
    /// The choice ("auto", "en" or "de") is kept per user in a small file beside the other settings of
    /// LARGER.slicer, shared by Grasshopper 1 and 2. "auto" follows the host: the language of Rhino in
    /// Grasshopper 1, the interface language of Grasshopper 2 there.
    ///
    /// Grasshopper keeps the names of components and of their inputs and outputs in the .gh file and shows the
    /// stored ones when a file is opened. The plug-in therefore renames them after a file is opened (and when the
    /// language changes): a stored text that is the English or the German text of that place becomes the text of
    /// the current language; a name the user typed stays as it is.
    /// </summary>
    public static class Lang
    {
        public const string Auto = "auto", English = "en", German = "de";

        private static Dictionary<string, string> _de;      // English -> German
        private static Dictionary<string, string> _en;      // German -> English (only where one English text has this German one)
        private static string _setting;

        /// <summary>Set by the Grasshopper 1 or 2 side: true when the host (Rhino, Grasshopper 2) speaks German.</summary>
        public static Func<bool> HostIsGerman;

        /// <summary>Raised after the language was changed with <see cref="Set"/>.</summary>
        public static event Action Changed;

        /// <summary>"auto", "en" or "de" as chosen by the user.</summary>
        public static string Setting
        {
            get
            {
                if (_setting == null) _setting = ReadSetting();
                return _setting;
            }
        }

        /// <summary>True when the texts are German now.</summary>
        public static bool IsGerman
        {
            get
            {
                string s = Setting;
                if (s == German) return true;
                if (s == English) return false;
                try { return HostIsGerman != null && HostIsGerman(); } catch { return false; }
            }
        }

        /// <summary>The language in use now: "en" or "de".</summary>
        public static string Current => IsGerman ? German : English;

        /// <summary>Choose the language ("auto", "en" or "de"). It is kept for the next start.</summary>
        public static void Set(string setting)
        {
            setting = Normalise(setting);
            if (setting == Setting) return;
            _setting = setting;
            WriteSetting(setting);
            try { Changed?.Invoke(); } catch { }
        }

        /// <summary>The text in the current language (English is the key; unknown texts stay as they are).</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || !IsGerman) return english;
            return Table.TryGetValue(english, out string de) ? de : english;
        }

        /// <summary>
        /// A message written in both languages where it is made (texts with numbers in them, which the table
        /// cannot key): the German one when the canvas speaks German.
        /// </summary>
        public static string Say(string english, string german) => IsGerman && !string.IsNullOrEmpty(german) ? german : english;

        /// <summary>The German text of an English one, or null when the table has none.</summary>
        public static string GermanOf(string english)
            => english != null && Table.TryGetValue(english, out string de) ? de : null;

        /// <summary>
        /// The text a label should show now. <paramref name="english"/> is the text the code gives this place (null when
        /// not known): a label that is that text, or its German, becomes the one of the current language. Without it,
        /// any English or German text of the table is turned. Returns null when the label is left as it is
        /// (typed by the user, or already right).
        /// </summary>
        public static string Relabel(string current, string english)
        {
            if (string.IsNullOrEmpty(current)) return null;
            string want = null;
            if (!string.IsNullOrEmpty(english))
            {
                string de = GermanOf(english);
                if (current == english || (de != null && current == de)) want = IsGerman && de != null ? de : english;
            }
            else
            {
                if (Table.TryGetValue(current, out string de)) want = IsGerman ? de : current;
                else if (Reverse.TryGetValue(current, out string en)) want = IsGerman ? current : en;
            }
            return want != null && want != current ? want : null;
        }

        // ---- the table

        private static Dictionary<string, string> Table { get { if (_de == null) Load(); return _de; } }
        private static Dictionary<string, string> Reverse { get { if (_en == null) Load(); return _en; } }

        /// <summary>How many texts the German table holds (for the Language component).</summary>
        public static int Count => Table.Count;

        private static void Load()
        {
            var de = new Dictionary<string, string>(StringComparer.Ordinal);
            var en = new Dictionary<string, string>(StringComparer.Ordinal);
            var twice = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                var asm = typeof(Lang).GetTypeInfo().Assembly;
                // the table, and local additions that are kept out of git (texts of components that are not public)
                foreach (var name in new[] { "LARGERslicer.Text.de.tsv", "LARGERslicer.Text.de.local.tsv" })
                    using (var s = asm.GetManifestResourceStream(name))
                        if (s != null)
                            using (var r = new StreamReader(s, Encoding.UTF8))
                                Parse(r.ReadToEnd(), de);
            }
            catch { }
            foreach (var kv in de)
            {
                if (twice.Contains(kv.Value)) continue;
                if (en.ContainsKey(kv.Value)) { en.Remove(kv.Value); twice.Add(kv.Value); }
                else if (!de.ContainsKey(kv.Value)) en[kv.Value] = kv.Key; // a German text that is also an English key stays English
            }
            _en = en; _de = de;
        }

        /// <summary>Reads the table: one text per line, "English TAB German"; "#" starts a comment line; \n, \t and \\ inside a text.</summary>
        public static void Parse(string text, Dictionary<string, string> into)
        {
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string en = Unescape(line.Substring(0, tab)), de = Unescape(line.Substring(tab + 1));
                if (de.Length == 0 || de == en) continue;
                into[en] = de;
            }
        }

        public static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "").Replace("\n", "\\n");

        public static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    sb.Append(n == 'n' ? '\n' : n == 't' ? '\t' : n);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        // ---- the setting

        private static string Normalise(string s)
        {
            s = (s ?? "").Trim().ToLowerInvariant();
            if (s.StartsWith("de") || s.StartsWith("ger")) return German;
            if (s.StartsWith("en")) return English;
            return Auto;
        }

        /// <summary>The folder of the per-user settings of LARGER.slicer.</summary>
        public static string SettingsFolder
        {
            get
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                bool mac = Directory.Exists(Path.Combine(home, "Library", "Application Support"));
                string root = mac ? Path.Combine(home, "Library", "Application Support") : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(root, "LARGERslicer");
            }
        }

        private static string SettingFile => Path.Combine(SettingsFolder, "language.txt");

        private static string ReadSetting()
        {
            try { if (File.Exists(SettingFile)) return Normalise(File.ReadAllText(SettingFile)); } catch { }
            return Auto;
        }

        private static void WriteSetting(string s)
        {
            try { Directory.CreateDirectory(SettingsFolder); File.WriteAllText(SettingFile, s); } catch { }
        }

        /// <summary>True for a Windows language id (LCID) of German (de-DE, de-AT, de-CH, ...).</summary>
        public static bool IsGermanLcid(int lcid) => (lcid & 0x3FF) == 0x07;
    }
}
