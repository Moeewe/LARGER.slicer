using System;
using System.Collections.Generic;
using System.Linq;
using Clipper2Lib;
using Rhino.Geometry;

namespace LARGERslicer.Toolpaths
{
    /// <summary>
    /// Closes the places a solid fill leaves open with a narrower bead, so the one line goes on.
    ///
    /// A fill lays its lines one bead spacing apart. Where the room between the last line and the
    /// wall (or between two families of rings) is narrower than a bead spacing, no further line
    /// fits and the place stays empty: the strip under the last zigzag row, the ring that is
    /// missing between the rings of an outline and those of a hole, the middle of a pocket. The
    /// bead can be laid narrower there (less material per mm), down to the nozzle diameter; a
    /// narrower bead than the nozzle is not formed by the nozzle any more.
    ///
    /// 1. The gaps: what the walls and fill lines of the layer (each swept with its bead width)
    ///    leave uncovered inside the wall. Each gap gets its widest point.
    /// 2. A gap that a bead of at least the nozzle diameter can fill (gap + the usual overlap)
    ///    gets a line through its middle; along it the bead is as wide as the gap is there, plus
    ///    the overlap on both sides, never wider than the normal bead. Where it gets narrower than
    ///    the nozzle the line stops.
    /// 3. The line becomes part of the fill line, without a move that does not print: an open
    ///    line is added at an end of the fill line when one is close; a closed line (a missing
    ///    ring) is entered as a side trip, as the rings of a Fermat fill are.
    /// Gaps that cannot be reached that way stay open and are counted.
    /// </summary>
    internal static class GapFill
    {
        public class Result
        {
            public int Filled, Skipped;
            public double FilledArea, SkippedArea;
            public List<Point2d> NarrowAt = new List<Point2d>();
            public List<double> NarrowWidth = new List<double>();
            public List<string> Why = new List<string>();
        }

        /// <summary>
        /// Paths as pieces: every outer edge with the holes that lie directly in it, told apart by how deep a path
        /// lies inside the others (not by its orientation, which the offsets do not keep reliably).
        /// </summary>
        internal static List<PathsD> Pieces(PathsD paths)
        {
            var list = paths.Where(p => p.Count >= 3).ToList();
            var depth = new int[list.Count];
            var parent = new int[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                parent[i] = -1; double best = double.MaxValue;
                for (int j = 0; j < list.Count; j++)
                {
                    if (i == j) continue;
                    if (Clipper.PointInPolygon(list[i][0], list[j]) == PointInPolygonResult.IsOutside) continue;
                    depth[i]++;
                    double a = Math.Abs(Clipper.Area(list[j]));
                    if (a < best) { best = a; parent[i] = j; }
                }
            }
            var pieces = new Dictionary<int, PathsD>();
            for (int i = 0; i < list.Count; i++) if (depth[i] % 2 == 0) pieces[i] = new PathsD { list[i] };
            for (int i = 0; i < list.Count; i++) if (depth[i] % 2 == 1 && parent[i] >= 0 && pieces.ContainsKey(parent[i])) pieces[parent[i]].Add(list[i]);
            return pieces.Values.ToList();
        }

        private static PathD ToPath(IList<Point2d> pts)
        {
            var p = new PathD(pts.Count);
            foreach (var q in pts) p.Add(new PointD(q.X, q.Y));
            return p;
        }

