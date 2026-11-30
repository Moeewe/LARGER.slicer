using System;
using System.Collections.Generic;
using Rhino.Geometry;

namespace LARGERslicer.Toolpaths
{
    /// <summary>What a toolpath point is printing. The role belongs to the move that arrives at the point.</summary>
    public enum PathRole { Wall = 0, Bottom = 1, Infill = 2, Support = 3, Seam = 4, Travel = 5, Skirt = 6 }

    /// <summary>
    /// Print parameters shared by all slicer components, so bead width, layer height and speed
    /// are defined in exactly one place.
    /// </summary>
    public class PrintSettings
    {
        public double BeadWidth = 5.0;        // mm (house standard: 3 mm nozzle, 5 mm bead, 2 mm layer)
        public double LayerHeight = 2.0;      // mm
        public double FirstLayerHeight = 0.0; // mm, height of the first layer above the bed (part bottom); 0 = LayerHeight
        public double Overlap = 0.15;         // sideways overlap of neighbouring beads, 0..1
        public double Speed = 3000.0;         // mm/min, nominal print speed
        public double MinSpeed = 300.0;       // mm/min, lower limit when speed compensates height
        public double FirstLayerSpeed = 0.0;  // mm/min, 0 = Speed: the first layer (and the skirt) at this speed, for adhesion
        public double MinLayerTime = 0.0;     // s, 0 = off: shorter layers are printed slower (Process), never below MinSpeed
        public double ShortLapTime = 0.0;     // s, 0 = MinLayerTime: the minimum for short laps (shorter than min + 0.7464 x (max - min) of all lap lengths), as the printed head of 2024 (40 s short, 35 s long)
        public double MaxVolumeRate = 0.0;    // mm3/s, 0 = off: no move asks the extruder for more (Ginger about 330)
        public double SkinThickness = 0.0;    // mm, 0 = layer height: thickness of the skin where non-planar laps step mostly sideways (crown, under a chin); never below 0.4 x layer height (BeadLaw)
        public double MaxSpeed = 12000.0;     // mm/min, upper limit and travel speed
        public double MinRadius = 0.0;        // mm, 0 = half the bead width (at least half the nozzle: Ginger handbook)
        public double Flow = 1.0;             // global extrusion multiplier
        public double FilamentDiameter = 0.0; // mm, 0 = report extrusion as volume (mm3)
        public double Resolution = 2.0;       // mm, smallest point spacing of the path
        public bool Preview = false;          // fast mode: coarse meshing, no rounding
        public double Density = 1.25;         // g/cm3 of the printed material, for the weight in file names and reports
        public double Nozzle = 0.0;           // mm, 0 = not given (see Nozzles)
        /// <summary>mm/min per role (Wall, Infill, Bottom, Skirt ...); a role that is missing prints at Speed. Set by Print Tuning.</summary>
        public System.Collections.Generic.Dictionary<PathRole, double> RoleSpeeds;
        public double Coasting = 0.0;         // mm, 0 = off: the extruder stops this far before every stop or travel, so no blob forms (pellet screws run on)
        public double Prime = 0.0;            // mm, 0 = off: after a stop the first move gets the material of this much bead extra, so the bead starts full
        public double TravelLift = 0.0;       // mm, 0 = off: G-code machines lift the nozzle this far for travel moves (Z-hop)
        public Nozzles.Shape NozzleShape = Nozzles.Shape.Unknown;
        /// <summary>Close the gaps a solid fill leaves (narrower than a bead spacing) with a narrower bead, never narrower than the nozzle (GapFill).</summary>
        public bool GapFill = true;
        /// <summary>The narrowest bead a gap may get: the nozzle diameter, or 0.6 x the bead width when no nozzle is given.</summary>
        public double MinBeadWidth => Nozzle > 0 ? Math.Min(Nozzle, BeadWidth) : 0.6 * BeadWidth;
        public MachineProfile Machine = new MachineProfile();

