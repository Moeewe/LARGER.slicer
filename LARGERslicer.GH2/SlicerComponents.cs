using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Grasshopper2.Components;
using Grasshopper2.Parameters;
using Grasshopper2.UI;
using Grasshopper2.UI.Icon;
using GrasshopperIO;
using LARGERslicer.Toolpaths;
using Rhino.Geometry;

namespace LARGERslicer.GH2
{
    /// <summary>All layers of a part, handed from component to component as one item.</summary>
    public sealed class LayerStack
    {
        public List<SliceLayer> Layers = new List<SliceLayer>();
        public LayerStack() { }
        public LayerStack(IEnumerable<SliceLayer> layers) { Layers = layers.OrderBy(l => l.Index).ToList(); }
        public override string ToString() => Layers.Count + " layers";
    }

    /// <summary>
    /// The groups of the Slicer section, in the order of the Grasshopper 1 tab (its exposure groups):
    /// a slot is a group of its own in the section, as an exposure is in Grasshopper 1.
    /// </summary>
    internal static class Group
    {
        public const int Start = 0;      // the whole chain in one block, and the panel and result of a group
        public const int Settings = 1;   // print settings, machine profile, material, design rules, print bed
        public const int Layers = 2;     // Slice and the self-support tools
        public const int Walls = 3;      // inside a layer: walls, bottom, infill, support fins
        public const int Path = 4;       // the one continuous line, corners, start and end, patterns, weave, reshape
        public const int Check = 5;      // checks of the path
        public const int Output = 6;     // the machine, files, simulation, imported code
    }

    internal static partial class Io
    {
        public const string Chapter = "LARGER";
        public const string Slicer = "Slicer";
        public const string Dxr = "DXR";
        public const string Robot = "Robot";
        public const string Utilities = "Utilities";
        public const string Cnc = "CNC";
        /// <summary>Curve tools: one drawn outline becomes one print line, without slicing a part.</summary>
        public const string Curves = "Curves";
        /// <summary>Studies and the bridge to the analysis: variants, test series, joints, material field.</summary>
        public const string Research = "Research";

        public static Nomen Name(string name, string info, string section, int slot) => new Nomen(Lang.T(name), Lang.T(info), Chapter, section, slot, Rank.Normal);

        /// <summary>Loads old files, but is not offered on the tab: replaced by the components of Grasshopper 1.</summary>
        public static Nomen HiddenName(string name, string info, string section, int slot) => new Nomen(Lang.T(name), Lang.T(info), Chapter, section, slot, Rank.Hidden);

        public static T Get<T>(IDataAccess access, int index) where T : class
        {
            object o;
            return access.GetItem(index, out o) ? o as T : null;
        }

        public static PrintSettings Settings(IDataAccess access, int index) => Get<PrintSettings>(access, index) ?? new PrintSettings();

        public static List<SliceLayer> Layers(IDataAccess access, int index)
        {
            var stack = Get<LayerStack>(access, index);
            if (stack == null) access.AddError("No layers", "Connect the Layers output of a slicer component.");
            return stack?.Layers;
        }

        public static Toolpath Path(IDataAccess access, int index)
        {
            var tp = Get<Toolpath>(access, index);
            if (tp == null || tp.Count < 2) { access.AddError("No toolpath", "Connect the Toolpath output of Continuous Path."); return null; }
            return tp;
        }

        public static void Contours(IDataAccess access, int index, IEnumerable<SliceLayer> layers)
            => access.SetTwig(index, layers.SelectMany(l => l.RealContours()).ToArray(), null, null);

        /// <summary>Grasshopper 2 hands over boxes, spheres and other primitives as plain values: make them Breps.</summary>
        public static object Solid(object o)
        {
            if (o is Box bx) return bx.ToBrep();
            if (o is BoundingBox bb) return bb.ToBrep();
            if (o is Sphere sp) return sp.ToBrep();
            if (o is Cylinder cy) return cy.ToBrep(true, true);
            if (o is Cone co) return co.ToBrep(true);
            if (o is Torus to) return to.ToRevSurface().ToBrep();
            if (o is BrepFace face) return face.DuplicateFace(false);
            return o;
        }

        /// <summary>Long calculations: shows how far it is (0 to 100 %) and returns true when Grasshopper
        /// has cancelled this solution (the inputs changed meanwhile), so the component stops early.</summary>
        public static bool Step(IDataAccess access, int percent)
        {
            access.SetProgress(Math.Max(0, Math.Min(100, percent)));
            return access.Solution != null && access.Solution.Token.IsCancellationRequested;
        }

        /// <summary>For the whole Process of a long component: the slicer core stops its loops when Grasshopper
        /// cancels this solution (an input changed meanwhile), so the old work frees the CPU at once.</summary>
        public static IDisposable Cancellable(IDataAccess access)
            => Cancel.Use(access.Solution != null ? access.Solution.Token : default);

        private static readonly System.Reflection.PropertyInfo LabelProperty = typeof(Component).GetProperty("Label");

        /// <summary>
        /// The short text on the component, as the message under a Grasshopper 1 component ("Layered",
        /// "1 wall, inside", "Fits", "OK"). Set on the UI thread: Process may run beside it.
        /// </summary>
        public static void Label(Component c, string text)
        {
            if (c == null || LabelProperty == null || string.Equals(c.Label, text, StringComparison.Ordinal)) return;
            Rhino.RhinoApp.InvokeOnUiThread((Action)(() => { try { LabelProperty.SetValue(c, text); } catch { } }));
        }

        public static void Remarks(IDataAccess access, IEnumerable<string> log)
        {
            foreach (var l in log) access.AddRemark(l.Length > 60 ? l.Substring(0, 60) + "…" : l, l);
        }
    }

