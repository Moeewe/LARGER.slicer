using System; using System.Collections.Generic; using System.Linq; using System.Text; using System.IO;
using Rhino.Geometry; using LARGERslicer.Toolpaths;

namespace PathBench
{
    /// <summary>
    /// Sweep of the slicing chain (Slice -> Easy Slicer chain: walls, bottom/top, infill, continuous path,
    /// round corners, skirt, check) over test shapes and settings. Every result is measured independently
    /// of the plug-in's own check: travel moves inside the part, crossings of printed lines in a layer,
    /// printed lines closer than the bead spacing allows (half on each other, on top of each other),
    /// beads beside the layer below, broken values. G-code of each case is written for gcode_audit.py.
    /// Loaded into a Rhino 8 slot and called by reflection (run.csx).
    /// </summary>
    public static class B
    {
        static readonly System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        static string F(double v) => v.ToString("0.###", ci);

        // ------------------------------------------------------------------ shapes
        static Brep Ext(Curve c, double h) => Extrusion.Create(c, h, true)?.ToBrep();
        static Curve Poly(params double[] xy)
        {
            var pts = new List<Point3d>();
            for (int i = 0; i + 1 < xy.Length; i += 2) pts.Add(new Point3d(xy[i], xy[i + 1], 0));
            pts.Add(pts[0]);
            return new PolylineCurve(pts);
        }
        static Curve Star(int n, double r0, double r1)
        {
            var pts = new List<Point3d>();
            for (int i = 0; i < 2 * n; i++) { double a = Math.PI * i / n; double r = i % 2 == 0 ? r1 : r0; pts.Add(new Point3d(r * Math.Cos(a), r * Math.Sin(a), 0)); }
            pts.Add(pts[0]);
            return new PolylineCurve(pts);
        }
        static Brep Diff(Brep a, params Brep[] b)
        {
            var r = Brep.CreateBooleanDifference(new[] { a }, b, 0.01);
            return r != null && r.Length > 0 ? r[0] : null;
        }
        static Brep Cyl(double x, double y, double r, double h, double z0 = 0) => new Cylinder(new Circle(new Plane(new Point3d(x, y, z0), Vector3d.ZAxis), r), h).ToBrep(true, true);

        public static Dictionary<string, Func<double, List<object>>> Shapes = new Dictionary<string, Func<double, List<object>>>
        {
            ["cylinder"] = h => new List<object> { Cyl(0, 0, 100, h) },
            ["box"] = h => new List<object> { new Box(Plane.WorldXY, new Interval(-100, 100), new Interval(-60, 60), new Interval(0, h)).ToBrep() },
            ["star"] = h => new List<object> { Ext(Star(7, 50, 110), h) },
            ["lshape"] = h => new List<object> { Ext(Poly(-100, -100, 100, -100, 100, -20, -20, -20, -20, 100, -100, 100), h) },
            ["tube"] = h => new List<object> { Diff(Cyl(0, 0, 100, h), Cyl(0, 0, 60, h + 20, -10)) },
            ["plateholes"] = h => new List<object> { Diff(new Box(Plane.WorldXY, new Interval(-120, 120), new Interval(-70, 70), new Interval(0, h)).ToBrep(), Cyl(-60, 0, 30, h + 20, -10), Cyl(60, 0, 20, h + 20, -10)) },
            ["thinwall"] = h => new List<object> { new Box(Plane.WorldXY, new Interval(-100, 100), new Interval(-4, 4), new Interval(0, h)).ToBrep() },
            ["wedge"] = h => new List<object> { Ext(Poly(-100, -30, 100, -1.5, 100, 1.5, -100, 30), h) },
            ["islands"] = h => new List<object> { Cyl(-70, 0, 40, h), Cyl(70, 0, 40, h) },
            ["ellipse"] = h => new List<object> { Ext(new Ellipse(Plane.WorldXY, 120, 30).ToNurbsCurve(), h) },
            ["vase"] = h =>
            {
                var cs = new List<Curve>();
                for (int i = 0; i <= 4; i++)
                {
                    double z = h * i / 4.0, r = 70 + 25 * Math.Sin(i * 1.3);
                    var c = new Circle(new Plane(new Point3d(8 * Math.Sin(i), 6 * Math.Cos(i), z), Vector3d.ZAxis), r).ToNurbsCurve();
                    cs.Add(c);
                }
                var lofts = Brep.CreateFromLoft(cs, Point3d.Unset, Point3d.Unset, LoftType.Normal, false);
                var b = lofts[0].CapPlanarHoles(0.01) ?? lofts[0];
                return new List<object> { b };
            },
            ["dome"] = h =>
            {
                var s = new Sphere(new Point3d(0, 0, -20), 90).ToBrep();
                var box = new Box(Plane.WorldXY, new Interval(-200, 200), new Interval(-200, 200), new Interval(0, 200)).ToBrep();
                var r = Brep.CreateBooleanIntersection(s, box, 0.01);
                return new List<object> { r[0] };
            },
            ["openwall"] = h =>
            {
                var crv = Curve.CreateInterpolatedCurve(new[] { new Point3d(-120, 0, 0), new Point3d(-60, 50, 0), new Point3d(0, 0, 0), new Point3d(60, -50, 0), new Point3d(120, 0, 0) }, 3);
                return new List<object> { Surface.CreateExtrusion(crv, new Vector3d(0, 0, h)).ToBrep() };
            },
        };

