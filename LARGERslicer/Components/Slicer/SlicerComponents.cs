using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;
using LARGERslicer.Toolpaths;
using LARGERslicer.Utils;

namespace LARGERslicer.Components.Slicer
{
    internal static class SlicerIO
    {
        public const string Category = "LARGER";
        public const string SubCategory = "Slicer";

        public static T Get<T>(IGH_DataAccess da, int index) where T : class
        {
            IGH_Goo goo = null;
            if (!da.GetData(index, ref goo) || goo == null) return null;
            if (goo is GH_Goo<T> typed) return typed.Value;
            return goo.ScriptVariable() as T;
        }
    }

    /// <summary>
    /// Base for all slicer components. A freshly placed component brings its own drop-down
    /// lists and sliders, so nobody has to remember what "Mode 1" means.
    /// </summary>
    public abstract class SlicerComponent : GH_Component, LARGERslicer.Components.IOptionRows
    {
        /// <summary>Kept for Quick Start; settings are rows on the component now, nothing is placed beside it.</summary>
        internal static bool SuppressAutoInputs;

        protected SlicerComponent(string name, string nick, string description)
            : base(name, nick, description, SlicerIO.Category, SlicerIO.SubCategory) { }

        /// <summary>Override to declare the settings drawn on the component: AddValueList (a choice),
        /// AddSlider / AddAngle (a number), AddToggle (on/off), AddButton (a button, e.g. Save).</summary>
        protected virtual void CreateAutoInputs(GH_Document doc) { }

        // ---- calculating in the background (see AsyncSolve)
        /// <summary>True for components with long calculations: they solve in the background, with a
        /// "Background" row to switch it off. SolveInstance then uses Async.Deliver / Async.Run.</summary>
        protected virtual bool CanRunInBackground => false;
        private LARGERslicer.Components.AsyncSolve _async;
        protected LARGERslicer.Components.AsyncSolve Async => CanRunInBackground ? (_async ?? (_async = new LARGERslicer.Components.AsyncSolve(this))) : null;
        protected override void BeforeSolveInstance() { _written.Clear(); Async?.Before(); base.BeforeSolveInstance(); }
        protected override void AfterSolveInstance() { base.AfterSolveInstance(); Async?.After(); }
        /// <summary>While a component upstream still computes in the background, a missing input is waiting, not an error.</summary>
        public override void ComputeData() { base.ComputeData(); LARGERslicer.Components.AsyncSolve.ShowWaiting(this); }
        public override void ExpireSolution(bool recompute) { Async?.Expired(); base.ExpireSolution(recompute); }
        public override void RemovedFromDocument(GH_Document document) { Async?.Cancel(); base.RemovedFromDocument(document); }
        public override void DocumentContextChanged(GH_Document document, GH_DocumentContext context) { if (context == GH_DocumentContext.Close) Async?.Cancel(); base.DocumentContextChanged(document, context); }
        public override bool Write(GH_IO.Serialization.GH_IWriter writer) { Async?.Write(writer); return base.Write(writer); }
        public override bool Read(GH_IO.Serialization.GH_IReader reader)
        {
            _placed = true; Async?.Read(reader);
            // A file saved before the component got further inputs (added at the end) has fewer input chunks. Grasshopper
            // would then report "Input parameter chunk is missing. Archive is corrupt" and show a dialog, although nothing is
            // lost: the new inputs are taken off while the file is read and put back afterwards with their defaults.
            int stored = 0;
            while (reader.ChunkExists("param_input", stored)) stored++;
            List<IGH_Param> added = null;
            if (stored > 0 && stored < Params.Input.Count)
            {
                added = Params.Input.Skip(stored).ToList();
                foreach (var a in added) Params.UnregisterInputParameter(a, false);
            }
            bool ok = base.Read(reader);
            if (added != null)
            {
                foreach (var a in added) Params.RegisterInputParam(a);
                Params.OnParametersChanged();
            }
            return ok;
        }
        protected override void AppendAdditionalComponentMenuItems(System.Windows.Forms.ToolStripDropDown menu) { base.AppendAdditionalComponentMenuItems(menu); Async?.AppendMenu(menu); }

        private List<LARGERslicer.Components.OptionRow> _rows;
        public List<LARGERslicer.Components.OptionRow> Rows
        {
            get
            {
                if (_rows == null)
                {
                    _rows = new List<LARGERslicer.Components.OptionRow>();
                    try { CreateAutoInputs(null); } catch { }
                    // settings first (in the order of the inputs), then buttons, then settings of the component itself
                    _rows = _rows.OrderBy(r => r.Input < 0 ? 2 : r.Kind == LARGERslicer.Components.RowKind.Button ? 1 : 0).ThenBy(r => r.Input).ToList();
                }
                return _rows;
            }
        }

        /// <summary>An Options component for this one (null = none): a freshly placed component gets it
        /// docked on its left, wired into the inputs of its settings. Rows of wired inputs are not drawn,
        /// so the settings then sit on the Options component only, and the inputs stay for wires.</summary>
        protected virtual OptionsPanelComponent CreatePanel() => null;
        private bool _placed;

        public override void AddedToDocument(GH_Document document)
        {
            base.AddedToDocument(document);
            if (_placed) return;
            _placed = true;
            // only for a component placed from the toolbar: not for files, paste, undo or Quick Start
            if (SuppressAutoInputs || Params.Input.Any(p => p.SourceCount > 0)) return;
            var panel = CreatePanel();
            if (panel != null) OptionsPanelComponent.Dock(document, this, panel);
        }

        /// <summary>The settings rows of the inputs (choices, numbers, switches), as declared, for the Options component.</summary>
        internal List<LARGERslicer.Components.OptionRow> SettingRows()
        {
            var keep = _rows;
            _rows = new List<LARGERslicer.Components.OptionRow>();
            try { CreateAutoInputs(null); } catch { }
            var all = _rows; _rows = keep;
            return all.Where(r => r.Input >= 0 && r.Input < Params.Input.Count && r.Kind != LARGERslicer.Components.RowKind.Button).OrderBy(r => r.Input).ToList();
        }

        /// <summary>The rows are declared again (e.g. in another unit).</summary>
        protected void ResetRows() { _rows = null; Attributes?.ExpireLayout(); }

        public override void CreateAttributes()
        {
            if (Rows.Count > 0) m_attributes = new LARGERslicer.Components.OptionAttributes(this);
            else base.CreateAttributes();
        }

