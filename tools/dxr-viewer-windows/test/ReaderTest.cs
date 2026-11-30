using System;
using LargerDxrViewer;
foreach (var f in args)
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    var p = DxrProgram.Load(f);
    Console.WriteLine($"{p.Name}: {p.Format} {p.Machine} lines {p.Lines} moves {p.Moves} print {p.PrintMoves} layers {p.LayerCount} header {p.HeaderLayers?.ToString() ?? "-"} printLen {(int)p.PrintLength} travel {(int)p.TravelLength} time {(int)p.Seconds} file {(p.FileSeconds.HasValue ? ((int)p.FileSeconds).ToString() : "-")} temps {p.NozzleTemp ?? 0}/{p.BedTemp ?? 0} fan {p.Fan ?? 0} bad {p.BadNumbers} below0 {p.BelowZero} weber {p.WeberProblems().Count} {sw.Elapsed.TotalSeconds:0.00}s");
}