        // ------------------------------------------------------------------ one case
        public class Case
        {
            public string Shape; public double Bead = 5, Layer = 2, Height = 30;
            public EasySlicer.Options O = new EasySlicer.Options();
            public string Name => $"{Shape}_b{F(Bead)}_w{O.Walls}_i{O.Infill}_bt{O.BottomLayers}_tp{O.TopLayers}_sp{(O.Spiral ? 1 : 0)}_pos{O.WallPosition}_se{O.Seam}_br{O.BrimSide}_bg{(O.Bridge ? 1 : 0)}";
        }

        public static List<Case> AllCases(string filter)
        {
            var list = new List<Case>();
            var beads = new[] { (5.0, 2.0, 30.0), (8.0, 3.0, 36.0), (3.0, 1.0, 16.0) };
            foreach (var shape in Shapes.Keys)
                foreach (var (b, l, h) in beads)
                {
                    Func<Case> mk = () => new Case { Shape = shape, Bead = b, Layer = l, Height = h };
                    for (int w = 1; w <= 3; w++)
                        for (int inf = 0; inf <= 8; inf++)
                        { var c = mk(); c.O.Walls = w; c.O.Infill = inf; list.Add(c); }
                    { var c = mk(); c.O.Spiral = true; list.Add(c); }
                    { var c = mk(); c.O.Walls = 2; c.O.BottomLayers = 3; c.O.TopLayers = 3; c.O.Infill = 6; list.Add(c); }
                    { var c = mk(); c.O.Walls = 2; c.O.BottomLayers = 3; list.Add(c); }
                    { var c = mk(); c.O.Walls = 1; c.O.BottomLayers = 2; c.O.BottomPattern = 2; list.Add(c); }
                    { var c = mk(); c.O.Walls = 2; c.O.WallPosition = 1; list.Add(c); }
                    { var c = mk(); c.O.Walls = 2; c.O.WallPosition = 2; list.Add(c); }
                    { var c = mk(); c.O.Walls = 2; c.O.Seam = 1; list.Add(c); }
                    { var c = mk(); c.O.Walls = 1; c.O.Seam = 2; list.Add(c); }
                    { var c = mk(); c.O.Walls = 2; c.O.BrimSide = 3; list.Add(c); }
                    { var c = mk(); c.O.Walls = 2; c.O.Bridge = false; list.Add(c); }
                }
            if (!string.IsNullOrEmpty(filter))
            {
                var parts = filter.Split(';');
                list = list.Where(c => parts.All(p => c.Name.Contains(p))).ToList();
            }
            return list;
        }

        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
        /// <summary>Switch for comparisons: close the gaps of solid layers with a narrower bead (PrintSettings.GapFill).</summary>
        public static bool GapFill = true;

