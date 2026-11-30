using System;
using System.Globalization;
using System.Linq;

namespace LARGERslicer.Types
{
    /// <summary>The cutters CNC - Cutter offers, shared by Grasshopper 1 and 2.</summary>
    public static class CutterPresets
    {
        /// <summary>The cutters of the list, then an own flat and an own ball cutter (kinds 6 and 7: the sizes come from the inputs).</summary>
        public static string[] Choices => Names.Concat(new[] { "Own flat cutter (the sizes below)", "Own ball cutter (the sizes below)" }).Concat(MoreNames).ToArray();

        /// <summary>The further bits of the Zünd set, as kinds 8 and up (after the two own cutters, so older files keep their choice).</summary>
        private static readonly string[] More = { "R207-A", "R208-A", "R209-A", "R141-A", "E6-A" };
        public static readonly string[] MoreNames = { "R207-A (flat, 2 mm, ACM)", "R208-A (flat, 3 mm)", "R209-A (flat, 4 mm)", "R141-A (V-groove, 10 mm)", "E6-A (engraving, 92 degrees)" };

        /// <summary>The built-in cutter of a kind of the list (0-5, 8-12), or null.</summary>
        public static Cutter Builtin(int kind)
        {
            string n = kind >= 0 && kind < FromDatabase.Length ? FromDatabase[kind] : kind >= 8 && kind < 8 + More.Length ? More[kind - 8] : null;
            return n == null ? null : Cutter.FindCutter(Cutter.GetDefaultCutters(), n).Copy();
        }

        private static readonly string[] FromDatabase = { "R206-A", "R204-A", "R202-A", "Ball 6", "Ball 4", "Ball 3" };
        public static readonly string[] Names = { "R206-A (flat, 6 mm)", "R204-A (flat, 4 mm)", "R202-A (flat, 2 mm)", "Ball 6 mm", "Ball 4 mm", "Ball 3 mm" };
        public static readonly string[] Shapes = { "Flat", "Ball" };
        public static readonly string[] Bits = new[] { "Not set" }
            .Concat(Enumerable.Range(1, 10).Select(i => "By hand " + i))
            .Concat(Enumerable.Range(1, 8).Select(i => "Place " + i)).ToArray();

        public const string Help = "Which cutter: 0 = R206-A (Zünd, flat, 6 mm: the one for roughing), 1 = R204-A (flat, 4 mm), 2 = R202-A (flat, 2 mm), 3 = ball 6 mm (the one for finishing), 4 = ball 4 mm, 5 = ball 3 mm, 6 = own flat cutter, 7 = own ball cutter, 8 = R207-A (flat, 2 mm, ACM), 9 = R208-A (flat, 3 mm), 10 = R209-A (flat, 4 mm), 11 = R141-A (V-groove), 12 = E6-A (engraving). Balls are not in the Zünd set: check that yours has the same size. Cutters saved by yourself: CNC - Cutter Library";
        public const string BitHelp = "Where the cutter sits: place 1 to 8 of the magazine (11 to 18, the machine changes it by itself), or by hand 1 to 10 (the machine stops and asks for it). Look into the machine: the wrong place means the wrong cutter. 0 = not set, then there is one file per cutter. It is the number of XX351";

        public static Cutter Make(int kind, int bit, double feed, double rpm, double diameter, double length, double max, int module, double stepDown, double stepover, out string error)
        {
            error = null;
            Cutter c;
            if ((kind >= 0 && kind < FromDatabase.Length) || (kind >= 8 && kind < 8 + More.Length)) c = Builtin(kind);
            else if (kind == 6 || kind == 7)
            {
                if (!(diameter > 0)) { error = "An own cutter needs its Diameter."; return null; }
                c = new Cutter((kind == 6 ? "Flat " : "Ball ") + diameter.ToString("0.##", CultureInfo.InvariantCulture), 31, diameter, max > 0 ? max : 22, max > 0 ? max : 22, "own cutter") { Shape = kind == 6 ? Cutter.Flat : Cutter.Ball, Feed = 40, SpindleSpeed = 30000 };
            }
            else { error = "Cutter is 0 to " + (7 + More.Length) + "."; return null; }
            if (bit < 0 || bit > 18) { error = "Magazine is 0 to 18: 11-18 = place 1-8, 1-10 = by hand, 0 = not set."; return null; }
            if (module != 11 && module != 21 && module != 31) { error = "Module is 11, 21 or 31."; return null; }
            if (diameter > 0 && kind != 6 && kind != 7) { c.Name += " (D " + diameter.ToString("0.##", CultureInfo.InvariantCulture) + ")"; c.Diameter = diameter; }
            if (length > 0) c.CuttingLength = length;
            if (max > 0) { c.MaxSurfaceDepth = max; c.MaxCuttingDepth = max; }
            if (feed > 0) c.Feed = feed;
            if (rpm > 0) c.SpindleSpeed = rpm;
            c.RouterBit = bit; c.ToolPosition = module;
            c.StepDown = Math.Max(0, stepDown); c.Stepover = Math.Max(0, stepover);
            return c;
        }

