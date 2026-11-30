using System; using System.Collections.Generic; using System.Linq; using System.Text; using System.IO;
using Rhino.Geometry; using LARGERslicer.Toolpaths; using Clipper2Lib;

namespace PathBench
{
    /// <summary>
    /// Holes in solid layers: what of the part's cross-section no bead covers. For the first two
    /// (bottom) layers of each case: target = the slice outline of the part, covered = every printed
    /// move of that layer swept with its own bead width (round ends). The rest is split into pieces;
    /// each piece gets its widest point (largest circle inside it). A piece at least a quarter bead
    /// wide is a gap a bead could have gone into; thinner slivers are where neighbouring beads meet.
    /// </summary>
    public static class Gaps
    {
        static readonly System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
        static string F(double v) => v.ToString("0.##", ci);

        public static Dictionary<string, Func<double, List<object>>> More = new Dictionary<string, Func<double, List<object>>>
        {
            ["triangle"] = h => new List<object> { Ext(Poly(-110, -40, 110, -40, 60, 45), h) },
            ["spikes"] = h => new List<object> { Ext(Star(5, 35, 115), h) },
            ["rounded"] = h => new List<object> { Ext(Curve.JoinCurves(new Curve[] { new Rectangle3d(Plane.WorldXY, new Interval(-90, 90), new Interval(-55, 55)).ToNurbsCurve() })[0], h) },
            ["drop"] = h => new List<object> { Ext(Curve.CreateInterpolatedCurve(new[] { new Point3d(-100, 0, 0), new Point3d(0, 50, 0), new Point3d(60, 30, 0), new Point3d(110, 0, 0), new Point3d(60, -30, 0), new Point3d(0, -50, 0), new Point3d(-100, 0, 0) }, 3, CurveKnotStyle.ChordPeriodic), h) },
        };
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

        public class Piece { public double Area, Wide; public Point2d At; public PathD Ring; }

        /// <summary>Uncovered pieces of one layer.</summary>
        public static List<Piece> Uncovered(SliceLayer slice, Toolpath tp, int layerIndex, out double targetArea)
        {
            var target = new PathsD();
            foreach (var c in slice.Contours)
            {
                if (c.Count < 4 || c[0].DistanceTo(c[c.Count - 1]) > 1e-3) continue;
                var p = new PathD(); foreach (var q in c) p.Add(new PointD(q.X, q.Y)); target.Add(p);
            }
            target = Clipper.Union(target, FillRule.EvenOdd);
            targetArea = Math.Abs(Clipper.Area(target));
            var cover = new PathsD();
            for (int i = 1; i < tp.Count; i++)
            {
                if (tp.Layers[i] != layerIndex || tp.Flows[i] <= 0 || tp.Roles[i] == PathRole.Travel || tp.Roles[i] == PathRole.Skirt) continue;
                Point3d a = tp.Points[i - 1], b = tp.Points[i];
                if (a.DistanceTo(b) < 1e-6) continue;
                double w = 0.5 * (tp.Widths[i] + tp.Widths[i - 1]) * Math.Min(1.0, tp.Flows[i]);
                var seg = new PathsD { new PathD { new PointD(a.X, a.Y), new PointD(b.X, b.Y) } };
                cover.AddRange(Clipper.InflatePaths(seg, 0.5 * w, JoinType.Round, EndType.Round, 2.0, 3));
            }
            cover = Clipper.Union(cover, FillRule.NonZero);
            var rest = Clipper.Difference(target, cover, FillRule.NonZero, 3);
            var list = new List<Piece>();
            foreach (var r in rest)
            {
                double ar = Clipper.Area(r);
                if (ar <= 0.5) continue;   // holes of the rest (positive pieces only) and specks
                // widest point: grow the inset until nothing is left
                double lo = 0, hi = 50;
                var one = new PathsD { r };
                for (int k = 0; k < 14; k++)
                {
                    double mid = 0.5 * (lo + hi);
                    var ins = Clipper.InflatePaths(one, -mid, JoinType.Round, EndType.Polygon, 2.0, 3);
                    if (ins != null && ins.Count > 0 && ins.Sum(x => Math.Abs(Clipper.Area(x))) > 1e-4) lo = mid; else hi = mid;
                }
                var at = Clipper.InflatePaths(one, -0.9 * lo, JoinType.Round, EndType.Polygon, 2.0, 3);
                var c0 = at != null && at.Count > 0 && at[0].Count > 0 ? at[0][0] : r[0];
                list.Add(new Piece { Area = ar, Wide = 2 * lo, At = new Point2d(c0.x, c0.y), Ring = r });
            }
            return list;
        }