    // ============================================================== design rules (CEAD and Ginger sheets)
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1010")]
    public sealed class DesignRulesComponent : Component
    {
        public DesignRulesComponent() : base(Io.Name("Design Rules", "Before you model: layer height range, overlap, how thick to model a wall of two beads (Wall Thickness, and Wall Thickness 45 at 45 degrees; CEAD: CO90, CO45), the bead width for a finished wall at 45 degrees (Bead Width 45; CEAD: LW45), corner radius, start and end feature. From the CEAD 45-degree sheets and the Ginger handbook.", Io.Slicer, Group.Settings)) { }
        public DesignRulesComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerDesignRulesIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddNumber("Bead Width", "W", "Layer width in mm.").Set(5.0).Values(3, 4, 5, 6, 8, 10, 12, 15, 20);
            inputs.AddNumber("Nozzle", "N", "Nozzle diameter in mm. 0 = bead width / 1.5.").Set(3.0);
            inputs.AddNumber("Layer Height", "H", "Layer height in mm, to be checked. 0 = not checked.").Set(2.0).Values(1, 1.5, 2, 2.5, 3, 4, 5);
            inputs.AddNumber("Overlap", "OL", "Overlap of two beads side by side in mm. 0 = middle of 5 to 10 % of the bead width.").Set(0.0);
            inputs.AddNumber("Finish Thickness", "t", "Optional: the wall thickness the finished part needs, in mm.").Set(0.0);
            inputs.AddNumber("Milling", "Mill", "Optional: how much is milled away from that wall afterwards, in mm.").Set(0.0);
            inputs.AddGeneric("Settings", "S", "Optional: Print Settings. Then bead width, layer height, nozzle and overlap are taken from them, so Wall Thickness is exactly what Walls prints.", Access.Item, Requirement.MayBeMissing);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddBoolean("OK", "OK", "True if bead width, nozzle and layer height fit together.");
            outputs.AddText("Report", "R", "The rules with your numbers.", Access.Twig);
            outputs.AddNumber("Wall Thickness", "Wall", "Model a wall of two beads this thick where the layers stand square to it, as in normal flat printing (mm). CEAD calls it CO90: CAD offset at 90 degrees = 2 x bead width - overlap.");
            outputs.AddNumber("Wall Thickness 45", "Wall 45", "Model a wall of two beads this thick where the layers cross it at 45 degrees, as in angled printing (mm). CEAD calls it CO45: CAD offset at 45 degrees = 0.707 x (2 x bead width - overlap).");
            outputs.AddNumber("Bead Width 45", "Bead 45", "Angled printing: the bead width that gives the Finish Thickness when the layers lean 45 degrees, milling included (mm). CEAD calls it LW45: layer width at 45 degrees = 1.41 x (finish thickness - milling).");
            outputs.AddInterval("Layer Range", "HR", "Layer heights the nozzle allows (mm).");
        }