        public static string RunOne(Case c, string outDir, out Toolpath tp, out List<SliceLayer> layersOut)
        {
            tp = null; layersOut = null;
            var st = new PrintSettings { BeadWidth = c.Bead, LayerHeight = c.Layer, Resolution = Math.Min(2.0, c.Bead * 0.4) };
            st.Machine = MachineDefinition.GingerOne().Profile;
            st.GapFill = GapFill;
            string key = c.Shape + "_" + F(c.Height) + "_" + F(st.Resolution);
            if (!meshCache.TryGetValue(key, out var mesh))
            {
                var geo = Shapes[c.Shape](c.Height);
                if (geo.Any(g => g == null)) return "shape failed";
                // move to the bed of the Ginger (positive coordinates)
                var moved = geo.Select(g => { var d = ((GeometryBase)g).Duplicate(); d.Translate(new Vector3d(400, 400, 0)); return (object)d; }).ToList();
                double tol = Math.Max(0.01, st.Resolution * 0.025);
                mesh = SliceEngine.ToMesh(moved, tol, new List<string>());
                meshCache[key] = mesh;
            }
            if (mesh == null) return "mesh failed";
            var log = new List<string>();
            var layers = SliceEngine.Slice(mesh, Plane.WorldXY, st.LayerHeight, st.PointSpacing, log, null, st.FirstLayerHeight);
            var r = EasySlicer.Run(layers, st, c.O);
            layersOut = r.Layers;
            tp = r.Path;
            if (tp == null || tp.Count < 2) return "no path: " + string.Join(" | ", r.Notes.Take(3));
            if (outDir != null)
            {
                try
                {
                    var g = MachineGCode.Build(tp, MachineDefinition.GingerOne());
                    File.WriteAllLines(Path.Combine(outDir, c.Name + ".gcode"), g.Lines);
                }
                catch (Exception e) { return "gcode failed: " + e.Message; }
            }
            return "ok" + (r.Check != null && !r.Check.Ok ? " check:" + string.Join(" / ", r.Check.Report.Take(2)).Replace("\t", " ").Replace("\n", " ") : "") +
                   (r.Notes.Count > 0 ? " notes:" + string.Join(" / ", r.Notes.Take(4)).Replace("\t", " ").Replace("\n", " ") : "");
        }

        // ------------------------------------------------------------------ measuring
        public class M
        {
            public int AdaptedCross, Layers, Travels, TravelInside, Crossings, Unsupported, Broken, Points;
            public double Printed, CloseLen, DoubleLen, AdaptedLen, MaxShift, MinD = double.MaxValue;
            public List<string> Where = new List<string>();
            public string Row() => $"{Layers}\t{Points}\t{Printed / 1000:0.00}\t{TravelInside}\t{Crossings}\t{F(CloseLen)}\t{F(DoubleLen)}\t{Unsupported}\t{F(MaxShift)}\t{Broken}\t{(MinD == double.MaxValue ? "-" : F(MinD))}\t{F(AdaptedLen)}\t{AdaptedCross}";
            public static string Head => "layers\tpoints\tprinted_m\ttravel_in\tcross\tclose_mm\tdouble_mm\tunsup\tmaxshift\tbroken\tmin_d\tadapted_mm\tadapted_x";
        }

        struct Seg { public Point3d A, B; public double S0, S1, Flow; public int I; public bool Adapted; }