        // ---- files: several inputs (lists, trees) never write over each other
        private readonly HashSet<string> _written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The path for a file of this solution: _2, _3 ... when this solution has written that one already.</summary>
        protected string FreePath(string file, string defaultName)
        {
            string path = OutputFile.Resolve(file, defaultName), free = path;
            string stem = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path) ?? "", System.IO.Path.GetFileNameWithoutExtension(path)), ext = System.IO.Path.GetExtension(path);
            for (int n = 2; !_written.Add(free); n++) free = stem + "_" + n.ToString(System.Globalization.CultureInfo.InvariantCulture) + ext;
            return free;
        }

        /// <summary>Writes the lines to a free path; returns the path written, or throws.</summary>
        protected string Save(string file, string defaultName, IEnumerable<string> lines) => OutputFile.Write(FreePath(file, defaultName), defaultName, lines);

        protected void AddValueList(GH_Document doc, int input, string name, params string[] items) => AddValueListAt(doc, input, name, 0, items);

        /// <summary>A choice on the component: item i has the value i.</summary>
        protected void AddValueListAt(GH_Document doc, int input, string name, int selected, params string[] items)
        {
            _rows?.Add(new LARGERslicer.Components.OptionRow { Kind = LARGERslicer.Components.RowKind.Choice, Label = name, Input = input, Items = items });
        }

        private static readonly double[] Nice = { 0.05, 0.1, 0.2, 0.25, 0.5, 0.75, 1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 30, 40, 50, 60, 75, 80, 100, 120, 150, 200, 250, 300, 400, 500, 600, 800, 1000, 1200, 1500, 2000, 2500, 3000, 4000, 5000, 6000, 8000, 10000, 12000 };

        /// <summary>A handful of round values between min and max (always with min, the default and max).</summary>
        internal static double[] QuickPicks(double min, double max, double value, int decimals, int count = 6)
        {
            double step = Math.Pow(10, -Math.Max(0, decimals));
            var all = Nice.Where(v => v > min + 1e-9 && v < max - 1e-9 && Math.Abs(v / step - Math.Round(v / step)) < 1e-6).ToList();
            var picks = new List<double> { min, max, value };
            int inner = Math.Max(0, count - 2);
            for (int k = 1; k <= inner && all.Count > 0; k++)
                picks.Add(all[(int)Math.Round((all.Count - 1) * (k - 0.5) / inner)]);
            return picks.Distinct().OrderBy(v => v).ToArray();
        }

        /// <summary>A number on the component: drag it left or right between min and max, click to type
        /// any value, or pick one of a few round values from the arrow. A wire into the input still wins.</summary>
        protected LARGERslicer.Components.OptionRow AddSlider(GH_Document doc, int input, string name, decimal min, decimal max, decimal value, int decimals, string unit = "", double[] presets = null)
        {
            var row = new LARGERslicer.Components.OptionRow
            {
                Kind = LARGERslicer.Components.RowKind.Number, Label = name, Input = input, Decimals = decimals, Unit = unit ?? "",
                Min = (double)min, Max = (double)max, Default = (double)value,
                Presets = presets ?? QuickPicks((double)min, (double)max, (double)value, decimals),
            };
            _rows?.Add(row);
            return _rows != null ? row : null;
        }

        /// <summary>An angle in degrees: drag in 1 degree steps, quick picks 0 / 15 / 30 / 45 / 60 / 75 / 90.</summary>
        protected void AddAngle(GH_Document doc, int input, string name, double min, double max, double value)
        {
            var picks = new[] { 0.0, 15, 30, 45, 60, 75, 90 }.Where(a => a >= min - 1e-9 && a <= max + 1e-9).ToList();
            if (!picks.Contains(value)) picks.Add(value);
            AddSlider(doc, input, name, (decimal)min, (decimal)max, (decimal)value, 0, "°", picks.OrderBy(a => a).ToArray());
        }

        /// <summary>A speed in mm/s, or in mm/min where an old definition still reads it that way.</summary>
        protected void AddSpeed(GH_Document doc, int input, string name, double min, double max, double value, double[] presets, bool old)
        {
            double f = old ? 60 : 1;
            AddSlider(doc, input, name, (decimal)(min * f), (decimal)(max * f), (decimal)(value * f), 0, old ? "mm/min" : "mm/s", presets.Select(v => v * f).ToArray());
        }

        /// <summary>A count (walls, layers, loops): whole numbers only.</summary>
        protected void AddCount(GH_Document doc, int input, string name, int min, int max, int value)
        {
            // every small count can be picked (0, 1, 2, 3 ... as one bottom layer), then the largest
            var picks = Enumerable.Range(min, Math.Min(max, min + 5) - min + 1).Select(v => (double)v).Concat(new[] { (double)max }).Distinct().ToArray();
            AddSlider(doc, input, name, min, max, value, 0, "", picks);
        }

        /// <summary>The choice row of this input.</summary>
        protected LARGERslicer.Components.OptionRow Choice(int input) => _rows?.Find(r => r.Input == input && r.Kind == LARGERslicer.Components.RowKind.Choice);

        /// <summary>An on/off switch on the component.</summary>
        protected void AddToggle(GH_Document doc, int input, string name, bool value, string on = null, string off = null)
        {
            _rows?.Add(new LARGERslicer.Components.OptionRow { Kind = LARGERslicer.Components.RowKind.Toggle, Label = name, Input = input, On = on, Off = off });
        }

        /// <summary>A button on the component for a Save-like input: true for one solution, then false again.</summary>
        protected void AddButton(GH_Document doc, int input, string label)
        {
            _rows?.Add(new LARGERslicer.Components.OptionRow { Kind = LARGERslicer.Components.RowKind.Button, Label = label, Input = input, Momentary = true });
        }
    }

    // ============================================================== 0 Quick Start
    /// <summary>
    /// Drop it on an empty canvas: it builds the complete slicing chain with a demo part and the
    /// house settings, wired and ready, and then removes itself.
    /// </summary>
    public class QuickStartComponent : GH_Component
    {
        private bool _done;
        /// <summary>Tests and example builders: build every example unlocked (computes all eight at once).</summary>
        public static bool BuildAllUnlocked;

        /// <summary>The section of the tab where the examples are.</summary>
        public const string Section = "Quick Start";

        public QuickStartComponent()
            : base("Quick Start - All Examples", "All",
                  "Place this on the canvas to get all eight examples at once, each in its own labelled group and all standing side by side on one print bed (examples 2 to 8 are placed switched off, so it loads fast). For one example at a time take Example 1 to 8 of this section: they are easier to read. 1 flat layers from the part to the file for the machine (G-code for the Ginger One, DXR for the Weber DXR, a small test print for a desktop printer), 2 non-planar layers along a guide surface, 3 multi-axis layers along a guide curve, 4 a part with an opening and wave infill, 5 angled layers, 6 Easy Slicer, 7 a head with layers that follow its surface on the Ginger One, played in Printer Simulation, 8 a vase with a surface pattern.",
                  SlicerIO.Category, Section) { }

        /// <summary>One example only (Example 1 to 8 of the Quick Start section).</summary>
        protected QuickStartComponent(string name, string nick, string description)
            : base(name, nick, description, SlicerIO.Category, Section) { }

        /// <summary>0 = all eight examples; 1 to 8 = only that example, with the settings above it.</summary>
        protected virtual int Only => 0;

        public override Guid ComponentGuid => new Guid("5CC24A30-0D0B-4EDC-906E-F78FD264DAB3");
        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerQuickStartIcon.png", this);
        protected override void RegisterInputParams(GH_InputParamManager p) { }
        protected override void RegisterOutputParams(GH_OutputParamManager p) { }
        protected override void SolveInstance(IGH_DataAccess da) { }

        public override bool Read(GH_IO.Serialization.GH_IReader reader) { _done = true; return base.Read(reader); }

        public override void AddedToDocument(GH_Document document)
        {
            base.AddedToDocument(document);
            if (_done) return;
            _done = true;
            // build after the current solution so the canvas is in a clean state
            document.ScheduleSolution(5, doc => Build(doc));
        }

        private const double BedSize = DemoParts.BedSize;
        private static Brep DemoPart() => DemoParts.Hull();
        private static void NonPlanarDemo(Point3d c, out Brep part, out Brep guide) => DemoParts.NonPlanar(c, out part, out guide);
        private static void MultiAxisDemo(Point3d c, out Brep part, out Curve guide) => DemoParts.MultiAxis(c, out part, out guide);
        private static Brep PlateDemo(Point3d c) => DemoParts.Plate(c);
        private static Brep LeanDemo(Point3d c) => DemoParts.Lean(c);

        private void Build(GH_Document doc)
        {
            SlicerComponent.SuppressAutoInputs = true;
            try { BuildRows(doc); } finally { SlicerComponent.SuppressAutoInputs = false; }
        }

        private void BuildRows(GH_Document doc)
        {
            float x0 = Attributes.Pivot.X + 260f, y0 = Attributes.Pivot.Y;
            Func<IGH_DocumentObject, float, float, IGH_DocumentObject> place = (obj, dx, dy) =>
            {
                obj.CreateAttributes();
                obj.Attributes.Pivot = new System.Drawing.PointF(x0 + dx, y0 + dy);
                doc.AddObject(obj, false);
                return obj;
            };
            // A "wireless" link: a named parameter next to the blocks that use it, fed from far away by
            // a hidden wire (shown only when it is selected). The chains keep short wires and nobody
            // has to follow a wire across the canvas.
            Func<IGH_Param, string, float, float, IGH_Param> relay = (source, name, dx, dy) =>
            {
                var r = new Grasshopper.Kernel.Parameters.Param_GenericObject { NickName = "\u21E2 " + name, Name = name };
                place(r, dx, dy);
                r.AddSource(source);
                r.WireDisplay = GH_ParamWireDisplay.hidden;
                r.Description = name + ", sent from far away (select it to see where it comes from).";
                return r;
            };
            var relays = new List<IGH_DocumentObject>();
            var sectionTops = new List<float>();
            var grouped = new List<Tuple<int, string, IGH_DocumentObject[]>>();
            var groupObjects = new List<Tuple<int, string, Grasshopper.Kernel.Special.GH_Group>>();
            Action<string, System.Drawing.Color, IGH_DocumentObject[]> group = (title, colour, members) =>
            {
                grouped.Add(Tuple.Create(sectionTops.Count, title, members));
                var g = new Grasshopper.Kernel.Special.GH_Group { NickName = title, Colour = colour };
                groupObjects.Add(Tuple.Create(sectionTops.Count, title, g));
                g.CreateAttributes();
                doc.AddObject(g, false);
                foreach (var m in members) g.AddObject(m.InstanceGuid);
                g.ExpireCaches();
            };
            Action<IGH_Param, int> setInt = (prm, v) => { var pi = prm as Grasshopper.Kernel.Parameters.Param_Integer; if (pi == null) return; pi.PersistentData.Clear(); pi.PersistentData.Append(new GH_Integer(v)); };
            // Titles as on the canvas of the FH Muenster definition: a numbered title in capitals,
            // one line below it that says what the section is for, then the blocks.
            Action<string, float, float, float> write = (text, dx, dy, size) =>
            {
                var sc = new Grasshopper.Kernel.Special.GH_Scribble { Text = text, Font = new System.Drawing.Font("Arial", size, size >= 30 ? System.Drawing.FontStyle.Bold : System.Drawing.FontStyle.Regular) };
                sc.CreateAttributes();
                sc.Attributes.Pivot = new System.Drawing.PointF(x0 + dx, y0 + dy);
                doc.AddObject(sc, false);
            };
            // every example after the first is placed locked, so Quick Start loads fast; its band on the canvas
            // starts at its title (see LockLaterExamples at the end)
            var before = new HashSet<Guid>(doc.Objects.Select(o => o.InstanceGuid));
            Action<string, string, float> section = (title, about, y) => { write(title, -200, y - 300, 44); write(about, -200, y - 232, 16); sectionTops.Add(y0 + y - 300); };
            var yellow = System.Drawing.Color.FromArgb(255, 255, 250, 90);
            write("LARGER.slicer", -1100, -640, 72);
            write("QUICK START  -  EIGHT EXAMPLES ON ONE PRINT BED\nLarge-format 3D printing as one continuous line, FH Muenster", -1100, -540, 18);
            write("00. SETTINGS FOR ALL EXAMPLES", -200, -420, 44);
            write("Bead width and layer height drive everything else. Print Bed shows the bed in the Rhino viewport and checks that every path lies on it.", -200, -352, 16);
            var all = new List<GH_Component>();
            var hide = new List<IGH_PreviewObject>();

            // ---- read me first
            var note = new Grasshopper.Kernel.Special.GH_Panel();
            note.NickName = "INSTRUCTIONS";
            note.Properties.Colour = yellow;
            note.UserText =
                "INSTRUCTIONS\n\n" +
                "The eight examples stand side by side on one print bed (1000 x 1000 mm, origin in the front left corner). Look at the Rhino viewport.\n\n" +
                "1  Replace 'Your part' (example 1) with your own geometry. It has to stand on the XY plane, in millimetres, on the positive side of the origin.\n" +
                "2  Set Bead Width and Layer Height in the Settings group. Everything else follows from them.\n" +
                "3  Read Path Check. OK = the path can be printed. If not, it says what to change.\n" +
                "4  Take the file for your machine:\n" +
                "     Output A - Ginger One: choose your machine on 'Machine' (Ginger One, Marlin or Klipper, or your own), then click 'Save G-code' on 'Machine G-code'. The file lands on the Desktop.\n" +
                "     Output B - robot with Weber DXR: put your tool and the place of robot and bed into the robot cell, read the Report of 'Robot Program', then click 'Save DXR' on the DXR Generator.\n" +
                "   Watch the robot first: move the slider 'Simulation' in output B, or click 'Play' on 'Robot Simulation'. The robot, its extruder and the cell stand in the Rhino viewport.\n" +
                "5  Before the big print: Output C, 'Desktop Test Print', writes the same path small for a desktop printer.\n\n" +
                "File names are made for you: GIN or DXR, date and time, the part name, weight and print time, e.g. DXR_2611051216_Test Object_2668g_53min.dxr. Type your part name into the yellow panel 'Part name'.\n" +
                "Settings sit on the components themselves: click a row such as 'Brim: None' or 'Mode: Layered' to choose, a number to pick or type a value. A wire into the same input wins.\nSeam: 'Seam Gap' of 'Continuous Path' (0 = one bead width).\n" +
                "Another machine: 'Machine' and 'Machine G-code' on the Slicer tab; your own machines live as .machine files in Documents/LARGER/Machines.\n" +
                "Other infill: delete 'Infill Ribs' and put Infill Wave, Cells or Chambers in its place (or draw curves and connect them to Locations of Infill Ribs).\nPellet extruders: 'Print Tuning' after Print Settings sets speeds by line type, Coasting, Prime and Travel Lift.\n" +
                "Curved layers: examples 2 and 3. A part with openings: example 4. Overhangs and roofs: example 5.\n" +
                "Just want a path quickly? Example 6: the single component 'Easy Slicer' does the whole chain; choose the nozzle there.\n" +
                "Printer with a vertical nozzle and curved layers (Ginger One): example 7, a head sliced along its surface as the head of 2024. Printer Simulation plays it on the Ginger One: click Play.\n" +
                "Textures in the wall (knit, ribs, waves, loops): example 8, Surface Pattern between Continuous Path and Start and End.\n" +
                "Nozzle: 'Nozzle' on Print Settings sets bead width and layer height for the nozzle that is screwed in (Weber Additive profiles, and a tested 3 mm flat nozzle = 5 mm bead, 2 mm layer). Speeds are in mm/s.\n" +
                "Wireless links: blocks named '\u21E2 Settings' or '\u21E2 Robot Cell' receive their value from far away. Select one to see its wire.";
            note.Properties.Multiline = true;
            note.Properties.Wrap = true;
            note.CreateAttributes();
            // left of the settings, clear of the Control Panel that is put on their left
            note.Attributes.Pivot = new System.Drawing.PointF(x0 - 1100, y0 - 420);
            note.Attributes.Bounds = new System.Drawing.RectangleF(x0 - 1100, y0 - 420, 520, 640);
            doc.AddObject(note, false);

            // ---- settings, shared by all examples
            var machine = (GH_Component)place(new MachineProfileComponent(), -180, -60);
            var settings = (GH_Component)place(new PrintSettingsComponent(), 60, -60);
            { var v1 = settings.Params.Input.Count > 15 ? settings.Params.Input[15] as Grasshopper.Kernel.Parameters.Param_Number : null; if (v1 != null) { v1.PersistentData.Clear(); v1.PersistentData.Append(new GH_Number(25)); } } // first layer at 25 mm/s, as the Ginger prints it
            settings.Params.Input[11].AddSource(machine.Params.Output[0]);
            IGH_Param s = settings.Params.Output[0];
            all.Add(machine); all.Add(settings);
            var bed = (GH_Component)place(new PrintBedComponent(), 380, -60);
            all.Add(bed);
            var beds = new List<IGH_Param>(); // the finished path of every example, for the bed check
            group("PRINT SETTINGS AND PRINT BED", System.Drawing.Color.FromArgb(70, 120, 130, 145), new IGH_DocumentObject[] { machine, settings, bed });

            // ---- 1 flat layers
            float y1 = 800;
            section("01. FLAT LAYERS  -  FROM THE PART TO THE FILE", "The normal case. Replace 'Your part' with your own geometry, read Path Check, then take the file for your machine: output A, B or C.", y1 - 240);
            var part = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y1 + 20);
            part.NickName = "Your part";
            Brep demo = DemoPart();
            if (demo != null) part.PersistentData.Append(new GH_Brep(demo));
            var s1 = relay(s, "Settings", 60, y1 + 110); relays.Add(s1);
            var slice = (GH_Component)place(new SliceComponent(), 300, y1);
            var walls = (GH_Component)place(new WallsComponent(), 520, y1);
            var bottom = (GH_Component)place(new BottomFillComponent(), 730, y1);
            var ribs = (GH_Component)place(new InfillRibsComponent(), 950, y1);
            var path = (GH_Component)place(new ContinuousPathComponent(), 1220, y1);
            var round = (GH_Component)place(new RoundCornersComponent(), 1440, y1);
            var lead = (GH_Component)place(new StartEndComponent(), 1650, y1);
            var extrude = (GH_Component)place(new ExtrusionSpeedComponent(), 1930, y1 - 90);
            var check = (GH_Component)place(new PathCheckComponent(), 1930, y1 + 150);
            slice.Params.Input[0].AddSource(part); slice.Params.Input[1].AddSource(s1);
            walls.Params.Input[0].AddSource(slice.Params.Output[0]); walls.Params.Input[1].AddSource(s1);
            bottom.Params.Input[0].AddSource(walls.Params.Output[0]); bottom.Params.Input[1].AddSource(s1);
            ribs.Params.Input[0].AddSource(bottom.Params.Output[0]); ribs.Params.Input[1].AddSource(s1);
            path.Params.Input[0].AddSource(ribs.Params.Output[0]); path.Params.Input[1].AddSource(s1);
            round.Params.Input[0].AddSource(path.Params.Output[0]);
            lead.Params.Input[0].AddSource(round.Params.Output[0]);
            extrude.Params.Input[0].AddSource(lead.Params.Output[0]);
            check.Params.Input[0].AddSource(lead.Params.Output[0]);
            beds.Add(lead.Params.Output[0]);
            // demo values: ribs every 150 mm, meeting in the middle
            var spacing = (Grasshopper.Kernel.Parameters.Param_Number)ribs.Params.Input[3];
            spacing.PersistentData.Clear(); spacing.PersistentData.Append(new GH_Number(150));
            var meet = (Grasshopper.Kernel.Parameters.Param_Boolean)ribs.Params.Input[5];
            meet.PersistentData.Clear(); meet.PersistentData.Append(new GH_Boolean(true));
            all.AddRange(new[] { slice, walls, bottom, ribs, path, round, lead, extrude, check });
            hide.AddRange(new IGH_PreviewObject[] { part, slice, walls, bottom, ribs, path, round, extrude });
            group("INPUT GEOMETRY AND SLICER", System.Drawing.Color.FromArgb(70, 10, 132, 255),
                new IGH_DocumentObject[] { part, s1, slice, walls, bottom, ribs, path, round, lead });
            group("CHECK AND VALUES FOR THE MACHINE", System.Drawing.Color.FromArgb(70, 48, 176, 110), new IGH_DocumentObject[] { extrude, check });

            // ---- output: the file for the machine
            // the Ginger One as a Machine, written by Machine G-code (the same writer as for every G-code machine)
            var machineA = (GH_Component)place(new MachineComponent(), 2260, y1 - 260);
            var ginger = (GH_Component)place(new MachineGCodeComponent(), 2260, y1 - 90);
            ginger.Params.Input[0].AddSource(lead.Params.Output[0]); ginger.Params.Input[1].AddSource(machineA.Params.Output[0]);
            hide.Add(machineA); // its 3D model would stand on top of the bed
            // the robot cell: robot behind the bed, tool, work base in the bed corner
            var robot = (GH_Component)place(new LARGERslicer.Components.Robot.RobotArmComponent(), 2430, y1 + 190);
            var tool = (GH_Component)place(new LARGERslicer.Components.Robot.RobotToolComponent(), 2430, y1 + 330);
            var cellC = (GH_Component)place(new LARGERslicer.Components.Robot.RobotCellComponent(), 2670, y1 + 250);
            var program = (GH_Component)place(new LARGERslicer.Components.Robot.RobotProgramComponent(), 2890, y1 + 190);
            Action<IGH_Param, Plane> setPlane = (prm, pl) => { var pp = prm as Grasshopper.Kernel.Parameters.Param_Plane; if (pp == null) return; pp.PersistentData.Clear(); pp.PersistentData.Append(new GH_Plane(pl)); };
            // the cell of the FH Muenster: it says where the robot stands and what stands around it
            var cellGeo = (GH_Component)place(new LARGERslicer.Components.Robot.CellGeometryComponent(), 2180, y1 + 390);
            robot.Params.Input[2].AddSource(cellGeo.Params.Output[2]);
            cellC.Params.Input[2].AddSource(cellGeo.Params.Output[3]);
            if (cellC.Params.Input.Count > 4) cellC.Params.Input[4].AddSource(cellGeo.Params.Output[0]);
            all.Add(cellGeo);
            // the extruder of the FH Muenster cell, as its definition sets it up in the Robots plug-in
            // (AE20 extruder): TCP = YZ plane at -460, 3, 108 of the flange, 46 kg
            setPlane(tool.Params.Input[1], new Plane(new Point3d(-460, 3, 108), Vector3d.YAxis, Vector3d.ZAxis));
            { var tn = tool.Params.Input[0] as Grasshopper.Kernel.Parameters.Param_String; if (tn != null) { tn.PersistentData.Clear(); tn.PersistentData.Append(new GH_String("AE20_Extruder")); } }
            { var tw = tool.Params.Input[2] as Grasshopper.Kernel.Parameters.Param_Number; if (tw != null) { tw.PersistentData.Clear(); tw.PersistentData.Append(new GH_Number(46)); } }
            { var tc = tool.Params.Input[3] as Grasshopper.Kernel.Parameters.Param_Point; if (tc != null) { tc.PersistentData.Clear(); tc.PersistentData.Append(new GH_Point(new Point3d(-61, -28, 113))); } }
            cellC.Params.Input[0].AddSource(robot.Params.Output[0]);
            cellC.Params.Input[1].AddSource(tool.Params.Output[0]);
            program.Params.Input[0].AddSource(lead.Params.Output[0]);
            program.Params.Input[1].AddSource(cellC.Params.Output[0]);
            var dxrMachine = (GH_Component)place(new LARGERslicer.Components.Export.MachineSettingsComponent(), 2890, y1 + 540);
            var dxr = (GH_Component)place(new LARGERslicer.Components.Export.DXRGeneratorComponent(), 3190, y1 + 250);
            dxr.Params.Input[0].AddSource(program.Params.Output[0]);
            dxr.Params.Input[1].AddSource(program.Params.Output[1]);
            dxr.Params.Input[2].AddSource(program.Params.Output[2]);
            dxr.Params.Input[3].AddSource(dxrMachine.Params.Output[0]);
            // a small test print of the same path
            var desktop = (GH_Component)place(new DesktopTestPrintComponent(), 2620, y1 - 280);
            desktop.Params.Input[0].AddSource(lead.Params.Output[0]);
            all.AddRange(new[] { machineA, ginger, robot, tool, cellC, program, desktop });
            hide.Add(tool); hide.Add(desktop);
            group("OUTPUT C  -  DESKTOP TEST PRINT  (choose your printer, click Save G-code)", System.Drawing.Color.FromArgb(70, 150, 110, 200), new IGH_DocumentObject[] { desktop });
            group("OUTPUT A  -  GINGER ONE G-CODE  (choose the machine, click Save G-code)", System.Drawing.Color.FromArgb(70, 232, 135, 12), new IGH_DocumentObject[] { machineA, ginger });
            group("OUTPUT B  -  ROBOT CELL, ROBOT PROGRAM AND DXR GENERATOR  (the cell of the FH Muenster: robot, AE20 extruder, fence; move Pose to watch the robot)", System.Drawing.Color.FromArgb(70, 210, 63, 69), new IGH_DocumentObject[] { cellGeo, robot, tool, cellC, program, dxrMachine, dxr });
            // the demo is set up for the Ginger: its E values need the Ginger factor
            var presetList = machine.Params.Input[0].Sources.OfType<Grasshopper.Kernel.Special.GH_ValueList>().FirstOrDefault();
            if (presetList != null && presetList.ListItems.Count > 4) presetList.SelectItem(4);
            else setInt(machine.Params.Input[0], 4);

            // ---- 2 non-planar and 3 multi-axis: part + guide -> slice -> walls -> path -> round -> start/end -> check
            Func<float, IGH_Param, IGH_Param, int, int, IGH_DocumentObject[]> chain = (y, partParam, guideParam, guideMode, pathMode) =>
            {
                var sr = relay(s, "Settings", 60, y + 140);
                var sl = (GH_Component)place(new SliceComponent(), 300, y);
                var wa = (GH_Component)place(new WallsComponent(), 520, y);
                var pa = (GH_Component)place(new ContinuousPathComponent(), 730, y);
                var ro = (GH_Component)place(new RoundCornersComponent(), 950, y);
                var le = (GH_Component)place(new StartEndComponent(), 1160, y);
                var ch = (GH_Component)place(new PathCheckComponent(), 1440, y);
                sl.Params.Input[0].AddSource(partParam); sl.Params.Input[1].AddSource(sr); sl.Params.Input[4].AddSource(guideParam);
                setInt(sl.Params.Input[5], guideMode);
                wa.Params.Input[0].AddSource(sl.Params.Output[0]); wa.Params.Input[1].AddSource(sr);
                pa.Params.Input[0].AddSource(wa.Params.Output[0]); pa.Params.Input[1].AddSource(sr);
                setInt(pa.Params.Input[2], pathMode);
                ro.Params.Input[0].AddSource(pa.Params.Output[0]);
                le.Params.Input[0].AddSource(ro.Params.Output[0]);
                ch.Params.Input[0].AddSource(le.Params.Output[0]);
                beds.Add(le.Params.Output[0]);
                all.AddRange(new[] { sl, wa, pa, ro, le, ch });
                hide.AddRange(new IGH_PreviewObject[] { sl, wa, pa, ro });
                return new IGH_DocumentObject[] { sr, sl, wa, pa, ro, le, ch };
            };

            // a slider that runs the print from 0 (start) to 1 (end), placed under its simulation and left-aligned with it
            Func<GH_Component, int, decimal, Grasshopper.Kernel.Special.GH_NumberSlider> poseSlider = (sim, input, value) =>
            {
                var sl = new Grasshopper.Kernel.Special.GH_NumberSlider();
                sl.CreateAttributes();
                sl.NickName = "Animation (0 = start, 1 = end)";
                sl.Slider.Minimum = 0; sl.Slider.Maximum = 1; sl.Slider.DecimalPlaces = 4; // skirt and brim take the first per cent
                sl.SetSliderValue(value);
                sim.Attributes.ExpireLayout(); sim.Attributes.PerformLayout();
                sl.Attributes.Pivot = new System.Drawing.PointF(sim.Attributes.Bounds.Left, sim.Attributes.Bounds.Bottom + 12);
                doc.AddObject(sl, false);
                sl.Attributes.ExpireLayout(); sl.Attributes.PerformLayout();
                var b = sl.Attributes.Bounds;
                sl.Attributes.Pivot = new System.Drawing.PointF(sl.Attributes.Pivot.X + (sim.Attributes.Bounds.Left - b.Left), sl.Attributes.Pivot.Y + (sim.Attributes.Bounds.Bottom + 12 - b.Top));
                sl.Attributes.ExpireLayout(); sl.Attributes.PerformLayout();
                sim.Params.Input[input].AddSource(sl);
                return sl;
            };
            // the print played on the Ginger One (Printer Simulation without a Machine = Ginger One), with its slider
            Func<IGH_Param, float, float, IGH_DocumentObject[]> gingerPlayer = (toolpath, dx, y) =>
            {
                var sim = (GH_Component)place(new PrinterSimulationComponent(), dx, y);
                sim.Params.Input[1].AddSource(toolpath);
                var sl = poseSlider(sim, 2, 0.5m);
                all.Add(sim);
                group("PRINTER SIMULATION ON THE GINGER ONE  -  move the slider or click Play", System.Drawing.Color.FromArgb(70, 240, 110, 20), new IGH_DocumentObject[] { sim, sl });
                return new IGH_DocumentObject[] { sim, sl };
            };

            float y2 = y1 + 780;
            section("02. NON-PLANAR LAYERS", "The layers follow a guide surface. The first layer lies flat on the bed, the last one follows the top of the part. Draw the guide surface over your part.", y2);
            Brep npPart, npGuide; NonPlanarDemo(new Point3d(190, 700, 0), out npPart, out npGuide);
            var part2 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y2 - 20);
            part2.NickName = "Part";
            if (npPart != null) part2.PersistentData.Append(new GH_Brep(npPart));
            var guide2 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y2 + 60);
            guide2.NickName = "Guide surface";
            if (npGuide != null) guide2.PersistentData.Append(new GH_Brep(npGuide));
            var row2 = chain(y2, part2, guide2, 0, 1).ToList(); row2.Add(part2); row2.Add(guide2);
            hide.Add(part2);
            group("PART, GUIDE SURFACE AND SLICER", System.Drawing.Color.FromArgb(70, 255, 149, 0), row2.ToArray());
            gingerPlayer(((GH_Component)row2[5]).Params.Output[0], 1720, y2 - 20);

            float y3 = y2 + 520;
            section("03. MULTI-AXIS LAYERS", "The layers stand square to a guide curve, for parts that grow along a bent axis (robot with tilting tool). Draw the axis of your part as the guide curve.", y3);
            Brep maPart; Curve maGuide; MultiAxisDemo(new Point3d(445, 700, 0), out maPart, out maGuide);
            var part3 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y3 - 20);
            part3.NickName = "Part";
            if (maPart != null) part3.PersistentData.Append(new GH_Brep(maPart));
            var guide3 = (Grasshopper.Kernel.Parameters.Param_Curve)place(new Grasshopper.Kernel.Parameters.Param_Curve(), 60, y3 + 60);
            guide3.NickName = "Guide curve";
            if (maGuide != null) guide3.PersistentData.Append(new GH_Curve(maGuide));
            var row3 = chain(y3, part3, guide3, 0, 1).ToList(); row3.Add(part3); row3.Add(guide3);
            hide.Add(part3);
            group("PART, GUIDE CURVE AND SLICER", System.Drawing.Color.FromArgb(70, 175, 82, 222), row3.ToArray());

            // the robot for this example: with layers square to the guide curve the tool leans, and here you can watch it
            {
                var lead3 = (GH_Component)row3[5];
                var program3 = (GH_Component)place(new LARGERslicer.Components.Robot.RobotProgramComponent(), 1800, y3 - 20);
                program3.Params.Input[0].AddSource(lead3.Params.Output[0]);
                var cell3 = relay(cellC.Params.Output[0], "Robot Cell", 1600, y3 + 80);
                program3.Params.Input[1].AddSource(cell3);
                { var pn = program3.Params.Input[3] as Grasshopper.Kernel.Parameters.Param_String; if (pn != null) { pn.PersistentData.Clear(); pn.PersistentData.Append(new GH_String("Multi Axis")); } }
                var simulate3 = (GH_Component)place(new LARGERslicer.Components.Robot.RobotSimulationComponent(), 2340, y3 - 20);
                if (program3.Params.Output.Count > 12) simulate3.Params.Input[0].AddSource(program3.Params.Output[12]);
                var slider3 = new Grasshopper.Kernel.Special.GH_NumberSlider();
                slider3.CreateAttributes();
                slider3.NickName = "Animation (0 = start, 1 = end)";
                slider3.Slider.Minimum = 0; slider3.Slider.Maximum = 1; slider3.Slider.DecimalPlaces = 4; // skirt and brim take the first per cent
                slider3.SetSliderValue(0.9m);
                slider3.Attributes.Pivot = new System.Drawing.PointF(x0 + 1840, y0 + y3 + 20);
                doc.AddObject(slider3, false);
                simulate3.Params.Input[1].AddSource(slider3);
                // Play is a button on Robot Simulation itself
                // slider and Play under the simulation, left-aligned with it, so nothing covers Robot Program
                simulate3.Attributes.ExpireLayout(); simulate3.Attributes.PerformLayout();
                float under = simulate3.Attributes.Bounds.Bottom + 12;
                foreach (var h in new IGH_DocumentObject[] { slider3 })
                {
                    h.Attributes.ExpireLayout(); h.Attributes.PerformLayout();
                    var hb = h.Attributes.Bounds;
                    h.Attributes.Pivot = new System.Drawing.PointF(h.Attributes.Pivot.X + (simulate3.Attributes.Bounds.Left - hb.Left), h.Attributes.Pivot.Y + (under - hb.Top));
                    h.Attributes.ExpireLayout(); h.Attributes.PerformLayout();
                    under = h.Attributes.Bounds.Bottom + 6;
                }
                all.Add(program3); all.Add(simulate3);
                group("ROBOT SIMULATION OF THE MULTI-AXIS PRINT  -  the tool leans with the layers: move the slider or click Play on the component. Read the Report of Robot Program for reach and collisions", System.Drawing.Color.FromArgb(70, 240, 110, 20), new IGH_DocumentObject[] { cell3, program3, simulate3, slider3 });
            }

            // ---- 4 part with an opening and 5 angled layers: part -> slice -> walls (-> infill) -> path -> round -> start/end -> check
            Func<float, IGH_Param, GH_Component, double, IGH_DocumentObject[]> flatChain = (y, partParam, infill, angle) =>
            {
                float dx = infill != null ? 250 : 0;
                var sr = relay(s, "Settings", 60, y + 110);
                var sl = (GH_Component)place(new SliceComponent(), 300, y);
                var wa = (GH_Component)place(new WallsComponent(), 520, y);
                if (infill != null) place(infill, 740, y);
                var pa = (GH_Component)place(new ContinuousPathComponent(), 730 + dx, y);
                var ro = (GH_Component)place(new RoundCornersComponent(), 950 + dx, y);
                var le = (GH_Component)place(new StartEndComponent(), 1160 + dx, y);
                var ch = (GH_Component)place(new PathCheckComponent(), 1440 + dx, y);
                sl.Params.Input[0].AddSource(partParam); sl.Params.Input[1].AddSource(sr);
                if (Math.Abs(angle) > 1e-9) { var pa3 = (Grasshopper.Kernel.Parameters.Param_Number)sl.Params.Input[3]; pa3.PersistentData.Clear(); pa3.PersistentData.Append(new GH_Number(angle)); }
                wa.Params.Input[0].AddSource(sl.Params.Output[0]); wa.Params.Input[1].AddSource(sr);
                IGH_Param layersOut = wa.Params.Output[0];
                if (infill != null) { infill.Params.Input[0].AddSource(layersOut); infill.Params.Input[1].AddSource(sr); layersOut = infill.Params.Output[0]; }
                pa.Params.Input[0].AddSource(layersOut); pa.Params.Input[1].AddSource(sr);
                ro.Params.Input[0].AddSource(pa.Params.Output[0]);
                le.Params.Input[0].AddSource(ro.Params.Output[0]);
                ch.Params.Input[0].AddSource(le.Params.Output[0]);
                beds.Add(le.Params.Output[0]);
                var members = new List<GH_Component> { sl, wa, pa, ro, le, ch }; if (infill != null) members.Add(infill);
                all.AddRange(members);
                hide.AddRange(new IGH_PreviewObject[] { sl, wa, pa, ro }); if (infill != null) hide.Add(infill);
                return members.Cast<IGH_DocumentObject>().Concat(new IGH_DocumentObject[] { sr }).ToArray();
            };

            float y4 = y3 + 520;
            section("04. PART WITH AN OPENING", "Infill Wave joins the wall of the opening and the outer wall into one line, so no move inside the part runs without extrusion. Wavelength 60 mm here; try Shape 1 (Truss) or 2 (Meander).", y4);
            var part4 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y4);
            part4.NickName = "Part";
            Brep plate = PlateDemo(new Point3d(820, 700, 0));
            if (plate != null) part4.PersistentData.Append(new GH_Brep(plate));
            var wave4 = new InfillWaveComponent();
            var row4 = flatChain(y4, part4, wave4, 0).ToList(); row4.Add(part4);
            // demo values: waves of 60 mm that reach as far as they can, so they meet the wall of the opening
            var wlSlider = wave4.Params.Input[3].Sources.OfType<Grasshopper.Kernel.Special.GH_NumberSlider>().FirstOrDefault();
            if (wlSlider != null) wlSlider.SetSliderValue(60);
            else { var wl4 = (Grasshopper.Kernel.Parameters.Param_Number)wave4.Params.Input[3]; wl4.PersistentData.Clear(); wl4.PersistentData.Append(new GH_Number(60)); }
            hide.Add(part4);
            group("PART AND SLICER WITH WAVE INFILL", System.Drawing.Color.FromArgb(70, 48, 176, 199), row4.ToArray());
            gingerPlayer(((GH_Component)row4[4]).Params.Output[0], 1970, y4);

            float y5 = y4 + 520;
            section("05. ANGLED LAYERS", "Slice with Angle 45: this block leans 55 degrees, more than a bead can overhang in flat layers. With leaning layers every bead rests on the one below. Needs a robot or a tilted bed.", y5);
            var part5 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y5);
            part5.NickName = "Part";
            Brep lean = LeanDemo(new Point3d(785, 380, 0));
            if (lean != null) part5.PersistentData.Append(new GH_Brep(lean));
            var row5 = flatChain(y5, part5, null, 45).ToList(); row5.Add(part5);
            hide.Add(part5);
            group("PART AND SLICER WITH ANGLE 45", System.Drawing.Color.FromArgb(70, 230, 90, 140), row5.ToArray());
            // leaning layers need a tool that leans: the robot of the FH Muenster cell plays them
            {
                var lead5 = (GH_Component)row5[4];
                var program5 = (GH_Component)place(new LARGERslicer.Components.Robot.RobotProgramComponent(), 1900, y5 - 20);
                program5.Params.Input[0].AddSource(lead5.Params.Output[0]);
                var cell5 = relay(cellC.Params.Output[0], "Robot Cell", 1700, y5 + 80);
                program5.Params.Input[1].AddSource(cell5);
                { var pn = program5.Params.Input[3] as Grasshopper.Kernel.Parameters.Param_String; if (pn != null) { pn.PersistentData.Clear(); pn.PersistentData.Append(new GH_String("Angled")); } }
                // the tool turned a quarter: with the layers leaning 45 degrees the wrist stays in its range (tested: 0 and 180 degrees do not reach)
                { var tn = program5.Params.Input[2] as Grasshopper.Kernel.Parameters.Param_Number; if (tn != null) { tn.PersistentData.Clear(); tn.PersistentData.Append(new GH_Number(90)); } }
                var simulate5 = (GH_Component)place(new LARGERslicer.Components.Robot.RobotSimulationComponent(), 2440, y5 - 20);
                if (program5.Params.Output.Count > 12) simulate5.Params.Input[0].AddSource(program5.Params.Output[12]);
                var slider5 = poseSlider(simulate5, 1, 0.5m);
                all.Add(program5); all.Add(simulate5);
                group("ROBOT SIMULATION OF THE ANGLED PRINT  -  move the slider or click Play on the component", System.Drawing.Color.FromArgb(70, 240, 110, 20), new IGH_DocumentObject[] { cell5, program5, simulate5, slider5 });
            }

            float y6 = y5 + 520;
            section("06. EASY SLICER  -  ONE COMPONENT", "The whole chain in one block, here a vase printed as a spiral. Choose nozzle, walls, infill, solid layers, angle and brim in the rows under it, then connect Toolpath to an output.", y6);
            var part6 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y6);
            part6.NickName = "Part";
            // a vase in the free corner of the bed: one wall, printed as a spiral that climbs all the time
            Brep demo6 = new Cylinder(new Circle(new Plane(new Point3d(935, 515, 0), Vector3d.ZAxis), 38), 140).ToBrep(true, true);
            if (demo6 != null) part6.PersistentData.Append(new GH_Brep(demo6));
            var easy = (GH_Component)place(new EasySlicerComponent(), 360, y6);
            var check6 = (GH_Component)place(new PathCheckComponent(), 700, y6);
            easy.Params.Input[0].AddSource(part6);
            setInt(easy.Params.Input[4], 4);   // Ginger machine profile, as the other examples
            { var sp = easy.Params.Input[9] as Grasshopper.Kernel.Parameters.Param_Boolean; if (sp != null) { sp.PersistentData.Clear(); sp.PersistentData.Append(new GH_Boolean(true)); } } // spiral (vase mode)
            if (easy.Params.Input.Count > 12) setInt(easy.Params.Input[12], 1); // nozzle: 3 mm flat, wide bead (tested)
            check6.Params.Input[0].AddSource(easy.Params.Output[0]);
            beds.Add(easy.Params.Output[0]);
            all.Add(easy); all.Add(check6);
            hide.Add(part6);
            group("EASY SLICER  -  click the rows to change nozzle, infill, walls, angle", System.Drawing.Color.FromArgb(70, 90, 160, 90), new IGH_DocumentObject[] { part6, easy, check6 });
            gingerPlayer(easy.Params.Output[0], 1000, y6);

            // ---- 7 non-planar head (Ginger One): layers that follow the surface, as the head of 2024
            // Easy Slicer is a tall block (all its rows): the next section starts below it
            easy.Attributes.ExpireLayout(); easy.Attributes.PerformLayout();
            float y7 = Math.Max(y6 + 520, easy.Attributes.Bounds.Bottom - y0 + 360);
            section("07. NON-PLANAR HEAD  -  GINGER ADDITIVE · GINGER ONE (MARLIN)", "A head sliced along its own surface, as the head of 2024 (Slice: Follow the surface): rings from the neck to the crown, under the chin as well, the nozzle vertical, one spiral; each lap gets the material of the vertical gap to the lap below (the skin where it steps sideways at the crown). Printer Simulation plays the print on the Ginger One: click Play.", y7);
            var part7 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), -60, y7);
            part7.NickName = "Head";
            Brep demo7 = DemoParts.Head(new Point3d(480, 470, 0));
            if (demo7 != null) part7.PersistentData.Append(new GH_Brep(demo7));
            // its own settings, as the head of 2024: bead 4, layer 1.75, first layer 0.9 mm at 25 mm/s, the
            // small crown rings may slow down far (Min Speed 0.2 mm/s) so every lap gets its cooling time
            var settings7 = (GH_Component)place(new PrintSettingsComponent(), 90, y7 - 20);
            // no Machine Profile: Machine G-code writes with the profile of its machine (Ginger One with Marlin: the Ginger E factor)
            Action<int, double> set7 = (i, v) => { var pn = settings7.Params.Input[i] as Grasshopper.Kernel.Parameters.Param_Number; if (pn != null) { pn.PersistentData.Clear(); pn.PersistentData.Append(new GH_Number(v)); } };
            set7(0, 4); set7(1, 1.75); set7(2, 20); set7(4, 0); set7(8, 0.2); set7(13, 0.9); set7(15, 25);
            IGH_Param s7 = settings7.Params.Output[0];
            all.Add(settings7);
            var slice7 = (GH_Component)place(new SliceComponent(), 360, y7);
            slice7.Params.Input[0].AddSource(part7); slice7.Params.Input[1].AddSource(s7);
            setInt(slice7.Params.Input[5], 3); // Guide Mode: follow the surface (no guide)
            setInt(slice7.Params.Input[6], 1); // the nozzle stays vertical
            var walls7 = (GH_Component)place(new WallsComponent(), 620, y7);
            walls7.Params.Input[0].AddSource(slice7.Params.Output[0]); walls7.Params.Input[1].AddSource(s7);
            var path7 = (GH_Component)place(new ContinuousPathComponent(), 880, y7);
            path7.Params.Input[0].AddSource(walls7.Params.Output[0]); path7.Params.Input[1].AddSource(s7);
            setInt(path7.Params.Input[2], 0); // spiral: one line that climbs all the time
            { var vr = path7.Params.Input.Count > 8 ? path7.Params.Input[8] as Grasshopper.Kernel.Parameters.Param_Number : null; if (vr != null) { vr.PersistentData.Clear(); vr.PersistentData.Append(new GH_Number(330)); } } // the Ginger delivers about 330 mm3/s
            { var lt = path7.Params.Input.Count > 7 ? path7.Params.Input[7] as Grasshopper.Kernel.Parameters.Param_Number : null; if (lt != null) { lt.PersistentData.Clear(); lt.PersistentData.Append(new GH_Number(30)); } } // the crown rings need time to cool
            var lead7 = (GH_Component)place(new StartEndComponent(), 1140, y7);
            lead7.Params.Input[0].AddSource(path7.Params.Output[0]);
            // Machine G-code right after Start and End, the machine under Start and End, the
            // checks in a column under Machine G-code, Printer Simulation right of the G-code
            var check7 = (GH_Component)place(new PathCheckComponent(), 1440, y7 + 260);
            check7.Params.Input[0].AddSource(lead7.Params.Output[0]);
            var np7 = (GH_Component)place(new NonPlanarCheckComponent(), 1440, y7 + 460);
            np7.Params.Input[0].AddSource(lead7.Params.Output[0]);
            var machine7 = (GH_Component)place(new MachineComponent(), 1160, y7 + 330);
            setInt(machine7.Params.Input[0], 0); // Ginger Additive · Ginger One (Marlin), the firmware of the FH Muenster Ginger; Klipper: choose it on Machine
            var gcode7 = (GH_Component)place(new MachineGCodeComponent(), 1440, y7);
            gcode7.Params.Input[0].AddSource(lead7.Params.Output[0]); gcode7.Params.Input[1].AddSource(machine7.Params.Output[0]);
            var sim7 = (GH_Component)place(new PrinterSimulationComponent(), 1720, y7);
            if (gcode7.Params.Output.Count > 4) sim7.Params.Input[1].AddSource(gcode7.Params.Output[4]); // Simulation: the print with its machine and times
            { var pz = sim7.Params.Input[2] as Grasshopper.Kernel.Parameters.Param_Number; if (pz != null) { pz.PersistentData.Clear(); pz.PersistentData.Append(new GH_Number(0.6)); } }
            beds.Add(lead7.Params.Output[0]);
            all.Add(slice7); all.Add(walls7); all.Add(path7); all.Add(lead7); all.Add(check7); all.Add(np7); all.Add(machine7); all.Add(gcode7); all.Add(sim7);
            hide.Add(part7);
            // one Ginger in the viewport: the one of Printer Simulation (Machine, Machine G-code and the head of Non-Planar Check would stand on top of it)
            hide.Add(machine7); hide.Add(gcode7); hide.Add(np7);
            hide.Add(slice7); hide.Add(walls7); hide.Add(path7);
            group("HEAD SLICED ALONG ITS SURFACE, ONE SPIRAL, CHECKS  -  own settings as the head of 2024; then 'Save G-code' on Machine G-code", System.Drawing.Color.FromArgb(70, 90, 140, 200), new IGH_DocumentObject[] { part7, settings7, slice7, walls7, path7, lead7, check7, np7, machine7, gcode7 });
            var slider7 = poseSlider(sim7, 2, 0.5m);
            group("PRINTER SIMULATION  -  move the slider or click Play", System.Drawing.Color.FromArgb(70, 240, 110, 20), new IGH_DocumentObject[] { sim7, slider7 });

            // ---- 8 surface pattern: a vase with waves in its wall
            float y8 = y7 + 1020;
            section("08. SURFACE PATTERN  -  A VASE WITH WAVES", "Surface Pattern between Continuous Path and Start and End pulls the wall out in a rhythm: Knit, Ribs, Waves, Zigzag, Dots, Loops or a picture. Choose it in the rows; the path stays one line.", y8);
            var part8 = (Grasshopper.Kernel.Parameters.Param_Brep)place(new Grasshopper.Kernel.Parameters.Param_Brep(), 60, y8);
            part8.NickName = "Vase";
            Brep demo8 = DemoParts.Vase(new Point3d(200, 470, 0));
            if (demo8 != null) part8.PersistentData.Append(new GH_Brep(demo8));
            var s8 = relay(s, "Settings", 60, y8 + 110); relays.Add(s8);
            var slice8 = (GH_Component)place(new SliceComponent(), 360, y8);
            slice8.Params.Input[0].AddSource(part8); slice8.Params.Input[1].AddSource(s8);
            var walls8 = (GH_Component)place(new WallsComponent(), 620, y8);
            walls8.Params.Input[0].AddSource(slice8.Params.Output[0]); walls8.Params.Input[1].AddSource(s8);
            var path8 = (GH_Component)place(new ContinuousPathComponent(), 880, y8);
            path8.Params.Input[0].AddSource(walls8.Params.Output[0]); path8.Params.Input[1].AddSource(s8);
            var pattern8 = (GH_Component)place(new SurfacePatternComponent(), 1140, y8);
            pattern8.Params.Input[0].AddSource(path8.Params.Output[0]);
            setInt(pattern8.Params.Input[1], 2); // Waves
            { var am = pattern8.Params.Input[2] as Grasshopper.Kernel.Parameters.Param_Number; if (am != null) { am.PersistentData.Clear(); am.PersistentData.Append(new GH_Number(2.5)); } } // half a bead: every bead rests on the one below
            { var pi = pattern8.Params.Input[3] as Grasshopper.Kernel.Parameters.Param_Number; if (pi != null) { pi.PersistentData.Clear(); pi.PersistentData.Append(new GH_Number(30)); } }
            { var ph = pattern8.Params.Input[5] as Grasshopper.Kernel.Parameters.Param_Number; if (ph != null) { ph.PersistentData.Clear(); ph.PersistentData.Append(new GH_Number(0.05)); } } // slow diagonal
            var lead8 = (GH_Component)place(new StartEndComponent(), 1400, y8);
            lead8.Params.Input[0].AddSource(pattern8.Params.Output[0]);
            var check8 = (GH_Component)place(new PathCheckComponent(), 1660, y8);
            check8.Params.Input[0].AddSource(lead8.Params.Output[0]);
            beds.Add(lead8.Params.Output[0]);
            all.Add(slice8); all.Add(walls8); all.Add(path8); all.Add(pattern8); all.Add(lead8); all.Add(check8);
            hide.Add(part8); hide.Add(slice8); hide.Add(walls8); hide.Add(path8); hide.Add(pattern8);
            group("VASE, SLICER AND SURFACE PATTERN  -  try Knit, Ribs or Loops in the Pattern row", System.Drawing.Color.FromArgb(70, 200, 120, 60), new IGH_DocumentObject[] { part8, s8, slice8, walls8, path8, pattern8, lead8, check8 });
            gingerPlayer(lead8.Params.Output[0], 1960, y8);

            // one name for all files of this part
            var jobName = new Grasshopper.Kernel.Special.GH_Panel { NickName = "Part name" };
            jobName.UserText = "Test Object";
            jobName.Properties.Colour = yellow;
            jobName.CreateAttributes();
            jobName.Attributes.Pivot = new System.Drawing.PointF(x0 + 1930, y0 + y1 - 330);
            jobName.Attributes.Bounds = new System.Drawing.RectangleF(x0 + 1930, y0 + y1 - 330, 160, 40);
            doc.AddObject(jobName, false);
            ginger.Params.Input[2].AddSource(jobName); // Name
            if (desktop.Params.Input.Count > 11) desktop.Params.Input[11].AddSource(jobName);
            program.Params.Input[3].AddSource(jobName);
            if (dxr.Params.Input.Count > 4 && program.Params.Output.Count > 11) dxr.Params.Input[4].AddSource(program.Params.Output[11]);

            // play the program: the robot at any moment of the print
            var simulate = (GH_Component)place(new LARGERslicer.Components.Robot.RobotSimulationComponent(), 3190, y1 + 730);
            if (program.Params.Output.Count > 12) simulate.Params.Input[0].AddSource(program.Params.Output[12]);
            var simSlider = new Grasshopper.Kernel.Special.GH_NumberSlider();
            simSlider.CreateAttributes();
            simSlider.NickName = "Animation (0 = start, 1 = end)";
            simSlider.Slider.Minimum = 0; simSlider.Slider.Maximum = 1; simSlider.Slider.DecimalPlaces = 4; // skirt and brim take the first per cent
            simSlider.SetSliderValue(0.5m);
            simSlider.Attributes.Pivot = new System.Drawing.PointF(x0 + 2810, y0 + y1 + 800);
            doc.AddObject(simSlider, false);
            simulate.Params.Input[1].AddSource(simSlider);
            // Play is a button on Robot Simulation itself
            all.Add(simulate);
            group("ROBOT SIMULATION  -  move the slider, or click Play on the component: the robot runs the print in the Rhino viewport", System.Drawing.Color.FromArgb(70, 240, 110, 20), new IGH_DocumentObject[] { simulate, simSlider });
            group("PART NAME  -  goes into every file name", System.Drawing.Color.FromArgb(70, 120, 130, 145), new IGH_DocumentObject[] { jobName });

            // the bed checks the paths of all examples; its wires only show when it is selected
            foreach (var b in beds) bed.Params.Input[3].AddSource(b);
            bed.Params.Input[3].WireDisplay = GH_ParamWireDisplay.hidden;

            // the settings reach every slicer component: thin wires, so the chains stay readable
            foreach (var c in all)
                foreach (var prm in c.Params.Input)
                    if (prm.Sources.Contains(s) || prm.Sources.Any(src => relays.Contains(src))) prm.WireDisplay = GH_ParamWireDisplay.faint;

            // spell out every input and output, so nobody has to guess what "W" or "Fl" means
            foreach (var c in all)
            {
                foreach (var prm in c.Params.Input) prm.NickName = prm.Name;
                foreach (var prm in c.Params.Output) prm.NickName = prm.Name;
                c.Attributes.ExpireLayout();
            }

            // show only the finished paths, the guides and the checks
            foreach (var h in hide) h.Hidden = true;

            // every example gets a Control Panel on its left and a Result on its right, members of all of its
            // groups: the panel shows the settings of the example, the Result its checks, numbers and files
            // (the robot simulation and the part name, grouped at the very end, belong to example 01)
            {
                Func<Tuple<int, string, Grasshopper.Kernel.Special.GH_Group>, int> exampleOf = t =>
                    t.Item2.StartsWith("ROBOT SIMULATION  -  move the slider") || t.Item2.StartsWith("PART NAME") ? 1 : t.Item1;
                foreach (var ex in groupObjects.GroupBy(exampleOf).OrderBy(x => x.Key))
                {
                    var gs = ex.Select(t => t.Item3).ToList();
                    var members = gs.SelectMany(g => g.ObjectIDs).Distinct().Select(id => doc.FindObject(id, true)).Where(o => o != null && !(o is Grasshopper.Kernel.Special.GH_Group)).ToList();
                    if (members.Count == 0) continue;
                    foreach (var m in members) { m.Attributes.ExpireLayout(); m.Attributes.PerformLayout(); }
                    float minX = members.Min(o => o.Attributes.Bounds.Left), maxX = members.Max(o => o.Attributes.Bounds.Right);
                    // the top of the example's main chain (the group with the most members)
                    var main = gs.OrderByDescending(g => g.ObjectIDs.Count).First();
                    float top = main.ObjectIDs.Select(id => doc.FindObject(id, true)).Where(o => o != null).Min(o => o.Attributes.Bounds.Top);
                    var panel = new ControlPanelComponent();
                    panel.CreateAttributes(); panel.Attributes.Pivot = new System.Drawing.PointF(minX - 290, top); doc.AddObject(panel, false);
                    foreach (var g in gs) g.AddObject(panel.InstanceGuid);
                    if (ex.Key >= 1)
                    {
                        var result = new ResultComponent();
                        result.CreateAttributes(); result.Attributes.Pivot = new System.Drawing.PointF(maxX + 50, top); doc.AddObject(result, false);
                        foreach (var g in gs) g.AddObject(result.InstanceGuid);
                    }
                    foreach (var g in gs) g.ExpireCaches();
                }
            }

            // one example only: the settings and that example are kept, the other examples are taken off again,
            // and the example moves up under the settings, so the canvas holds one clear chain
            if (Only > 0)
            {
                KeepOnly(doc, before, groupObjects, sectionTops, Only);
                doc.RemoveObject(this, false);
                return;
            }

            // examples 02 to 08 stay locked until they are wanted: only example 01 computes when Quick Start is placed
            if (!BuildAllUnlocked)
            {
                var tops = sectionTops.ToList();
                if (tops.Count > 1)
                {
                    // the groups of examples 02 to 08; the robot simulation and the part name of example 01 are grouped at the end
                    var keep = new HashSet<Guid> { simulate.InstanceGuid, simSlider.InstanceGuid, jobName.InstanceGuid };
                    var lockIt = new HashSet<Guid>();
                    foreach (var gm in grouped)
                        if (gm.Item1 >= 2 && !gm.Item2.StartsWith("ROBOT SIMULATION  -  move the slider") && !gm.Item2.StartsWith("PART NAME"))
                            foreach (var m in gm.Item3) lockIt.Add(m.InstanceGuid);
                    float firstLocked = tops[1];
                    foreach (var o in doc.Objects.ToList())
                    {
                        if (before.Contains(o.InstanceGuid) || keep.Contains(o.InstanceGuid) || !(o is IGH_ActiveObject ao)) continue;
                        // members of those groups, and components without a group that stand in their bands
                        if (lockIt.Contains(o.InstanceGuid) || (o is IGH_Component && o.Attributes.Pivot.Y >= firstLocked - 1 && !grouped.Any(gm => gm.Item1 < 2 && gm.Item3.Contains(o)))) ao.Locked = true;
                    }
                    for (int k = 1; k < tops.Count; k++)
                        write("LOCKED so that Quick Start loads fast. To compute this example: select its groups and press Ctrl+E (Mac: Cmd+E), or right-click > Enable.", -200, tops[k] - y0 + 100, 16);
                }
            }

            doc.RemoveObject(this, false);
        }

        /// <summary>
        /// Keeps the chain of example 'only' and nothing else: its own groups and title, and what its components take
        /// their data from (the print settings when it uses them, the robot cell of example 1 for example 3). The general
        /// block (title, instructions, print bed, the other examples) is taken off again. The chain starts where the
        /// component was placed; what it takes from elsewhere stands on its left (settings) or right (robot cell).
        /// </summary>
        private void KeepOnly(GH_Document doc, HashSet<Guid> before, List<Tuple<int, string, Grasshopper.Kernel.Special.GH_Group>> groupObjects, List<float> tops, int only)
        {
            // which example each group belongs to, by the group itself (several examples have groups of the same title)
            var byGroup = groupObjects.GroupBy(t => t.Item3.InstanceGuid).ToDictionary(x => x.Key, x => x.First());
            Func<Grasshopper.Kernel.Special.GH_Group, Tuple<int, string, Grasshopper.Kernel.Special.GH_Group>> entryOf = g => byGroup.TryGetValue(g.InstanceGuid, out var e) ? e : null;
            Func<int, string, int> exampleOf = (k, title) => title.StartsWith("ROBOT SIMULATION  -  move the slider") || title.StartsWith("PART NAME") ? 1 : k;
            float settingsEnd = tops.Count > 0 ? tops[0] : float.MaxValue;
            float bandTop = only - 1 < tops.Count ? tops[only - 1] : float.MaxValue;
            float bandEnd = only < tops.Count ? tops[only] : float.MaxValue;
            var keep = new HashSet<Guid>();
            var ownGroups = new List<Grasshopper.Kernel.Special.GH_Group>();
            foreach (var g in doc.Objects.OfType<Grasshopper.Kernel.Special.GH_Group>())
            {
                if (before.Contains(g.InstanceGuid)) continue;
                var entry = entryOf(g);
                if (entry == null || exampleOf(entry.Item1, entry.Item2) != only) continue;
                ownGroups.Add(g); keep.Add(g.InstanceGuid);
                foreach (var id in g.ObjectIDs) keep.Add(id);
            }
            // members of the groups of the other examples (example 1 puts its robot simulation further down)
            var others = new HashSet<Guid>();
            foreach (var g in doc.Objects.OfType<Grasshopper.Kernel.Special.GH_Group>())
            {
                var entry = entryOf(g);
                if (entry != null && exampleOf(entry.Item1, entry.Item2) != only) foreach (var id in g.ObjectIDs) others.Add(id);
            }
            // everything else that stands in the band of the example (its title, relays, notes)
            foreach (var o in doc.Objects)
            {
                if (before.Contains(o.InstanceGuid) || ReferenceEquals(o, this) || o is Grasshopper.Kernel.Special.GH_Group || others.Contains(o.InstanceGuid)) continue;
                float y = o.Attributes.Pivot.Y;
                if (y >= bandTop && y < bandEnd) keep.Add(o.InstanceGuid);
            }
            // whatever the kept components take their data from
            var pulled = new HashSet<Guid>();
            for (bool more = true; more;)
            {
                more = false;
                foreach (var o in doc.Objects.Where(x => keep.Contains(x.InstanceGuid)).ToList())
                {
                    var inputs = o is IGH_Component c ? c.Params.Input.Cast<IGH_Param>() : o is IGH_Param pp ? new[] { pp } : Enumerable.Empty<IGH_Param>();
                    foreach (var src in inputs.SelectMany(i => i.Sources))
                    {
                        var owner = src.Attributes?.GetTopLevel?.DocObject ?? src;
                        if (owner == null || keep.Contains(owner.InstanceGuid)) continue;
                        keep.Add(owner.InstanceGuid); pulled.Add(owner.InstanceGuid); more = true;
                    }
                }
            }
            doc.RemoveObjects(doc.Objects.Where(o => !before.Contains(o.InstanceGuid) && !ReferenceEquals(o, this) && !keep.Contains(o.InstanceGuid)).ToList(), false);

            // Control Panel and Result belong to the main group only; in every group they made all groups of the
            // example the same size, one over the other, with their titles on top of each other
            if (ownGroups.Count > 1)
            {
                var main = ownGroups.OrderByDescending(g => g.ObjectIDs.Count).First();
                foreach (var g in ownGroups.Where(g => !ReferenceEquals(g, main)))
                    foreach (var id in g.ObjectIDs.ToList())
                    {
                        if (doc.FindObject(id, true) is IGH_DocumentObject o && (o is ControlPanelComponent || o is ResultComponent)) g.RemoveObject(id);
                        // the rest is in the main group too, so Control Panel and Result still see it (Play, Save)
                        else if (!main.ObjectIDs.Contains(id)) main.AddObject(id);
                    }
            }

            var kept = doc.Objects.Where(o => keep.Contains(o.InstanceGuid) && !(o is Grasshopper.Kernel.Special.GH_Group)).ToList();
            foreach (var o in kept) { o.Attributes.ExpireLayout(); o.Attributes.PerformLayout(); }
            var chain = kept.Where(o => !pulled.Contains(o.InstanceGuid)).ToList();
            var settingsPart = kept.Where(o => pulled.Contains(o.InstanceGuid) && o.Attributes.Pivot.Y < settingsEnd).ToList();
            var otherPart = kept.Where(o => pulled.Contains(o.InstanceGuid) && o.Attributes.Pivot.Y >= settingsEnd).ToList();
            if (chain.Count == 0) return;
            Action<List<IGH_DocumentObject>, float, float> moveTo = (list, left, top) =>
            {
                if (list.Count == 0) return;
                float dx = left - list.Min(o => o.Attributes.Bounds.Left), dy = top - list.Min(o => o.Attributes.Bounds.Top);
                foreach (var o in list) { var p = o.Attributes.Pivot; o.Attributes.Pivot = new System.Drawing.PointF(p.X + dx, p.Y + dy); o.Attributes.ExpireLayout(); o.Attributes.PerformLayout(); }
            };
            // the chain where the component was placed, the settings it uses on its left, a borrowed robot cell on its right
            var at = Attributes.Pivot;
            float settingsWidth = settingsPart.Count == 0 ? 0 : settingsPart.Max(o => o.Attributes.Bounds.Right) - settingsPart.Min(o => o.Attributes.Bounds.Left);
            moveTo(chain, at.X + (settingsPart.Count > 0 ? settingsWidth + 200 : 0), at.Y);
            float chainTop = chain.Min(o => o.Attributes.Bounds.Top), chainLeft = chain.Min(o => o.Attributes.Bounds.Left), chainRight = chain.Max(o => o.Attributes.Bounds.Right);
            float firstGroupTop = ownGroups.Count == 0 ? chainTop : chain.Where(o => ownGroups.Any(g => g.ObjectIDs.Contains(o.InstanceGuid))).Select(o => o.Attributes.Bounds.Top).DefaultIfEmpty(chainTop).Min();
            moveTo(settingsPart, at.X, firstGroupTop);
            moveTo(otherPart, chainRight + 200, firstGroupTop);
            Action<List<IGH_DocumentObject>, string, System.Drawing.Color> wrap = (list, title, colour) =>
            {
                if (list.Count == 0) return;
                var g = new Grasshopper.Kernel.Special.GH_Group { NickName = title, Colour = colour };
                g.CreateAttributes(); doc.AddObject(g, false);
                foreach (var o in list) g.AddObject(o.InstanceGuid);
            };
            wrap(settingsPart, "PRINT SETTINGS  -  bead width and layer height drive everything else", System.Drawing.Color.FromArgb(70, 120, 130, 145));
            wrap(otherPart, "ROBOT CELL  -  the cell of the FH Muenster: robot, AE20 extruder, fence", System.Drawing.Color.FromArgb(70, 210, 63, 69));
            foreach (var g in doc.Objects.OfType<Grasshopper.Kernel.Special.GH_Group>()) g.ExpireCaches();
        }
    }

    /// <summary>The examples of Quick Start, one component each: it places its example with the settings and removes itself.</summary>
    public class QuickStartExample1 : QuickStartComponent
    {
        public QuickStartExample1() : base("Example 1 - Flat Layers to the Machine", "Ex 1", "Place it on the canvas: flat layers from a part to the file for the machine, G-code for the Ginger One, DXR for a robot with the Weber DXR, a small test print for a desktop printer. With the print settings and the print bed. Replace the demo part with your own.") { }
        protected override int Only => 1;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample1Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E01");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }
    public class QuickStartExample2 : QuickStartComponent
    {
        public QuickStartExample2() : base("Example 2 - Non-Planar Layers", "Ex 2", "Place it on the canvas: non-planar layers that bend along a guide surface, printed by a robot with the tool square to the layers.") { }
        protected override int Only => 2;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample2Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E02");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }
    public class QuickStartExample3 : QuickStartComponent
    {
        public QuickStartExample3() : base("Example 3 - Multi-Axis Layers", "Ex 3", "Place it on the canvas: multi-axis layers square to a guide curve, for parts that grow along a bent axis, with the robot simulation.") { }
        protected override int Only => 3;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample3Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E03");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }
    public class QuickStartExample4 : QuickStartComponent
    {
        public QuickStartExample4() : base("Example 4 - Opening and Wave Infill", "Ex 4", "Place it on the canvas: a part with an opening and wave infill, all printed as one line.") { }
        protected override int Only => 4;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample4Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E04");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }
    public class QuickStartExample5 : QuickStartComponent
    {
        public QuickStartExample5() : base("Example 5 - Angled Layers", "Ex 5", "Place it on the canvas: layers at 45 degrees, for overhangs and roofs without support.") { }
        protected override int Only => 5;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample5Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E05");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }
    public class QuickStartExample6 : QuickStartComponent
    {
        public QuickStartExample6() : base("Example 6 - Easy Slicer", "Ex 6", "Place it on the canvas: Easy Slicer, the whole chain in one component.") { }
        protected override int Only => 6;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample6Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E06");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }
    public class QuickStartExample7 : QuickStartComponent
    {
        public QuickStartExample7() : base("Example 7 - Head, Non-Planar (Ginger One)", "Ex 7", "Place it on the canvas: a head with layers that follow its surface, one spiral, as the head of 2024, played on the Ginger One in Printer Simulation.") { }
        protected override int Only => 7;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample7Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E07");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }
    public class QuickStartExample8 : QuickStartComponent
    {
        public QuickStartExample8() : base("Example 8 - Vase with Surface Pattern", "Ex 8", "Place it on the canvas: a vase with a texture in its wall (Surface Pattern: knit, ribs, waves, loops).") { }
        protected override int Only => 8;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("QuickStartExample8Icon.png", this);
        public override Guid ComponentGuid => new Guid("C1E4D2A0-7B31-4F6A-9C11-0A1B2C3D4E08");
        public override GH_Exposure Exposure => GH_Exposure.primary;
    }

    // ============================================================== 0b open interface
    public class LayersToCurvesComponent : SlicerComponent
    {
        public LayersToCurvesComponent()
            : base("Layers to Curves", "L>Crv",
                  "Opens layers up as plain curves, one branch per layer. Use it to try your own pattern in a script or with standard Grasshopper components, then turn the result back into layers with Curves to Layers.") { }

        public override Guid ComponentGuid => new Guid("85370F11-452C-4324-BEBE-FBB9A6C3EC29");
        public override GH_Exposure Exposure => GH_Exposure.tertiary;
        public override string SubCategory => "Curves";
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerOpenIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from any slicer component", GH_ParamAccess.list);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddCurveParameter("Curves", "C", "Contours, one branch per layer", GH_ParamAccess.tree);
            p.AddPlaneParameter("Planes", "Pl", "Layer plane at nozzle height, one per layer", GH_ParamAccess.list);
            p.AddNumberParameter("Heights", "H", "Layer height, one per layer", GH_ParamAccess.list);
            p.AddTextParameter("Roles", "R", "Role of every curve (Wall, Bottom, Infill ...), same tree as the curves", GH_ParamAccess.tree);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).OrderBy(l => l.Index).ToList();
            var curves = new Grasshopper.DataTree<Curve>();
            var roles = new Grasshopper.DataTree<string>();
            // several parts (branches): the layers of every part stay apart, {part;layer}
            var parts = Params.Input[0].VolatileData;
            bool several = parts.PathCount > 1 && da.Iteration < parts.PathCount;
            if (several && da.Iteration == 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, $"{parts.PathCount} branches of layers: the curves are sorted {{part;layer}}. Curves to Layers takes one part at a time.");
            for (int i = 0; i < layers.Count; i++)
            {
                var branch = several ? parts.get_Path(da.Iteration).AppendElement(i) : new Grasshopper.Kernel.Data.GH_Path(i);
                var real = layers[i].RealContours().ToList(); // where they print (mapped back on non-planar layers)
                for (int c = 0; c < real.Count; c++)
                {
                    curves.Add(new PolylineCurve(real[c]), branch);
                    roles.Add((layers[i].ContourRoles != null && c < layers[i].ContourRoles.Count ? layers[i].ContourRoles[c] : PathRole.Wall).ToString(), branch);
                }
            }
            if (layers.Any(l => l.Warp != null) && da.Iteration == 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Non-planar layers: the curves lie where they print. Curves to Layers turns them back into layers without the mapping, so do not bend them again with Slice.");
            Message = layers.Count + " layers";
            da.SetDataTree(0, curves);
            da.SetDataList(1, layers.Select(l => l.Plane));
            da.SetDataList(2, layers.Select(l => l.Height));
            da.SetDataTree(3, roles);
        }
    }

    public class CurvesToLayersComponent : SlicerComponent
    {
        public CurvesToLayersComponent()
            : base("Curves to Layers", "Crv>L",
                  "Turns your own curves into layers, one branch per layer. Everything after it (Continuous Path, Round Corners, Extrusion ...) then works on your pattern. Closed curves are printed as loops, open curves back and forth.") { }

        public override Guid ComponentGuid => new Guid("94691320-4B3D-4C27-9CE4-83CBAAE545AD");
        public override GH_Exposure Exposure => GH_Exposure.tertiary;
        public override string SubCategory => "Curves";
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerCurvesToLayersIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddCurveParameter("Curves", "C", "Curves, one branch per layer, bottom layer first", GH_ParamAccess.tree);
            p.AddPlaneParameter("Planes", "Pl", "Layer plane at nozzle height, one per layer. With a single plane the layers are stacked along its normal", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddTextParameter("Roles", "R", "Optional role per curve (Wall, Bottom, Infill, Support), same tree as the curves", GH_ParamAccess.tree);
            p[1].Optional = true; p[2].Optional = true; p[3].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers for the path components", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            Grasshopper.Kernel.Data.GH_Structure<GH_Curve> tree;
            if (!da.GetDataTree(0, out tree) || tree.PathCount == 0) return;
            var planes = new List<Plane>();
            da.GetDataList(1, planes);
            var settings = SlicerIO.Get<PrintSettings>(da, 2) ?? new PrintSettings();
            Grasshopper.Kernel.Data.GH_Structure<GH_String> roleTree;
            da.GetDataTree(3, out roleTree);

            var layers = new List<GH_SliceLayer>();
            for (int b = 0; b < tree.PathCount; b++)
            {
                var branch = tree.Branches[b];
                var layer = new SliceLayer { Index = b, Height = settings.LayerHeight, ContourRoles = new List<PathRole>() };
                Point3d firstPoint = Point3d.Unset;
                for (int c = 0; c < branch.Count; c++)
                {
                    Curve crv = branch[c]?.Value;
                    if (crv == null) continue;
                    Polyline pl;
                    if (!crv.TryGetPolyline(out pl))
                    {
                        var pc = crv.ToPolyline(0.05, 0.05, Math.Max(0.5, settings.PointSpacing), 0);
                        if (pc == null) continue;
                        pl = pc.ToPolyline();
                    }
                    if (pl.Count < 2) continue;
                    if (!firstPoint.IsValid) firstPoint = pl[0];
                    layer.Contours.Add(pl);
                    PathRole role = PathRole.Wall;
                    if (roleTree != null && b < roleTree.PathCount && c < roleTree.Branches[b].Count && roleTree.Branches[b][c] != null)
                        Enum.TryParse(roleTree.Branches[b][c].Value, true, out role);
                    layer.ContourRoles.Add(role);
                }
                if (layer.Contours.Count == 0) continue;

                if (planes.Count > b) layer.Plane = planes[b];
                else if (planes.Count == 1)
                {
                    // same orientation as the given plane, moved along its normal to this layer's curves
                    Plane basePlane = planes[0];
                    layer.Plane = new Plane(basePlane.Origin + basePlane.Normal * basePlane.DistanceTo(firstPoint), basePlane.XAxis, basePlane.YAxis);
                }
                else layer.Plane = new Plane(new Point3d(0, 0, firstPoint.Z), Vector3d.XAxis, Vector3d.YAxis);
                // the height of this layer: the first one as First Layer Height says, the others the distance to the layer below
                if (layers.Count == 0) layer.Height = settings.FirstLayerHeight > 0 ? settings.FirstLayerHeight : settings.LayerHeight;
                else
                {
                    var below = layers[layers.Count - 1].Value.Plane;
                    double d = Math.Abs((layer.Plane.Origin - below.Origin) * below.Normal);
                    if (d > 0.05 * settings.LayerHeight && d < 3 * settings.LayerHeight) layer.Height = d;
                }
                layers.Add(new GH_SliceLayer(layer));
            }
            Message = layers.Count + " layers";
            da.SetDataList(0, layers);
        }
    }

    // ============================================================== 1 Print Settings
    public class PrintSettingsComponent : SlicerComponent
    {
        public PrintSettingsComponent()
            : base("Print Settings", "PrintSet",
                  "Bead width, layer height, speed and quality for all slicer components. Preview = fast and coarse, without rounding.") { }

        public override Guid ComponentGuid => new Guid("EC73D6C2-DE66-465F-ACAB-F7D5861F7489");
        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerSettingsIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Bead Width", "W", "Width of the printed bead, in mm", GH_ParamAccess.item, 5.0);
            p.AddNumberParameter("Layer Height", "H", "Layer height, in mm", GH_ParamAccess.item, 2.0);
            p.AddNumberParameter("Speed", "V", "Print speed, in mm/s (50 mm/s = F3000 in G-code)", GH_ParamAccess.item, 50.0);
            p.AddNumberParameter("Flow", "Fl", "Extrusion multiplier (1 = calculated amount)", GH_ParamAccess.item, 1.0);
            p.AddNumberParameter("Overlap", "Ov", "Sideways overlap of neighbouring beads, 0-1 (used by walls and infill)", GH_ParamAccess.item, 0.15);
            p.AddNumberParameter("Min Radius", "R", "Smallest corner radius of the path (mm). 0 = half the bead width (the Ginger handbook asks for at least half the nozzle)", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Resolution", "Res", "Smallest point spacing of the path (mm)", GH_ParamAccess.item, 2.0);
            p.AddNumberParameter("Filament Diameter", "Fil", "0 = extrusion as volume in mm3 (pellet extruder). >0 = extrusion as filament length", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Min Speed", "Vmin", "Lowest speed when speed compensates the layer height, in mm/s", GH_ParamAccess.item, 5.0);
            p.AddNumberParameter("Max Speed", "Vmax", "Highest speed and travel speed, in mm/s", GH_ParamAccess.item, 200.0);
            p.AddBooleanParameter("Preview", "Prev", "True = fast preview: coarse slicing, corners are not rounded", GH_ParamAccess.item, false);
            p.AddGenericParameter("Machine Profile", "MP", "Optional Machine Profile: how your printer wants the extrusion values (volume, filament length, or a value the controller scales). Empty = volume in mm3.", GH_ParamAccess.item);
            p.AddNumberParameter("Density", "D", "Density of the printed material (g/cm3), for the weight in file names and reports. PLA and PETG about 1.25, PP about 0.9, with glass fibre more", GH_ParamAccess.item, 1.25);
            p.AddNumberParameter("First Layer Height", "H1", "Height of the first layer (mm): the nozzle runs this high above the bed, so the first bead is not pressed into it. 0 = the layer height", GH_ParamAccess.item, 0.0);
            p.AddIntegerParameter("Nozzle Preset", "Nz", "The nozzle that is screwed in; it sets bead width (mm) and layer height (mm). 0 = own values from Bead Width and Layer Height:\n" + string.Join("\n", Nozzles.Names.Select((n, i) => i + " = " + n)), GH_ParamAccess.item, 0);
            p.AddNumberParameter("First Layer Speed", "V1", "Speed of the first layer, in mm/s, for adhesion (the Ginger prints it at about 25 mm/s). 0 = the same as Speed", GH_ParamAccess.item, 0.0);
            p.AddIntegerParameter("Installed Nozzle", "IN", "The nozzle that is installed on the machine now, as a tool in a tool changer. It does not change bead width or layer height (the Nozzle Preset does); it warns when the bead does not suit it, Path Check reports beads it cannot lay, and solid fills lay no bead narrower than it where they close gaps:\n" + string.Join("\n", Nozzles.InstalledNames.Select((n, i) => i + " = " + n)), GH_ParamAccess.item, 0);
            p[11].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddValueList(doc, 14, "Nozzle", Nozzles.Names);
            AddValueList(doc, 16, "Installed Nozzle", Nozzles.InstalledNames);
            AddSlider(doc, 13, "First Layer", 0, 10, 0, 1, "mm", new double[] { 0, 1, 2, 3, 4, 5 });
            AddSlider(doc, 0, "Bead Width", 1m, 40m, 5m, 1, "mm", new double[] { 3, 4, 5, 6, 8, 10, 12, 15, 20 });
            AddSlider(doc, 1, "Layer Height", 0.5m, 20m, 2m, 1, "mm", new double[] { 1, 1.5, 2, 2.5, 3, 4, 5 });
            AddSpeed(doc, 2, "Speed", 5, 200, 50, new double[] { 10, 25, 30, 50, 80, 100, 150 }, _oldSpeedUnit);
            AddToggle(doc, 10, "Preview", false);
            AddSlider(doc, 15, "First Layer Speed", 0m, 100m, 0m, 0, "mm/s", new double[] { 0, 15, 20, 25, 30, 40 });
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Settings", "S", "Print settings", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var s = new PrintSettings();
            da.GetData(0, ref s.BeadWidth); da.GetData(1, ref s.LayerHeight); da.GetData(2, ref s.Speed);
            da.GetData(3, ref s.Flow); da.GetData(4, ref s.Overlap); da.GetData(5, ref s.MinRadius);
            da.GetData(6, ref s.Resolution); da.GetData(7, ref s.FilamentDiameter);
            da.GetData(8, ref s.MinSpeed); da.GetData(9, ref s.MaxSpeed); da.GetData(10, ref s.Preview);
            // speeds are given in mm/s; the path keeps mm/min (the F of the machine)
            if (SpeedUnits.ToMmPerMin(this, _oldSpeedUnit, ref s.Speed, ref s.MinSpeed, ref s.MaxSpeed)) { }
            if (Params.Input.Count > 11)
            {
                var machine = SlicerIO.Get<MachineProfile>(da, 11);
                if (machine != null) s.Machine = machine.Duplicate();
            }
            if (Params.Input.Count > 12) { da.GetData(12, ref s.Density); if (s.Density <= 0) s.Density = 1.25; }
            if (Params.Input.Count > 13) { da.GetData(13, ref s.FirstLayerHeight); s.FirstLayerHeight = Math.Max(0, s.FirstLayerHeight); }
            if (Params.Input.Count > 15) { double v1 = 0; da.GetData(15, ref v1); s.FirstLayerSpeed = v1 > 0 ? SpeedUnits.ToMmPerMin(this, false, v1) : 0; } // added after speeds became mm/s: always mm/s
            int nozzle = 0, installed = 0;
            bool preset = Params.Input.Count > 14 && da.GetData(14, ref nozzle) && nozzle > 0;
            if (preset) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, Nozzles.Apply(s, nozzle));
            if (Params.Input.Count > 16 && da.GetData(16, ref installed) && installed > 0)
            {
                string note = Nozzles.Install(s, installed);
                if (note != null) AddRuntimeMessage(note.StartsWith("The Nozzle Preset") ? GH_RuntimeMessageLevel.Warning : GH_RuntimeMessageLevel.Remark, note);
            }
            if (preset || installed > 0)
                foreach (var note in Nozzles.Check(s.Nozzle, s.NozzleShape, s.BeadWidth, s.LayerHeight)) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, note);
            if (s.Machine.FilamentDiameter <= 0 && s.FilamentDiameter > 0)
            {
                s.Machine.FilamentDiameter = s.FilamentDiameter;
                s.Machine.Unit = "mm filament";
            }

            if (s.BeadWidth <= 0 || s.LayerHeight <= 0 || s.Speed <= 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Bead width, layer height and speed must be greater than 0.");
                return;
            }
            if (s.LayerHeight > 0.6 * s.BeadWidth)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, Inv.F($"The layer height is {s.LayerHeight / s.BeadWidth * 100:0} % of the bead width. Stay below about half the bead width or the beads bond poorly (the same rule as Easy Slicer)."));
            if (s.FirstLayerHeight > 0 && (s.FirstLayerHeight < 0.5 * s.LayerHeight || s.FirstLayerHeight > 1.5 * s.LayerHeight))
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"The first layer is {s.FirstLayerHeight:0.##} mm, the others {s.LayerHeight:0.##} mm. Stay between half and one and a half layer heights, or the first bead is crushed or does not stick.");
            s.Resolution = Math.Max(0.05, s.Resolution);
            s.MaxSpeed = Math.Max(s.MaxSpeed, s.Speed);
            s.MinSpeed = Math.Min(Math.Max(1, s.MinSpeed), s.Speed);
            Message = (s.Preview ? "Preview" : "Final") + $"\n{s.BeadWidth:0.##} x {s.LayerHeight:0.##} mm, {SpeedUnits.Text(s.Speed)}" + (s.Nozzle > 0 ? $"\nNozzle {s.Nozzle:0.#} mm" : "");
            da.SetData(0, new GH_PrintSettings(s));
        }

        private bool _oldSpeedUnit;
        public override bool Write(GH_IO.Serialization.GH_IWriter writer) { SpeedUnits.Mark(writer, _oldSpeedUnit); return base.Write(writer); }
        public override bool Read(GH_IO.Serialization.GH_IReader reader) { _oldSpeedUnit = SpeedUnits.IsOld(reader); bool ok = base.Read(reader); ResetRows(); return ok; }
        protected override void AppendAdditionalComponentMenuItems(System.Windows.Forms.ToolStripDropDown menu)
        {
            base.AppendAdditionalComponentMenuItems(menu);
            if (_oldSpeedUnit) SpeedUnits.AppendMenu(menu, this, new[] { 2, 8, 9 }, () => { _oldSpeedUnit = false; ResetRows(); });
        }
    }

    // ============================================================== design rules (CEAD and Ginger sheets)
    public class DesignRulesComponent : SlicerComponent
    {
        public DesignRulesComponent()
            : base("Design Rules", "Rules",
                  "Before you model: what the bead width and the nozzle allow. Layer height range, overlap, how thick to model a wall of two beads (Wall Thickness for layers square to it, Wall Thickness 45 for layers crossing it at 45 degrees; CEAD: CO90, CO45), the bead width for a finished wall thickness at 45 degrees (Bead Width 45; CEAD: LW45), corner radius, start and end feature. From the CEAD sheets 'Angled printing (45 deg) design process' and 'Nozzle size and layer width' and the Ginger handbook of the FH Muenster.") { }

        public override Guid ComponentGuid => new Guid("4B8E2C71-9D35-4F0A-B6E2-7C1D9A3F5E08");
        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerDesignRulesIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Bead Width", "W", "Layer width (mm)", GH_ParamAccess.item, 5.0);
            p.AddNumberParameter("Nozzle", "N", "Nozzle diameter (mm). 0 = bead width / 1.5, as CEAD pairs them", GH_ParamAccess.item, 3.0);
            p.AddNumberParameter("Layer Height", "H", "Layer height (mm), to be checked. 0 = not checked", GH_ParamAccess.item, 2.0);
            p.AddNumberParameter("Overlap", "OL", "Overlap of two beads side by side (mm). 0 = the middle of the recommended range (5 to 10 % of the bead width)", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Finish Thickness", "t", "Optional: the wall thickness the finished part needs (mm). Gives the layer width for 45-degree printing", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Milling", "Mill", "Optional: how much is milled away from that wall afterwards (mm). CEAD recommends 5", GH_ParamAccess.item, 0.0);
            p.AddGenericParameter("Settings", "S", "Optional: Print Settings. Then bead width, layer height, nozzle and overlap are taken from them, so Wall Thickness is exactly what Walls prints", GH_ParamAccess.item);
            p[6].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddBooleanParameter("OK", "OK", "True if bead width, nozzle and layer height fit together", GH_ParamAccess.item);
            p.AddTextParameter("Report", "R", "The rules with your numbers", GH_ParamAccess.list);
            p.AddNumberParameter("Wall Thickness", "Wall", "Model a wall of two beads this thick where the layers stand square to it, as in normal flat printing (mm). CEAD calls it CO90: CAD offset at 90 degrees = 2 x bead width - overlap", GH_ParamAccess.item);
            p.AddNumberParameter("Wall Thickness 45", "Wall 45", "Model a wall of two beads this thick where the layers cross it at 45 degrees, as in angled printing (mm). CEAD calls it CO45: CAD offset at 45 degrees = 0.707 x (2 x bead width - overlap)", GH_ParamAccess.item);
            p.AddNumberParameter("Bead Width 45", "Bead 45", "Angled printing: the bead width that gives the Finish Thickness when the layers lean 45 degrees, milling included (mm); 0 without a Finish Thickness. CEAD calls it LW45: layer width at 45 degrees = 1.41 x (finish thickness - milling)", GH_ParamAccess.item);
            p.AddIntervalParameter("Layer Range", "HR", "Layer heights the nozzle allows (mm)", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            double w = 5, n = 3, h = 2, ol = 0, t = 0, mill = 0;
            da.GetData(0, ref w); da.GetData(1, ref n); da.GetData(2, ref h); da.GetData(3, ref ol); da.GetData(4, ref t); da.GetData(5, ref mill);
            var st = Params.Input.Count > 6 ? SlicerIO.Get<PrintSettings>(da, 6) : null;
            if (st != null)
            {
                // the numbers the slicer prints with: overlap there is a share of the bead width
                w = st.BeadWidth; h = st.LayerHeight; if (st.Nozzle > 0) n = st.Nozzle; ol = st.Overlap * st.BeadWidth;
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, Inv.F($"From Print Settings: bead {w:0.##} mm, layer {h:0.##} mm, overlap {st.Overlap * 100:0} % ({ol:0.##} mm)") + (n > 0 ? Inv.F($", nozzle {n:0.#} mm.") : "."));
            }
            if (w <= 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Bead Width must be greater than 0."); return; }
            var r = DesignRules.Evaluate(w, n, h, ol, t, mill);
            if (st == null) r.Report.Add(Inv.F($"Walls prints with the overlap of Print Settings (15 % by default): two walls of {w:0.##} mm are {2 * w - 0.15 * w:0.##} mm thick there. Connect Settings to get the Wall Thickness for exactly what is printed."));
            if (!r.Ok) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, r.Report.Find(l => l.Contains("TOO")) ?? "See Report.");
            Message = $"wall {r.CO90:0.#} / at 45°: {r.CO45:0.#} mm";
            da.SetData(0, r.Ok); da.SetDataList(1, r.Report); da.SetData(2, r.CO90); da.SetData(3, r.CO45); da.SetData(4, r.LW45);
            da.SetData(5, new Interval(r.LayerMin, r.LayerMax));
        }
    }

    // ============================================================== 1b Machine Profile
    public class MachineProfileComponent : SlicerComponent
    {
        public MachineProfileComponent()
            : base("Machine Profile", "Profile",
                  "Describes how your printer wants the extrusion values. Pick a starting point and change the numbers to calibrate it: Factor scales every value, First Layer Factor only the first layer. Connect it to Print Settings. The Weber and Ginger presets use the values of the FH Muenster definition; check them on your machine.") { }

        public override Guid ComponentGuid => new Guid("9F2AB030-5375-43C2-ADEE-84F63E5D8EE6");
        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerMachineIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddIntegerParameter("Preset", "P", "Starting point:\n" + string.Join("\n", MachineProfile.PresetNames.Select((n, i) => i + " = " + n)), GH_ParamAccess.item, 0);
            p.AddNumberParameter("Factor", "Fa", "Multiplies every extrusion value. Empty = value of the preset", GH_ParamAccess.item);
            p.AddNumberParameter("First Layer Factor", "F1", "Multiplies the extrusion of the first layer only (e.g. 1.1 to squash it onto the bed). Empty = value of the preset", GH_ParamAccess.item);
            p.AddNumberParameter("Filament Diameter", "Fil", "0 = E is a volume. >0 = E is the length of filament of this diameter (mm). Empty = value of the preset", GH_ParamAccess.item);
            p.AddIntegerParameter("Cross Section", "CS", "How the bead volume is calculated:\n0 = squashed bead with round sides\n1 = width x height (rectangle). Empty = value of the preset", GH_ParamAccess.item);
            p.AddTextParameter("Name", "N", "Your name for this machine. Empty = name of the preset", GH_ParamAccess.item);
            for (int i = 1; i < 6; i++) p[i].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddValueList(doc, 0, "Machine", MachineProfile.PresetNames);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Machine Profile", "MP", "Machine profile for Print Settings", GH_ParamAccess.item);
            p.AddTextParameter("Info", "I", "What E means for this machine", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            int preset = 0;
            da.GetData(0, ref preset);
            if (preset < 0 || preset >= MachineProfile.PresetNames.Length)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Preset {preset} does not exist. Using 0.");
                preset = 0;
            }
            var m = MachineProfile.Preset(preset);
            double factor = 0, first = 0, fil = 0; int cs = 0; string name = null;
            if (da.GetData(1, ref factor)) m.Factor = factor;
            if (da.GetData(2, ref first)) m.FirstLayerFactor = first;
            if (da.GetData(3, ref fil)) { m.FilamentDiameter = Math.Max(0, fil); m.Unit = m.FilamentDiameter > 0 ? "mm filament" : (m.Unit == "mm filament" ? "mm3" : m.Unit); }
            if (da.GetData(4, ref cs)) m.RectangleSection = cs == 1;
            if (da.GetData(5, ref name) && !string.IsNullOrWhiteSpace(name)) m.Name = name.Trim();
            if (m.Factor <= 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Factor must be greater than 0. A factor of 0 gives no extrusion at all.");
                return;
            }
            if (m.FirstLayerFactor <= 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "First Layer Factor must be greater than 0.");
                return;
            }
            Message = MachineProfile.ShortName(m.Name);
            string section = m.RectangleSection ? "width x height" : "squashed bead (width - height) x height + pi/4 x height2";
            da.SetData(0, new GH_MachineProfile(m));
            da.SetData(1, $"{m.Name}: E = {section} x length x Flow x {m.Factor:0.####}" +
                          (m.FirstLayerFactor != 1 ? $" (first layer x {m.FirstLayerFactor:0.##})" : "") +
                          (m.FilamentDiameter > 0 ? $" / filament area ({m.FilamentDiameter:0.##} mm)" : "") + $", unit: {m.Unit}");
        }
    }

    // ============================================================== 2 Slice
    public class SliceComponent : SlicerComponent
    {
        public SliceComponent()
            : base("Slice", "Slice",
                  "Cuts any geometry (open or closed Breps, surfaces, SubDs, meshes) into layers. Planar by default; set an angle for angled printing (e.g. 45 degrees). Connect a guide surface for non-planar layers or a guide curve for multi-axis printing along a bent axis.") { }

        public override Guid ComponentGuid => new Guid("0EC13A81-79E9-437A-88E4-103796F5B31F");
        public override GH_Exposure Exposure => GH_Exposure.tertiary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerSliceIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Geometry", "G", "Breps, surfaces, extrusions, SubDs or meshes - open or closed", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddPlaneParameter("Plane", "P", "Layer plane. Its normal is the build direction and the tool axis", GH_ParamAccess.item, Plane.WorldXY);
            p.AddNumberParameter("Angle", "A", "Tilts the layers around the plane's X axis (degrees). 45 = 45 degree slicing", GH_ParamAccess.item, 0.0);
            p.AddGenericParameter("Guide", "Gd", "Optional. A surface, Brep or mesh: the layers follow it (non-planar). A curve: the layers stand square to it (multi-axis, for parts that grow along a bent axis). Empty = flat layers.", GH_ParamAccess.item);
            p.AddIntegerParameter("Guide Mode", "GM", "Only with a guide surface:\n0 = Flat bottom, top follows the guide: the first layer lies flat on the bed and the layers bend gradually\n1 = All layers follow the guide: for printing on a curved base or mould\n2 = Follow the part (no guide): leave Guide empty; the layers follow the part's own wall from bottom to top, so overhangs get layers of even thickness. The nozzle stays vertical\n3 = Follow the surface (no guide): leave Guide empty; for closed parts such as a head: rings on the part's surface from the ring it stands on to the crown, under chin and nose as well, closing the top. Use Continuous Path in Spiral mode. The bead height follows the shell law: the vertical gap to the lap below, or where the laps step mostly sideways (crown, under a chin) the sideways step x Skin Thickness / bead width (Continuous Path). The nozzle stays vertical", GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Tool Axis", "TA", "Only with a guide:\n0 = Tool square to the layer (robot)\n1 = Tool stays vertical (3-axis printer)", GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Sacrificial Layers", "SE", "Sacrificial layers before the part's first and after its last layer, milled away afterwards (CEAD recommends about 5 for angled printing). The start feature stands on the bed and gives the first leaning layer a full layer to lie on; flat layers get only the end feature. 0 = none", GH_ParamAccess.item, 0);
            p[1].Optional = true;
            p[4].Optional = true;
        }

        // the settings of Slice are set in the Control Panel (or on Slice itself); nothing docks beside it any more

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddAngle(doc, 3, "Angle", 0, 90, 0);
            AddCount(doc, 7, "Sacrificial Layers", 0, 10, 0);
            AddValueList(doc, 5, "Guide Mode", "Flat bottom, top follows guide", "All layers follow guide", "Follow the part (no guide)", "Follow the surface (no guide)");
            AddValueList(doc, 6, "Tool Axis", "Square to the layer (robot)", "Stays vertical (3-axis)");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers for the path components", GH_ParamAccess.list);
            p.AddCurveParameter("Contours", "C", "Layer contours as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override bool CanRunInBackground => true;

        protected override void SolveInstance(IGH_DataAccess da)
        {
            if (Async.Deliver(da)) return;
            var geoIn = new List<object>();
            if (!da.GetDataList(0, geoIn) || geoIn.Count == 0) return;
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            Plane plane = Plane.WorldXY; double angle = 0;
            da.GetData(2, ref plane); da.GetData(3, ref angle);
            if (Math.Abs(angle) > 1e-9) plane.Rotate(Rhino.RhinoMath.ToRadians(angle), plane.XAxis, plane.Origin);
            IGH_Goo guideGoo = null;
            int guideMode = 0, toolMode = 0;
            da.GetData(4, ref guideGoo); da.GetData(5, ref guideMode); da.GetData(6, ref toolMode);
            int extra = 0; if (Params.Input.Count > 7) da.GetData(7, ref extra);
            // copies for the background: the geometry stays untouched where it came from
            var geo = LARGERslicer.Components.AsyncSolve.Copy(geoIn);
            object guideCopy = guideGoo == null ? null : LARGERslicer.Components.AsyncSolve.Copy(guideGoo);

            Async.Run(da, job =>
            {
                var log = new List<string>();
                var sw = Stopwatch.StartNew();
                double tol = Math.Max(0.01, settings.Preview ? settings.Resolution * 0.25 : settings.Resolution * 0.025);
                // optional guide: surface -> non-planar, curve -> multi-axis
                Warp warp = null;
                if (guideGoo != null)
                {
                    object guide = guideCopy;
                    if (guide is Line gl) guide = new LineCurve(gl);
                    if (guide is Curve gc)
                    {
                        var cw = new CurveWarp(gc, toolMode == 0);
                        if (cw.Valid) warp = cw;
                    }
                    else
                    {
                        Mesh gm = SliceEngine.ToMesh(new[] { guide }, tol, null);
                        if (gm != null)
                        {
                            var sw2 = new SurfaceWarp(gm, guideMode == 0, toolMode == 0);
                            if (sw2.Valid) warp = sw2;
                        }
                    }
                    if (warp == null)
                        job.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "The guide could not be used. Connect a surface, Brep or mesh (non-planar) or a curve (multi-axis). Slicing flat.");
                    else
                    {
                        if (Math.Abs(plane.Normal.Z) < 0.9999 || Math.Abs(angle) > 1e-9)
                            job.AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "With a guide the layers are defined by the guide; Plane and Angle are ignored.");
                        plane = Plane.WorldXY;
                    }
                }

                // a bent layer needs a fine mesh, or long flat faces would stay straight
                bool followPart = guideGoo == null && (guideMode == 2 || guideMode == 3);
                Mesh mesh = SliceEngine.ToMesh(geo, tol, log, warp != null || followPart ? Math.Max(4.0, settings.BeadWidth * 1.5) : 0);
                if (mesh == null)
                {
                    job.AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No usable geometry. Connect Breps, surfaces, SubDs or meshes.");
                    return;
                }
                if (followPart)
                {
                    // non-planar layers from the part itself (meridians), nozzle vertical
                    MeridianWarp mw;
                    if (guideMode == 3)
                    {
                        // Follow the surface: the way along the surface from the bottom ring to the crown
                        var field = new SurfaceField(mesh);
                        mw = new MeridianWarp(mesh, settings.LayerHeight, settings.BeadWidth, field, 240);
                    }
                    else mw = new MeridianWarp(mesh, settings.LayerHeight, settings.BeadWidth);
                    if (mw.Valid)
                    {
                        warp = mw; plane = Plane.WorldXY;
                        log.Add(mw.Summary(settings.BeadWidth)); log.AddRange(mw.Notes);
                        if (mw.ThickMeridians > 0 && guideMode == 2) job.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, mw.Summary(settings.BeadWidth));
                    }
                    else job.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, (guideMode == 3 ? "Follow the surface: " : "Follow the part: ") + mw.Problem + ". Slicing flat.");
                }
                long meshMs = sw.ElapsedMilliseconds;
                var layers = SliceEngine.Slice(mesh, plane, settings.LayerHeight, settings.PointSpacing, log, warp, settings.FirstLayerHeight);
                if (extra > 0 && warp == null)
                {
                    // sacrificial layers before and after the part (CEAD: about 5 for angled printing)
                    int before = layers.Count;
                    layers = StartEndFeature.AddStart(layers, extra, 0.0, log);
                    int startMade = layers.Count - before;
                    layers = StartEndFeature.AddEnd(layers, extra, log);
                    log.Add(startMade > 0
                        ? $"Start and end feature: {startMade} layer(s) in front of the part, standing on the bed, and {extra} on top of its last layer. They are sacrificial: mill them away."
                        : $"End feature: {extra} layer(s) on top of the last one{(Math.Abs(plane.Normal.Z) > 0.999 ? " (flat layers start on the bed and need no start feature)" : "")}. Mill them away.");
                }
                else if (extra > 0) log.Add("Start and end feature: only for flat or angled layers, not with a guide.");
                sw.Stop();

                foreach (var l in log) job.AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);
                if (layers.Count == 0)
                {
                    job.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No layers. Check layer height and plane.");
                    return;
                }

                job.Message = layers.Count + " layers" + (warp is CurveWarp ? "\nmulti-axis" : warp != null ? "\nnon-planar" : "");
                int open = layers.Sum(l => l.Contours.Count(c => !Geo.Closed(c)));
                int total = layers.Sum(l => l.Contours.Count);
                job.SetDataList(0, layers.Select(l => new GH_SliceLayer(l)));
                job.SetDataList(1, layers.SelectMany(l => l.RealContours()).Select(c => new PolylineCurve(c)));
                job.SetData(2, $"{layers.Count} layers{(warp != null ? ", " + warp.Name : "")}, {total} contours ({open} open), meshing {meshMs} ms, slicing {sw.ElapsedMilliseconds - meshMs} ms" +
                              (settings.Preview ? " [preview]" : ""));
            });
        }
    }

    // ============================================================== 2b Walls
    public class WallsComponent : SlicerComponent
    {
        public WallsComponent()
            : base("Walls", "Walls",
                  "Turns the model contour into wall paths. Position decides whether the bead lies inside your geometry (default), is centred on it, or lies outside. Further walls follow at bead spacing (bead width x (1 - overlap)).") { }

        public override Guid ComponentGuid => new Guid("48764F79-F830-4CF8-8F8B-9B2928110004");
        public override GH_Exposure Exposure => GH_Exposure.quarternary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerWallsIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Slice", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddIntegerParameter("Count", "N", "Number of walls", GH_ParamAccess.item, 1);
            p.AddIntegerParameter("Position", "Pos", "Where the bead lies relative to your geometry:\n0 = Inside: the outside of the print is the geometry (path moves half a bead width inward)\n1 = Centred: the geometry is the middle of the print path\n2 = Outside: the inside of the print is the geometry", GH_ParamAccess.item, 0);
            p[1].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddCount(doc, 2, "Walls", 1, 4, 1);
            AddValueList(doc, 3, "Position", "Inside the geometry", "Centred on the geometry", "Outside the geometry");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers with wall paths", GH_ParamAccess.list);
            p.AddCurveParameter("Contours", "C", "Wall paths as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override bool CanRunInBackground => true;

        protected override void SolveInstance(IGH_DataAccess da)
        {
            if (Async.Deliver(da)) return;
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).ToList();
            if (layers.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Slice."); return; }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            int count = 1, position = 0;
            da.GetData(2, ref count); da.GetData(3, ref position);

            // long stacks run in the background (Background row); a change of the inputs stops the old work
            Async.Run(da, job =>
            {
                var log = new List<string>();
                var sw = Stopwatch.StartNew();
                var result = FillEngine.Walls(layers, settings, count, position, log, job.Token, null);
                if (result == null) return; // cancelled: the inputs changed meanwhile
                job.Message = (count == 1 ? "1 wall" : count + " walls") + (position == 1 ? ", centred" : position == 2 ? ", outside" : ", inside");
                sw.Stop();
                foreach (var l in log) job.AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);

                job.SetDataList(0, result.Select(l => new GH_SliceLayer(l)));
                job.SetDataList(1, result.SelectMany(l => l.RealContours()).Select(c => new PolylineCurve(c)));
                job.SetData(2, $"{result.Count} layers, {result.Sum(l => l.Contours.Count)} wall paths, spacing {settings.BeadSpacing:0.##} mm, {sw.ElapsedMilliseconds} ms");
            });
        }
    }

    // ============================================================== 2d Infill Cells
    public class InfillCellsComponent : SlicerComponent
    {
        public InfillCellsComponent()
            : base("Infill Cells", "Cells",
                  "Fills the part with honeycomb or grid cells as part of the one continuous wall line. Every cell is a closed loop; neighbouring loops lie one bead spacing apart and fuse into a double wall. All loops and the wall are joined by short bridges into a single closed line that never crosses itself. Layers with cells are printed flat (Layered), also when Continuous Path is set to Spiral.") { }

        public override Guid ComponentGuid => new Guid("9C6C787F-70B0-4358-9253-5D30EAE46AD4");
        public override GH_Exposure Exposure => GH_Exposure.quarternary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerCellsIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Walls or Bottom Fill", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddIntegerParameter("Pattern", "P", "0 = Honeycomb\n1 = Grid", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Cell Size", "Sz", "Distance between the middles of two neighbouring cells (mm). At least four bead spacings.", GH_ParamAccess.item, 60.0);
            p.AddNumberParameter("Angle", "A", "Turns the pattern (degrees)", GH_ParamAccess.item, 0.0);
            p.AddPointParameter("Origin", "O", "Fixed point of the pattern: the middle of one cell. Move it to shift the whole pattern. The cells stand exactly above each other in all layers. Empty = world origin.", GH_ParamAccess.item);
            p.AddNumberParameter("Stretch", "St", "Stretches the cells along the pattern direction (1 = regular, 2 = twice as long). Turn the direction with Angle.", GH_ParamAccess.item, 1.0);
            p[1].Optional = true; p[5].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddValueList(doc, 2, "Pattern", "Honeycomb", "Grid");
            AddSlider(doc, 3, "Cell Size", 20, 300, 60, 0, "mm");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers with the cells joined into the wall path", GH_ParamAccess.list);
            p.AddCurveParameter("Contours", "C", "Paths as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).ToList();
            if (layers.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Walls or Bottom Fill."); return; }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            int pattern = 0; double size = 60, angle = 0; Point3d origin = Point3d.Unset;
            da.GetData(2, ref pattern); da.GetData(3, ref size); da.GetData(4, ref angle);
            bool hasOrigin = da.GetData(5, ref origin) && origin.IsValid;
            double stretch = 1.0;
            if (Params.Input.Count > 6) da.GetData(6, ref stretch);
            if (size < 4 * settings.BeadSpacing)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, $"Cell Size raised to {4 * settings.BeadSpacing:0.#} mm: a cell needs room for two beads and an opening.");

            var log = new List<string>();
            var sw = Stopwatch.StartNew();
            var result = FillEngine.Cells(layers, settings, pattern, size, angle, hasOrigin ? (Point3d?)origin : null, log, out int cells, stretch);
            sw.Stop();
            foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);
            if (cells == 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No cells fit. Reduce Cell Size or check that the layers have a closed wall.");
            Message = cells == 0 ? "No cells" : (pattern == 1 ? "Grid" : "Honeycomb");
            da.SetDataList(0, result.Select(l => new GH_SliceLayer(l)));
            da.SetDataList(1, result.SelectMany(l => l.RealContours()).Select(c => new PolylineCurve(c)));
            da.SetData(2, $"up to {cells} cells per layer, bead spacing {settings.BeadSpacing:0.##} mm, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== 2e Infill Wave
    public class InfillWaveComponent : SlicerComponent
    {
        public InfillWaveComponent()
            : base("Infill Wave", "Wave",
                  "A single inner line that runs along the wall and dips into the part at regular intervals: as a smooth wave, a truss (straight flanks) or a meander (steep flanks). Every straight side gets a whole number of equal waves, corners stay clear, and the line is part of the one continuous wall path. Wavelength and Depth scale the pattern; on round parts Origin moves it.") { }

        public override Guid ComponentGuid => new Guid("80A0FC23-1A1C-44EA-89C1-EEF889BA2507");
        public override GH_Exposure Exposure => GH_Exposure.quarternary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerWaveIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Walls or Bottom Fill", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddIntegerParameter("Shape", "Sh", "0 = Wave (smooth, no corners)\n1 = Truss (straight flanks, triangles)\n2 = Meander (steep flanks, long contact with the wall)", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Wavelength", "WL", "Distance from crest to crest along the wall (mm). The slicer fits a whole number of waves around the part.", GH_ParamAccess.item, 80.0);
            p.AddNumberParameter("Depth", "D", "How far the line may reach into the part (mm). With Meet this is the limit; 0 = as far as the part allows.", GH_ParamAccess.item, 0.0);
            p.AddPointParameter("Origin", "O", "Round parts only: a crest sits at the wall point nearest to this point. Empty = the right-most side of the part.", GH_ParamAccess.item);
            p.AddBooleanParameter("Meet", "Meet", "True = every dip reaches until it meets something: the dip from the opposite side (in the middle of the part) or the wall of a hole. That is what makes the part stiff.\nFalse = all dips have the same Depth and end freely.", GH_ParamAccess.item, true);
            p[1].Optional = true; p[5].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddValueList(doc, 2, "Shape", "Wave", "Truss", "Meander");
            AddSlider(doc, 3, "Wavelength", 30, 400, 80, 0, "mm");
            AddToggle(doc, 6, "Meet", true);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers with the wave joined into the wall path", GH_ParamAccess.list);
            p.AddCurveParameter("Contours", "C", "Paths as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).ToList();
            if (layers.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Walls or Bottom Fill."); return; }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            int shape = 0; double wavelength = 80, depth = 0; Point3d origin = Point3d.Unset;
            da.GetData(2, ref shape); da.GetData(3, ref wavelength); da.GetData(4, ref depth);
            bool hasOrigin = da.GetData(5, ref origin) && origin.IsValid;
            bool meet = true;
            if (Params.Input.Count > 6) da.GetData(6, ref meet);
            if (!(meet && depth <= 0) && depth < 2 * settings.BeadWidth)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"Depth must be at least {2 * settings.BeadWidth:0.#} mm (two bead widths). The layers pass through without waves.");
                da.SetDataList(0, layers.Select(l => new GH_SliceLayer(l))); // the chain after it keeps working
                return;
            }

            var log = new List<string>();
            var sw = Stopwatch.StartNew();
            var result = FillEngine.Waves(layers, settings, Math.Max(0, Math.Min(2, shape)), wavelength, depth, hasOrigin ? (Point3d?)origin : null, log, out int waves, meet);
            sw.Stop();
            foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);
            if (waves == 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No wave fits. Reduce Depth or Wavelength, or check that the layers have a closed wall.");
            Message = waves == 0 ? "No wave" : (shape == 1 ? "Truss" : shape == 2 ? "Meander" : "Wave");
            da.SetDataList(0, result.Select(l => new GH_SliceLayer(l)));
            da.SetDataList(1, result.SelectMany(l => l.RealContours()).Select(c => new PolylineCurve(c)));
            da.SetData(2, $"up to {waves} waves per layer, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== 2f Infill Sketch
    public class InfillSketchComponent : SlicerComponent
    {
        public InfillSketchComponent()
            : base("Infill Sketch", "Sketch",
                  "Draw your infill. Sketch curves over the part in top view; every curve that runs from wall to wall becomes a rib that follows it, built from two fused beads and joined into the one continuous wall path. Works on every layer the curve crosses, also on tilted and bent layers.") { }

        public override Guid ComponentGuid => new Guid("336FF81A-BFB3-464E-AE8F-61E1D320126F");
        public override GH_Exposure Exposure => GH_Exposure.hidden;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerSketchIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Walls or Bottom Fill", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddCurveParameter("Sketch", "Sk", "Curves drawn in top view (flat, at any height). Each one should cross the part from wall to wall. Keep bends wider than the bead width.", GH_ParamAccess.list);
            p.AddBooleanParameter("Meet", "Meet", "False = one rib along the whole curve\nTrue = two ribs, one from each wall, that meet on the curve; the joint changes sides every layer so the ribs interlock", GH_ParamAccess.item, false);
            p.AddNumberParameter("Stagger", "St", "Meet only: how far the joint moves off the middle, alternating every layer (0-0.35)", GH_ParamAccess.item, 0.15);
            p[1].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddToggle(doc, 3, "Meet", false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers with the sketched ribs joined into the wall path", GH_ParamAccess.list);
            p.AddCurveParameter("Contours", "C", "Paths as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).ToList();
            if (layers.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Walls or Bottom Fill."); return; }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            var curves = new List<Curve>();
            da.GetDataList(2, curves);
            bool meet = false; double stagger = 0.15;
            da.GetData(3, ref meet); da.GetData(4, ref stagger);
            var sketch = curves.Where(c => c != null && c.IsValid).Cast<object>().ToList();
            if (sketch.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Draw curves over the part in top view and connect them to Sketch.");
                da.SetDataList(0, layers.Select(l => new GH_SliceLayer(l)));
                return;
            }
            var log = new List<string>();
            var sw = Stopwatch.StartNew();
            var crossLog = new List<string>();
            sketch = FillEngine.WithoutCrossingSketches(sketch, crossLog);
            foreach (var l in crossLog) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, l);
            var result = FillEngine.Ribs(layers, settings, sketch, 0, 0, meet, stagger, log, out int ribs);
            sw.Stop();
            foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);
            if (ribs == 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No rib could be made. Each curve must be flat (drawn in top view) and cross the part from wall to wall.");
            Message = ribs == 0 ? "No ribs" : sketch.Count + (sketch.Count == 1 ? " curve" : " curves");
            da.SetDataList(0, result.Select(l => new GH_SliceLayer(l)));
            da.SetDataList(1, result.SelectMany(l => l.RealContours()).Select(c => new PolylineCurve(c)));
            da.SetData(2, $"{sketch.Count} sketched curve(s), {ribs} rib(s) in total over {result.Count} layers, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== 2g Infill Chambers
    public class InfillChambersComponent : SlicerComponent
    {
        public InfillChambersComponent()
            : base("Infill Chambers", "Chambers",
                  "A band of closed chambers along the inside of the wall: the classic double wall with webs, as boxes or as a truss with diagonals. Every chamber is a loop, neighbouring loops fuse, and all are joined into the one continuous wall path. The chambers of a layer stand on those of the layer below, also on twisting or tapering parts.") { }

        public override Guid ComponentGuid => new Guid("7BBFAAF9-6748-49F9-A6A3-0549539812DE");
        public override GH_Exposure Exposure => GH_Exposure.quarternary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerChambersIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Walls or Bottom Fill", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddIntegerParameter("Shape", "Sh", "0 = Boxes (webs square to the wall)\n1 = Truss (boxes with alternating diagonals)", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Length", "Len", "Length of a chamber along the wall (mm). Every side gets a whole number of equal chambers.", GH_ParamAccess.item, 70.0);
            p.AddNumberParameter("Depth", "D", "Depth of the band, from the wall inwards (mm). Reduced automatically where the part is too narrow.", GH_ParamAccess.item, 50.0);
            p[1].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddValueList(doc, 2, "Shape", "Boxes", "Truss");
            AddSlider(doc, 3, "Length", 30, 400, 70, 0, "mm");
            AddSlider(doc, 4, "Depth", 20, 300, 50, 0, "mm");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers with the chambers joined into the wall path", GH_ParamAccess.list);
            p.AddCurveParameter("Contours", "C", "Paths as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).ToList();
            if (layers.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Walls or Bottom Fill."); return; }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            int shape = 0; double length = 70, depth = 50;
            da.GetData(2, ref shape); da.GetData(3, ref length); da.GetData(4, ref depth);
            var log = new List<string>();
            var sw = Stopwatch.StartNew();
            var result = FillEngine.Chambers(layers, settings, shape == 1 ? 1 : 0, length, depth, log, out int chambers);
            sw.Stop();
            foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);
            if (chambers == 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "No chamber fits. Reduce Depth or Length, or check that the layers have a closed wall.");
            Message = chambers == 0 ? "No chambers" : (shape == 1 ? "Truss" : "Boxes");
            da.SetDataList(0, result.Select(l => new GH_SliceLayer(l)));
            da.SetDataList(1, result.SelectMany(l => l.RealContours()).Select(c => new PolylineCurve(c)));
            da.SetData(2, $"up to {chambers} chambers per layer, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== 2c Infill Ribs
    public class InfillRibsComponent : SlicerComponent
    {
        public InfillRibsComponent()
            : base("Infill Ribs", "Ribs",
                  "Adds stiffening ribs as part of the continuous path. Each rib is a hairpin whose two legs lie one bead spacing apart and fuse; the tip stops one bead spacing before the opposite wall. Draw curves in top view to say where the ribs run, or let them be distributed evenly.") { }

        public override Guid ComponentGuid => new Guid("044D4817-5A79-47BC-945D-643A38F6CB95");
        public override GH_Exposure Exposure => GH_Exposure.quarternary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerRibsIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Walls or Bottom Fill", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddGenericParameter("Locations", "Loc", "Where ribs go:\nCurve drawn in top view = the rib follows the curve from wall to wall (draw your infill)\nPoint = straight rib at the nearest wall point in every layer\nCurve running upwards = rib where the curve crosses each layer\nPlane = rib where the plane cuts the wall", GH_ParamAccess.list);
            p.AddNumberParameter("Spacing", "Sp", "Additionally distribute ribs evenly along the wall at about this distance (mm). 0 = only the given locations", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Depth", "D", "Rib length (mm). 0 = across to the opposite wall", GH_ParamAccess.item, 0.0);
            p.AddBooleanParameter("Meet", "Meet", "True = two ribs, one from each wall, meet inside the part. False = one rib across", GH_ParamAccess.item, false);
            p.AddNumberParameter("Stagger", "St", "Meet only: how far the joint of the two ribs is moved off the middle, alternating every layer (0-0.35 of the wall distance). The ribs then overlap from layer to layer and lock together", GH_ParamAccess.item, 0.15);
            p[1].Optional = true; p[2].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddSlider(doc, 3, "Spacing", 0, 1000, 0, 0, "mm", new double[] { 0, 100, 150, 200, 300 });
            AddToggle(doc, 5, "Meet", false);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers with ribs spliced into the wall path", GH_ParamAccess.list);
            p.AddCurveParameter("Contours", "C", "Paths as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).ToList();
            if (layers.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Walls or Slice."); return; }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();

            var locGoos = new List<IGH_Goo>();
            da.GetDataList(2, locGoos);
            var locations = new List<object>();
            int unknown = 0;
            foreach (var g in locGoos)
            {
                object o = g?.ScriptVariable();
                if (o is Point3d || o is Point || o is Curve || o is Line || o is Plane) locations.Add(o);
                else if (o is Arc arc) locations.Add(new ArcCurve(arc));
                else if (o is Circle circle) locations.Add(new ArcCurve(circle));
                else if (o != null) unknown++;
            }
            if (unknown > 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"{unknown} location(s) ignored. Use points, curves, lines or planes.");

            double spacing = 0, depth = 0, stagger = 0.15; bool meet = false;
            da.GetData(3, ref spacing); da.GetData(4, ref depth); da.GetData(5, ref meet); da.GetData(6, ref stagger);
            if (locations.Count == 0 && spacing <= 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "No ribs: connect Locations or set Spacing.");

            var log = new List<string>();
            var sw = Stopwatch.StartNew();
            // curves drawn in top view must not cross each other: a printed line cannot run across itself (as Infill Sketch did)
            var crossLog = new List<string>();
            locations = FillEngine.WithoutCrossingSketches(locations, crossLog);
            foreach (var l in crossLog) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, l);
            var result = FillEngine.Ribs(layers, settings, locations, spacing, depth, meet, stagger, log, out int ribs);
            Message = ribs == 0 ? "No ribs" : (meet ? "Meet" : "Across");
            sw.Stop();
            foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);

            da.SetDataList(0, result.Select(l => new GH_SliceLayer(l)));
            da.SetDataList(1, result.SelectMany(l => l.RealContours()).Select(c => new PolylineCurve(c)));
            da.SetData(2, $"{ribs} ribs in {result.Count} layers ({(result.Count > 0 ? (double)ribs / result.Count : 0):0.#} per layer), leg spacing {settings.BeadSpacing:0.##} mm, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== 2d Bottom Fill
    public class BottomFillComponent : SlicerComponent
    {
        public BottomFillComponent()
            : base("Bottom Fill", "Bottom",
                  "Solid layers at the bottom, as part of the continuous path. The fill is one line that never crosses itself; lines lie one bead spacing apart and the wall connects to it with one short step. Top Layers closes the part at the top in the same way.") { }

        public override Guid ComponentGuid => new Guid("A29B6A71-A470-4E16-B257-DF8C32D97ED9");
        public override GH_Exposure Exposure => GH_Exposure.quarternary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerBottomIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Walls", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddIntegerParameter("Count", "N", "Number of solid bottom layers. 0 = no bottom (walls and ribs only). A number as large as the layer count fills the whole part", GH_ParamAccess.item, 1);
            p.AddIntegerParameter("Pattern", "P", "0 = Auto (zigzag where one continuous zigzag fits, otherwise contour)\n1 = Zigzag (parallel lines, turned 90 degrees every layer)\n2 = Contour (follows the wall inward as one line; for curved hulls, openings, narrow arms)", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Angle", "A", "Zigzag direction in the layer plane (degrees)", GH_ParamAccess.item, 0.0);
            p.AddIntegerParameter("Top Layers", "Top", "Number of solid layers that close the part at the top, in the same pattern. 0 = open top", GH_ParamAccess.item, 0);
            p[1].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddCount(doc, 2, "Bottom Layers", 0, 10, 1);
            AddValueList(doc, 3, "Pattern", "Auto", "Zigzag", "Contour (follows the wall)");
            AddCount(doc, 5, "Top Layers", 0, 10, 0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers with bottom fill", GH_ParamAccess.list);
            p.AddCurveParameter("Fill", "F", "Fill lines as curves (for checking)", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).ToList();
            if (layers.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Walls."); return; }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            int count = 1, pattern = 0, top = 0; double angle = 0;
            da.GetData(2, ref count); da.GetData(3, ref pattern); da.GetData(4, ref angle);
            if (Params.Input.Count > 5) da.GetData(5, ref top);

            var log = new List<string>();
            var sw = Stopwatch.StartNew();
            var result = FillEngine.Bottom(layers, settings, Math.Max(0, count), pattern, angle, log, out int filled, Math.Max(0, top));
            Message = count <= 0 && top <= 0 ? "Off" : (pattern == 1 ? "Zigzag" : pattern == 2 ? "Contour" : "Auto") + (top > 0 ? " + top" : "");
            sw.Stop();
            foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);

            var fills = new List<PolylineCurve>();
            int pieces = 0;
            foreach (var l in result)
            {
                if (l.ContourRoles == null) continue;
                for (int c = 0; c < l.Contours.Count; c++)
                    if (l.ContourRoles[c] == PathRole.Bottom) { fills.Add(new PolylineCurve(l.Contours[c])); pieces++; }
            }
            da.SetDataList(0, result.Select(l => new GH_SliceLayer(l)));
            da.SetDataList(1, fills);
            da.SetData(2, $"{filled} solid layer(s) filled with {pieces} continuous line(s), line spacing {settings.BeadSpacing:0.##} mm, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== 3 Continuous Path
    public class ContinuousPathComponent : SlicerComponent
    {
        public ContinuousPathComponent()
            : base("Continuous Path", "ContPath",
                  "Joins all layers into one print path without stops. Spiral = vase mode, no seam. Layered = flat layers that climb to the next layer over a ramp at one fixed seam; open contours are printed back and forth.") { }

        public override Guid ComponentGuid => new Guid("9D15FB9C-67D1-4DC8-A98B-962362497525");
        public override GH_Exposure Exposure => GH_Exposure.quinary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerPathIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Layers", "L", "Layers from Slice", GH_ParamAccess.list);
            p.AddGenericParameter("Settings", "S", "Print Settings", GH_ParamAccess.item);
            p.AddIntegerParameter("Mode", "M", "1 = Layered (default): every layer is flat, the path changes layer over a short ramp at one fixed place\n0 = Spiral (vase mode): the path climbs all the time. Only for single walls without infill - layers with ribs, cells or a bottom are always printed flat", GH_ParamAccess.item, 1);
            p.AddGeometryParameter("Seam", "Seam", "Optional point or curve: where the seam is. Every layer starts at the place on its contour nearest to it. Without it the seam stays where the first layer started", GH_ParamAccess.item);
            p.AddNumberParameter("Seam Gap", "Gap", "Layered only: the gap at the seam in mm. Every layer ends this far before its own start, so the end never runs into the beginning; the path crosses the gap on a short incline up to the next layer, at the same place on every layer. 0 = one bead width (default). Longer = softer seam, but more of the layer is inclined", GH_ParamAccess.item, 0.0);
            p.AddBooleanParameter("Bridge", "Bg", "True (default) = a contour that lies inside another (inner shell, the wall of an opening) is joined to it by a bridge of two lines one bead spacing apart, at the same place on every layer, so they stack into a rib: one line without travel moves, as in 45-degree printing of double shells. False = the nozzle moves between them without extrusion", GH_ParamAccess.item, true);
            p.AddIntegerParameter("Seam Mode", "Sm", "Layered only: where the seam goes\n0 = Fixed point (default): at the Seam point, or where the first layer starts\n1 = Inner corner: in an inner corner of the outer wall, where it shows least and milling does not run over it (no inner corner: the sharpest outer corner)\n2 = Sharpest corner: the sharpest corner of the outer wall\nThe corner is followed from layer to layer, at most half a bead to the side. A Seam point picks which corner", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Min Layer Time", "Tmin", "Shortest time a layer may take (s). A layer that would be done sooner is printed slower, so the layer below can cool: F stays constant within the layer and never goes below Min Speed. 0 = off (default). About 60 s suits many large pellet prints", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Max Volume Rate", "Qmax", "Most the extruder can deliver (mm3/s). Moves that would ask for more run slower, never below Min Speed. 0 = off (default). The Ginger gives about 330 mm3/s", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Short Lap Time", "Tshort", "Minimum time for short laps (s), as the printed head of 2024: laps shorter than min + 0.7464 x (max - min) of all lap lengths get this time, the longer ones Min Layer Time, with a change over 5 laps between them. Small laps (neck, crown) then cool longer than wide ones. 0 = Min Layer Time for all (default). The head: Min Layer Time 35 s, Short Lap Time 40 s", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Skin Thickness", "Skin", "Non-planar only (Guide Mode Follow the part / Follow the surface): thickness of the skin in mm where the laps step mostly sideways instead of up (the crown, the shelf under a chin). The bead height is the vertical gap to the lap below (a shell of one bead width gains bead width x gap per lap, however far the lap leans), or, where that is less, the sideways step x Skin Thickness / bead width. 0 = the layer height (default); never below 0.4 x layer height", GH_ParamAccess.item, 0.0);
            p[1].Optional = true; p[3].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddToggle(doc, 5, "Bridge", true);
            AddValueListAt(doc, 2, "Mode", 1, "Spiral (vase, single wall only)", "Layered (flat layers)");
            AddValueList(doc, 6, "Seam", "Fixed point", "Inner corner", "Sharpest corner");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Continuous print path", GH_ParamAccess.item);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override bool CanRunInBackground => true;

        protected override void SolveInstance(IGH_DataAccess da)
        {
            if (Async.Deliver(da)) return;
            var goos = new List<IGH_Goo>();
            if (!da.GetDataList(0, goos)) return;
            var layers = goos.OfType<GH_SliceLayer>().Select(g => g.Value).Where(l => l != null).OrderBy(l => l.Index).ToList();
            if (layers.Count == 0)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect the Layers output of Slice.");
                return;
            }
            var settings = SlicerIO.Get<PrintSettings>(da, 1) ?? new PrintSettings();
            int mode = 0; double ramp = 0; bool alternate = false;
            da.GetData(2, ref mode); da.GetData(4, ref ramp);
            IGH_GeometricGoo seamGoo = null; GeometryBase seam = null;
            if (da.GetData(3, ref seamGoo) && seamGoo != null)
            {
                object sv = seamGoo.ScriptVariable();
                if (sv is Point3d pt) seam = new Point(pt); else seam = (sv as GeometryBase)?.Duplicate();
            }
            bool bridge = true; if (Params.Input.Count > 5) da.GetData(5, ref bridge);
            int seamMode = 0; if (Params.Input.Count > 6) da.GetData(6, ref seamMode);
            double minTime = 0, maxRate = 0;
            if (Params.Input.Count > 8) { da.GetData(7, ref minTime); da.GetData(8, ref maxRate); }
            double shortTime = 0; if (Params.Input.Count > 9) da.GetData(9, ref shortTime);
            double skin = 0; if (Params.Input.Count > 10) da.GetData(10, ref skin);

            Async.Run(da, job =>
            {
                var log = new List<string>();
                var sw = Stopwatch.StartNew();
                if (minTime > 0 || maxRate > 0 || shortTime > 0 || skin > 0)
                {
                    // the limits travel with the path, so every machine output (G-code, DXR, robot) uses them
                    settings = settings.Duplicate();
                    settings.MinLayerTime = Math.Max(0, minTime); settings.MaxVolumeRate = Math.Max(0, maxRate);
                    settings.ShortLapTime = Math.Max(0, shortTime);
                    settings.SkinThickness = Math.Max(0, skin);
                }
                var tp = PathEngine.Build(layers, settings, mode == 0 ? ContinuousMode.Spiral : ContinuousMode.Layered, seam, ramp, alternate, log, bridge, (SeamMode)Math.Max(0, Math.Min(2, seamMode)));
                sw.Stop();
                // slivers left out are a note, not a problem: they are where a layer just touches the part
                foreach (var l in log) job.AddRuntimeMessage(l.Contains("(slivers") || l.Contains("bridge(s) join") || l.StartsWith("Seam:") || l.StartsWith("Bead height by the") ? GH_RuntimeMessageLevel.Remark : GH_RuntimeMessageLevel.Warning, l);
                if (tp.Count < 2) { job.AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Empty path."); return; }

                int travels = tp.Roles.Count(r => r == PathRole.Travel);
                bool spiral = mode == 0 && !log.Any(l => l.StartsWith("Spiral needs"));
                job.Message = spiral ? "Spiral" : "Layered";
                job.SetData(0, new GH_Toolpath(tp));
                job.SetData(1, $"{tp.Count} points, {tp.Length() / 1000.0:0.00} m, {travels} travel move(s), {sw.ElapsedMilliseconds} ms");
            });
        }
    }

    // ============================================================== 4 Round Corners
    public class RoundCornersComponent : SlicerComponent
    {
        public RoundCornersComponent()
            : base("Round Corners", "Round",
                  "Rounds every corner of the path with an arc that leaves and rejoins the path tangentially. Zigzag turns and rib tips become half circles. Skipped while Preview is on in the Print Settings.") { }

        public override Guid ComponentGuid => new Guid("602A12F1-F59C-4403-8CBE-D2E54491A9B7");
        public override GH_Exposure Exposure => GH_Exposure.quinary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerRoundIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Print path", GH_ParamAccess.item);
            p.AddNumberParameter("Min Radius", "R", "Corner radius for walls (mm). 0 = value from the Print Settings (Min Radius there; not set = half the bead width, the Ginger handbook asks for at least half the nozzle)", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Rib Radius", "Rr", "Corner radius where ribs and fill leave the wall (mm). 0 = bead spacing. Larger = softer, wider rib foot", GH_ParamAccess.item, 0.0);
        }

        // the radius actually used when Min Radius is 0 (from the Print Settings), for the row
        private double _autoRadius = -1;

        protected override void CreateAutoInputs(GH_Document doc)
        {
            var row = AddSlider(doc, 1, "Min Radius", 0, 20, 0, 1, "mm", new[] { 0.0, 1, 1.5, 2, 2.5, 3, 4, 5, 8 });
            // 0 = from the Print Settings: the row says which radius that is
            if (row != null) row.ZeroText = () => _autoRadius > 0 ? Inv.F($"auto {_autoRadius:0.##} mm") : "auto (half the bead)";
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Rounded print path", GH_ParamAccess.item);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null) return;
            double r = 0, rr = 0; da.GetData(1, ref r); da.GetData(2, ref rr);
            if (r <= 0) { r = tp.Settings.EffectiveMinRadius; _autoRadius = r; }

            if (tp.Settings.Preview)
            {
                da.SetData(0, new GH_Toolpath(tp));
                da.SetData(1, "Preview: corners not rounded");
                Message = "Preview: off";
                return;
            }
            var sw = Stopwatch.StartNew();
            var log = new List<string>();
            var rounded = PathEngine.Round(tp, r, rr, out int corners, out int tooSharp, log);
            foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, l);
            sw.Stop();
            Message = $"R{r:0.#}";
            da.SetData(0, new GH_Toolpath(rounded));
            if (tooSharp > 0)
                AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, $"{tooSharp} wall corner(s) have too little room for R{r:0.##} (another corner is too close); they got the largest arc that fits.");
            da.SetData(1, $"{corners} corner(s) rounded, {tooSharp} with a smaller radius than R{r:0.##}, {rounded.Count} points, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== 4b Start and End
    public class StartEndComponent : SlicerComponent
    {
        public StartEndComponent()
            : base("Start and End", "StartEnd",
                  "Adds a skirt before the part, a brim against its first layer if you want one, and an exit move after it. The skirt is always printed first and runs on into the outer wall as one continuous bead; the exit moves the nozzle off the part before it stops, so no drop is left on it.") { }

        public override Guid ComponentGuid => new Guid("33D81FBE-3B35-431E-A621-D0944C613D7F");
        public override GH_Exposure Exposure => GH_Exposure.quinary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerStartEndIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Print path", GH_ParamAccess.item);
            p.AddIntegerParameter("Skirt Loops", "Sk", "Loops around the first layer before the part starts. 0 = no skirt", GH_ParamAccess.item, 1);
            p.AddNumberParameter("Skirt Distance", "Sd", "Distance between skirt and part (mm). 0 = three bead widths", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Exit Length", "Ex", "After the last point: move sideways off the part by this length (mm). 0 = none", GH_ParamAccess.item, 50.0);
            p.AddNumberParameter("Exit Lift", "Lift", "Then lift the nozzle by this height (mm)", GH_ParamAccess.item, 20.0);
            p.AddCurveParameter("Exit Curve", "Crv", "Optional: your own exit path. Replaces Exit Length and Exit Lift", GH_ParamAccess.item);
            p.AddNumberParameter("Exit Flow", "Fl", "Flow factor on the exit move. 0 = no extrusion, 1 = full extrusion", GH_ParamAccess.item, 0.0);
            p.AddIntegerParameter("Brim", "Br", "Beads that lie right against the first layer and widen its foot, so the part holds on to the bed:\n0 = none\n1 = outside\n2 = inside (only where the first layer is open inside)\n3 = both sides\nThe brim is part of the one continuous line: outside it runs into the wall, inside it is printed when the first layer is finished", GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Brim Loops", "Bl", "Number of brim beads on each side", GH_ParamAccess.item, 3);
            p[5].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddCount(doc, 1, "Skirt Loops", 0, 5, 1);
            AddCount(doc, 8, "Brim Loops", 1, 6, 3);
            AddValueList(doc, 7, "Brim", "None", "Outside", "Inside", "Both sides");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Print path with skirt and exit", GH_ParamAccess.item);
            p.AddTextParameter("Info", "I", "Statistics", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null || tp.Count < 2) return;
            int loops = 1; double dist = 0, exit = 50, lift = 20, flow = 0; Curve crv = null;
            da.GetData(1, ref loops); da.GetData(2, ref dist); da.GetData(3, ref exit); da.GetData(4, ref lift);
            da.GetData(5, ref crv); da.GetData(6, ref flow);
            int brim = 0, brimLoops = 3;
            da.GetData(7, ref brim); da.GetData(8, ref brimLoops);
            brim = Math.Max(0, Math.Min(3, brim));

            var log = new List<string>();
            var result = LeadEngine.StartEnd(tp, Math.Max(0, loops), dist, Math.Max(0, brimLoops), brim, Math.Max(0, exit), Math.Max(0, lift), crv, flow, log);
            // "Note: ..." is worth knowing, no problem: grey
            foreach (var l in log) AddRuntimeMessage(l.StartsWith("Note: ") ? GH_RuntimeMessageLevel.Remark : GH_RuntimeMessageLevel.Warning, l);
            int skirt = result.Roles.Count(r => r == PathRole.Skirt);
            Message = (loops > 0 ? "Skirt" : "No skirt") + (brim > 0 && brimLoops > 0 ? " + brim" : "") + (crv != null ? " + curve exit" : (exit > 0 || lift > 0 ? " + exit" : ""));
            da.SetData(0, new GH_Toolpath(result));
            da.SetData(1, $"{skirt} skirt and brim points, {result.Count} points in all ({tp.Count} before; points closer than {Math.Max(0.5, 0.2 * tp.Settings.BeadWidth):0.#} mm to the one before are left out), path now {result.Length() / 1000.0:0.00} m");
        }
    }

    // ============================================================== 5b Path Check
    public class PathCheckComponent : SlicerComponent
    {
        public PathCheckComponent()
            : base("Path Check", "Check",
                  "Checks whether the path can be printed. Main test: every bead must lie on the bead below. The path is the middle of the bead, so it may sit at most half a bead width beside the layer below. Points further out are shown; they would hang in the air.") { }

        public override Guid ComponentGuid => new Guid("8D9D06FF-B358-4D10-AAB8-6531B0F20E1E");
        public override GH_Exposure Exposure => GH_Exposure.senary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerCheckIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Print path", GH_ParamAccess.item);
            p.AddNumberParameter("Max Offset", "Max", "Largest allowed sideways offset to the layer below (mm). 0 = half the bead width", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Min Layer Time", "Tmin", "Shortest time a layer may take (s), so the layer below has cooled enough to carry the next one. A layer printed faster lands on soft material: overhangs sag and the part warps. 0 = the Min Layer Time of Continuous Path, or off (the report still lists the times). About 60 s suits many large pellet prints", GH_ParamAccess.item, 0.0);
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddSlider(doc, 2, "Min Layer Time", 0, 300, 0, 0, "s", new double[] { 0, 30, 60, 90, 120, 180 });
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddBooleanParameter("OK", "OK", "True if nothing stands in the way of printing", GH_ParamAccess.item);
            p.AddTextParameter("Report", "R", "What was checked and what was found", GH_ParamAccess.list);
            p.AddPointParameter("Unsupported", "U", "Path points that clearly do not lie on the layer below (more than 1.5 x the allowed offset). Smaller overshoots are counted in the report and visible in Offset", GH_ParamAccess.list);
            p.AddNumberParameter("Offset", "Off", "Sideways offset to the layer below for every path point (mm). Use it to colour the path", GH_ParamAccess.list);
            p.AddPointParameter("Crossings", "X", "Places where the path crosses itself within a layer, a bead is laid where a bead already is (double material), or a travel goes through the print. Should be empty", GH_ParamAccess.list);
            p.AddNumberParameter("Layer Times", "Lt", "Time of every layer at the print speed (s), from the first layer up", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null || tp.Count < 2) return;
            double max = 0; da.GetData(1, ref max);
            double minTime = 0; if (Params.Input.Count > 2) da.GetData(2, ref minTime);
            var r = LeadEngine.Check(tp, max, Math.Max(0, minTime));
            Message = r.Ok ? "OK" : "Check!";
            if (!r.Ok) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, r.Report.FirstOrDefault(l => l.StartsWith("CROSSES") || l.StartsWith("NOT") || l.StartsWith("Bead shape:") || l.StartsWith("Speed"))
                ?? r.Report.FirstOrDefault(l => l.Length > 0 && char.IsUpper(l[0]) && l.Split(' ')[0].ToUpperInvariant() == l.Split(' ')[0] && l.Split(' ')[0].Length > 2)
                ?? "The path is not printable: read Report.");
            // too short layers and an extruder over its limit: the path can be printed, but say it
            foreach (var l in r.Report.Where(l => l.StartsWith("LAYER TIME") || l.StartsWith("VOLUME RATE"))) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, l);
            foreach (var l in Nozzles.CheckPath(tp)) { AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, l); r.Report.Add(l); }
            da.SetData(0, r.Ok);
            da.SetDataList(1, r.Report);
            da.SetDataList(2, r.Unsupported);
            da.SetDataList(3, r.Offsets);
            da.SetDataList(4, r.Crossings.Concat(r.DoubleAt));
            if (Params.Output.Count > 5) da.SetDataList(5, r.LayerTimes);
        }
    }

    // ============================================================== print bed
    /// <summary>The print bed, drawn in the viewport, and a check that every path lies on it.</summary>
    public class PrintBedComponent : SlicerComponent
    {
        private double _x = 1000, _y = 1000, _z = 1000;
        private bool _fits = true;

        public PrintBedComponent()
            : base("Print Bed", "Bed",
                  "Shows the print bed of your machine in the Rhino viewport, with a grid every 100 mm and the origin in the front left corner, and checks that every connected path lies on it: no negative coordinates, nothing beyond the edge, nothing higher than the machine. Place your part on the bed before slicing.") { }

        public override Guid ComponentGuid => new Guid("6E2B8C13-47A9-4D5F-9B30-C1D8E7A45F92");
        public override GH_Exposure Exposure => GH_Exposure.secondary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerBedIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddNumberParameter("Size X", "X", "Width of the bed (mm)", GH_ParamAccess.item, 1000.0);
            p.AddNumberParameter("Size Y", "Y", "Depth of the bed (mm)", GH_ParamAccess.item, 1000.0);
            p.AddNumberParameter("Height", "Z", "Largest print height of the machine (mm)", GH_ParamAccess.item, 1000.0);
            p.AddGenericParameter("Toolpath", "T", "Optional. The finished paths: they are checked against the bed", GH_ParamAccess.list);
            p[3].Optional = true;
            p[3].DataMapping = GH_DataMapping.Flatten; // all paths are checked together, however they come in
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddCurveParameter("Bed", "B", "Outline of the bed", GH_ParamAccess.item);
            p.AddBooleanParameter("OK", "OK", "True if every path lies on the bed and below the height", GH_ParamAccess.item);
            p.AddTextParameter("Info", "I", "Size of the bed, and how much room the paths leave to its edges", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            double x = 1000, y = 1000, z = 1000;
            da.GetData(0, ref x); da.GetData(1, ref y); da.GetData(2, ref z);
            if (x <= 0 || y <= 0 || z <= 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Size X, Size Y and Height must be greater than 0."); return; }
            _x = x; _y = y; _z = z; _fits = true;
            var info = new List<string> { $"Bed {x:0} x {y:0} mm, height {z:0} mm, origin in the front left corner." };
            var raw = new List<object>(); da.GetDataList(3, raw);
            var box = BoundingBox.Empty; int paths = 0;
            foreach (var o in raw)
            {
                Toolpath tp = (o as GH_Toolpath)?.Value ?? (o as Grasshopper.Kernel.Types.GH_ObjectWrapper)?.Value as Toolpath;
                if (tp == null || tp.Count < 2) continue;
                paths++;
                foreach (var q in tp.Points) box.Union(q);
            }
            if (paths > 0)
            {
                const double tol = 0.01;
                var problems = new List<string>();
                if (box.Min.X < -tol || box.Min.Y < -tol) problems.Add($"runs to X {box.Min.X:0}, Y {box.Min.Y:0}: negative coordinates are off the bed. Move the part onto the positive side of the origin");
                if (box.Max.X > x + tol || box.Max.Y > y + tol) problems.Add($"runs to X {box.Max.X:0}, Y {box.Max.Y:0}: beyond the bed of {x:0} x {y:0} mm");
                if (box.Min.Z < -tol) problems.Add($"goes down to Z {box.Min.Z:0.0}: below the bed");
                if (box.Max.Z > z + tol) problems.Add($"is {box.Max.Z:0} mm high: more than the {z:0} mm of the machine");
                _fits = problems.Count == 0;
                if (_fits)
                {
                    double room = Math.Min(Math.Min(box.Min.X, box.Min.Y), Math.Min(x - box.Max.X, y - box.Max.Y));
                    info.Add($"{paths} path(s) fit: X {box.Min.X:0}..{box.Max.X:0}, Y {box.Min.Y:0}..{box.Max.Y:0}, up to Z {box.Max.Z:0}. Smallest distance to the edge of the bed (skirt included): {room:0} mm.");
                }
                else foreach (var pr in problems) { info.Add("DOES NOT FIT: the path " + pr + "."); AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "The path " + pr + "."); }
                Message = _fits ? "Fits" : "Does not fit";
            }
            else { info.Add("Connect the finished paths to Toolpath to check that they lie on the bed."); Message = $"{x:0} x {y:0}"; }
            da.SetData(0, new Rectangle3d(Plane.WorldXY, x, y).ToNurbsCurve());
            da.SetData(1, _fits);
            da.SetDataList(2, info);
        }

        public override BoundingBox ClippingBox => new BoundingBox(new Point3d(-60, -60, 0), new Point3d(_x + 60, _y + 60, 1));

        public override void DrawViewportMeshes(IGH_PreviewArgs args)
        {
            if (Hidden || Locked) return;
            var plate = new Mesh();
            plate.Vertices.Add(0, 0, -0.2); plate.Vertices.Add(_x, 0, -0.2); plate.Vertices.Add(_x, _y, -0.2); plate.Vertices.Add(0, _y, -0.2);
            plate.Faces.AddFace(0, 1, 2, 3); plate.Normals.ComputeNormals();
            var colour = _fits ? System.Drawing.Color.FromArgb(214, 218, 224) : System.Drawing.Color.FromArgb(240, 200, 196);
            args.Display.DrawMeshShaded(plate, new Rhino.Display.DisplayMaterial(colour, 0.35));
        }

        public override void DrawViewportWires(IGH_PreviewArgs args)
        {
            if (Hidden || Locked) return;
            var fine = System.Drawing.Color.FromArgb(150, 158, 170);
            var edge = _fits ? System.Drawing.Color.FromArgb(70, 80, 96) : System.Drawing.Color.FromArgb(200, 50, 40);
            for (double gx = 100; gx < _x - 1e-6; gx += 100) args.Display.DrawLine(new Point3d(gx, 0, 0), new Point3d(gx, _y, 0), fine, 1);
            for (double gy = 100; gy < _y - 1e-6; gy += 100) args.Display.DrawLine(new Point3d(0, gy, 0), new Point3d(_x, gy, 0), fine, 1);
            args.Display.DrawPolyline(new[] { new Point3d(0, 0, 0), new Point3d(_x, 0, 0), new Point3d(_x, _y, 0), new Point3d(0, _y, 0), new Point3d(0, 0, 0) }, edge, 2);
            // the origin: X red, Y green, as in Rhino
            double a = Math.Min(80, 0.12 * Math.Min(_x, _y));
            args.Display.DrawArrow(new Line(Point3d.Origin, new Point3d(a, 0, 0)), System.Drawing.Color.FromArgb(215, 60, 50));
            args.Display.DrawArrow(new Line(Point3d.Origin, new Point3d(0, a, 0)), System.Drawing.Color.FromArgb(50, 160, 70));
        }
    }

    // ============================================================== 5 Extrusion and Speed
    public class ExtrusionSpeedComponent : SlicerComponent
    {
        public ExtrusionSpeedComponent()
            : base("Extrusion and Speed", "E+F",
                  "Calculates extrusion and speed for every move from the local layer height and bead width. Outputs points, tool planes, E and F ready for the DXR/GCode components.") { }

        public override Guid ComponentGuid => new Guid("273EE2E4-32D8-4874-B0F5-47F32A4D5E1F");
        public override GH_Exposure Exposure => GH_Exposure.septenary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerExtrusionIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Print path", GH_ParamAccess.item);
            p.AddIntegerParameter("Compensation", "C", "How a changing layer height is handled:\n0 = Flow: speed stays constant, extrusion follows the height\n1 = Speed: extruder output stays constant, thin layers are printed faster", GH_ParamAccess.item, 0);
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddValueList(doc, 1, "Compensation", "Flow follows height", "Speed follows height");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddCurveParameter("Path", "P", "Print path as polyline", GH_ParamAccess.item);
            p.AddPointParameter("Points", "Pt", "Path points", GH_ParamAccess.list);
            p.AddPlaneParameter("Planes", "Pl", "Tool planes: Z = tool axis, X = travel direction", GH_ParamAccess.list);
            p.AddNumberParameter("Extrusion", "E", "Extrusion for the move that ends at each point (mm3, or mm filament)", GH_ParamAccess.list);
            p.AddNumberParameter("Feed", "F", "Feed F for the machine, in mm/min (mm/s x 60), for the move that ends at each point", GH_ParamAccess.list);
            p.AddNumberParameter("Layer Height", "H", "Local layer height at each point (mm)", GH_ParamAccess.list);
            p.AddIntegerParameter("Layer", "L", "Layer index of each point", GH_ParamAccess.list);
            p.AddTextParameter("Role", "Role", "Wall, Bottom, Infill, Support, Seam or Travel", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Length, volume and print time", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null || tp.Count < 2) return;
            int mode = 0; da.GetData(1, ref mode);

            var r = PathEngine.Process(tp, mode == 1);
            Message = $"{r.Minutes:0} min";
            da.SetData(0, new PolylineCurve(tp.Points));
            da.SetDataList(1, tp.Points);
            da.SetDataList(2, r.Frames);
            da.SetDataList(3, r.Extrusion);
            da.SetDataList(4, r.Speed);
            da.SetDataList(5, tp.Heights);
            da.SetDataList(6, tp.Layers);
            da.SetDataList(7, tp.Roles.Select(x => x.ToString()));
            string unit = tp.Settings.Machine != null ? tp.Settings.Machine.Unit : (tp.Settings.FilamentDiameter > 0 ? "mm filament" : "mm3");
            da.SetData(8, $"Path {r.Length / 1000.0:0.00} m (printing {r.PrintLength / 1000.0:0.00} m), " +
                          $"volume {r.Volume / 1000.0:0.0} cm3, time {r.Minutes:0.0} min, E in {unit}");
        }
    }

    // ============================================================== 6 Desktop Test Print
    public class DesktopTestPrintComponent : SlicerComponent
    {
        public DesktopTestPrintComponent()
            : base("Desktop Test Print", "Desktop",
                  "Scaled-down G-code of the same toolpath for a small filament printer (Bambu Lab, Prusa, Creality, Elegoo and other Marlin or Klipper machines). Path, bead width and layer height shrink by the same factor, so you can check the line pattern, seams and overhangs on the desk before the large print. It checks the path, not the material: cooling and sagging of a pellet extruder do not scale. Start and end code are generic; compare them with your printer before the first run.") { }

        public override Guid ComponentGuid => new Guid("960F3310-1853-4750-A622-E2FBFD8DBE5D");
        public override GH_Exposure Exposure => GH_Exposure.septenary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerDesktopIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Toolpath from Start and End (or Round Corners)", GH_ParamAccess.item);
            p.AddIntegerParameter("Printer", "P", "Bed size:\n" + string.Join("\n", DesktopPrinter.Presets.Select((x, i) => i + " = " + x.Name)), GH_ParamAccess.item, 0);
            p.AddNumberParameter("Scale", "Sc", "Scale of the test print (0.1 = one tenth). 0 = automatic: the bead becomes 1.2 x the nozzle diameter", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("Nozzle", "Nz", "Nozzle diameter of the desktop printer (mm)", GH_ParamAccess.item, 0.4);
            p.AddNumberParameter("Filament Diameter", "Fil", "Filament diameter (mm)", GH_ParamAccess.item, 1.75);
            p.AddNumberParameter("Nozzle Temperature", "Tn", "Degrees C", GH_ParamAccess.item, 215.0);
            p.AddNumberParameter("Bed Temperature", "Tb", "Degrees C", GH_ParamAccess.item, 60.0);
            p.AddNumberParameter("Speed", "V", "Print speed (mm/s). The first layer runs at half of it", GH_ParamAccess.item, 40.0);
            p.AddNumberParameter("Flow", "Fl", "Extrusion multiplier (1 = calculated amount)", GH_ParamAccess.item, 1.0);
            p.AddTextParameter("File", "File", "Optional. File or folder. Empty = the Desktop, with a name made of TEST, date and time and the Name: TEST_2611051216_Test Object.gcode", GH_ParamAccess.item);
            p.AddBooleanParameter("Save", "Save", "True = write the file (to the Desktop if File is empty)", GH_ParamAccess.item, false);
            p.AddTextParameter("Name", "N", "Name of the part, for the file name", GH_ParamAccess.item, "Print");
            p[9].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddButton(doc, 10, "Save G-code");
            AddValueList(doc, 1, "Printer", DesktopPrinter.Presets.Select(x => x.Name).ToArray());
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("G-code", "G", "G-code lines", GH_ParamAccess.list);
            p.AddCurveParameter("Path", "P", "The scaled path as it lies on the printer bed", GH_ParamAccess.item);
            p.AddTextParameter("Info", "I", "Size, bead, filament and time", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null || tp.Count < 2) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a Toolpath."); return; }
            int printer = 0; double scale = 0, nozzle = 0.4, filament = 1.75, tn = 215, tb = 60, speed = 40, flow = 1; string file = null; bool save = false;
            da.GetData(1, ref printer); da.GetData(2, ref scale); da.GetData(3, ref nozzle); da.GetData(4, ref filament);
            da.GetData(5, ref tn); da.GetData(6, ref tb); da.GetData(7, ref speed); da.GetData(8, ref flow); da.GetData(9, ref file); da.GetData(10, ref save);
            if (nozzle <= 0 || filament <= 0 || flow <= 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Nozzle, Filament and Flow must be greater than 0."); return; }
            printer = Math.Max(0, Math.Min(DesktopPrinter.Presets.Length - 1, printer));

            var r = DesktopGCode.Build(tp, DesktopPrinter.Presets[printer], scale, nozzle, filament, tn, tb, speed, flow);
            foreach (var wmsg in r.Warnings) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, wmsg);
            Message = "1 : " + (1.0 / (scale > 0 ? scale : r.SuggestedScale)).ToString("0.#");
            if (save)
            {
                try { AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Saved " + Save(file, OutputFile.Name("TEST", TestName(da), r.Grams, r.Minutes, ".gcode"), r.Lines)); }
                catch (Exception ex) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Could not write the file: " + ex.Message); }
            }
            da.SetDataList(0, r.Lines);
            if (r.Preview.Count > 1) da.SetData(1, new PolylineCurve(r.Preview));
            da.SetData(2, r.Info);
        }

        private string TestName(IGH_DataAccess da)
        {
            string part = "Print";
            if (Params.Input.Count > 11) da.GetData(11, ref part);
            return part;
        }
    }
    // ============================================================== easy slicer
    /// <summary>The whole chain in one component, for the first print and for simple parts.</summary>
    public class EasySlicerComponent : SlicerComponent
    {
        private bool _oldSpeedUnit;
        public override bool Write(GH_IO.Serialization.GH_IWriter writer) { SpeedUnits.Mark(writer, _oldSpeedUnit); return base.Write(writer); }
        public override bool Read(GH_IO.Serialization.GH_IReader reader) { _oldSpeedUnit = SpeedUnits.IsOld(reader); bool ok = base.Read(reader); ResetRows(); return ok; }
        protected override void AppendAdditionalComponentMenuItems(System.Windows.Forms.ToolStripDropDown menu)
        {
            base.AppendAdditionalComponentMenuItems(menu);
            if (_oldSpeedUnit) SpeedUnits.AppendMenu(menu, this, new[] { 3 }, () => { _oldSpeedUnit = false; ResetRows(); });
        }

        public EasySlicerComponent()
            : base("Easy Slicer", "Easy",
                  "Model in, checked print path out: slices, builds walls, bottom and infill, joins everything into one continuous line, rounds the corners, adds skirt and exit and checks the result. Uses settings that suit most prints. For every option use the single components (Slice, Walls, Infill ..., Continuous Path) - they do the same steps one by one.") { }

        public override Guid ComponentGuid => new Guid("2A7F9D41-8C35-4E60-B1A9-7D3E5F2C8B46");
        public override GH_Exposure Exposure => GH_Exposure.primary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerEasyIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Geometry", "G", "Your part: Breps, surfaces, SubDs or meshes, standing on the XY plane", GH_ParamAccess.list);
            p.AddNumberParameter("Bead Width", "W", "Width of one printed bead (mm). Every dimension follows from it", GH_ParamAccess.item, 5.0);
            p.AddNumberParameter("Layer Height", "H", "Layer height (mm): a third to a half of the bead width", GH_ParamAccess.item, 2.0);
            p.AddNumberParameter("Speed", "V", "Print speed, in mm/s, the same for every move (50 mm/s = F3000 in G-code)", GH_ParamAccess.item, 50.0);
            p.AddIntegerParameter("Profile Preset", "MP", "Machine profile (how the machine wants the extrusion values):\n" + string.Join("\n", MachineProfile.PresetNames.Select((n, i) => i + " = " + n)), GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Walls", "N", "Number of walls", GH_ParamAccess.item, 1);
            p.AddIntegerParameter("Bottom Layers", "B", "Solid layers at the bottom. 0 = open (hulls, vases)", GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Infill", "I", string.Join("\n", EasySlicer.Infills.Select((n, i) => i + " = " + n)), GH_ParamAccess.item, 0);
            p.AddNumberParameter("Infill Size", "Sz", "Rib distance, wavelength or cell size (mm). 0 = chosen from the bead width", GH_ParamAccess.item, 0.0);
            p.AddBooleanParameter("Spiral", "Sp", "Vase mode: the path climbs all the time. Only for walls without infill and bottom", GH_ParamAccess.item, false);
            p.AddIntegerParameter("Brim", "Br", "Three beads right against the first layer, so the part holds on to the bed:\n0 = none\n1 = outside\n2 = inside\n3 = both sides", GH_ParamAccess.item, 0);
            p.AddNumberParameter("First Layer Height", "H1", "Height of the first layer (mm): the nozzle runs this high above the bed. 0 = the layer height", GH_ParamAccess.item, 0.0);
            p.AddIntegerParameter("Nozzle Preset", "Nz", "The nozzle that is screwed in; it sets bead width and layer height. 0 = own values from Bead Width and Layer Height:\n" + string.Join("\n", Nozzles.Names.Select((n, i) => i + " = " + n)), GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Solid Pattern", "SP", "Pattern of the bottom and top layers:\n0 = auto\n1 = zigzag\n2 = contour (rings along the wall)", GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Top Layers", "T", "Solid layers that close the top of the part. They need something to lie on: infill (ribs, cells, waves) below them, or a top that narrows slowly", GH_ParamAccess.item, 0);
            p.AddNumberParameter("Angle", "A", "Slice angle in degrees: 0 = flat layers, 45 = layers leaning 45 degrees (robot or tilted bed)", GH_ParamAccess.item, 0.0);
            p.AddIntegerParameter("Sacrificial Layers", "SE", "Sacrificial layers before the first and after the last layer, milled away later (about 5 when printing at an angle)", GH_ParamAccess.item, 0);
            p.AddIntegerParameter("Wall Position", "WP", "Where the walls lie:\n0 = inside the geometry\n1 = centred on it\n2 = outside", GH_ParamAccess.item, 0);
            p.AddBooleanParameter("Bridge", "Bg", "Join contours that lie inside others (openings, inner shells) to them, so the line never stops", GH_ParamAccess.item, true);
            p.AddIntegerParameter("Installed Nozzle", "IN", "The nozzle that is installed on the machine now. It does not change bead width or layer height; it warns when the bead does not suit it, and solid fills lay no bead narrower than it where they close gaps:\n" + string.Join("\n", Nozzles.InstalledNames.Select((n, i) => i + " = " + n)), GH_ParamAccess.item, 0);
            p[0].Optional = true; // an empty input shows "Connect your part" instead of a collect error
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddSpeed(doc, 3, "Speed", 5, 200, 50, new double[] { 10, 25, 30, 50, 80, 100, 150 }, _oldSpeedUnit);
            AddCount(doc, 5, "Walls", 1, 4, 1);
            AddCount(doc, 6, "Bottom Layers", 0, 10, 0);
            AddToggle(doc, 9, "Spiral", false);
            AddSlider(doc, 11, "First Layer", 0, 10, 0, 1, "mm", new double[] { 0, 1, 2, 3, 4, 5 });
            AddSlider(doc, 1, "Bead Width", 2, 20, 5, 1, "mm", new double[] { 3, 4, 5, 6, 8, 10, 12, 15, 20 });
            AddSlider(doc, 2, "Layer Height", 0.5m, 10, 2, 1, "mm", new double[] { 1, 1.5, 2, 2.5, 3, 4, 5 });
            AddValueList(doc, 4, "Machine Profile", MachineProfile.PresetNames);
            AddValueList(doc, 7, "Infill", EasySlicer.Infills);
            AddValueList(doc, 10, "Brim", "None", "Outside", "Inside", "Both sides");
            AddValueList(doc, 12, "Nozzle", Nozzles.Names);
            AddValueList(doc, 13, "Solid Pattern", "Auto", "Zigzag", "Contour (follows the wall)");
            AddCount(doc, 14, "Top Layers", 0, 10, 0);
            AddAngle(doc, 15, "Angle", 0, 90, 0);
            AddCount(doc, 16, "Sacrificial Layers", 0, 10, 0);
            AddValueList(doc, 17, "Wall Position", "Inside the geometry", "Centred on the geometry", "Outside the geometry");
            AddToggle(doc, 18, "Bridge", true);
            AddValueList(doc, 19, "Installed Nozzle", Nozzles.InstalledNames);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "The finished path: connect to Ginger G-code, Robot Program, Desktop Test Print or Extrusion and Speed", GH_ParamAccess.item);
            p.AddCurveParameter("Path", "P", "The path as a curve", GH_ParamAccess.item);
            p.AddBooleanParameter("OK", "OK", "True if the path can be printed", GH_ParamAccess.item);
            p.AddTextParameter("Report", "R", "What was done, what the check found and what to do about it", GH_ParamAccess.list);
            p.AddGenericParameter("Layers", "L", "The layers with walls and infill, for the single components", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var geo = new List<object>();
            if (!da.GetDataList(0, geo) || geo.Count == 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Connect your part to Geometry: a Brep, surface, SubD or mesh that stands on the XY plane."); Message = "Connect a part"; return; }
            double w = 5, h = 2, f = 50, size = 0; int machine = 0, walls = 1, bottom = 0, infill = 0; bool spiral = false;
            da.GetData(1, ref w); da.GetData(2, ref h); da.GetData(3, ref f); da.GetData(4, ref machine); da.GetData(5, ref walls);
            da.GetData(6, ref bottom); da.GetData(7, ref infill); da.GetData(8, ref size); da.GetData(9, ref spiral);
            int brim = 0; da.GetData(10, ref brim); brim = Math.Max(0, Math.Min(3, brim));
            if (w <= 0 || h <= 0 || f <= 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Bead Width, Layer Height and Speed must be greater than 0."); return; }
            if (h > 0.6 * w) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"The layer height is {h / w * 100:0} % of the bead width. Stay below half the bead width or the beads bond poorly.");
            machine = Math.Max(0, Math.Min(MachineProfile.PresetNames.Length - 1, machine));
            double h1 = 0; if (Params.Input.Count > 11) da.GetData(11, ref h1);
            f = SpeedUnits.ToMmPerMin(this, _oldSpeedUnit, f);
            var st = new PrintSettings { BeadWidth = w, LayerHeight = h, FirstLayerHeight = Math.Max(0, h1), Speed = f, Machine = MachineProfile.Preset(machine) };
            int nozzle = 0, solidPattern = 0, top = 0, extra = 0, wallPos = 0; double angle = 0; bool bridge = true;
            if (Params.Input.Count > 12) da.GetData(12, ref nozzle);
            if (Params.Input.Count > 13) da.GetData(13, ref solidPattern);
            if (Params.Input.Count > 14) da.GetData(14, ref top);
            if (Params.Input.Count > 15) da.GetData(15, ref angle);
            if (Params.Input.Count > 16) da.GetData(16, ref extra);
            if (Params.Input.Count > 17) da.GetData(17, ref wallPos);
            if (Params.Input.Count > 18) da.GetData(18, ref bridge);
            string nozzleNote = Nozzles.Apply(st, nozzle);
            int installedNozzle = 0;
            if (Params.Input.Count > 19) da.GetData(19, ref installedNozzle);
            string installNote = Nozzles.Install(st, installedNozzle);
            if (installNote != null) nozzleNote = nozzleNote == null ? installNote : nozzleNote + " " + installNote;
            if (nozzleNote != null) foreach (var note in Nozzles.Check(st.Nozzle, st.NozzleShape, st.BeadWidth, st.LayerHeight)) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, note);

            var log = new List<string>();
            Mesh mesh = SliceEngine.ToMesh(geo, Math.Max(0.01, st.Resolution * 0.025), log);
            if (mesh == null) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "No usable geometry. Connect Breps, surfaces, SubDs or meshes."); return; }
            var plane = Plane.WorldXY;
            if (Math.Abs(angle) > 1e-9) plane.Rotate(Rhino.RhinoMath.ToRadians(angle), plane.XAxis, plane.Origin);
            var layers = SliceEngine.Slice(mesh, plane, st.LayerHeight, st.PointSpacing, log, null, st.FirstLayerHeight);
            if (extra > 0 && layers.Count > 0)
            {
                layers = StartEndFeature.AddStart(layers, extra, 0.0, log);
                layers = StartEndFeature.AddEnd(layers, extra, log);
                log.Add($"Start and end feature: {extra} sacrificial layer(s) before and after the part. Mill them away.");
            }
            var r = EasySlicer.Run(layers, st, new EasySlicer.Options { Walls = walls, BottomLayers = Math.Max(0, bottom), Infill = infill, InfillSize = size, Spiral = spiral, BrimSide = brim,
                BottomPattern = solidPattern, TopLayers = Math.Max(0, top), WallPosition = wallPos, Bridge = bridge });
            if (nozzleNote != null) r.Notes.Insert(0, nozzleNote);
            if (Math.Abs(angle) > 1e-9) r.Notes.Add($"Layers lean {angle:0.#} degrees: print with a robot (Robot Program) or a tilted bed. Weber: the first beads very slowly (about 10 mm/s) with much more material, set the static tilt and the automatic nozzle offset on the machine.");

            var report = new List<string>();
            report.Add("DONE: " + string.Join(" > ", r.Steps));
            if (r.Check != null) report.AddRange(r.Check.Report);
            foreach (var note in r.Notes.Concat(log).Distinct()) report.Add("Note: " + note);
            if (r.Path == null || r.Path.Count < 2)
            {
                AddRuntimeMessage(GH_RuntimeMessageLevel.Error, r.Notes.FirstOrDefault() ?? "No print path could be made.");
                Message = "No path";
                da.SetData(2, false); da.SetDataList(3, report);
                return;
            }
            if (!r.Check.Ok) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "The check found something: read Report. " + (r.Check.Report.FirstOrDefault(l => l.StartsWith("NOT") || l.StartsWith("CROSS")) ?? ""));
            report.Add(r.Ok ? "NEXT: connect Toolpath to Ginger G-code, Robot Program or Desktop Test Print." : "NEXT: fix what the check reports, then connect Toolpath to an output component.");
            Message = r.Ok ? "Printable" : "Read the report";
            da.SetData(0, new GH_Toolpath(r.Path));
            da.SetData(1, new PolylineCurve(r.Path.Points));
            da.SetData(2, r.Ok);
            da.SetDataList(3, report);
            da.SetDataList(4, r.Layers.Select(l => new GH_SliceLayer(l)));
        }
    }

    // ============================================================== machine output
    public class GingerGCodeComponent : SlicerComponent
    {
        public GingerGCodeComponent()
            : base("Ginger G-code", "Ginger",
                  "Writes the toolpath as G-code for the Ginger One, in full size: the start and end sequence of the Ginger quick start guide, absolute positions, relative extrusion, one constant feedrate. Use Machine Profile with the Ginger preset so the E values fit the pellet extruder.") { }

        public override Guid ComponentGuid => new Guid("3B1D6C52-9E0A-4F37-8C1B-5D2A7E9F4A10");
        public override GH_Exposure Exposure => GH_Exposure.hidden;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerGingerIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Toolpath from Start and End", GH_ParamAccess.item);
            p.AddTextParameter("File", "File", "Optional. File or folder. Empty = the Desktop, with a name made of GIN, date and time, the Name, weight and print time: GIN_2611051216_Test Object_2668g_53min.gcode", GH_ParamAccess.item);
            p.AddBooleanParameter("Save", "Save", "True = write the file (to the Desktop if File is empty)", GH_ParamAccess.item, false);
            p.AddTextParameter("Name", "N", "Name of the part, for the file name", GH_ParamAccess.item, "Print");
            p[1].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddButton(doc, 2, "Save G-code");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("G-code", "G", "G-code lines", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Layers, length, extrusion and time", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null || tp.Count < 2) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a Toolpath."); return; }
            string file = null, part = "Print"; bool save = false;
            da.GetData(1, ref file); da.GetData(2, ref save);
            if (Params.Input.Count > 3) da.GetData(3, ref part);
            var r = GingerGCode.Build(tp);
            foreach (var wmsg in r.Warnings) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, wmsg);
            if (save)
            {
                try { AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Saved " + Save(file, OutputFile.Name("GIN", part, tp, ".gcode"), r.Lines)); }
                catch (Exception ex) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Could not write the file: " + ex.Message); }
            }
            Message = r.Lines.Count + " lines";
            da.SetDataList(0, r.Lines);
            da.SetData(1, r.Info);
        }
    }

    public class MachineComponent : SlicerComponent
    {
        public MachineComponent()
            : base("Machine", "Machine",
                  "A machine that prints from G-code: its start code, end code, layer code, how it wants the extrusion, and how it looks in 3D. The Ginger One is built in. Add your own machine in one of two ways: put a .machine text file into Documents/LARGER/Machines (it then appears in the list of every new Machine component; a .3dm of the same name next to it is its 3D model), or type its codes into the inputs here, connect its 3D model and set Save once. Connect the result to Machine G-code. The Weber DXR on the robot is not a G-code machine: it has its own components on the Robot tab.") { }

        public override Guid ComponentGuid => new Guid("7C4E19A2-5B36-4D8F-A0C7-2E9B6F13D584");
        public override GH_Exposure Exposure => GH_Exposure.septenary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerGantryIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddIntegerParameter("Machine", "M", "Which machine (manufacturer \u00B7 machine):\n" + string.Join("\n", MachineDefinition.BuiltIn().Select((m, i) => i + " = " + m.Title)) + "\nthen your own machines from Documents/LARGER/Machines, in the order of their file names", GH_ParamAccess.item, 0);
            p.AddTextParameter("File", "File", "Optional. A .machine file anywhere on the computer: used instead of the list", GH_ParamAccess.item);
            p.AddTextParameter("Name", "N", "Optional. Name of your own machine: everything you do not set below is taken from the machine chosen above", GH_ParamAccess.item);
            p.AddTextParameter("Start Code", "Start", "Optional. Your start code, one line per item", GH_ParamAccess.list);
            p.AddTextParameter("Layer Code", "Layer", "Optional. Code at every layer change. {layer} is replaced by the number of the layer, {z} by its height", GH_ParamAccess.list);
            p.AddTextParameter("End Code", "End", "Optional. Your end code, one line per item", GH_ParamAccess.list);
            p.AddNumberParameter("Extrusion Factor", "Ef", "Optional. E = bead width x layer height x length x flow x this factor. Print a test wall, weigh it and correct the factor until the weight is right", GH_ParamAccess.item);
            p.AddNumberParameter("Filament Diameter", "Fil", "Optional. 0 = E is a volume (pellet extruder). Larger = E is the length of filament of this diameter (mm)", GH_ParamAccess.item);
            p.AddBooleanParameter("Save", "Save", "True = write this machine as a .machine file into Documents/LARGER/Machines, so it is in the list next time and you can pass it on", GH_ParamAccess.item, false);
            p.AddGenericParameter("Model", "3D", "Optional. Your machine in 3D for the preview (frame, bed, gantry: meshes, Breps or surfaces), drawn in the machine's coordinates: its 0, 0, 0 is the origin. Save writes it next to the .machine file as a .3dm of the same name. Empty = the model of the machine chosen above, or its bed", GH_ParamAccess.list);
            p.AddTextParameter("Material", "Mat", "Optional. The material, written where the codes say {material} (Ginger One (Klipper): START_PRINT MATERIAL=...). Empty = the machine's own (PLA)", GH_ParamAccess.item);
            p.AddNumberParameter("Bed Temperature", "Bed", "Optional. Bed temperature in degrees C, written where the codes say {bed}. Empty = the machine's own (90)", GH_ParamAccess.item);
            p.AddIntegerParameter("Kind", "K", "How the machine moves, which decides what it can print and how Printer Simulation moves its model: 0 = as the machine chosen above, 1 = gantry, 2 = bed slinger (the bed moves in Y), 3 = delta, 4 = belt printer (45 degrees), 5 = robot", GH_ParamAccess.item, 0);
            for (int i = 1; i <= 7; i++) p[i].Optional = true;
            p[9].Optional = true; p[10].Optional = true; p[11].Optional = true; p[12].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddButton(doc, 8, "Save machine");
            AddValueList(doc, 0, "Machine", MachineDefinition.All().Select(m => m.Title).ToArray());
            _choice.Attach(Choice(0));
            AddValueList(doc, 12, "Kind", "as the machine", "Gantry", "Bed slinger", "Delta", "Belt 45", "Robot");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddGenericParameter("Machine", "M", "The machine: connect to Machine G-code", GH_ParamAccess.item);
            p.AddTextParameter("Definition", "Def", "The machine as text, the way it is stored in a .machine file", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Where the machine comes from and what it does", GH_ParamAccess.item);
            p.AddMeshParameter("Model", "3D", "The machine in 3D as the preview shows it: its own model, or its bed", GH_ParamAccess.list);
            p.HideParameter(3); // drawn by the component in its own colour
        }

        // the machine chosen in the row, by name: new files in the folder move the numbers of the list
        private readonly NamedChoice _choice = new NamedChoice();
        public override bool Write(GH_IO.Serialization.GH_IWriter writer) { _choice.Write(writer); return base.Write(writer); }
        public override bool Read(GH_IO.Serialization.GH_IReader reader) { _choice.Read(reader); return base.Read(reader); }

        private readonly LARGERslicer.Components.MachinePreview _preview = new LARGERslicer.Components.MachinePreview();
        protected override void BeforeSolveInstance() { _preview.Clear(); base.BeforeSolveInstance(); }
        public override BoundingBox ClippingBox => _preview.Box(base.ClippingBox);
        public override void DrawViewportMeshes(IGH_PreviewArgs args)
        {
            base.DrawViewportMeshes(args);
            if (!Hidden) _preview.Draw(args);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            int index = 0; string file = null, name = null; double factor = 0, filament = -1; bool save = false;
            var start = new List<string>(); var layer = new List<string>(); var end = new List<string>();
            da.GetData(0, ref index); da.GetData(1, ref file); da.GetData(2, ref name);
            bool hasStart = da.GetDataList(3, start), hasLayer = da.GetDataList(4, layer), hasEnd = da.GetDataList(5, end);
            bool hasFactor = da.GetData(6, ref factor), hasFilament = da.GetData(7, ref filament);
            da.GetData(8, ref save);
            var modelIn = new List<IGH_Goo>();
            List<Mesh> ownModel = null;
            if (Params.Input.Count > 9 && da.GetDataList(9, modelIn) && modelIn.Count > 0)
            {
                var mesh = SliceEngine.ToMesh(modelIn.Select(g => g.ScriptVariable()), 0.5, null);
                if (mesh != null) ownModel = new List<Mesh> { MachineLook.Prepare(mesh) };
                else AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Model: connect meshes, Breps, surfaces or SubDs.");
            }

            var log = new List<string>();
            MachineDefinition m;
            if (!string.IsNullOrWhiteSpace(file))
            {
                string path = file.Trim().Trim('"');
                if (path.StartsWith("~")) path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + path.Substring(1);
                m = MachineDefinition.Load(path, out string error);
                if (m == null) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "The machine file could not be read: " + error); return; }
            }
            else
            {
                var all = MachineDefinition.All(log);
                foreach (var l in log) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Machine file left out. " + l);
                index = _choice.Resolve(this, 0, index, all.Select(a => a.Title).ToArray(), "machine", "Documents/LARGER/Machines");
                if (index < 0 || index >= all.Count) { AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, $"There are {all.Count} machines (0 to {all.Count - 1}); using the first."); index = 0; }
                m = all[index].Duplicate();
            }
            bool own = !string.IsNullOrWhiteSpace(name) || hasStart || hasLayer || hasEnd || hasFactor || hasFilament;
            if (!string.IsNullOrWhiteSpace(name)) { m.Name = name.Trim(); m.Prefix = OutputFile.Clean(m.Name).Replace(" ", "").ToUpperInvariant(); if (m.Prefix.Length > 4) m.Prefix = m.Prefix.Substring(0, 4); }
            if (hasStart) m.Start = start.SelectMany(t => (t ?? "").Replace("\r", "").Split('\n')).ToList();
            if (hasLayer) m.Layer = layer.SelectMany(t => (t ?? "").Replace("\r", "").Split('\n')).ToList();
            if (hasEnd) m.End = end.SelectMany(t => (t ?? "").Replace("\r", "").Split('\n')).ToList();
            if (hasFactor) { if (factor <= 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "The extrusion factor must be greater than 0."); return; } m.Profile.Factor = factor; }
            if (hasFilament && filament >= 0) m.Profile.FilamentDiameter = filament;
            string material = null; double bedTemp = 0;
            if (Params.Input.Count > 10 && da.GetData(10, ref material) && !string.IsNullOrWhiteSpace(material)) m.Material = material.Trim();
            if (Params.Input.Count > 11 && da.GetData(11, ref bedTemp)) m.BedTemperature = bedTemp;
            int kind = 0;
            if (Params.Input.Count > 12 && da.GetData(12, ref kind) && kind >= 1 && kind <= MachineKinds.All.Length) { m.Kind = MachineKinds.All[kind - 1]; own = true; }
            m.Profile.Name = m.Name;
            if (own) m.Source = "made here";
            if (own && string.IsNullOrWhiteSpace(name)) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Give your machine a Name, so its files and its entry in the list are not called " + m.Name + ".");
            if (m.Start.Count == 0) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "The machine has no start code: the G-code begins with the first move.");
            if (save)
            {
                if (MachineDefinition.BuiltIn().Any(b => string.Equals(b.Name, m.Name, StringComparison.OrdinalIgnoreCase))) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "Not saved: " + m.Name + " is built in. Give your machine a Name of its own.");
                else
                {
                    try { string path = m.Save(ownModel); m.Source = path; AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Saved " + path + (string.IsNullOrWhiteSpace(m.Model) ? "" : " with its 3D model " + System.IO.Path.GetFileName(m.Model)) + ". New Machine components show it in their list."); }
                    catch (Exception ex) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Could not write the machine file: " + ex.Message); }
                }
            }
            Message = m.Name;
            string note = null;
            List<Mesh> preview;
            if (ownModel != null) { preview = ownModel; foreach (var om in ownModel) _preview.Add(om, System.Drawing.Color.FromArgb(120, 124, 132)); }
            else
            {
                var parts = m.PreviewParts(out note);
                preview = parts.Select(pp => pp.Mesh).ToList();
                foreach (var pp in parts) _preview.Add(pp.Mesh, pp.Color);
            }
            if (ownModel == null && note != null) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, note);
            if (Params.Output.Count > 3) da.SetDataList(3, preview);
            da.SetData(0, new GH_ObjectWrapper(m));
            da.SetDataList(1, m.ToText());
            da.SetData(2, $"{m.Name} ({m.Source}), {MachineKinds.Label(m.Kind, m.BeltAngle)}: prints {MachineKinds.Can(m.Kind)}. {m.Start.Count} lines of start code, {m.Layer.Count} per layer, {m.End.Count} of end code, {m.Profile}, {m.Material}, bed {m.BedTemperature:0} C.{(m.AfterLayer.Count > 0 ? " After layer " + string.Join(", ", m.AfterLayer.Keys) + ": " + string.Join(" / ", m.AfterLayer.Values.Select(v => string.Join(" ", v))) + "." : "")}{(string.IsNullOrWhiteSpace(m.Note) ? "" : " " + m.Note)} 3D: {(ownModel != null ? "your model" : !string.IsNullOrWhiteSpace(m.Model) ? System.IO.Path.GetFileName(m.Model) : !string.IsNullOrWhiteSpace(m.BuiltInModel) ? m.BuiltInModel + " (built in: layers Frame, Bed, Z, Y, X; play it with Printer Simulation)" : m.BedX > 0 ? $"bed {m.BedX:0} x {m.BedY:0} mm" : "none")}. Your own machines: {MachineDefinition.Folder}");
        }
    }

    public class MachineGCodeComponent : SlicerComponent
    {
        public MachineGCodeComponent()
            : base("Machine G-code", "G-code",
                  "Writes the toolpath as G-code for the machine you connect: its start code, absolute positions, relative extrusion scaled the way the machine wants it, one constant feedrate that is written on every line and never 0, its layer code at every layer change, its end code. For the Ginger One this gives the same file as Ginger G-code.") { }

        public override Guid ComponentGuid => new Guid("A91F3D07-6E42-4B5C-8D19-4C7A0B2E63F5");
        public override GH_Exposure Exposure => GH_Exposure.septenary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerMachineGCodeIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Toolpath from Start and End", GH_ParamAccess.item);
            p.AddGenericParameter("Machine", "M", "The machine, from the Machine component. Empty = Ginger One", GH_ParamAccess.item);
            p.AddTextParameter("Name", "N", "Name of the part, for the file name", GH_ParamAccess.item, "Print");
            p.AddTextParameter("File", "File", "Optional. File or folder. Empty = the Desktop, with a name made of the machine's letters, date and time, the Name, weight and print time", GH_ParamAccess.item);
            p.AddBooleanParameter("Save", "Save", "True = write the file (to the Desktop if File is empty)", GH_ParamAccess.item, false);
            p[1].Optional = true; p[3].Optional = true;
        }

        protected override void CreateAutoInputs(GH_Document doc)
        {
            AddButton(doc, 4, "Save G-code");
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("G-code", "G", "G-code lines", GH_ParamAccess.list);
            p.AddTextParameter("Info", "I", "Layers, length, extrusion, time and weight", GH_ParamAccess.item);
            p.AddTextParameter("File Name", "Fn", "The name the file gets on the Desktop", GH_ParamAccess.item);
            p.AddMeshParameter("Model", "3D", "The machine in 3D with the nozzle at the start of the path (Ginger One built in). Play the whole print with Printer Simulation", GH_ParamAccess.list);
            p.AddGenericParameter("Simulation", "Sim", "The print with its machine and the times of the G-code: connect to Printer Simulation to play it (as Program of Robot Program goes to Robot Simulation)", GH_ParamAccess.item);
            p.HideParameter(3); // drawn by the component in the colours of the model
        }

        private readonly LARGERslicer.Components.MachinePreview _preview = new LARGERslicer.Components.MachinePreview();
        protected override void BeforeSolveInstance() { _preview.Clear(); base.BeforeSolveInstance(); }
        public override BoundingBox ClippingBox => _preview.Box(base.ClippingBox);
        public override void DrawViewportMeshes(IGH_PreviewArgs args)
        {
            base.DrawViewportMeshes(args);
            if (!Hidden) _preview.Draw(args);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null || tp.Count < 2) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a Toolpath."); return; }
            var machine = SlicerIO.Get<MachineDefinition>(da, 1) ?? MachineDefinition.GingerOne();
            string part = "Print", file = null; bool save = false;
            da.GetData(2, ref part); da.GetData(3, ref file); da.GetData(4, ref save);
            var r = MachineGCode.Build(tp, machine, out PrinterRun run);
            // what the kind of machine cannot print is an error (angled layers on a gantry); the G-code is written all the same
            foreach (var wmsg in r.Warnings) AddRuntimeMessage(wmsg.StartsWith("NOT PRINTABLE") ? GH_RuntimeMessageLevel.Error : GH_RuntimeMessageLevel.Warning, wmsg);
            foreach (var note in r.Notes) AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, note);
            if (Params.Output.Count > 4 && run != null) da.SetData(4, new GH_ObjectWrapper(run));
            // with a Printer Simulation connected, that one shows the machine
            bool simulated = Params.Output.Count > 4 && Params.Output[4].Recipients.Count > 0;
            var named = tp.Duplicate(); named.Settings = tp.Settings.Duplicate(); named.Settings.Machine = machine.Profile.Duplicate();
            string fileName = OutputFile.Name(machine.Prefix, part, named, machine.Extension);
            if (save)
            {
                try { AddRuntimeMessage(GH_RuntimeMessageLevel.Remark, "Saved " + Save(file, fileName, r.Lines)); }
                catch (Exception ex) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Could not write the file: " + ex.Message); }
            }
            Message = machine.Name;
            da.SetDataList(0, r.Lines);
            da.SetData(1, r.Info);
            da.SetData(2, fileName);
            if (Params.Output.Count > 3)
            {
                var printer = machine.Printer(out _);
                if (printer != null)
                {
                    var posed = printer.Pose(tp.Points[0], machine.Kind, out _);
                    if (!simulated) foreach (var pp in posed) _preview.Add(pp.Mesh, pp.Color);
                    da.SetDataList(3, posed.Select(pp => pp.Mesh));
                }
            }

        }
    }

    public class ToolpathToRobotLinesComponent : SlicerComponent
    {
        public ToolpathToRobotLinesComponent()
            : base("Toolpath to Robot Lines", "PTP",
                  "Writes the toolpath as robot moves for the DXR Generator: one PTP line per point, with the matching extrusion and speed. The tool orientation A, B, C is the same for every point: use it for flat layers with a vertical tool and check it against your robot cell before the first run. With the Robots plug-in, take its program instead.") { }

        public override Guid ComponentGuid => new Guid("7C4E9A21-63B8-4D15-A0F2-1E8B5C7D3F92");
        public override GH_Exposure Exposure => GH_Exposure.septenary;
        protected override System.Drawing.Bitmap Icon => IconHelper.Load("SlicerRobotLinesIcon.png", this);

        protected override void RegisterInputParams(GH_InputParamManager p)
        {
            p.AddGenericParameter("Toolpath", "T", "Toolpath from Start and End", GH_ParamAccess.item);
            p.AddNumberParameter("A", "A", "Tool orientation A in degrees (rotation about Z), as your robot cell expects it for a vertical tool", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("B", "B", "Tool orientation B in degrees (rotation about Y)", GH_ParamAccess.item, 0.0);
            p.AddNumberParameter("C", "C", "Tool orientation C in degrees (rotation about X)", GH_ParamAccess.item, 0.0);
        }

        protected override void RegisterOutputParams(GH_OutputParamManager p)
        {
            p.AddTextParameter("Robot Path", "Path", "One PTP line per path point: connect to Robot Path of the DXR Generator", GH_ParamAccess.list);
            p.AddNumberParameter("Extrusion", "E", "Extrusion per line, plus one closing value (the DXR Generator drops the last value)", GH_ParamAccess.list);
            p.AddNumberParameter("Feed", "F", "Feed F for the machine, in mm/min (mm/s x 60), per line, plus one closing value", GH_ParamAccess.list);
        }

        protected override void SolveInstance(IGH_DataAccess da)
        {
            var tp = SlicerIO.Get<Toolpath>(da, 0);
            if (tp == null || tp.Count < 2) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "Connect a Toolpath."); return; }
            double a = 0, b = 0, c = 0;
            da.GetData(1, ref a); da.GetData(2, ref b); da.GetData(3, ref c);
            var r = RobotLines.Build(tp, a, b, c);
            if (r.ProfileWarning != null) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, r.ProfileWarning);
            if (r.Tilted) AddRuntimeMessage(GH_RuntimeMessageLevel.Warning, "This path has tilted tool axes (angled, non-planar or multi-axis). The lines carry one fixed orientation, so the tool will not follow the tilt. Use the Planes of Extrusion and Speed with your robot programming instead.");
            if (r.Speed.Any(v => v <= 0)) AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "A move has speed 0; the machine would stop there.");
            // the DXR Generator of this plug-in removes the last extrusion and speed value: give it one to remove
            var e = new List<double>(r.Extrusion) { 0 }; var f = new List<double>(r.Speed) { r.Speed.Count > 0 ? r.Speed[r.Speed.Count - 1] : tp.Settings.Speed };
            Message = r.Lines.Count + " moves";
            da.SetDataList(0, r.Lines);
            da.SetDataList(1, e);
            da.SetDataList(2, f);
        }
    }

}