        /// <param name="fills">fill lines of the layer; changed in place</param>
        /// <param name="walls">closed wall centre lines of the layer (all rings, hole walls included)</param>
        /// <param name="width">bead width</param>
        /// <param name="spacing">bead spacing (centre distance of neighbouring lines)</param>
        /// <param name="minWidth">narrowest bead (the nozzle diameter)</param>
        public static Result Apply(List<List<Point2d>> fills, List<List<Point2d>> walls, double width, double spacing, double minWidth, bool mayPrepend)
        {
            var res = new Result();
            if (fills == null || fills.Count == 0 || walls == null || walls.Count == 0 || width <= 0) return res;
            double overlap = Math.Max(0, width - spacing);
            minWidth = Math.Max(0.2 * width, Math.Min(minWidth, width));

            // ---- 1) target and cover
            var target = Clipper.Union(new PathsD(walls.Where(w => w.Count >= 3).Select(ToPath)), FillRule.EvenOdd);
            if (target == null || target.Count == 0) return res;
            var cover = new PathsD();
            foreach (var w in walls)
                if (w.Count >= 3) cover.AddRange(Clipper.InflatePaths(new PathsD { ToPath(w) }, 0.5 * width, JoinType.Round, EndType.Joined, 2.0, 3));
            foreach (var f in fills)
                if (f.Count >= 2) cover.AddRange(Clipper.InflatePaths(new PathsD { ToPath(f) }, 0.5 * width, JoinType.Round, EndType.Round, 2.0, 3));
            cover = Clipper.Union(cover, FillRule.NonZero);
            var rest = Clipper.Difference(target, cover, FillRule.NonZero, 3);
            if (rest == null || rest.Count == 0) return res;

            // pieces: each outer edge with the holes that lie in it
            var pieceList = Pieces(rest);
            double zeroBase = -1; // length the bead-room test would leave without material, before the next side trip
            foreach (var piece in pieceList)
            {
                double area = Math.Abs(Clipper.Area(piece));
                if (area < 0.15 * width * width) continue;
                double gap = Widest(piece, 0.5 * width + spacing);
                if (gap + overlap < minWidth) continue;   // a sliver: no bead of nozzle width fits
                var boundary = piece.Select(p => p.Select(q => new Point2d(q.x, q.y)).ToList()).ToList();

                // ---- 2) the middle line(s) of the gap
                // where the middle of a bead of nozzle width can lie (half that bead, less the overlap, from the edge)
                double inset = Math.Max(0.1 * width, 0.5 * (minWidth - overlap));
                var core = Clipper.InflatePaths(piece, -inset, JoinType.Round, EndType.Polygon, 2.0, 3);
                if (core == null || core.Count == 0) { res.Skipped++; res.SkippedArea += area; res.Why.Add("no core g=" + gap.ToString("0.0")); continue; }
                // pocket lines: a ring along the edge of a pocket two beads of at least nozzle width fit into side by
                // side (in a narrow pocket a hairpin: in and back beside itself), each side as wide as half the pocket
                // (plus the overlap), at most a bead; the rest is closed in the next round
                var pocketLines = new List<Tuple<List<Point2d>, bool>>();
                // mean width of the gap (area / half its edge): a strip that is wide only in one place gets one middle line
                double edgeLength = piece.Sum(pp => { double l = 0; for (int i = 0; i < pp.Count; i++) { var a = pp[i]; var b = pp[(i + 1) % pp.Count]; l += Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y)); } return l; });
                double meanWidth = edgeLength > 0 ? 2 * area / edgeLength : 0;
                if (gap >= 2 * minWidth - overlap && meanWidth >= 2 * minWidth - overlap)
                {
                    double edgeInset = 0.5 * Math.Min(spacing, 0.5 * gap);
                    var edge = Clipper.InflatePaths(piece, -edgeInset, JoinType.Round, EndType.Polygon, 2.0, 3);
                    foreach (var e in Pieces(edge).Select(pc => pc[0]))
                    {
                        var ring = Resample(e.Select(q => new Point2d(q.x, q.y)).ToList(), 0.4 * spacing, true);
                        if (Length(ring) > 3 * width) pocketLines.Add(Tuple.Create(ring, true));
                    }
                }
                // middle lines: one bead through the middle of the gap
                var middleLines = new List<Tuple<List<Point2d>, bool>>();
                foreach (var cp in Pieces(core))
                {
                    var co = cp[0];
                    var inner = cp.Count > 1 ? cp[1] : null;
                    var pts = co.Select(q => new Point2d(q.x, q.y)).ToList();
                    if (inner != null)
                    {
                        // a ring: the middle between its outer and inner edge
                        var hole = new List<List<Point2d>> { inner.Select(q => new Point2d(q.x, q.y)).ToList() };
                        middleLines.Add(Tuple.Create(Resample(pts, 0.4 * spacing, true).Select(p => { var c = Closest(hole, p); return new Point2d(0.5 * (p.X + c.X), 0.5 * (p.Y + c.Y)); }).ToList(), true));
                    }
                    else
                    {
                        var spine = Spine(pts, 0.4 * spacing);
                        if (spine.Count >= 2) middleLines.Add(Tuple.Create(spine, false));
                        else res.Why.Add("no spine n=" + pts.Count);
                    }
                }