        static bool Cross(Point3d a, Point3d b, Point3d c, Point3d d)
        {
            double d1 = Orient(c, d, a), d2 = Orient(c, d, b), d3 = Orient(a, b, c), d4 = Orient(a, b, d);
            const double e = 1e-9;
            return ((d1 > e && d2 < -e) || (d1 < -e && d2 > e)) && ((d3 > e && d4 < -e) || (d3 < -e && d4 > e));
        }
        static double Orient(Point3d a, Point3d b, Point3d c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        // XY distance from p to segment ab; double.MaxValue when the closest point lies more than dzMax above or below p
        static double DistSeg(Point3d p, Point3d a, Point3d b, double dzMax = double.MaxValue)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, L = dx * dx + dy * dy;
            double t = L < 1e-18 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / L));
            if (Math.Abs(a.Z + t * (b.Z - a.Z) - p.Z) > dzMax) return double.MaxValue;
            double x = a.X + t * dx - p.X, y = a.Y + t * dy - p.Y;
            return Math.Sqrt(x * x + y * y);
        }

        public static M Measure(Toolpath tp)
        {
            var m = new M();
            var st = tp.Settings; double w = st.BeadWidth, s = st.BeadSpacing;
            int n = tp.Count; m.Points = n;
            // broken values
            for (int i = 0; i < n; i++)
            {
                var p = tp.Points[i];
                if (!p.IsValid || double.IsNaN(tp.Flows[i]) || double.IsNaN(tp.Heights[i]) || tp.Flows[i] < 0 || (tp.Flows[i] > 0 && (tp.Heights[i] <= 0 || tp.Widths[i] <= 0))) m.Broken++;
                if (i > 0 && tp.Points[i].DistanceTo(tp.Points[i - 1]) < 1e-9 && tp.Flows[i] > 0) m.Broken++;
            }
            Func<int, bool> printed = i => i > 0 && tp.Flows[i] > 0 && tp.Roles[i] != PathRole.Travel && tp.Roles[i] != PathRole.Skirt;
            int first = -1, last = -1;
            for (int i = 1; i < n; i++) if (printed(i)) { if (first < 0) first = i; last = i; }
            for (int i = Math.Max(1, first); i <= last; i++)
                if (!printed(i) && tp.Roles[i] != PathRole.Skirt && tp.Points[i].DistanceTo(tp.Points[i - 1]) > 1.0 && (i == 1 || printed(i - 1))) m.TravelInside++;

            // segments per layer with arc length along the printed path
            var byLayer = new SortedDictionary<int, List<Seg>>();
            double arc = 0;
            for (int i = 1; i < n; i++)
            {
                double L = tp.Points[i].DistanceTo(tp.Points[i - 1]);
                if (printed(i))
                {
                    if (!byLayer.TryGetValue(tp.Layers[i], out var l)) byLayer[tp.Layers[i]] = l = new List<Seg>();
                    l.Add(new Seg { A = tp.Points[i - 1], B = tp.Points[i], S0 = arc, S1 = arc + L, I = i, Flow = tp.Flows[i], Adapted = tp.Flows[i] < 0.95 || tp.Heights[i] < 0.9 * tp.Settings.LayerHeight && tp.Layers[i] > 0 });
                    m.Printed += L;
                }
                arc += L;
            }
            m.Layers = byLayer.Count;
            double cell = w;
            Func<double, double, long> key = (x, y) => ((long)Math.Floor(x / cell) * 73856093L) ^ ((long)Math.Floor(y / cell) * 19349663L);
            Dictionary<long, List<int>> Grid(List<Seg> segs)
            {
                var g = new Dictionary<long, List<int>>();
                for (int k = 0; k < segs.Count; k++)
                {
                    var a = segs[k].A; var b = segs[k].B;
                    int x0 = (int)Math.Floor(Math.Min(a.X, b.X) / cell), x1 = (int)Math.Floor(Math.Max(a.X, b.X) / cell);
                    int y0 = (int)Math.Floor(Math.Min(a.Y, b.Y) / cell), y1 = (int)Math.Floor(Math.Max(a.Y, b.Y) / cell);
                    for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++)
                        { long kk = ((long)x * 73856093L) ^ ((long)y * 19349663L); if (!g.TryGetValue(kk, out var li)) g[kk] = li = new List<int>(); li.Add(k); }
                }
                return g;
            }
            double dz = 0.5 * st.LayerHeight;
            List<Seg> prev = null; Dictionary<long, List<int>> prevGrid = null; bool firstLayer = true;
            foreach (var kv in byLayer)
            {
                var segs = kv.Value; var g = Grid(segs);
                // crossings
                var seen = new HashSet<long>();
                foreach (var li in g.Values)
                    for (int a = 0; a < li.Count; a++)
                        for (int b = a + 1; b < li.Count; b++)
                        {
                            int i = Math.Min(li[a], li[b]), j = Math.Max(li[a], li[b]);
                            if (j - i <= 1 || segs[j].I - segs[i].I <= 1) continue;
                            long pk = ((long)i << 32) | (uint)j; if (!seen.Add(pk)) continue;
                            double zi0 = Math.Min(segs[i].A.Z, segs[i].B.Z), zi1 = Math.Max(segs[i].A.Z, segs[i].B.Z), zj0 = Math.Min(segs[j].A.Z, segs[j].B.Z), zj1 = Math.Max(segs[j].A.Z, segs[j].B.Z);
                            if (zj0 > zi1 + dz || zi0 > zj1 + dz) continue;
                            if (!Cross(segs[i].A, segs[i].B, segs[j].A, segs[j].B)) continue;
                            if (segs[i].Adapted || segs[j].Adapted) { m.AdaptedCross++; continue; } // a bead laid onto another with less material

                            { m.Crossings++; if (m.Where.Count < 6) m.Where.Add($"X L{kv.Key} ({segs[i].A.X:0},{segs[i].A.Y:0})"); }
                        }
                // closeness: samples against segments far along the path
                double K = 3.0 * w;
                foreach (var sg in segs)
                {
                    double L = sg.S1 - sg.S0; int k = Math.Max(1, (int)Math.Ceiling(L / (0.25 * w)));
                    for (int t = 0; t < k; t++)
                    {
                        double u = (t + 0.5) / k; var q = sg.A + (sg.B - sg.A) * u; double sq = sg.S0 + u * L;
                        double best = double.MaxValue; bool bestAdapted = false;
                        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                            if (g.TryGetValue(key(q.X + dx * cell, q.Y + dy * cell), out var li))
                                foreach (int o in li)
                                {
                                    var so = segs[o];
                                    if (so.S1 > sq - K && so.S0 < sq + K) continue;
                                    double d = DistSeg(q, so.A, so.B, dz); if (d < best) { best = d; bestAdapted = so.Adapted; }
                                }
                        if (best < m.MinD) m.MinD = best;
                        double piece = L / k;
                        // a move whose material the engine reduced because it lies into a bead (ramp, closing pass): counted apart
                        if (best < 0.9 * s && (sg.Adapted || bestAdapted)) { m.AdaptedLen += piece; continue; }
                        if (best < 0.5 * w) { m.DoubleLen += piece; if (m.Where.Count < 6 && best < 0.25 * w) m.Where.Add($"D L{kv.Key} ({q.X:0},{q.Y:0}) d={best:0.0}"); }
                        else if (best < 0.9 * s) m.CloseLen += piece;
                    }
                }
                // support by the layer below (flat layers: XY distance to the printed path below)
                if (!firstLayer && prev != null)
                {
                    foreach (var sg in segs)
                    {
                        var q = sg.B; double best = double.MaxValue;
                        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                            if (prevGrid.TryGetValue(key(q.X + dx * cell, q.Y + dy * cell), out var li))
                                foreach (int o in li) { double d = DistSeg(q, prev[o].A, prev[o].B); if (d < best) best = d; }
                        if (best > 0.5 * w * 1.05) { m.Unsupported++; if (m.Where.Count < 8) m.Where.Add($"U L{kv.Key} ({q.X:0.0},{q.Y:0.0}) {best:0.0}"); }
                        if (best < double.MaxValue && best > m.MaxShift) m.MaxShift = best;
                    }
                }
                prev = segs; prevGrid = g; firstLayer = false;
            }
            return m;
        }

        /// <summary>Points of the first case matching the filter: index, layer, role, flow, x y z; only those within r of (x,y) when r > 0, else the last 'count'.</summary>
        public static string Dump(string filter, double x, double y, double r, int count)
        {
            var c = AllCases(filter).FirstOrDefault(); if (c == null) return "no case";
            string st = RunOne(c, null, out var tp, out _);
            var sb = new StringBuilder(c.Name + " " + st + "\n");
            int from = r > 0 ? 0 : Math.Max(0, tp.Count - count);
            for (int i = from; i < tp.Count; i++)
            {
                var p = tp.Points[i];
                if (r > 0 && Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y)) > r) continue;
                sb.Append($"{i}\tL{tp.Layers[i]}\t{tp.Roles[i]}\tf={tp.Flows[i]:0.###}\th={tp.Heights[i]:0.##}\tw={tp.Widths[i]:0.##}\t{p.X:0.00}\t{p.Y:0.00}\t{p.Z:0.00}\n");
            }
            return sb.ToString();
        }

        /// <summary>A toolpath of the plug-in copy that Grasshopper loaded (another assembly than this bench's copy), copied by reflection.</summary>
        public static Toolpath Copy(object foreign)
        {
            var t = foreign.GetType();
            object F(string n) => t.GetField(n)?.GetValue(foreign) ?? t.GetProperty(n)?.GetValue(foreign);
            var tp = new Toolpath();
            tp.Points = new List<Point3d>((IEnumerable<Point3d>)F("Points"));
            tp.Normals = new List<Vector3d>((IEnumerable<Vector3d>)F("Normals"));
            tp.Heights = new List<double>((IEnumerable<double>)F("Heights"));
            tp.Widths = new List<double>((IEnumerable<double>)F("Widths"));
            tp.Flows = new List<double>((IEnumerable<double>)F("Flows"));
            tp.Layers = new List<int>((IEnumerable<int>)F("Layers"));
            tp.Roles = ((System.Collections.IEnumerable)F("Roles")).Cast<object>().Select(r => (PathRole)Convert.ToInt32(r)).ToList();
            var st = F("Settings"); var stt = st.GetType();
            double D(string n) => Convert.ToDouble(stt.GetField(n).GetValue(st));
            tp.Settings = new PrintSettings { BeadWidth = D("BeadWidth"), LayerHeight = D("LayerHeight"), Overlap = D("Overlap") };
            tp.Warp = F("Warp") == null ? null : tp.Warp; // non-planar: measured in world space (approximate)
            return tp;
        }

        /// <summary>Measures a foreign toolpath; the row plus a flag whether it had a warp (non-planar: crossings and spacing are only approximate in world space).</summary>
        public static string MeasureForeign(object foreign)
        {
            var tp = Copy(foreign);
            var t = foreign.GetType(); bool warp = (t.GetField("Warp")?.GetValue(foreign)) != null;
            bool tilted = tp.Normals.Any(n => Math.Abs(n.Z) < 0.999);
            var m = Measure(tp);
            return m.Row() + $"\tbead={F(tp.Settings.BeadWidth)} layer={F(tp.Settings.LayerHeight)}{(warp ? " warp" : "")}{(tilted ? " tilted" : "")}\t" + string.Join("; ", m.Where);
        }

        /// <summary>The travel runs (moves without extrusion) between the first and the last printed move, with roles around them.</summary>
        public static string Travels(object foreign)
        {
            var tp = foreign is Toolpath own ? own : Copy(foreign);
            var sb = new StringBuilder();
            int first = -1, last = -1;
            for (int i = 1; i < tp.Count; i++) if (tp.Flows[i] > 0 && tp.Roles[i] != PathRole.Travel && tp.Roles[i] != PathRole.Skirt) { if (first < 0) first = i; last = i; }
            for (int i = Math.Max(1, first); i <= last; i++)
            {
                bool pr(int k) => tp.Flows[k] > 0 && tp.Roles[k] != PathRole.Travel && tp.Roles[k] != PathRole.Skirt;
                if (pr(i) || !pr(i - 1)) continue;
                int j = i; double len = 0; while (j <= last && !pr(j)) { len += tp.Points[j].DistanceTo(tp.Points[j - 1]); j++; }
                if (len < 1.0) continue;
                sb.Append($"travel {i}..{j - 1} L{tp.Layers[i]} {len:0.0} mm from {tp.Roles[i - 1]} ({tp.Points[i - 1].X:0.0},{tp.Points[i - 1].Y:0.0},{tp.Points[i - 1].Z:0.0}) via {string.Join(",", Enumerable.Range(i, j - i).Select(k => tp.Roles[k] + (tp.Flows[k] > 0 ? "+" : "")).Distinct())} to {(j < tp.Count ? tp.Roles[j].ToString() : "-")} ({(j < tp.Count ? $"{tp.Points[j].X:0.0},{tp.Points[j].Y:0.0},{tp.Points[j].Z:0.0}" : "")})\n");
            }
            return sb.ToString();
        }

        public static string TravelsOf(string filter)
        {
            var c = AllCases(filter).FirstOrDefault(); if (c == null) return "no case";
            RunOne(c, null, out var tp, out _);
            return c.Name + "\n" + Travels(tp);
        }

        /// <summary>Continuous Path options Easy Slicer does not use: seam gap (ramp length), a seam point, spiral; walls 1-2.</summary>
        public static string SeamSweep(string outDir)
        {
            Directory.CreateDirectory(outDir);
            string tsv = Path.Combine(outDir, "results.tsv");
            File.WriteAllText(tsv, "case\tms\t" + M.Head + "\tstatus\twhere\n");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int n = 0;
            foreach (var shape in new[] { "cylinder", "box", "star", "lshape", "tube", "ellipse", "vase", "wedge" })
                foreach (int walls in new[] { 1, 2 })
                    foreach (double gap in new[] { 0.0, 15.0, 40.0 })
                        foreach (int seamKind in new[] { 0, 1 })
                            foreach (bool spiral in new[] { false, true })
                            {
                                if (spiral && (walls > 1 || gap > 0)) continue;
                                string name = $"{shape}_w{walls}_gap{gap:0}_seam{seamKind}_{(spiral ? "spiral" : "layered")}";
                                long t0 = sw.ElapsedMilliseconds; string status; M m = null;
                                try
                                {
                                    var st = new PrintSettings { BeadWidth = 5, LayerHeight = 2, Resolution = 2 };
                                    st.Machine = MachineDefinition.GingerOne().Profile;
                                    var geo = Shapes[shape](30).Select(g => { var d = ((GeometryBase)g).Duplicate(); d.Translate(new Vector3d(400, 400, 0)); return (object)d; }).ToList();
                                    var mesh = SliceEngine.ToMesh(geo, 0.05, new List<string>());
                                    var log = new List<string>();
                                    var layers = SliceEngine.Slice(mesh, Plane.WorldXY, st.LayerHeight, st.PointSpacing, log, null, 0);
                                    layers = FillEngine.Walls(layers, st, walls, 0, log);
                                    GeometryBase seam = seamKind == 1 ? new Rhino.Geometry.Point(new Point3d(400 + 300, 400 + 40, 0)) : null;
                                    var tp = PathEngine.Build(layers, st, spiral ? ContinuousMode.Spiral : ContinuousMode.Layered, seam, gap, false, log, true, SeamMode.Fixed);
                                    tp = PathEngine.Round(tp, st.EffectiveMinRadius, 0, out _, out _, log);
                                    tp = LeadEngine.StartEnd(tp, 1, 0, 0, 0, 10 * st.BeadWidth, 4 * st.BeadWidth, null, 0, log);
                                    var chk = LeadEngine.Check(tp, 0);
                                    m = Measure(tp);
                                    File.WriteAllLines(Path.Combine(outDir, name + "_b5_.gcode"), MachineGCode.Build(tp, MachineDefinition.GingerOne()).Lines);
                                    status = (chk.Ok ? "ok" : "CHECK: " + string.Join(" / ", chk.Report.Take(2))) + " | " + string.Join(" / ", log.Distinct().Take(3));
                                }
                                catch (Exception e) { status = "EXCEPTION " + e.GetType().Name + ": " + e.Message; }
                                File.AppendAllText(tsv, $"{name}\t{sw.ElapsedMilliseconds - t0}\t{(m == null ? string.Join("\t", Enumerable.Repeat("-", 13)) : m.Row())}\t{status.Replace("\t", " ").Replace("\n", " ")}\t{(m == null ? "" : string.Join("; ", m.Where))}\n");
                                n++;
                            }
            return n + " cases";
        }

        // ------------------------------------------------------------------ sweep with a time budget
        public static string Sweep(string outDir, string filter, int start, double seconds)
        {
            Directory.CreateDirectory(outDir);
            var cases = AllCases(filter);
            string tsv = Path.Combine(outDir, "results.tsv");
            if (start == 0 && !File.Exists(tsv)) File.WriteAllText(tsv, "case\tms\t" + M.Head + "\tstatus\twhere\n");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int i = start;
            for (; i < cases.Count && sw.Elapsed.TotalSeconds < seconds; i++)
            {
                var c = cases[i]; var t0 = sw.ElapsedMilliseconds; string status; M m = null;
                try
                {
                    status = RunOne(c, outDir, out var tp, out _);
                    if (tp != null && tp.Count > 1) m = Measure(tp);
                }
                catch (Exception e) { status = "EXCEPTION " + e.GetType().Name + ": " + e.Message + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim(); }
                File.AppendAllText(tsv, $"{c.Name}\t{sw.ElapsedMilliseconds - t0}\t{(m == null ? string.Join("\t", Enumerable.Repeat("-", 13)) : m.Row())}\t{status.Replace("\t", " ").Replace("\n", " ")}\t{(m == null ? "" : string.Join("; ", m.Where))}\n");
            }
            foreach (var mm in meshCache.Values) mm?.Dispose();
            meshCache.Clear();
            return $"next={i} of {cases.Count}";
        }
    }
}