        /// <summary>Height of the first layer: the nozzle runs this high above the bottom of the part.</summary>
        public double FirstLayer => FirstLayerHeight > 0 ? FirstLayerHeight : LayerHeight;
        public double PointSpacing => Preview ? Resolution * 3.0 : Resolution;
        /// <summary>Skin thickness used by the non-planar bead law: Skin Thickness, or the layer height when it is
        /// not set, and never below 0.4 x layer height (thinner beads are pressed flat).</summary>
        public double EffectiveSkin => Math.Max(0.4 * LayerHeight, SkinThickness > 0 ? SkinThickness : LayerHeight);
        /// <summary>
        /// Corner radius of the walls. Not set: half the bead width. The Ginger handbook asks for at least half
        /// the nozzle, and a bead is at least 1.5 nozzles wide (CEAD, Ginger), so half the bead is 0.75 nozzle
        /// or more; with a nozzle given the radius never goes below half of it. A full bead width as radius
        /// pulled 90 degree corners about 2 mm inwards (5 mm bead); half of it about 1 mm.
        /// </summary>
        public double EffectiveMinRadius => MinRadius > 0 ? MinRadius : Math.Max(0.5 * BeadWidth, 0.5 * Nozzle);
        /// <summary>Centre distance of two beads lying next to each other.</summary>
        public double BeadSpacing => BeadWidth * (1.0 - Math.Max(0.0, Math.Min(0.9, Overlap)));

        /// <summary>Cross section of a squashed bead (rectangle with round ends), mm2.</summary>
        public static double BeadArea(double width, double height)
        {
            if (width <= 0 || height <= 0) return 0;
            if (width >= height) return (width - height) * height + Math.PI * 0.25 * height * height;
            return Math.PI * 0.25 * width * height;
        }

        public PrintSettings Duplicate()
        {
            var d = (PrintSettings)MemberwiseClone();
            d.Machine = Machine?.Duplicate() ?? new MachineProfile();
            if (RoleSpeeds != null) d.RoleSpeeds = new System.Collections.Generic.Dictionary<PathRole, double>(RoleSpeeds);
            return d;
        }

        public override string ToString() =>
            Inv.F($"Print Settings (bead {BeadWidth:0.##} x {LayerHeight:0.##} mm, {Speed / 60:0.#} mm/s{(Preview ? ", preview" : "")})");
    }

    /// <summary>
    /// How a printer turns the path into an extrusion value. Machines differ: one wants the
    /// volume, another the filament length, another a value that the controller multiplies by its
    /// own screw or RPM factor. The profile only describes that conversion, so any printer can be
    /// added with numbers instead of code.
    /// E = cross section x length x Flow x Factor (x First Layer Factor on the first layer),
    /// divided by the filament area when a filament diameter is set.
    /// </summary>
    public class MachineProfile
    {
        public string Name = "Generic pellet extruder";
        /// <summary>Multiplies every extrusion value (calibration of the machine).</summary>
        public double Factor = 1.0;
        /// <summary>Extra multiplier on the first layer (squash or spare it).</summary>
        public double FirstLayerFactor = 1.0;
        /// <summary>0 = E is a volume; &gt;0 = E is the length of filament of this diameter.</summary>
        public double FilamentDiameter = 0.0;
        /// <summary>true = cross section width x height (as in many hand-made scripts); false = squashed bead with round sides.</summary>
        public bool RectangleSection = false;
        /// <summary>Unit shown next to E, e.g. "mm3", "mm filament", "x P1".</summary>
        public string Unit = "mm3";

        public MachineProfile Duplicate() => (MachineProfile)MemberwiseClone();

        public double Section(double width, double height)
        {
            if (width <= 0 || height <= 0) return 0;
            return RectangleSection ? width * height : PrintSettings.BeadArea(width, height);
        }

        public override string ToString() => Inv.F($"{Name} (E x {Factor:0.###}{(FirstLayerFactor != 1 ? Inv.F($", first layer x {FirstLayerFactor:0.##}") : "")}, {Unit})");

        /// <summary>Starting points. Weber 1.128 (a Cura value) and Ginger 0.21 are the factors of the GCODE MAKER in the FH Muenster definition at 100 % flow, applied to width x height x length.</summary>
        public static readonly string[] PresetNames =
        {
            "Generic \u00B7 Pellet extruder (E = volume in mm\u00B3)",
            "Generic \u00B7 Filament printer 1.75 mm (E = filament length)",
            "Generic \u00B7 Filament printer 2.85 mm (E = filament length)",
            "Weber Additive \u00B7 DXR25 on a robot (XE = volume x P1)",
            "Ginger Additive \u00B7 Ginger One (E = width x height x length x 0.21)",
        };

        /// <summary>The machine part of a preset name: "DXR25 on a robot" of "Weber Additive · DXR25 on a robot (...)".</summary>
        public static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int dot = name.IndexOf('\u00B7'); string n = dot >= 0 ? name.Substring(dot + 1).Trim() : name;
            int par = n.IndexOf(" ("); return par > 0 ? n.Substring(0, par) : n;
        }

        public static MachineProfile Preset(int i)
        {
            switch (i)
            {
                case 1: return new MachineProfile { Name = PresetNames[1], FilamentDiameter = 1.75, Unit = "mm filament" };
                case 2: return new MachineProfile { Name = PresetNames[2], FilamentDiameter = 2.85, Unit = "mm filament" };
                case 3: return new MachineProfile { Name = PresetNames[3], Factor = 1.128, RectangleSection = true, Unit = "x P1" };
                case 4: return new MachineProfile { Name = PresetNames[4], Factor = 0.21, RectangleSection = true, Unit = "mm (Ginger E)" };
                default: return new MachineProfile();
            }
        }
    }