        public static string Notes(string shape, double bead, double layer, int pattern, int walls)
        {
            foreach (var kv in More) if (!B.Shapes.ContainsKey(kv.Key)) B.Shapes[kv.Key] = kv.Value;
            var st = new PrintSettings { BeadWidth = bead, LayerHeight = layer, Resolution = Math.Min(2.0, bead * 0.4) };
            st.Machine = MachineDefinition.GingerOne().Profile;
            var geo = B.Shapes[shape](4 * layer).Select(g => { var d = ((GeometryBase)g).Duplicate(); d.Translate(new Vector3d(400, 400, 0)); return (object)d; }).ToList();
            var mesh = SliceEngine.ToMesh(geo, Math.Max(0.01, st.Resolution * 0.025), new List<string>());
            var layers = SliceEngine.Slice(mesh, Plane.WorldXY, st.LayerHeight, st.PointSpacing, new List<string>(), null, st.FirstLayerHeight);
            var o = new EasySlicer.Options { Walls = walls, BottomLayers = 2, BottomPattern = pattern };
            var r = EasySlicer.Run(layers, st, o);
            int narrow = r.Layers.Sum(l => l.NarrowAt?.Count ?? 0);
            var raw = PathEngine.Build(r.Layers, st, ContinuousMode.Layered, null, 0, false, new List<string>(), true, SeamMode.Fixed);
            int zeroRaw = 0; for (int k = 1; k < raw.Count; k++) if (raw.Flows[k] <= 0 && raw.Roles[k] == PathRole.Bottom) zeroRaw++;
            var rnd = PathEngine.Round(raw, st.EffectiveMinRadius, 0, out _, out _, new List<string>());
            int zeroRnd = 0; for (int k = 1; k < rnd.Count; k++) if (rnd.Flows[k] <= 0 && rnd.Roles[k] == PathRole.Bottom) zeroRnd++;
            int zeroEnd = 0; for (int k = 1; k < r.Path.Count; k++) if (r.Path.Flows[k] <= 0 && r.Path.Roles[k] == PathRole.Bottom) zeroEnd++;
            {
                var sb = new StringBuilder(); var tp = r.Path; int li = tp.Layers[tp.Roles.FindIndex(x => x == PathRole.Bottom)];
                foreach (var c in layers.First(x => x.Index == li).Contours) sb.AppendLine("T " + string.Join(" ", c.Select(q => F(q.X) + "," + F(q.Y))));
                for (int k = 1; k < tp.Count; k++)
                {
                    if (tp.Layers[k] != li || tp.Roles[k] == PathRole.Travel || tp.Roles[k] == PathRole.Skirt) continue;
                    string tag = tp.Flows[k] > 0 ? "L" : "Z";
                    sb.AppendLine(tag + " " + F(tp.Points[k - 1].X) + "," + F(tp.Points[k - 1].Y) + "," + F(tp.Widths[k - 1]) + " " + F(tp.Points[k].X) + "," + F(tp.Points[k].Y) + "," + F(tp.Widths[k]));
                }
                File.WriteAllText("/tmp/pathbench/zero_" + shape + ".txt", sb.ToString());
            }
            double minW = double.MaxValue; for (int k = 1; k < r.Path.Count; k++) if (r.Path.Flows[k] > 0 && r.Path.Roles[k] != PathRole.Travel) minW = Math.Min(minW, r.Path.Widths[k]);
            return "zero-flow bottom points: after Continuous Path " + zeroRaw + ", after Round " + zeroRnd + ", final " + zeroEnd + "\nnarrow samples " + narrow + ", min width in path " + F(minW) + "\n" + string.Join("\n", r.Steps.Concat(r.Notes));
        }