        /// <summary>The magazine as at the machine on 30.11.2026 (choice per place): 2 mm (R202-A), 3 mm (R208-A), 4 mm (R204-A),
        /// 6 mm (R206-A), engraving (E6-A), empty, V-groove (R141-A), empty.</summary>
        public static readonly int[] GuessPlaces = { 3, 8, 2, 1, 11, 0, 10, 0 };

        /// <summary>The choices of a magazine place: empty, then the cutters of the list.</summary>
        public static string[] PlaceChoices => new[] { "Empty" }.Concat(Names).Concat(MoreNames).ToArray();

        public const string PlaceHelp = "Which cutter sits in this place of the magazine: 0 = empty, 1 = R206-A (flat, 6 mm), 2 = R204-A (flat, 4 mm), 3 = R202-A (flat, 2 mm), 4 = ball 6 mm, 5 = ball 4 mm, 6 = ball 3 mm, 7 = R207-A, 8 = R208-A, 9 = R209-A, 10 = R141-A (V-groove), 11 = E6-A (engraving). A cutter of your own: connect it from CNC - Cutter or CNC - Cutter Library to Cutters, with its place set there";

        /// <summary>
        /// The magazine from the choices of places 1 to 8 (0 = empty, 1-6 = the cutters of the list) and cutters of
        /// one's own (from CNC - Cutter), each in the place set on it (Magazine 11-18). A cutter of one's own wins over
        /// the choice of its place. notes: what was not taken, and why.
        /// </summary>
        public static ToolMagazine Magazine(int[] places, System.Collections.Generic.IEnumerable<Cutter> own, System.Collections.Generic.List<string> notes)
        {
            var m = new ToolMagazine();
            for (int p = 0; p < ToolMagazine.PlaceCount && places != null && p < places.Length; p++)
            {
                int k = places[p];
                if (k <= 0) continue;
                var c = k <= FromDatabase.Length ? Builtin(k - 1) : Builtin(k - 1 - FromDatabase.Length + 8);
                if (c == null) { notes?.Add("Place " + (p + 1) + ": " + k + " is not a cutter of the list (0 to " + (FromDatabase.Length + More.Length) + "); the place stays empty."); continue; }
                c.RouterBit = ToolMagazine.BitOf(p + 1);
                m.Places[p] = c;
            }
            if (own != null)
                foreach (var c in own)
                {
                    if (c == null) continue;
                    int place = ToolMagazine.PlaceOfBit(c.RouterBit);
                    if (place == 0) { notes?.Add(c.Name + ": set its place on CNC - Cutter (Magazine: Place 1 to 8), then it is loaded there."); continue; }
                    if (m.Places[place - 1] != null && !ToolMagazine.Same(m.Places[place - 1], c))
                        notes?.Add("Place " + place + ": " + c.Name + " (from Cutters) replaces " + m.Places[place - 1].Name + ".");
                    m.Places[place - 1] = c.Copy();
                }
            return m;
        }

        public static string Info(Cutter c)
        {
            var i = CultureInfo.InvariantCulture;
            return string.Format(i, "{0}: {1}, {2:0.##} mm, cutting length {3}, reaches {4:0.##} mm deep, feed {5:0.#} mm/s, {6:0} RPM, module {7}, {8}. {9}",
                c.Name, c.Shape == Cutter.Ball ? "ball" : "flat", c.Diameter, c.CuttingLength > 0 ? c.CuttingLength.ToString("0.##", i) + " mm" : "not known", c.MaxSurfaceDepth, c.Feed, c.SpindleSpeed, c.ToolPosition, c.BitText, c.Description);
        }
    }
}