        protected override void Process(IDataAccess access)
        {
            double w, n, h, ol, t, mill;
            access.GetItem(0, out w); access.GetItem(1, out n); access.GetItem(2, out h); access.GetItem(3, out ol); access.GetItem(4, out t); access.GetItem(5, out mill);
            var st = Parameters.InputCount > 6 ? Io.Get<PrintSettings>(access, 6) : null;
            if (st != null)
            {
                w = st.BeadWidth; h = st.LayerHeight; if (st.Nozzle > 0) n = st.Nozzle; ol = st.Overlap * st.BeadWidth;
                access.AddRemark("From Print Settings", Inv.F($"Bead {w:0.##} mm, layer {h:0.##} mm, overlap {st.Overlap * 100:0} % ({ol:0.##} mm)."));
            }
            if (w <= 0) { access.AddError("Invalid bead width", "Bead Width must be greater than 0."); return; }
            var r = DesignRules.Evaluate(w, n, h, ol, t, mill);
            if (st == null) r.Report.Add(Inv.F($"Walls prints with the overlap of Print Settings (15 % by default): two walls of {w:0.##} mm are {2 * w - 0.15 * w:0.##} mm thick there. Connect Settings to get the Wall Thickness for exactly what is printed."));
            if (!r.Ok) access.AddWarning("Rule not met", r.Report.Find(l => l.Contains("TOO")) ?? "See Report.");
            access.SetItem(0, r.Ok); access.SetTwig(1, r.Report.ToArray(), null, null);
            access.SetItem(2, r.CO90); access.SetItem(3, r.CO45); access.SetItem(4, r.LW45);
            access.SetItem(5, new Interval(r.LayerMin, r.LayerMax));
        }
    }

    // ============================================================== settings
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1001")]
    public sealed class PrintSettingsComponent : Component
    {
        public PrintSettingsComponent() : base(Io.Name("Print Settings", "Bead width, layer height and speed for all slicer components. The bead width drives every generated dimension: wall spacing, infill spacing, smallest radius.", Io.Slicer, Group.Settings)) { }
        public PrintSettingsComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerSettingsIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddNumber("Bead Width", "W", "Width of one printed bead in mm.").Set(5.0).Values(3, 4, 5, 6, 8, 10, 12, 15, 20);
            inputs.AddNumber("Layer Height", "H", "Layer height in mm. A third to a half of the bead width.").Set(2.0).Values(1, 1.5, 2, 2.5, 3, 4, 5);
            inputs.AddNumber("Speed", "V", "Print speed in mm/s, the same for every move (50 mm/s = F3000 in G-code).").Set(50.0).Values(10, 25, 30, 50, 80, 100, 150);
            inputs.AddInteger("Profile Preset", "MP", "Machine profile:\n" + string.Join("\n", MachineProfile.PresetNames.Select((n, i) => i + " = " + n)) + "\nA Machine Profile component connected to Machine wins.").Set(0).Choices(MachineProfile.PresetNames);
            inputs.AddNumber("Flow", "Fl", "Extrusion multiplier (1 = 100 %).").Set(1.0).Values(0.8, 0.9, 1, 1.1, 1.2);
            inputs.AddBoolean("Preview", "P", "Fast and coarse, for trying things out.").Set(false);
            inputs.AddNumber("Density", "D", "Density of the printed material in g/cm3, for the weight in file names and reports. PLA and PETG about 1.25, PP about 0.9.").Set(1.25);
            inputs.AddNumber("First Layer Height", "H1", "Height of the first layer in mm: the nozzle runs this high above the bed, so the first bead is not pressed into it. 0 = the layer height.").Set(0.0).Values(0, 1, 2, 3, 4, 5);
            inputs.AddInteger("Nozzle Preset", "Nz", "The nozzle that is screwed in; it sets bead width and layer height. 0 = own values:\n" + string.Join("\n", Nozzles.Names.Select((n, i) => i + " = " + n))).Set(0).Choices(Nozzles.Names);
            inputs.AddNumber("First Layer Speed", "V1", "Speed of the first layer in mm/s, for adhesion (the Ginger prints it at about 25 mm/s). 0 = the same as Speed.").Set(0.0).Values(0, 15, 20, 25, 30, 40);
            // the inputs of Grasshopper 1 that this component did not have yet: added at the end, so older files keep their wires
            inputs.AddNumber("Overlap", "Ov", "Sideways overlap of neighbouring beads, 0-1 (used by walls and infill).").Set(0.15).Values(0, 0.1, 0.15, 0.2, 0.25);
            inputs.AddNumber("Min Radius", "R", "Smallest corner radius of the path (mm). 0 = half the bead width (the Ginger handbook asks for at least half the nozzle).").Set(0.0).Values(0, 1, 1.5, 2, 2.5, 3, 4, 5, 8);
            inputs.AddNumber("Resolution", "Res", "Smallest point spacing of the path (mm).").Set(2.0).Values(0.5, 1, 2, 3, 5);
            inputs.AddNumber("Filament Diameter", "Fil", "0 = extrusion as volume in mm3 (pellet extruder). >0 = extrusion as filament length.").Set(0.0);
            inputs.AddNumber("Min Speed", "Vmin", "Lowest speed when speed compensates the layer height, in mm/s.").Set(5.0);
            inputs.AddNumber("Max Speed", "Vmax", "Highest speed and travel speed, in mm/s.").Set(200.0);
            inputs.AddGeneric("Machine", "M", "Optional Machine Profile (from the Machine Profile component): how your printer wants the extrusion values. Wins over the Machine Profile number. Empty = the Machine Profile number.", Access.Item, Requirement.MayBeMissing);
            inputs.AddInteger("Installed Nozzle", "IN", "The nozzle that is installed on the machine now, as a tool in a tool changer. It does not change bead width or layer height (the Nozzle Preset does); it warns when the bead does not suit it, Path Check reports beads it cannot lay, and solid fills lay no bead narrower than it where they close gaps.").Set(0).Choices(Nozzles.InstalledNames);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddGeneric("Settings", "S", "Print settings for the slicer components.");
            outputs.AddText("Info", "I", "Summary.");
        }

        protected override void Process(IDataAccess access)
        {
            double w, h, f, flow; int machine; bool preview;
            access.GetItem(0, out w); access.GetItem(1, out h); access.GetItem(2, out f);
            access.GetItem(3, out machine); access.GetItem(4, out flow); access.GetItem(5, out preview);
            if (w <= 0 || h <= 0 || f <= 0) { access.AddError("Invalid values", "Bead width, layer height and speed must be larger than 0."); return; }
            if (machine < 0 || machine >= MachineProfile.PresetNames.Length) { access.AddWarning("Unknown machine", "Using the generic profile."); machine = 0; }
            f = Speeds.ToMmPerMin(access, f, "Speed"); // mm/s; a value above 1000 is an older definition in mm/min
            var s = new PrintSettings { BeadWidth = w, LayerHeight = h, Speed = f, Flow = flow > 0 ? flow : 1.0, Preview = preview, Machine = MachineProfile.Preset(machine) };
            double density; access.GetItem(6, out density); if (density > 0) s.Density = density;
            double first; access.GetItem(7, out first); s.FirstLayerHeight = Math.Max(0, first);
            if (first > 0 && (first < 0.5 * h || first > 1.5 * h)) access.AddWarning("First layer", $"The first layer is {first:0.##} mm, the others {h:0.##} mm. Stay between half and one and a half layer heights, or the first bead is crushed or does not stick.");
            double v1; access.GetItem(9, out v1); s.FirstLayerSpeed = v1 > 0 ? Speeds.ToMmPerMin(access, v1, "First Layer Speed") : 0;
            double overlap, minRadius, resolution, filament, vmin, vmax;
            access.GetItem(10, out overlap); access.GetItem(11, out minRadius); access.GetItem(12, out resolution);
            access.GetItem(13, out filament); access.GetItem(14, out vmin); access.GetItem(15, out vmax);
            s.Overlap = overlap; s.MinRadius = minRadius; s.Resolution = Math.Max(0.05, resolution); s.FilamentDiameter = Math.Max(0, filament);
            // speeds in mm/s; the path keeps mm/min (the F of the machine)
            if (vmin > 0) s.MinSpeed = Speeds.ToMmPerMin(access, vmin, "Min Speed");
            if (vmax > 0) s.MaxSpeed = Speeds.ToMmPerMin(access, vmax, "Max Speed");
            var own = Io.Get<MachineProfile>(access, 16);
            if (own != null) s.Machine = own.Duplicate();
            if (s.Machine.FilamentDiameter <= 0 && s.FilamentDiameter > 0) { s.Machine.FilamentDiameter = s.FilamentDiameter; s.Machine.Unit = "mm filament"; }
            s.MaxSpeed = Math.Max(s.MaxSpeed, s.Speed);
            s.MinSpeed = Math.Min(Math.Max(1, s.MinSpeed), s.Speed);
            int nozzle; access.GetItem(8, out nozzle);
            int installed = 0; if (Parameters.InputCount > 17) access.GetItem(17, out installed);
            if (nozzle > 0)
            {
                string applied = Nozzles.Apply(s, nozzle); if (applied != null) access.AddRemark("Nozzle", applied);
                w = s.BeadWidth; h = s.LayerHeight;
            }
            if (installed > 0)
            {
                string note = Nozzles.Install(s, installed);
                if (note != null) { if (note.StartsWith("The Nozzle Preset")) access.AddWarning("Installed nozzle", note); else access.AddRemark("Installed nozzle", note); }
            }
            if (nozzle > 0 || installed > 0)
                foreach (var note in Nozzles.Check(s.Nozzle, s.NozzleShape, w, h)) access.AddWarning("Nozzle", note);
            double ratio = h / w;
            if (ratio > 0.6) access.AddWarning("Layer too high", $"The layer height is {ratio * 100:0} % of the bead width. Stay below half the bead width or the beads bond poorly.");
            access.SetItem(0, s);
            access.SetItem(1, s.ToString());
            Io.Label(this, (s.Preview ? "Preview " : "") + Inv.F($"{w:0.##} x {h:0.##} mm, {s.Speed / 60.0:0.#} mm/s"));
        }
    }

    // ============================================================== slice
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1002")]
    public sealed class SliceComponent : Component
    {
        public SliceComponent() : base(Io.Name("Slice", "Cuts geometry (Breps, surfaces, SubDs, meshes; open or closed) into layers. Flat by default, tilted with an angle. With a guide surface the layers follow it (non-planar); with a guide curve they stand square to it (multi-axis).", Io.Slicer, Group.Layers)) { }
        public SliceComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerSliceIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Geometry", "G", "Breps, surfaces, extrusions, SubDs or meshes.", Access.Twig);
            inputs.AddGeneric("Settings", "S", "Print Settings.", Access.Item, Requirement.MayBeMissing);
            inputs.AddNumber("Angle", "A", "Tilts the layers around the X axis, in degrees. 45 = 45 degree slicing.").Set(0.0).Angles();
            inputs.AddGeneric("Guide", "Gd", "Optional. A surface, Brep or mesh: the layers follow it. A curve: the layers stand square to it.", Access.Item, Requirement.MayBeMissing);
            inputs.AddInteger("Guide Mode", "GM", "0 = with a guide surface: flat bottom, top follows the guide.\n1 = with a guide surface: all layers follow the guide (curved base or mould).\n2 = follow the part (no guide): leave Guide empty; the layers follow the part's own wall from bottom to top, so overhangs get layers of even thickness. The nozzle stays vertical.\n3 = follow the surface (no guide): leave Guide empty; for closed parts such as a head: rings on the part's surface from the ring it stands on to the crown, under chin and nose as well, closing the top. Use Continuous Path in Spiral mode. The bead height follows the shell law: the vertical gap to the lap below, or where the laps step mostly sideways (crown, under a chin) the sideways step x Skin Thickness / bead width (Continuous Path). The nozzle stays vertical.").Set(0)
                .Choices("Flat bottom, top follows guide", "All layers follow guide", "Follow the part (no guide)", "Follow the surface (no guide)");
            inputs.AddInteger("Tool Axis", "TA", "Only with a guide: 0 = tool square to the layer (robot). 1 = tool stays vertical.").Set(0).Choices("Square to the layer (robot)", "Stays vertical (3-axis)");
            inputs.AddInteger("Sacrificial Layers", "SE", "Sacrificial layers before the first and after the last layer, milled away afterwards (about 5 for angled printing). The start feature stands on the bed. 0 = none.").Set(0).Counts(0, 1, 2, 3, 4, 5, 10);
            inputs.AddPlane("Plane", "P", "Layer plane. Its normal is the build direction and the tool axis; Angle tilts it around its X axis. Empty = World XY.", Access.Item, Requirement.MayBeMissing);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddGeneric("Layers", "L", "Layers for the following components.");
            outputs.AddPolyline("Contours", "C", "Layer contours.", Access.Twig);
            outputs.AddText("Info", "I", "Statistics.");
        }

        protected override void Process(IDataAccess access)
        {
            using var cancel = Io.Cancellable(access); // stop the core loops when this solution is cancelled
            object[] geo;
            if (!access.ItemArray(0, out geo) || geo == null || geo.Length == 0) return;
            var settings = Io.Settings(access, 1);
            double angle; access.GetItem(2, out angle);
            object guide; access.GetItem(3, out guide);
            int guideMode, toolMode; access.GetItem(4, out guideMode); access.GetItem(5, out toolMode);

            Plane plane;
            if (!access.GetItem(7, out plane) || !plane.IsValid) plane = Plane.WorldXY;
            if (Math.Abs(angle) > 1e-9) plane.Rotate(Rhino.RhinoMath.ToRadians(angle), plane.XAxis, plane.Origin);
            var log = new List<string>();
            double tol = Math.Max(0.01, settings.Preview ? settings.Resolution * 0.25 : settings.Resolution * 0.025);

            Warp warp = null;
            if (guide != null)
            {
                if (guide is Line gl) guide = new LineCurve(gl);
                if (guide is Polyline gp) guide = new PolylineCurve(gp);
                if (guide is Arc ga) guide = new ArcCurve(ga);
                if (guide is Curve gc) { var cw = new CurveWarp(gc, toolMode == 0); if (cw.Valid) warp = cw; }
                else
                {
                    Mesh gm = SliceEngine.ToMesh(new[] { Io.Solid(guide) }, tol, null);
                    if (gm != null) { var sw = new SurfaceWarp(gm, guideMode == 0, toolMode == 0); if (sw.Valid) warp = sw; }
                }
                if (warp == null) access.AddWarning("Guide not usable", "Connect a surface, Brep or mesh (non-planar) or a curve (multi-axis). Slicing flat.");
                else
                {
                    if (Math.Abs(plane.Normal.Z) < 0.9999 || Math.Abs(angle) > 1e-9) access.AddRemark("Plane and Angle ignored", "With a guide the layers are defined by the guide; Plane and Angle are ignored.");
                    plane = Plane.WorldXY;
                }
            }

            // a bent layer needs a fine mesh, or long flat faces would stay straight
            bool followPart = guide == null && (guideMode == 2 || guideMode == 3);
            if (Io.Step(access, 5)) return; // progress; stop if the inputs changed meanwhile
            Mesh mesh = SliceEngine.ToMesh(geo.Where(g => g != null).Select(Io.Solid), tol, log, warp != null || followPart ? Math.Max(4.0, settings.BeadWidth * 1.5) : 0);
            if (mesh == null) { access.AddError("No usable geometry", "Connect Breps, surfaces, SubDs or meshes."); return; }
            if (followPart)
            {
                // non-planar layers from the part itself (meridians), nozzle vertical
                string what = guideMode == 3 ? "Follow the surface" : "Follow the part";
                var mw = guideMode == 3
                    ? new MeridianWarp(mesh, settings.LayerHeight, settings.BeadWidth, new SurfaceField(mesh), 240)
                    : new MeridianWarp(mesh, settings.LayerHeight, settings.BeadWidth);
                if (mw.Valid)
                {
                    warp = mw; plane = Plane.WorldXY;
                    log.Add(mw.Summary(settings.BeadWidth)); log.AddRange(mw.Notes);
                    if (mw.ThickMeridians > 0 && guideMode == 2) access.AddWarning(what, mw.Summary(settings.BeadWidth));
                }
                else access.AddWarning(what, mw.Problem + ". Slicing flat.");
            }
            int extra; access.GetItem(6, out extra);
            if (Io.Step(access, 40)) return; // progress; stop if the inputs changed meanwhile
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
            Io.Remarks(access, log);
            if (layers.Count == 0) { access.AddWarning("No layers", "Check the layer height and where the part stands."); return; }

            access.SetItem(0, new LayerStack(layers));
            Io.Contours(access, 1, layers);
            access.SetItem(2, $"{layers.Count} layers{(warp != null ? ", " + warp.Name : "")}, {layers.Sum(l => l.Contours.Count)} contours");
            Io.Label(this, layers.Count + " layers" + (warp is CurveWarp ? ", multi-axis" : warp != null ? ", non-planar" : ""));
        }
    }

    // ============================================================== walls
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1003")]
    public sealed class WallsComponent : Component
    {
        public WallsComponent() : base(Io.Name("Walls", "Turns the layer contours into walls: the centre lines of the beads, one bead spacing apart.", Io.Slicer, Group.Walls)) { }
        public WallsComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerWallsIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Layers", "L", "Layers from Slice.");
            inputs.AddGeneric("Settings", "S", "Print Settings.", Access.Item, Requirement.MayBeMissing);
            inputs.AddInteger("Count", "N", "Number of walls.").Set(1).Counts(1, 2, 3, 4);
            inputs.AddInteger("Position", "P", "0 = the outer bead lies inside the model surface. 1 = centred on it. 2 = outside.").Set(0).Choices("Inside the geometry", "Centred on the geometry", "Outside the geometry");
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddGeneric("Layers", "L", "Layers with walls.");
            outputs.AddPolyline("Contours", "C", "Wall centre lines.", Access.Twig);
            outputs.AddText("Info", "I", "Statistics.");
        }

        protected override void Process(IDataAccess access)
        {
            var layers = Io.Layers(access, 0); if (layers == null) return;
            var settings = Io.Settings(access, 1);
            int count, position; access.GetItem(2, out count); access.GetItem(3, out position);
            var log = new List<string>();
            var sw = Stopwatch.StartNew();
            // long stacks: progress on the component, and stop when Grasshopper cancels this solution
            var token = access.Solution != null ? access.Solution.Token : default;
            var result = FillEngine.Walls(layers, settings, Math.Max(1, count), Math.Max(0, Math.Min(2, position)), log, token,
                f => access.SetProgress((int)Math.Round(100 * f)));
            if (result == null) return;
            sw.Stop();
            Io.Remarks(access, log);
            access.SetItem(0, new LayerStack(result));
            Io.Contours(access, 1, result);
            Io.Label(this, (count <= 1 ? "1 wall" : count + " walls") + (position == 1 ? ", centred" : position == 2 ? ", outside" : ", inside"));
            access.SetItem(2, $"{(count <= 1 ? "1 wall" : count + " walls")}{(position == 1 ? ", centred" : position == 2 ? ", outside" : ", inside")}: {result.Count} layers, {result.Sum(l => l.Contours.Count)} wall paths, spacing {settings.BeadSpacing:0.##} mm, {sw.ElapsedMilliseconds} ms");
        }
    }

    // ============================================================== bottom
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1004")]
    public sealed class BottomFillComponent : Component
    {
        public BottomFillComponent() : base(Io.Name("Bottom Fill", "Closes the first layers with a solid bottom printed as one line.", Io.Slicer, Group.Walls)) { }
        public BottomFillComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerBottomIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Layers", "L", "Layers with walls.");
            inputs.AddGeneric("Settings", "S", "Print Settings.", Access.Item, Requirement.MayBeMissing);
            inputs.AddInteger("Count", "N", "Number of solid bottom layers. 0 = none.").Set(1).Counts(0, 1, 2, 3, 4, 5, 10);
            inputs.AddInteger("Pattern", "P", "0 = automatic. 1 = zigzag. 2 = contour (follows the wall inward).").Set(0).Choices("Auto", "Zigzag", "Contour (follows the wall)");
            inputs.AddNumber("Angle", "A", "Zigzag direction in the layer plane (degrees).").Set(0.0).Angles();
            inputs.AddInteger("Top Layers", "Top", "Number of solid layers that close the part at the top, in the same pattern. 0 = open top.").Set(0).Counts(0, 1, 2, 3, 4, 5, 10);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddGeneric("Layers", "L", "Layers with bottom.");
            outputs.AddPolyline("Contours", "C", "All contours.", Access.Twig);
            outputs.AddText("Info", "I", "Statistics.");
            outputs.AddPolyline("Fill", "F", "Fill lines only (for checking).", Access.Twig);
        }

        protected override void Process(IDataAccess access)
        {
            using var cancel = Io.Cancellable(access); // stop the core loops when this solution is cancelled
            var layers = Io.Layers(access, 0); if (layers == null) return;
            var settings = Io.Settings(access, 1);
            int count, pattern; access.GetItem(2, out count); access.GetItem(3, out pattern);
            var log = new List<string>();
            double angle; access.GetItem(4, out angle);
            int filled = 0;
            var sw = Stopwatch.StartNew();
            int top = 0; if (Parameters.InputCount > 5) access.GetItem(5, out top);
            var result = count > 0 || top > 0 ? FillEngine.Bottom(layers, settings, Math.Max(0, count), Math.Max(0, Math.Min(2, pattern)), angle, log, out filled, Math.Max(0, top)) : layers;
            sw.Stop();
            Io.Remarks(access, log);
            var fills = new List<Polyline>();
            foreach (var l in result)
            {
                if (l.ContourRoles == null) continue;
                for (int c = 0; c < l.Contours.Count && c < l.ContourRoles.Count; c++)
                    if (l.ContourRoles[c] == PathRole.Bottom) fills.Add(l.Contours[c]);
            }
            access.SetItem(0, new LayerStack(result));
            Io.Contours(access, 1, result);
            access.SetItem(2, $"{(count <= 0 ? "Off" : pattern == 1 ? "Zigzag" : pattern == 2 ? "Contour" : "Auto")}: {filled} solid layer(s) filled with {fills.Count} continuous line(s), line spacing {settings.BeadSpacing:0.##} mm, {sw.ElapsedMilliseconds} ms");
            access.SetTwig(3, fills.ToArray(), null, null);
        }
    }

    // ============================================================== infill
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1005")]
    public sealed class InfillComponent : Component
    {
        private static readonly string[] Patterns = { "Ribs (even spacing)", "Honeycomb", "Grid", "Wave", "Truss", "Meander", "Chamber wall", "Truss wall" };

        public InfillComponent() : base(Io.HiddenName("Infill", "Adds an infill that is part of the wall line: one closed line per layer, no travel moves. Ribs, cells, waves that meet in the middle, or a chamber wall.", Io.Slicer, Group.Walls)) { }
        public InfillComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerRibsIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Layers", "L", "Layers with walls (and bottom).");
            inputs.AddGeneric("Settings", "S", "Print Settings.", Access.Item, Requirement.MayBeMissing);
            inputs.AddInteger("Pattern", "P", string.Join("\n", Patterns.Select((n, i) => i + " = " + n))).Set(1).Choices(Patterns);
            inputs.AddNumber("Size", "Sz", "Rib spacing, cell size, wavelength or chamber length in mm.").Set(80.0);
            inputs.AddNumber("Depth", "D", "Waves and chambers: how far the pattern reaches into the part in mm. 0 = as far as the part allows.").Set(0.0);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddGeneric("Layers", "L", "Layers with infill.");
            outputs.AddPolyline("Contours", "C", "All contours.", Access.Twig);
            outputs.AddText("Info", "I", "What was built.");
        }

        protected override void Process(IDataAccess access)
        {
            using var cancel = Io.Cancellable(access); // stop the core loops when this solution is cancelled
            var layers = Io.Layers(access, 0); if (layers == null) return;
            var settings = Io.Settings(access, 1);
            int pattern; double size, depth;
            access.GetItem(2, out pattern); access.GetItem(3, out size); access.GetItem(4, out depth);
            pattern = Math.Max(0, Math.Min(Patterns.Length - 1, pattern));
            size = Math.Max(size, 4 * settings.BeadSpacing);
            var log = new List<string>();
            List<SliceLayer> result; int n;
            switch (pattern)
            {
                case 0: result = FillEngine.Ribs(layers, settings, new List<object>(), size, depth, true, 0.15, log, out n); break;
                case 1: result = FillEngine.Cells(layers, settings, 0, size, 0, null, log, out n); break;
                case 2: result = FillEngine.Cells(layers, settings, 1, size, 0, null, log, out n); break;
                case 3: case 4: case 5: result = FillEngine.Waves(layers, settings, pattern - 3, size, depth, null, log, out n); break;
                default: result = FillEngine.Chambers(layers, settings, pattern - 6, size, depth > 0 ? depth : 0.6 * size, log, out n); break;
            }
            Io.Remarks(access, log);
            access.SetItem(0, new LayerStack(result));
            Io.Contours(access, 1, result);
            access.SetItem(2, $"{Patterns[pattern]}: up to {n} per layer");
        }
    }

    // ============================================================== continuous path
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1006")]
    public sealed class ContinuousPathComponent : Component
    {
        public ContinuousPathComponent() : base(Io.Name("Continuous Path", "Joins all layers into one continuous print path. Layered: every layer is flat and the path climbs over a short ramp at one fixed place. Spiral: the path climbs all the time (single walls only).", Io.Slicer, Group.Path)) { }
        public ContinuousPathComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerPathIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Layers", "L", "Layers.");
            inputs.AddGeneric("Settings", "S", "Print Settings.", Access.Item, Requirement.MayBeMissing);
            inputs.AddInteger("Mode", "M", "1 = layered (default). 0 = spiral (vase mode).").Set(1).Choices("Spiral (vase, single wall only)", "Layered (flat layers)");
            inputs.AddNumber("Seam Gap", "G", "Layered: the gap at the seam in mm. Every layer ends this far before its own start; the path crosses the gap on a short incline up to the next layer. 0 = one bead width.").Set(0.0).Values(0, 2, 5, 10, 20);
            inputs.AddGeneric("Seam", "Seam", "Optional. A point or a curve: where the seam is. Every layer starts at the place on its contour nearest to it. Empty = the seam stays where the first layer started.", Access.Item, Requirement.MayBeMissing);
            inputs.AddBoolean("Bridge", "Bg", "True = a contour inside another (inner shell, opening) is joined to it by a bridge of two lines one bead spacing apart, stacked on every layer: one line without travel moves.").Set(true);
            inputs.AddInteger("Seam Mode", "Sm", "Layered only: where the seam goes.\n0 = fixed point (default): at the Seam point, or where the first layer starts.\n1 = inner corner: in an inner corner of the outer wall, where it shows least and milling does not run over it (no inner corner: the sharpest outer corner).\n2 = sharpest corner of the outer wall.\nThe corner is followed from layer to layer, at most half a bead to the side. A Seam point picks which corner.").Set(0).Choices("Fixed point", "Inner corner", "Sharpest corner");
            inputs.AddNumber("Min Layer Time", "Tmin", "Shortest time a layer may take in s. A layer that would be done sooner is printed slower, so the layer below can cool: F stays constant within the layer and never goes below Min Speed. 0 = off (default). About 60 s suits many large pellet prints.").Set(0.0).Values(0, 30, 60, 90, 120, 180);
            inputs.AddNumber("Max Volume Rate", "Qmax", "Most the extruder can deliver in mm3/s. Moves that would ask for more run slower, never below Min Speed. 0 = off (default). The Ginger gives about 330 mm3/s.").Set(0.0);
            inputs.AddNumber("Short Lap Time", "Tshort", "Minimum time for short laps (s), as the printed head of 2024: laps shorter than min + 0.7464 x (max - min) of all lap lengths get this time, the longer ones Min Layer Time, with a change over 5 laps between them. Small laps (neck, crown) then cool longer than wide ones. 0 = Min Layer Time for all (default). The head: Min Layer Time 35 s, Short Lap Time 40 s.").Set(0.0);
            inputs.AddNumber("Skin Thickness", "Skin", "Non-planar only (Guide Mode Follow the part / Follow the surface): thickness of the skin in mm where the laps step mostly sideways instead of up (the crown, the shelf under a chin). The bead height is the vertical gap to the lap below (a shell of one bead width gains bead width x gap per lap, however far the lap leans), or, where that is less, the sideways step x Skin Thickness / bead width. 0 = the layer height (default); never below 0.4 x layer height.").Set(0.0);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddGeneric("Toolpath", "T", "The print path.");
            outputs.AddPolyline("Path", "P", "The path as a polyline.");
            outputs.AddText("Info", "I", "Statistics.");
        }

        protected override void Process(IDataAccess access)
        {
            using var cancel = Io.Cancellable(access); // stop the core loops when this solution is cancelled
            var layers = Io.Layers(access, 0); if (layers == null) return;
            var settings = Io.Settings(access, 1);
            int mode; double ramp; access.GetItem(2, out mode); access.GetItem(3, out ramp);
            var log = new List<string>();
            object seamIn; access.GetItem(4, out seamIn);
            GeometryBase seam = null;
            if (seamIn is Point3d sp) seam = new Point(sp);
            else if (seamIn is Line sl) seam = new LineCurve(sl);
            else if (seamIn is Polyline spl) seam = new PolylineCurve(spl);
            else if (seamIn is GeometryBase sg) seam = sg;
            bool bridge; access.GetItem(5, out bridge);
            int seamMode; double minTime, maxRate;
            access.GetItem(6, out seamMode); access.GetItem(7, out minTime); access.GetItem(8, out maxRate);
            double shortTime; access.GetItem(9, out shortTime);
            double skin; access.GetItem(10, out skin);
            if (minTime > 0 || maxRate > 0 || shortTime > 0 || skin > 0)
            {
                // the limits travel with the path, so every machine output (G-code, DXR, robot) uses them
                settings = settings.Duplicate();
                settings.MinLayerTime = Math.Max(0, minTime); settings.MaxVolumeRate = Math.Max(0, maxRate);
                settings.ShortLapTime = Math.Max(0, shortTime);
                settings.SkinThickness = Math.Max(0, skin);
            }
            if (Io.Step(access, 10)) return; // progress; stop if the inputs changed meanwhile
            var tp = PathEngine.Build(layers, settings, mode == 0 ? ContinuousMode.Spiral : ContinuousMode.Layered, seam, Math.Max(0, ramp), false, log, bridge, (SeamMode)Math.Max(0, Math.Min(2, seamMode)));
            // as in Grasshopper 1: slivers, bridges and the seam are notes, everything else is a warning
            foreach (var l in log)
            {
                string title = l.Length > 60 ? l.Substring(0, 60) + "…" : l;
                if (l.Contains("(slivers") || l.Contains("bridge(s) join") || l.StartsWith("Seam:") || l.StartsWith("Bead height by the")) access.AddRemark(title, l);
                else access.AddWarning(title, l);
            }
            if (tp.Count < 2) { access.AddError("No path", "The layers contain no printable contour."); return; }
            int travels = 0; for (int i = 1; i < tp.Count; i++) if (tp.Roles[i] == PathRole.Travel && tp.Roles[i - 1] != PathRole.Travel) travels++;
            access.SetItem(0, tp);
            access.SetItem(1, tp.ToPolyline());
            access.SetItem(2, $"{tp.Count} points, {tp.Length() / 1000.0:0.00} m, {travels} travel move(s)");
            Io.Label(this, mode == 0 && !log.Any(l => l.StartsWith("Spiral needs")) ? "Spiral" : "Layered");
        }
    }

    // ============================================================== finish: round, skirt, exit
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1007")]
    public sealed class FinishPathComponent : Component
    {
        public FinishPathComponent() : base(Io.HiddenName("Round and Lead", "Rounds the corners of the path, puts a skirt in front of the part and an exit move behind it. The skirt ends opposite the start, so the way across is short and square to the wall.", Io.Slicer, Group.Path)) { }
        public FinishPathComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerRoundIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Toolpath", "T", "Path from Continuous Path.");
            inputs.AddNumber("Min Radius", "R", "Smallest corner radius in mm. 0 = from the Print Settings (half the bead width).").Set(0.0).Values(0, 1, 1.5, 2, 2.5, 3, 4, 5, 8);
            inputs.AddInteger("Skirt Loops", "Sk", "Loops around the first layer, printed first. 0 = none.").Set(1).Counts(0, 1, 2, 3, 4, 5);
            inputs.AddNumber("Exit Length", "E", "Sideways move off the part at the end, in mm.").Set(50.0);
            inputs.AddNumber("Exit Lift", "Z", "Lift at the very end, in mm.").Set(20.0);
            inputs.AddInteger("Brim", "Br", "Beads right against the first layer, so the part holds on to the bed.\n0 = none\n1 = outside\n2 = inside (only where the first layer is open inside)\n3 = both sides").Set(0);
            inputs.AddInteger("Brim Loops", "Bl", "Number of brim beads on each side.").Set(3).Counts(1, 2, 3, 4, 5, 6);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddGeneric("Toolpath", "T", "The finished path.");
            outputs.AddPolyline("Path", "P", "The path as a polyline.");
            outputs.AddText("Info", "I", "What was done.");
        }

        protected override void Process(IDataAccess access)
        {
            using var cancel = Io.Cancellable(access); // stop the core loops when this solution is cancelled
            var tp = Io.Path(access, 0); if (tp == null) return;
            double radius, exit, lift; int loops;
            access.GetItem(1, out radius); access.GetItem(2, out loops); access.GetItem(3, out exit); access.GetItem(4, out lift);
            var log = new List<string>();
            var rounded = PathEngine.Round(tp, radius > 0 ? radius : tp.Settings.EffectiveMinRadius, 0, out int corners, out int tooSharp, log);
            int brim, brimLoops; access.GetItem(5, out brim); access.GetItem(6, out brimLoops);
            var result = LeadEngine.StartEnd(rounded, Math.Max(0, loops), 0, Math.Max(0, brimLoops), Math.Max(0, Math.Min(3, brim)), Math.Max(0, exit), Math.Max(0, lift), null, 0, log);
            Io.Remarks(access, log);
            if (tooSharp > 0) access.AddWarning("Tight corners", $"{tooSharp} corner(s) could not reach the radius; the largest possible arc was used.");
            access.SetItem(0, result);
            access.SetItem(1, result.ToPolyline());
            access.SetItem(2, $"{corners} corner(s) rounded, {result.Count} points, {result.Length() / 1000.0:0.00} m");
        }
    }

    // ============================================================== check
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1008")]
    public sealed class PathCheckComponent : Component
    {
        public PathCheckComponent() : base(Io.Name("Path Check", "Checks whether the path can be printed: it never crosses itself, and every bead lies on the bead below. Read the report before every print.", Io.Slicer, Group.Check)) { }
        public PathCheckComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerCheckIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Toolpath", "T", "The path to check.");
            inputs.AddNumber("Min Layer Time", "Tmin", "Shortest time a layer may take in s, so the layer below has cooled enough to carry the next one. A layer printed faster lands on soft material: overhangs sag and the part warps. 0 = the Min Layer Time of Continuous Path, or off (the report still lists the times). About 60 s suits many large pellet prints.").Set(0.0).Values(0, 30, 60, 90, 120, 180);
            inputs.AddNumber("Max Offset", "Max", "Largest allowed sideways offset to the layer below (mm). 0 = half the bead width.").Set(0.0);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddBoolean("OK", "OK", "True if the path can be printed.");
            outputs.AddText("Report", "R", "What was checked and found.", Access.Twig);
            outputs.AddPoint("Crossings", "X", "Where the path crosses itself, lays a bead into a bead (double material) or travels through the print.", Access.Twig);
            outputs.AddPoint("Unsupported", "U", "Points that hang in the air.", Access.Twig);
            outputs.AddNumber("Layer Times", "Lt", "Time of every layer at the print speed in s, from the first layer up.", Access.Twig);
            outputs.AddNumber("Offset", "Off", "Sideways offset to the layer below for every path point (mm). Use it to colour the path.", Access.Twig);
        }

        protected override void Process(IDataAccess access)
        {
            using var cancel = Io.Cancellable(access); // stop the core loops when this solution is cancelled
            var tp = Io.Path(access, 0); if (tp == null) return;
            double minTime, max; access.GetItem(1, out minTime); access.GetItem(2, out max);
            var r = LeadEngine.Check(tp, Math.Max(0, max), Math.Max(0, minTime));
            if (!r.Ok) access.AddWarning("Not printable as it is", string.Join("\n", r.Report));
            Io.Label(this, r.Ok ? "OK" : "Check!");
            // too short layers and an extruder over its limit: the path can be printed, but say it
            foreach (var l in r.Report.Where(l => l.StartsWith("LAYER TIME") || l.StartsWith("VOLUME RATE"))) access.AddWarning(l.StartsWith("LAYER TIME") ? "Layer time" : "Volume rate", l);
            foreach (var l in Nozzles.CheckPath(tp)) { access.AddWarning("Nozzle", l); r.Report.Add(l); }
            access.SetItem(0, r.Ok);
            access.SetTwig(1, r.Report.ToArray(), null, null);
            access.SetTwig(2, r.Crossings.Concat(r.DoubleAt).ToArray(), null, null);
            access.SetTwig(3, r.Unsupported.ToArray(), null, null);
            access.SetTwig(4, r.LayerTimes.ToArray(), null, null);
            access.SetTwig(5, r.Offsets.ToArray(), null, null);
        }
    }

    // ============================================================== non-planar check
    [IoId("c3e7a2d4-6f1b-4a8e-9d25-8e2da5d2c15d")]
    public sealed class NonPlanarCheckComponent : Component
    {
        public NonPlanarCheckComponent() : base(Io.Name("Non-Planar Check", "Checks a non-planar path for a printer whose nozzle stays vertical. Bead height: at every point the height above the closest point of the lap below is measured (its vertical part, not a line straight down, which misses the lap below on a sloped wall) and compared with the bead width, the layer height and the height the extrusion was worked out for. Head: the nozzle is a cone with a wider head above it; nothing printed before may reach into it.", Io.Slicer, Group.Check)) { }
        public NonPlanarCheckComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerNonPlanarCheckIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Toolpath", "T", "The path to check.");
            inputs.AddNumber("Tip Radius", "r0", "Radius of the nozzle tip in mm.").Set(4.0);
            inputs.AddNumber("Cone Angle", "A", "Half angle of the nozzle cone, from vertical, in degrees.").Set(30.0).Angles();
            inputs.AddNumber("Cone Length", "Lc", "Height of the cone from the tip up to the head in mm.").Set(60.0);
            inputs.AddNumber("Head Radius", "R", "Radius of the head above the cone in mm.").Set(40.0);
            inputs.AddNumber("Pose", "P", "Where the head is shown along the path: 0 = start, 1 = end.").Set(1.0).Values(0, 0.25, 0.5, 0.75, 1);
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddBoolean("OK", "OK", "True if the bead heights fit and the head hits nothing.");
            outputs.AddText("Report", "R", "What was checked and found.", Access.Twig);
            outputs.AddNumber("Bead Height", "H", "Measured bead height (height above the closest point of the lap below) for every path point in mm; NaN = not measured. Use it to colour the path.", Access.Twig);
            outputs.AddPoint("Bad Heights", "Bh", "Points where the bead is higher than 0.8 x bead width or thinner than 0.4 x layer height.", Access.Twig);
            outputs.AddPoint("Collisions", "X", "Points where the head hits beads printed before, or the path climbs more steeply than the cone. Must be empty.", Access.Twig);
            outputs.AddMesh("Head", "Hd", "The head as it is checked (tip, cone, body), standing on the path at Pose.");
        }

        protected override void Process(IDataAccess access)
        {
            using var cancel = Io.Cancellable(access); // stop the core loops when this solution is cancelled
            var tp = Io.Path(access, 0); if (tp == null) return;
            var head = new NonPlanarCheck.Head();
            double tip, angle, length, radius, pose;
            access.GetItem(1, out tip); access.GetItem(2, out angle); access.GetItem(3, out length); access.GetItem(4, out radius); access.GetItem(5, out pose);
            head.TipRadius = tip; head.HalfAngle = angle; head.ConeLength = length; head.Radius = radius;
            if (tip < 0 || angle < 0 || angle >= 90 || length <= 0 || radius <= 0)
            {
                access.AddError("Invalid head", "Tip Radius must be 0 or more, Cone Angle between 0 and 90 degrees, Cone Length and Head Radius more than 0.");
                return;
            }
            if (tp.Normals.Any(n => Math.Abs(n.Z) < 0.9998))
                access.AddRemark("Tilted tool axes", "The path has tilted tool axes. This check is for a vertical nozzle.");
            if (Io.Step(access, 10)) return; // progress; stop if the inputs changed meanwhile
            var r = NonPlanarCheck.Run(tp, head);
            Io.Label(this, r.Ok ? "OK" : "Check!");
            if (!r.Ok) access.AddWarning("Check the path", r.Report.FirstOrDefault(l => l.StartsWith("HEAD") || l.StartsWith("TOO") || l.StartsWith("BEAD") || l.StartsWith("EXTRUSION") || l.StartsWith("Empty")) ?? "Read Report.");
            access.SetItem(0, r.Ok);
            access.SetTwig(1, r.Report.ToArray(), null, null);
            access.SetTwig(2, r.BeadHeights.Select(h => h > 0 ? h : double.NaN).ToArray(), null, null);
            access.SetTwig(3, r.BadHeights.ToArray(), null, null);
            access.SetTwig(4, r.Collisions.ToArray(), null, null);
            int at = (int)Math.Round(Math.Max(0, Math.Min(1, pose)) * (tp.Count - 1));
            access.SetItem(5, head.ToMesh(tp.Points[at]));
        }
    }

    // ============================================================== extrusion and speed
    [IoId("b1f0a6a2-3c1d-4f0e-9a51-0c6e5a7d1009")]
    public sealed class ExtrusionSpeedComponent : Component
    {
        public ExtrusionSpeedComponent() : base(Io.Name("Extrusion and Speed", "The values for the machine: one plane, one extrusion amount and one speed per path point. The speed is constant and never 0.", Io.Slicer, Group.Output)) { }
        public ExtrusionSpeedComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("SlicerExtrusionIcon");

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddGeneric("Toolpath", "T", "The finished path.");
            inputs.AddInteger("Compensation", "C", "How a changing layer height is handled:\n0 = Flow: speed stays constant, extrusion follows the height\n1 = Speed: extruder output stays constant, thin layers are printed faster").Set(0).Choices("Flow follows height", "Speed follows height");
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddPoint("Points", "P", "Path points.", Access.Twig);
            outputs.AddPlane("Planes", "Pl", "Tool planes; the normal is the tool axis.", Access.Twig);
            outputs.AddNumber("Extrusion", "E", "Extrusion for the move that ends at each point.", Access.Twig);
            outputs.AddNumber("Feed", "F", "Feed F for the machine in mm/min (mm/s x 60), for the move that ends at each point.", Access.Twig);
            outputs.AddText("Role", "R", "Wall, Bottom, Infill, Seam, Travel or Skirt.", Access.Twig);
            outputs.AddInteger("Layer", "L", "Layer index.", Access.Twig);
            outputs.AddText("Info", "I", "Length, volume and time.");
            outputs.AddPolyline("Path", "Pa", "Print path as polyline.");
            outputs.AddNumber("Layer Height", "H", "Local layer height at each point (mm).", Access.Twig);
        }

        protected override void Process(IDataAccess access)
        {
            var tp = Io.Path(access, 0); if (tp == null) return;
            int mode; access.GetItem(1, out mode);
            var r = PathEngine.Process(tp, mode == 1);
            access.SetTwig(0, tp.Points.ToArray(), null, null);
            access.SetTwig(1, r.Frames.ToArray(), null, null);
            access.SetTwig(2, r.Extrusion.ToArray(), null, null);
            access.SetTwig(3, r.Speed.ToArray(), null, null);
            access.SetTwig(4, tp.Roles.Select(x => x.ToString()).ToArray(), null, null);
            access.SetTwig(5, tp.Layers.ToArray(), null, null);
            string unit = tp.Settings.Machine != null ? tp.Settings.Machine.Unit : (tp.Settings.FilamentDiameter > 0 ? "mm filament" : "mm3");
            access.SetItem(6, $"{r.Length / 1000.0:0.00} m path, {r.PrintLength / 1000.0:0.00} m printed, {r.Volume / 1000.0:0.0} cm3, about {r.Minutes:0.0} min, E in {unit}");
            access.SetItem(7, tp.ToPolyline());
            access.SetTwig(8, tp.Heights.ToArray(), null, null);
        }
    }
}