                bool any = false;
                foreach (var set in new[] { pocketLines, middleLines })
                {
                    if (any) break; // the pocket lines went in: the rest of the pocket is closed in the next round
                    bool pocket = ReferenceEquals(set, pocketLines);
                    foreach (var ln in set)
                    {
                        // the bead along the line: as wide as the gap there plus the overlap, never wider than the bead
                        var pts = ln.Item1;
                        double cap = pocket ? Math.Min(width, 0.5 * gap + overlap) : width;
                        var widths = pts.Select(p => Math.Min(cap, 2.0 * DistanceTo(boundary, p) + overlap)).ToList();
                        var runs = Runs(pts, widths, minWidth, ln.Item2);
                        foreach (var run in runs)
                        {
                            if (Length(run.Item1) < Math.Max(spacing, 2 * minWidth) && !run.Item3) continue;
                            // an open line whose ends lie side by side (a ring the fill cuts once) is entered like a ring
                            bool asRing = run.Item3 || (Length(run.Item1) > 4 * width && run.Item1[0].DistanceTo(run.Item1[run.Item1.Count - 1]) < 2.5 * width);
                            string why;
                            var before = fills.Select(fl => new List<Point2d>(fl)).ToList();
                            bool ok = asRing && !run.Item3 ? Detour(fills, run.Item1, width, spacing, out why) : Splice(fills, run.Item1, asRing, width, spacing, mayPrepend, out why);
                            if (!ok && asRing && !run.Item3) ok = Splice(fills, run.Item1, false, width, spacing, mayPrepend, out why);
                            if (ok)
                            {
                                // the same test the path gets at the end (Bead room): the side trip must not lay a bead into
                                // one printed before it; if it does, it is taken back
                                if (zeroBase < 0) zeroBase = Doubled(walls, before, res.NarrowAt, res.NarrowWidth, width, spacing);
                                var at = new List<Point2d>(res.NarrowAt); at.AddRange(run.Item1);
                                var ws = new List<double>(res.NarrowWidth); ws.AddRange(run.Item2);
                                double zeroNew = Doubled(walls, fills, at, ws, width, spacing);
                                if (zeroNew > zeroBase + 0.5 * width) { fills.Clear(); fills.AddRange(before); ok = false; why = "would lay a bead into another (" + zeroBase.ToString("0") + " -> " + zeroNew.ToString("0") + " mm)"; }
                                else zeroBase = zeroNew;
                            }
                            if (!ok) res.Why.Add((asRing ? "closed " : "open ") + why);
                            else
                            {
                                any = true;
                                for (int i = 0; i < run.Item1.Count; i++)
                                    if (run.Item2[i] < width - 1e-6) { res.NarrowAt.Add(run.Item1[i]); res.NarrowWidth.Add(run.Item2[i]); }
                            }
                        }
                    }
                }
                if (any) { res.Filled++; res.FilledArea += area; }
                else { res.Skipped++; res.SkippedArea += area; }
            }
            return res;
        }

        /// <summary>
        /// How many fill moves of the layer the bead-room test of Start and End (LeadEngine.BeadRoom) would leave
        /// without material because they lie on a bead printed before them: walls first, then the fill lines,
        /// each point with its narrow width where it has one.
        /// </summary>
        private static double Doubled(List<List<Point2d>> walls, List<List<Point2d>> fills, List<Point2d> narrowAt, List<double> narrowWidth, double width, double spacing)
        {
            var tp = new Toolpath { Settings = new PrintSettings { BeadWidth = width } };
            double h = 0.4 * width, reach = spacing / 3.0;
            Func<Point2d, double> wOf = p =>
            {
                double best = reach, w = width;
                for (int i = 0; i < narrowAt.Count; i++) { double d = narrowAt[i].DistanceTo(p); if (d < best) { best = d; w = narrowWidth[i]; } }
                return w;
            };
            Action<List<Point2d>, bool, PathRole> add = (line, closed, role) =>
            {
                if (line.Count < 2) return;
                if (tp.Count > 0) tp.Add(new Point3d(line[0].X, line[0].Y, 0), Vector3d.ZAxis, h, width, 0, PathRole.Travel, 0);
                foreach (var q in line) tp.Add(new Point3d(q.X, q.Y, 0), Vector3d.ZAxis, h, role == PathRole.Bottom ? wOf(q) : width, 1, role, 0);
                if (closed) tp.Add(new Point3d(line[0].X, line[0].Y, 0), Vector3d.ZAxis, h, width, 1, role, 0);
            };
            foreach (var w in walls) add(w, true, PathRole.Wall);
            int firstFill = tp.Count;
            foreach (var f in fills) add(f, false, PathRole.Bottom);
            LeadEngine.BeadRoom(tp, 0, true);
            double zero = 0;
            for (int i = Math.Max(1, firstFill); i < tp.Count; i++) if (tp.Roles[i] == PathRole.Bottom && tp.Flows[i] <= 0) zero += tp.Points[i].DistanceTo(tp.Points[i - 1]);
            return zero;
        }

        /// <summary>Width of the widest circle inside the piece (twice its radius), by halving.</summary>
        private static double Widest(PathsD piece, double max)
        {
            double lo = 0, hi = max;
            for (int k = 0; k < 12; k++)
            {
                double mid = 0.5 * (lo + hi);
                var ins = Clipper.InflatePaths(piece, -mid, JoinType.Round, EndType.Polygon, 2.0, 3);
                if (ins != null && ins.Count > 0 && ins.Sum(x => Clipper.Area(x)) > 1e-4) lo = mid; else hi = mid;
            }
            return 2 * lo;
        }

        private static double DistanceTo(List<List<Point2d>> rings, Point2d p)
        {
            double best = double.MaxValue;
            foreach (var r in rings)
                for (int i = 0; i < r.Count; i++)
                {
                    Point2d a = r[i], b = r[(i + 1) % r.Count];
                    Vector2d ab = b - a; double l2 = ab.X * ab.X + ab.Y * ab.Y;
                    double t = l2 < 1e-12 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y) / l2));
                    double dx = a.X + t * ab.X - p.X, dy = a.Y + t * ab.Y - p.Y;
                    best = Math.Min(best, dx * dx + dy * dy);
                }
            return Math.Sqrt(best);
        }

        /// <summary>The point of the host after j that is nearest to 'to', within 'along' mm of host length after j; -1 if none.</summary>
        private static int Rejoin(List<Point2d> host, int j, Point2d to, double along)
        {
            int best = -1; double bd = double.MaxValue, run = 0;
            for (int i = j + 1; i < host.Count; i++)
            {
                run += host[i].DistanceTo(host[i - 1]);
                if (run > along) break;
                double d = host[i].DistanceTo(to);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private static List<Point2d> Densify(List<Point2d> line, double step)
        {
            if (line.Count < 2) return line;
            var res = new List<Point2d>(line.Count * 2) { line[0] };
            for (int i = 1; i < line.Count; i++)
            {
                double d = line[i].DistanceTo(line[i - 1]);
                int k = (int)Math.Ceiling(d / step);
                for (int j = 1; j < k; j++) res.Add(line[i - 1] + (line[i] - line[i - 1]) * (j / (double)k));
                res.Add(line[i]);
            }
            return res;
        }

        private static Point2d Closest(List<List<Point2d>> rings, Point2d p)
        {
            double best = double.MaxValue; Point2d at = p;
            foreach (var r in rings)
                for (int i = 0; i < r.Count; i++)
                {
                    Point2d a = r[i], b = r[(i + 1) % r.Count];
                    Vector2d ab = b - a; double l2 = ab.X * ab.X + ab.Y * ab.Y;
                    double t = l2 < 1e-12 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y) / l2));
                    var q = new Point2d(a.X + t * ab.X, a.Y + t * ab.Y);
                    double d = q.DistanceTo(p);
                    if (d < best) { best = d; at = q; }
                }
            return at;
        }

        private static double Length(List<Point2d> p)
        {
            double l = 0;
            for (int i = 1; i < p.Count; i++) l += p[i].DistanceTo(p[i - 1]);
            return l;
        }

        private static List<Point2d> Resample(List<Point2d> pts, double step, bool closed)
        {
            var src = new List<Point2d>(pts);
            if (closed && src.Count > 0) src.Add(src[0]);
            double len = Length(src);
            int n = Math.Max(2, (int)Math.Ceiling(len / step));
            var res = new List<Point2d>();
            var cum = new double[src.Count]; for (int i = 1; i < src.Count; i++) cum[i] = cum[i - 1] + src[i].DistanceTo(src[i - 1]);
            int seg = 1;
            for (int k = 0; k < (closed ? n : n + 1); k++)
            {
                double s = len * k / n;
                while (seg < src.Count - 1 && cum[seg] < s) seg++;
                double l = cum[seg] - cum[seg - 1];
                double t = l < 1e-12 ? 0 : (s - cum[seg - 1]) / l;
                res.Add(src[seg - 1] + (src[seg] - src[seg - 1]) * Math.Max(0, Math.Min(1, t)));
            }
            return res;
        }

        /// <summary>
        /// The middle line of a thin ring (also a bent one, a C or a crescent): the ring is split into two
        /// sides at its two ends, and the middle line runs between the sides, point by point along their
        /// length. The ends are the split whose two sides lie closest together (a thin ring folded at its
        /// ends): every start point is tried with the point half the ring further on.
        /// </summary>
        private static List<Point2d> Spine(List<Point2d> ring, double step)
        {
            int n = ring.Count;
            if (n < 4) return new List<Point2d>();
            var cum = new double[n + 1];
            for (int i = 1; i <= n; i++) cum[i] = cum[i - 1] + ring[i % n].DistanceTo(ring[i - 1]);
            double total = cum[n];
            int samples = Math.Max(4, Math.Min(60, (int)(total / (2 * step))));
            Func<int, int, List<Point2d>> side = (from, to) =>
            {
                var l = new List<Point2d>(); for (int i = from; ; i = (i + 1) % n) { l.Add(ring[i]); if (i == to) break; }
                return l;
            };
            int bestA = -1, bestB = -1; double bestMean = double.MaxValue;
            int stride = Math.Max(1, n / 120);
            for (int a = 0; a < n; a += stride)
            {
                // the point half the ring further on
                double target = cum[a] + 0.5 * total; if (target >= total) target -= total;
                int b = 0; double bd = double.MaxValue;
                for (int i = 0; i < n; i++) { double d = Math.Abs(cum[i] - target); if (d < bd) { bd = d; b = i; } }
                if (b == a) continue;
                var s1 = side(a, b); var s2 = side(b, a); s2.Reverse();
                var r1 = Resample(s1, Math.Max(1e-3, Length(s1) / samples), false); var r2 = Resample(s2, Math.Max(1e-3, Length(s2) / samples), false);
                int k = Math.Min(r1.Count, r2.Count); double mean = 0;
                for (int i = 0; i < k; i++) mean += r1[i].DistanceTo(r2[i]);
                mean /= Math.Max(1, k);
                if (mean < bestMean) { bestMean = mean; bestA = a; bestB = b; }
            }
            if (bestA < 0) return new List<Point2d>();
            var sideA = side(bestA, bestB); var sideB = side(bestB, bestA); sideB.Reverse();
            double len = 0.5 * (Length(sideA) + Length(sideB));
            int m = Math.Max(2, (int)Math.Ceiling(len / step) + 1);
            var q1 = Resample(sideA, Length(sideA) / (m - 1), false);
            var q2 = Resample(sideB, Length(sideB) / (m - 1), false);
            int kk = Math.Min(q1.Count, q2.Count);
            var spine = new List<Point2d>(kk);
            for (int i = 0; i < kk; i++) spine.Add(new Point2d(0.5 * (q1[i].X + q2[i].X), 0.5 * (q1[i].Y + q2[i].Y)));
            return spine;
        }

        /// <summary>The pieces of a line where the bead is at least minWidth wide. A closed line that is wide enough all round stays closed.</summary>
        private static List<Tuple<List<Point2d>, List<double>, bool>> Runs(List<Point2d> pts, List<double> widths, double minWidth, bool closed)
        {
            var runs = new List<Tuple<List<Point2d>, List<double>, bool>>();
            // a short narrow place between two wide stretches (shorter than about two beads) is bridged with a bead
            // of nozzle width, so the line does not fall apart into pieces that cannot be reached one by one
            widths = new List<double>(widths);
            {
                int n0 = pts.Count;
                var narrow = widths.Select(x => x < minWidth).ToList();
                double bridge = 2.5 * minWidth / 0.6;
                for (int i = 0; i < n0; i++)
                {
                    if (!narrow[i]) continue;
                    int j = i; double len = 0;
                    while (j + 1 < n0 && narrow[j + 1]) { len += pts[j + 1].DistanceTo(pts[j]); j++; }
                    bool inside = closed || (i > 0 && j < n0 - 1);
                    if (inside && len < bridge && !(closed && i == 0 && j == n0 - 1)) for (int k = i; k <= j; k++) widths[k] = minWidth;
                    i = j;
                }
            }
            if (closed && widths.All(x => x >= minWidth)) { runs.Add(Tuple.Create(pts, widths, true)); return runs; }
            int n = pts.Count, start = 0;
            // a closed line starts right after a narrow point, so a run is not cut in two at the seam
            if (closed) start = widths.FindIndex(x => x < minWidth);
            List<Point2d> cp = new List<Point2d>(); List<double> cw = new List<double>();
            for (int k = 0; k < n; k++)
            {
                int i = closed ? (start + k) % n : k;
                if (widths[i] >= minWidth) { cp.Add(pts[i]); cw.Add(widths[i]); continue; }
                if (cp.Count >= 2) runs.Add(Tuple.Create(cp, cw, false));
                cp = new List<Point2d>(); cw = new List<double>();
            }
            if (cp.Count >= 2) runs.Add(Tuple.Create(cp, cw, false));
            return runs;
        }

        // ---------------------------------------------------------------- joining the gap line to the fill line

        private static bool Cross(Point2d a, Point2d b, Point2d c, Point2d d)
        {
            double d1 = Orient(c, d, a), d2 = Orient(c, d, b), d3 = Orient(a, b, c), d4 = Orient(a, b, d);
            return ((d1 > 1e-9 && d2 < -1e-9) || (d1 < -1e-9 && d2 > 1e-9)) && ((d3 > 1e-9 && d4 < -1e-9) || (d3 < -1e-9 && d4 > 1e-9));
        }
        private static double Orient(Point2d a, Point2d b, Point2d c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

        /// <summary>True when the link a-b crosses none of the lines (their own end segments at a or b excepted).</summary>
        private static bool Free(Point2d a, Point2d b, List<List<Point2d>> lines)
        {
            foreach (var l in lines)
                for (int i = 1; i < l.Count; i++)
                {
                    Point2d p = l[i - 1], q = l[i];
                    if (p.DistanceTo(a) < 1e-6 || q.DistanceTo(a) < 1e-6 || p.DistanceTo(b) < 1e-6 || q.DistanceTo(b) < 1e-6) continue;
                    if (Cross(a, b, p, q)) return false;
                }
            return true;
        }

        /// <summary>
        /// An open line whose two ends lie side by side: a side trip from a fill line that passes both ends,
        /// in at one end and out at the other (as a ring, but without printing across between its ends).
        /// </summary>
        private static bool Detour(List<List<Point2d>> fills, List<Point2d> line, double width, double spacing, out string why)
        {
            why = "";
            double reach = 1.1 * width; // links only to the bead right beside the gap line
            Point2d e0 = line[0], e1 = line[line.Count - 1];
            var dense = fills.Select(fl => Densify(fl, 0.5 * spacing)).ToList();
            var cands = new List<Tuple<double, int, int, bool>>();
            for (int f = 0; f < dense.Count; f++)
            {
                var fl = dense[f];
                for (int j = 0; j + 1 < fl.Count; j++)
                {
                    if (fl[j].DistanceTo(e0) < reach) cands.Add(Tuple.Create(fl[j].DistanceTo(e0), f, j, false));
                    if (fl[j].DistanceTo(e1) < reach) cands.Add(Tuple.Create(fl[j].DistanceTo(e1), f, j, true));
                }
            }
            if (cands.Count == 0) { why = "detour: no host passes both ends"; return false; }
            foreach (var c in cands.OrderBy(x => x.Item1).Take(40))
            {
                var host = dense[c.Item2]; int jBest = c.Item3;
                var seq = new List<Point2d>(line); if (c.Item4) seq.Reverse();
                int back = Rejoin(host, jBest, seq[seq.Count - 1], 3 * width);
                if (back < 0) continue;
                Point2d p = host[jBest], q = host[back];
                if (seq[seq.Count - 1].DistanceTo(q) > reach) continue;
                var without = host.Take(jBest + 1).Concat(host.Skip(back)).ToList();
                var others = fills.Where((x, i) => i != c.Item2).Concat(new[] { without }).ToList();
                if (!Free(p, seq[0], others) || !Free(seq[seq.Count - 1], q, others) || Cross(p, seq[0], seq[seq.Count - 1], q)) continue;
                if (!Free(p, seq[0], new List<List<Point2d>> { seq }) || !Free(seq[seq.Count - 1], q, new List<List<Point2d>> { seq })) continue;
                fills[c.Item2] = host.Take(jBest + 1).Concat(seq).Concat(host.Skip(back)).ToList();
                return true;
            }
            why = "detour: links cross"; return false;
        }

        private static bool Splice(List<List<Point2d>> fills, List<Point2d> line, bool closed, double width, double spacing, bool mayPrepend, out string why)
        {
            why = "";
            double reach = 1.1 * width; // a link only to the bead right beside the gap line, never across another bead
            if (!closed)
            {
                reach = 3 * width; // the end of a fill line to the end of the gap line: the link runs through the narrow tip of the gap
                // at an end of a fill line: the line goes on into the gap
                int bestF = -1; bool atEnd = true, reversed = false; double bestD = reach;
                for (int f = 0; f < fills.Count; f++)
                {
                    var fl = fills[f]; if (fl.Count < 2) continue;
                    foreach (bool end in mayPrepend ? new[] { true, false } : new[] { true })
                    {
                        Point2d e = end ? fl[fl.Count - 1] : fl[0];
                        foreach (bool rev in new[] { false, true })
                        {
                            Point2d s = rev ? line[line.Count - 1] : line[0];
                            if (!end) s = rev ? line[0] : line[line.Count - 1];
                            double d = e.DistanceTo(s);
                            if (d < bestD && Free(e, s, fills) && Free(e, s, new List<List<Point2d>> { line })) { bestD = d; bestF = f; atEnd = end; reversed = rev; }
                        }
                    }
                }
                if (bestF < 0)
                {
                    double near = double.MaxValue; foreach (var fl in fills) if (fl.Count > 1) near = Math.Min(near, Math.Min(Math.Min(fl[0].DistanceTo(line[0]), fl[0].DistanceTo(line[line.Count - 1])), Math.Min(fl[fl.Count - 1].DistanceTo(line[0]), fl[fl.Count - 1].DistanceTo(line[line.Count - 1]))));
                    why = "no end near (" + near.ToString("0.0") + " mm)"; return false;
                }
                var seq = new List<Point2d>(line); if (reversed) seq.Reverse();
                // the ends of a fill line are where the wall enters it and where the next layer goes on: the line may
                // only grow at an end when its new end stays right beside the old one
                Point2d oldEnd = atEnd ? fills[bestF][fills[bestF].Count - 1] : fills[bestF][0];
                Point2d newEnd = atEnd ? seq[seq.Count - 1] : seq[0];
                if (oldEnd.DistanceTo(newEnd) > 1.5 * width) { why = "would move the end of the fill line"; return false; }
                if (atEnd) fills[bestF].AddRange(seq);
                else fills[bestF].InsertRange(0, seq);
                return true;
            }

            // closed: a side trip from a place of a fill line close to it, running against it; the nearest places
            // are tried first, until both links are free
            // points along the fill lines at least every half spacing, so the gap line is entered from the bead right
            // beside it; a line that gets the side trip keeps these points (they lie on its straight pieces)
            var dense = fills.Select(fl => Densify(fl, 0.5 * spacing)).ToList();
            var cands = new List<Tuple<double, int, int, int>>();
            for (int f = 0; f < dense.Count; f++)
            {
                var fl = dense[f];
                for (int j = 0; j + 1 < fl.Count; j++)
                {
                    int kb = -1; double db = reach;
                    for (int k = 0; k < line.Count; k++) { double d = fl[j].DistanceTo(line[k]); if (d < db) { db = d; kb = k; } }
                    if (kb >= 0) cands.Add(Tuple.Create(db, f, j, kb));
                }
            }
            if (cands.Count == 0) { why = "no host"; return false; }
            int n = line.Count;
            foreach (var c in cands.OrderBy(x => x.Item1).Take(60))
            {
                int fBest = c.Item2, jBest = c.Item3, kBest = c.Item4;
                var host = dense[fBest];
                Vector2d hd = host[jBest + 1] - host[jBest];
                foreach (bool backwards in new[] { true, false })
                {
                    var loop = new List<Point2d>(n);
                    for (int m = 0; m < n; m++) loop.Add(line[((kBest + (backwards ? -m : m)) % n + n) % n]);
                    // leave a gap of about a bead width before coming back to the start
                    double cut = 0;
                    while (loop.Count > 3 && (cut < 1.2 * width || loop[loop.Count - 1].DistanceTo(loop[0]) < width)) { cut += loop[loop.Count - 1].DistanceTo(loop[loop.Count - 2]); loop.RemoveAt(loop.Count - 1); }
                    if (loop.Count < 3 || Length(loop) < 2 * width) continue;
                    // rejoin the host where the loop ends (about a bead width further on); the host between the two
                    // links is left out, as the rings of a Fermat fill do: the links cover it
                    int back = Rejoin(host, jBest, loop[loop.Count - 1], 2.5 * width);
                    if (back < 0) continue;
                    Point2d a = host[jBest], b = host[back];
                    if (loop[loop.Count - 1].DistanceTo(b) > reach) continue;
                    var without = host.Take(jBest + 1).Concat(host.Skip(back)).ToList();
                    var others = fills.Where((x, i) => i != fBest).Concat(new[] { without }).ToList();
                    if (!Free(a, loop[0], others) || !Free(loop[loop.Count - 1], b, others) || Cross(a, loop[0], loop[loop.Count - 1], b)) continue;
                    if (!Free(a, loop[0], new List<List<Point2d>> { loop }) || !Free(loop[loop.Count - 1], b, new List<List<Point2d>> { loop })) continue;
                    var joined = host.Take(jBest + 1).Concat(loop).Concat(host.Skip(back)).ToList();
                    fills[fBest] = joined;
                    return true;
                }
            }
            why = "links cross (" + cands.Count + " places tried)";
            return false;
        }
    }
}