    /// <summary>One slice: the contours of the model on one layer, already lifted to nozzle height.</summary>
    public class SliceLayer
    {
        public int Index;
        public Plane Plane;      // plane at nozzle height (top of the layer); normal = tool axis
        public double Height;    // layer height in mm
        public List<Polyline> Contours = new List<Polyline>();
        /// <summary>Wall number of each contour (0 = outermost). Null until Walls has run.</summary>
        public List<int> Rings;
        /// <summary>The plain walls before infill was spliced in; used to tell wall from infill.</summary>
        public List<Polyline> Reference;
        /// <summary>Role of each contour (null = all walls). Bottom fill and similar set this.</summary>
        public List<PathRole> ContourRoles;
        /// <summary>Ends of the fill paths. The wall starts next to one of them so the path can turn from the wall into the fill.</summary>
        public List<Point3d> EntryHints;
        /// <summary>Non-planar / multi-axis mapping. The contours are in flat space; null = ordinary planar slicing.</summary>
        public Warp Warp;
        /// <summary>Where a fill line was laid narrower than the bead width to close a gap (GapFill): points of the line and the
        /// bead width there. Continuous Path gives the path these widths. Null = none.</summary>
        public List<Point3d> NarrowAt;
        public List<double> NarrowWidth;

        /// <summary>The contours as they will be printed (mapped back when the layer is non-planar).</summary>
        public IEnumerable<Polyline> RealContours()
        {
            if (Warp == null) return Contours;
            if (_real == null || _realCount != Contours.Count)
            {
                var list = new List<Polyline>(Contours.Count);
                foreach (var c in Contours) list.Add(Warp.ToReal(c, 4.0));
                _real = list; _realCount = Contours.Count;
            }
            return _real;
        }
        private List<Polyline> _real;
        private int _realCount;

        public override string ToString() => Inv.F($"Layer {Index} ({Contours.Count} contour{(Contours.Count == 1 ? "" : "s")})");
    }

    /// <summary>
    /// A print path. Every point carries what the machine needs: tool axis, local layer height,
    /// bead width, flow factor and role. Height/flow/role describe the move that ends at the point.
    /// </summary>
    public class Toolpath
    {
        public List<Point3d> Points = new List<Point3d>();
        public List<Vector3d> Normals = new List<Vector3d>();
        public List<double> Heights = new List<double>();
        public List<double> Widths = new List<double>();
        public List<double> Flows = new List<double>();
        public List<PathRole> Roles = new List<PathRole>();
        public List<int> Layers = new List<int>();
        public PrintSettings Settings = new PrintSettings();
        /// <summary>Set when the path was mapped back from a non-planar / multi-axis slicing. The points are in real space.</summary>
        public Warp Warp;

        public int Count => Points.Count;

        public void Add(Point3d p, Vector3d normal, double height, double width, double flow, PathRole role, int layer)
        {
            Points.Add(p); Normals.Add(normal); Heights.Add(height); Widths.Add(width);
            Flows.Add(flow); Roles.Add(role); Layers.Add(layer);
        }

        public void AddFrom(Toolpath o, int i)
        {
            Add(o.Points[i], o.Normals[i], o.Heights[i], o.Widths[i], o.Flows[i], o.Roles[i], o.Layers[i]);
        }

        public Toolpath Duplicate()
        {
            var t = new Toolpath { Settings = Settings, Warp = Warp };
            t.Points.AddRange(Points); t.Normals.AddRange(Normals); t.Heights.AddRange(Heights);
            t.Widths.AddRange(Widths); t.Flows.AddRange(Flows); t.Roles.AddRange(Roles); t.Layers.AddRange(Layers);
            return t;
        }

        public Polyline ToPolyline() => new Polyline(Points);

        public double Length()
        {
            double l = 0;
            for (int i = 1; i < Points.Count; i++) l += Points[i].DistanceTo(Points[i - 1]);
            return l;
        }

        public override string ToString()
        {
            int layers = Layers.Count > 0 ? Layers[Layers.Count - 1] + 1 : 0;
            return Inv.F($"Toolpath ({Count} points, {layers} layers, {Length() / 1000.0:0.00} m)");
        }
    }
}
