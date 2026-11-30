// FILE and OUTDIR are set at the top when pasted
var bindAll = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var sb = new System.Text.StringBuilder();
var pending = new List<(string, object)>();
var sw = System.Diagnostics.Stopwatch.StartNew();
string tag = System.IO.Path.GetFileNameWithoutExtension(FILE).Replace(" ", "_");
try {
  var arc = new GH_IO.Serialization.GH_Archive(); arc.ReadFromFile(FILE);
  var doc = new Grasshopper.Kernel.GH_Document(); arc.ExtractObject(doc, "Definition");
  int asyncOff = 0;
  foreach (var o in doc.Objects)
    for (var t = o.GetType(); t != null; t = t.BaseType)
      foreach (var f in t.GetFields(bindAll | System.Reflection.BindingFlags.DeclaredOnly))
        if (f.FieldType.Name == "AsyncSolve") { var a = f.GetValue(o); if (a != null) { a.GetType().GetProperty("Enabled").SetValue(a, false); asyncOff++; } }
  doc.Enabled = true;
  doc.NewSolution(true, Grasshopper.Kernel.GH_SolutionMode.Silent);
  sb.Append($"#FILE\t{tag}\tobjects={doc.ObjectCount}\tasyncOff={asyncOff}\tsolve_ms={sw.ElapsedMilliseconds}\n");
  int gi = 0;
  foreach (var c in doc.Objects.OfType<Grasshopper.Kernel.GH_Component>())
  {
    if (c.Locked) continue;
    var errs = c.RuntimeMessages(Grasshopper.Kernel.GH_RuntimeMessageLevel.Error);
    var warns = c.RuntimeMessages(Grasshopper.Kernel.GH_RuntimeMessageLevel.Warning);
    bool larger = c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("LARGERslicer");
    if (larger && (errs.Count > 0 || warns.Count > 0))
      sb.Append($"#MSG\t{c.Name}\t{c.InstanceGuid.ToString().Substring(0,8)}\tE{errs.Count} W{warns.Count}\t{string.Join(" | ", errs.Concat(warns).Select(x => x.Replace("\n"," ")).Take(3))}\n");
    foreach (var p in c.Params.Output)
      foreach (var goo in p.VolatileData.AllData(true))
      {
        if (goo == null || goo.GetType().Name != "GH_Toolpath") continue;
        var v = goo.GetType().GetProperty("Value").GetValue(goo);
        if (v == null) continue;
        pending.Add(($"TP\t{tag}\t{c.Name}\t{c.NickName}\t{p.Name}\t{c.InstanceGuid.ToString().Substring(0,8)}\t", v));
      }
    if (c.Name == "Machine G-code" || c.Name == "Ginger G-code")
    {
      var lines = c.Params.Output[0].VolatileData.AllData(true).Select(g => g?.ToString()).Where(x => x != null).ToList();
      double bead = 5, layer = 2;
      var tin = c.Params.Input[0].VolatileData.AllData(true).FirstOrDefault(g => g != null && g.GetType().Name == "GH_Toolpath");
      if (tin != null) { var v = tin.GetType().GetProperty("Value").GetValue(tin); var st = v.GetType().GetField("Settings").GetValue(v); bead = (double)st.GetType().GetField("BeadWidth").GetValue(st); layer = (double)st.GetType().GetField("LayerHeight").GetValue(st); }
      if (lines.Count > 10) { string fn = OUTDIR + tag + "__" + (gi++) + "_b" + bead + "_l" + layer + ".gcode"; System.IO.File.WriteAllLines(fn, lines); sb.Append($"GC\t{tag}\t{c.NickName}\t{lines.Count}\t{fn}\n"); }
    }
  }
  doc.Enabled = false;
  // the measuring bench is loaded only now: Grasshopper's own plug-in has bound its Clipper2Lib by then
  var REPO = "/path/to/LARGER.slicer/";
  var W = REPO + "LARGERslicer/bin/Release/net7.0/"; var R = REPO + "tests/PathBench/bin/Release/net7.0/";
  var alc = new System.Runtime.Loader.AssemblyLoadContext("pb-" + DateTime.Now.Ticks, true);
  var files = new Dictionary<string, string> { { "LARGERslicer", W + "LARGERslicer.gha" }, { "Clipper2Lib", W + "Clipper2Lib.dll" }, { "PathBench", R + "PathBench.dll" } };
  alc.Resolving += (ctx, name) => files.TryGetValue(name.Name, out var f) ? ctx.LoadFromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(f))) : null;
  foreach (var k in new[] { "Clipper2Lib", "LARGERslicer" }) alc.LoadFromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(files[k])));
  var B = alc.LoadFromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(files["PathBench"]))).GetType("PathBench.B");
  var measure = B.GetMethod("MeasureForeign");
  foreach (var (pre, v) in pending)
  {
    string row;
    try { row = (string)measure.Invoke(null, new[] { v }); } catch (Exception e) { row = "ERR " + (e.InnerException ?? e).Message; }
    sb.Append(pre + row + "\n");
  }
  alc.Unload();
  doc.Dispose();
} catch (Exception e) { sb.Append("#ERR\t" + e + "\n"); }
sb.Append($"#DONE\t{sw.ElapsedMilliseconds} ms\n");
System.IO.File.AppendAllText(OUTDIR + "files.tsv", sb.ToString());
Console.WriteLine(sb.ToString().Length > 15000 ? sb.ToString().Substring(0, 15000) : sb.ToString());