        public static string Run(string outDir, string filter, int start, double seconds)
        {
            Directory.CreateDirectory(outDir);
            string tsv = Path.Combine(outDir, "gaps.tsv");
            foreach (var kv in More) if (!B.Shapes.ContainsKey(kv.Key)) B.Shapes[kv.Key] = kv.Value;
            var cases = new List<B.Case>();
            foreach (var shape in B.Shapes.Keys.Where(k => k != "openwall" && k != "thinwall" && k != "vase" && k != "dome"))
                foreach (var (bead, layer) in new[] { (5.0, 2.0), (8.0, 3.0), (3.0, 1.0) })
                    foreach (int pattern in new[] { 0, 1, 2 })
                        foreach (int walls in new[] { 1, 2 })
                        {
                            var c = new B.Case { Shape = shape, Bead = bead, Layer = layer, Height = 4 * layer };
                            c.O.Walls = walls; c.O.BottomLayers = 2; c.O.BottomPattern = pattern;
                            cases.Add(c);
                        }
            if (!string.IsNullOrEmpty(filter)) cases = cases.Where(c => filter.Split(';').All(p => (c.Name + "_pat" + c.O.BottomPattern).Contains(p))).ToList();
            if (start == 0) File.WriteAllText(tsv, "case\tpattern\tlayer\ttarget_mm2\tgap_mm2\tgaps\twidest_mm\tgap_nozzle_mm2\tsliver_mm2\tminwidth_mm\tat\n");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int i = start;
            for (; i < cases.Count && sw.Elapsed.TotalSeconds < seconds; i++)
            {
                var c = cases[i];
                try
                {
                    string status = B.RunOne(c, null, out var tp, out var layers);
                    if (tp == null || tp.Count < 2) { File.AppendAllText(tsv, $"{c.Name}\t{c.O.BottomPattern}\t-\t-\t-\t-\t-\t-\t-\t-\t{status}\n"); continue; }
                    // the slice outline of the part: slice again (EasySlicer returns the walled layers)
                    var st = new PrintSettings { BeadWidth = c.Bead, LayerHeight = c.Layer, Resolution = Math.Min(2.0, c.Bead * 0.4) };
                    var geo = B.Shapes[c.Shape](c.Height).Select(g => { var d = ((GeometryBase)g).Duplicate(); d.Translate(new Vector3d(400, 400, 0)); return (object)d; }).ToList();
                    var mesh = SliceEngine.ToMesh(geo, Math.Max(0.01, st.Resolution * 0.025), new List<string>());
                    var raw = SliceEngine.Slice(mesh, Plane.WorldXY, st.LayerHeight, st.PointSpacing, new List<string>(), null, st.FirstLayerHeight);
                    var ids = tp.Layers.Where((l, k) => tp.Flows[k] > 0).Distinct().OrderBy(x => x).Take(2).ToList();
                    double minW = double.MaxValue;
                    for (int k = 1; k < tp.Count; k++) if (tp.Flows[k] > 0 && tp.Roles[k] != PathRole.Travel) minW = Math.Min(minW, tp.Widths[k] * tp.Flows[k]);
                    foreach (int li in ids)
                    {
                        var sl = raw.FirstOrDefault(x => x.Index == li) ?? raw[Math.Min(raw.Count - 1, ids.IndexOf(li))];
                        var pieces = Uncovered(sl, tp, li, out double tArea);
                        var real = pieces.Where(p => p.Wide >= 0.25 * c.Bead).ToList();
                        var nozzle = pieces.Where(p => p.Wide >= 0.6 * c.Bead).ToList();
                        var worst = real.OrderByDescending(p => p.Wide).FirstOrDefault();
                        File.AppendAllText(tsv, $"{c.Name}\t{c.O.BottomPattern}\t{li}\t{F(tArea)}\t{F(real.Sum(p => p.Area))}\t{real.Count}\t{F(worst?.Wide ?? 0)}\t{F(nozzle.Sum(p => p.Area))}\t{F(pieces.Where(p => p.Wide < 0.25 * c.Bead).Sum(p => p.Area))}\t{F(minW)}\t{(worst == null ? "" : F(worst.At.X) + "," + F(worst.At.Y))}\n");
                        if (outDir != null && real.Count > 0)
                        {
                            // drawing data for the pictures: target, printed lines, gaps
                            var sb = new StringBuilder();
                            foreach (var cc in sl.Contours) sb.AppendLine("T " + string.Join(" ", cc.Select(q => F(q.X) + "," + F(q.Y))));
                            var line = new List<string>(); double lw = 0;
                            for (int k = 1; k < tp.Count; k++)
                            {
                                bool on = tp.Layers[k] == li && tp.Flows[k] > 0 && tp.Roles[k] != PathRole.Travel && tp.Roles[k] != PathRole.Skirt;
                                if (on) { if (line.Count == 0) line.Add(F(tp.Points[k - 1].X) + "," + F(tp.Points[k - 1].Y) + "," + F(tp.Widths[k - 1] * tp.Flows[k])); line.Add(F(tp.Points[k].X) + "," + F(tp.Points[k].Y) + "," + F(tp.Widths[k] * tp.Flows[k])); }
                                else if (line.Count > 0) { sb.AppendLine("L " + string.Join(" ", line)); line.Clear(); }
                            }
                            if (line.Count > 0) sb.AppendLine("L " + string.Join(" ", line));
                            foreach (var p in real) sb.AppendLine("G " + string.Join(" ", p.Ring.Select(q => F(q.x) + "," + F(q.y))));
                            File.WriteAllText(Path.Combine(outDir, c.Name + "_pat" + c.O.BottomPattern + "_L" + li + ".txt"), sb.ToString());
                        }
                    }
                }
                catch (Exception e) { File.AppendAllText(tsv, $"{c.Name}\t{c.O.BottomPattern}\tEXC\t{e.GetType().Name}: {e.Message.Replace("\t", " ").Replace("\n", " ")}\n"); }
            }
            return $"next={i} of {cases.Count}";
        }
    }
}
