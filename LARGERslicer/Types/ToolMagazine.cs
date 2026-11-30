using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LARGERslicer.Types
{
    /// <summary>
    /// What is loaded into the machine: the cutter in every place of the tool magazine. The Zünd G3 has an
    /// ARC magazine with 8 places; the machine changes them by itself with XX351,11 to XX351,18. A cutter
    /// that is in no place has to be changed by hand. The CNC components ask the magazine where a cutter
    /// sits, so the place is defined once, here, and not on every cutter.
    /// Shared by Grasshopper 1 and 2.
    /// </summary>
    public class ToolMagazine
    {
        public const int PlaceCount = 8;

        public string Name = "Zünd G3, ARC magazine";
        /// <summary>Places 1 to 8 (index 0 to 7); null = empty.</summary>
        public Cutter[] Places = new Cutter[PlaceCount];

        // ---- the modules on the beam (Zünd G3: three slots, 1 left, 2 middle, 3 right)
        public const int SlotCount = 3;
        public static readonly string[] ModuleTypes = { "Empty", "UM-ZS (universal, speed)", "UM-ZP (universal, power)", "RM-A (router 1 kW, ARC)" };
        public static readonly string[] ModuleIds = { "", "UM-ZS", "UM-ZP", "RM-A" };
        /// <summary>The tools a universal module can carry (HP-GL OP37 names); written as "UCT, POT".</summary>
        public static readonly string[] KnifeTools = { "UCT", "KCT", "VCT", "POT", "EOT", "CTT1", "CTT2", "CTT3", "WKT", "SCT", "DRT", "PRT", "SDT", "PUNCH" };
        /// <summary>Module type of slot 1 to 3 (index into ModuleIds, 0 = empty).</summary>
        public int[] Modules = { 1, 2, 3 };
        /// <summary>The tools on each module, in their order: the first is tool 1 (SP s1), the second tool 2 (SP s2) ...</summary>
        public List<string>[] Tools = { new List<string> { "UCT", "KCT" }, new List<string> { "POT", "VCT", "CTT2" }, new List<string> { "ROUTER" } };
        /// <summary>The ARC with specialty holders (10 mm holders for V-groove and engraving bits) in places 5 to 8, as the
        /// machine of the FH Münster is set up (30.11.2026). False: standard holders everywhere, every place takes standard bits.</summary>
        public bool SpecialHolders = true;
        public static readonly int[] SpecialPlaces = { 5, 6, 7, 8 };
        /// <summary>Place 9 of the ARC holds the lock pin (Spannstift, XX351,19), never a cutter.</summary>
        public const int LockPinPlace = 9;
        /// <summary>True when every place, module and tool is the guessed default and not set by the user.</summary>
        public bool Guessed;

        /// <summary>The slot of the router module (1-3), 0 = no router.</summary>
        public int RouterSlot { get { for (int i = 0; i < SlotCount; i++) if (Modules[i] == 3) return i + 1; return 0; } }
        /// <summary>The tool number of the router for SP (slot x 10 + 1), 31 when no router is set.</summary>
        public int RouterTool => RouterSlot > 0 ? RouterSlot * 10 + 1 : 31;

        public ToolMagazine Copy()
        {
            var m = (ToolMagazine)MemberwiseClone();
            m.Places = Places.Select(c => c?.Copy()).ToArray();
            m.Modules = (int[])Modules.Clone();
            m.Tools = Tools.Select(t => new List<string>(t)).ToArray();
            return m;
        }

        /// <summary>The SP number of a tool on the beam (UCT, POT ...): slot x 10 + its place on the module, 0 = not mounted.</summary>
        public int ToolNumber(string tool)
        {
            for (int s = 0; s < SlotCount; s++)
            {
                int k = Tools[s].FindIndex(t => string.Equals(t, tool, StringComparison.OrdinalIgnoreCase));
                if (k >= 0) return (s + 1) * 10 + k + 1;
            }
            return 0;
        }

        /// <summary>Checks the modules: one router at most, only the router in the router module, at most 3 tools per module.</summary>
        public List<string> CheckModules()
        {
            var r = new List<string>();
            if (Modules.Count(m => m == 3) > 1) r.Add("More than one router module: the first one is used.");
            if (RouterSlot == 0) r.Add("No router module (RM-A) on the beam: milling needs one.");
            else if (RouterSlot != 3) r.Add(Inv($"The router module sits in slot {RouterSlot}. The ARC needs the tool initialisation ITI on the right (Zünd): check that it is set up for this slot."));
            for (int s = 0; s < SlotCount; s++)
            {
                if (Tools[s].Count > 3) r.Add(Inv($"Slot {s + 1}: a module carries 3 tools at most (SP {s + 1}1 to {s + 1}3); only the first three count."));
                if (Modules[s] == 0 && Tools[s].Count > 0) r.Add(Inv($"Slot {s + 1} is empty but has tools ({string.Join(", ", Tools[s])}): they are left out."));
                if (Modules[s] == 3 && Tools[s].Any(t => !t.Equals("ROUTER", StringComparison.OrdinalIgnoreCase))) r.Add(Inv($"Slot {s + 1}: the router module carries only the router."));
                foreach (var t in Tools[s])
                    if (!t.Equals("ROUTER", StringComparison.OrdinalIgnoreCase) && !KnifeTools.Contains(t, StringComparer.OrdinalIgnoreCase))
                        r.Add(Inv($"Slot {s + 1}: '{t}' is not a Zünd tool name the plug-in knows ({string.Join(", ", KnifeTools)})."));
            }
            return r;
        }

        /// <summary>The number the Zünd changes a magazine place with (XX351): place 1 = 11 ... place 8 = 18.</summary>
        public static int BitOf(int place) => place >= 1 && place <= PlaceCount ? 10 + place : 0;

        /// <summary>The place of a magazine number (11-18), else 0.</summary>
        public static int PlaceOfBit(int bit) => bit >= 11 && bit <= 10 + PlaceCount ? bit - 10 : 0;

        public Cutter At(int place) => place >= 1 && place <= PlaceCount ? Places[place - 1] : null;

        /// <summary>The name of a cutter without the size that CNC - Cutter adds for a changed diameter.</summary>
        private static string BaseName(Cutter c)
        {
            string n = c?.Name ?? "";
            int k = n.IndexOf(" (D ", StringComparison.Ordinal);
            return (k > 0 ? n.Substring(0, k) : n).Trim();
        }

        /// <summary>Two cutters are the same tool: same shape and diameter, and the same name (own cutters: the sizes are enough).</summary>
        public static bool Same(Cutter a, Cutter b)
        {
            if (a == null || b == null) return false;
            if (a.Shape != b.Shape || Math.Abs(a.Diameter - b.Diameter) > 0.01) return false;
            bool ownA = a.Description == "own cutter", ownB = b.Description == "own cutter";
            return ownA || ownB || string.Equals(BaseName(a), BaseName(b), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The place a cutter sits in (1-8), 0 = not loaded. With the same cutter in several places the first one.</summary>
        public int PlaceOf(Cutter c)
        {
            for (int i = 0; i < PlaceCount; i++) if (Same(Places[i], c)) return i + 1;
            return 0;
        }

        /// <summary>
        /// The cutter as it is loaded: a copy whose magazine number points to its place. A place set on the cutter
        /// itself is kept when the magazine holds this cutter there; otherwise the magazine wins and a note says why.
        /// A cutter that is in no place keeps a change by hand (1-10) if it had one, else gets none (0) and a note.
        /// level: 0 = fine, 1 = warning.
        /// </summary>
        public Cutter Load(Cutter c, out string note, out int level)
        {
            note = null; level = 0;
            if (c == null) return null;
            var r = c.Copy();
            r.ToolPosition = RouterTool;
            int asked = PlaceOfBit(c.RouterBit);
            if (asked > 0 && Same(At(asked), c)) return r;
            int place = PlaceOf(c);
            if (place > 0)
            {
                if (asked > 0)
                {
                    var there = At(asked);
                    note = Inv($"{c.Name}: place {asked} of the magazine holds {(there == null ? "nothing" : there.Name)}; {c.Name} sits in place {place}, so place {place} is used.");
                    level = 1;
                }
                else note = Inv($"{c.Name} sits in place {place} of the magazine (XX351,{BitOf(place)}).");
                r.RouterBit = BitOf(place);
                return r;
            }
            if (c.RouterBit >= 1 && c.RouterBit <= 10)
            {
                note = Inv($"{c.Name} is not in the magazine: it is changed by hand (bit {c.RouterBit}).");
                return r;
            }
            note = Inv($"{c.Name} is not in the magazine ({Free()}). Put it into a place and set it on CNC - Tool Magazine, or set Magazine on CNC - Cutter to 'By hand'. Without a number the program is written as one file per cutter.");
            level = 1;
            r.RouterBit = 0;
            return r;
        }

        private string Free()
        {
            var free = Enumerable.Range(1, PlaceCount).Where(p => At(p) == null).ToList();
            return free.Count == 0 ? "every place is taken" : "free: place " + string.Join(", ", free);
        }

        /// <summary>The machine as a table: the modules with their tools and SP numbers, then the magazine place by place.</summary>
        public List<string> Table()
        {
            var t = new List<string>();
            if (Guessed) t.Add("PLACES as at the machine on 30.11.2026; the modules and knife tools are a guess: check them against the machine.");
            t.Add("Modules on the beam:");
            for (int s = 0; s < SlotCount; s++)
            {
                string tools = Modules[s] == 0 ? "" : Modules[s] == 3 ? Inv($": router (SP {s + 1}1), ARC magazine") : ": " + (Tools[s].Count == 0 ? "no tools" : string.Join(", ", Tools[s].Take(3).Select((x, i) => Inv($"{x} (SP {s + 1}{i + 1})"))));
                t.Add(Inv($"Slot {s + 1}: ") + (Modules[s] == 0 ? "empty" : ModuleIds[Modules[s]]) + tools);
            }
            t.Add(Name + (SpecialHolders ? " (places " + string.Join(", ", SpecialPlaces) + ": specialty holders)" : " (all places with standard holders)") + ":");
            for (int p = 1; p <= PlaceCount; p++)
            {
                var c = At(p);
                t.Add(Inv($"Place {p} (XX351,{BitOf(p)}){(SpecialHolders && SpecialPlaces.Contains(p) ? " special" : "")}: ") + (c == null ? "empty" : CutterLibrary.Line(c)));
            }
            t.Add(Inv($"Place {LockPinPlace} (XX351,{10 + LockPinPlace}): lock pin (Spannstift), no cutter."));
            t.Add("The places can be changed on the machine at any time; the machine control knows where each bit is. Set them here as they are, so the program asks for the bit where it really sits.");
            return t;
        }

        /// <summary>Bits in a place that does not fit them: specialty bits need places 7 or 8, standard bits do not fit there (standard configuration).</summary>
        public List<string> CheckHolders()
        {
            var r = new List<string>();
            if (!SpecialHolders) return r;
            for (int p = 1; p <= PlaceCount; p++)
            {
                var c = At(p); if (c == null) continue;
                bool special = SpecialPlaces.Contains(p);
                if (c.Special && !special) r.Add(Inv($"Place {p}: {c.Name} is a specialty bit and needs a specialty holder (place {string.Join(" or ", SpecialPlaces)})."));
                if (!c.Special && special) r.Add(Inv($"Place {p} has a specialty holder: a standard bit ({c.Name}) needs a replacement holder there (set Special Holders off if both are in)."));
            }
            return r;
        }

        /// <summary>
        /// The loadout of the FH Münster machine as the operator gave it on 30.11.2026: place 1 2 mm, 2 3 mm, 3 4 mm,
        /// 4 6 mm, 5 engraving bit, 6 empty (10 mm holder), 7 V-groove bit, 8 empty (10 mm holder), 9 lock pin. Which
        /// 2, 3, 4 and 6 mm bits they are is assumed (R202-A, R208-A, R204-A, R206-A); the modules and knife tools are
        /// still the guess of the offer. Change it on CNC - Tool Magazine whenever the machine is loaded otherwise.
        /// </summary>
        public static ToolMagazine Guess()
        {
            var m = new ToolMagazine { Guessed = true };
            string[] names = { "R202-A", "R208-A", "R204-A", "R206-A", "E6-A", null, "R141-A", null };
            for (int i = 0; i < PlaceCount; i++) { var c = names[i] == null ? null : Cutter.FindCutter(Cutter.GetDefaultCutters(), names[i])?.Copy(); if (c != null) { c.RouterBit = BitOf(i + 1); m.Places[i] = c; } }
            return m;
        }

        /// <summary>Doubles in the magazine: the same cutter in two places (allowed, the first one is used).</summary>
        public List<string> Doubles()
        {
            var r = new List<string>();
            for (int i = 0; i < PlaceCount; i++)
                for (int j = i + 1; j < PlaceCount; j++)
                    if (Same(Places[i], Places[j])) r.Add(Inv($"{Places[i].Name} is in place {i + 1} and in place {j + 1}: place {i + 1} is used."));
            return r;
        }

        public override string ToString()
        {
            int n = Places.Count(c => c != null);
            return Inv($"{Name}: {n} of {PlaceCount} places loaded");
        }

        private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
    }
}
