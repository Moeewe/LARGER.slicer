// Paste into run_csharp of a Rhino 8 test slot (Grasshopper loaded). Build first:
//   dotnet build LARGERslicer/LARGERslicer.csproj -c Release -f net7.0
//   dotnet build tests/PathBench -c Release
// ARGS: output folder, filter ("" = all; parts separated by ';' must all be in the case name), first case, seconds.
var REPO = "/path/to/LARGER.slicer/";
var OUT = "/tmp/pathbench/run1/"; var FILTER = ""; int START = 0; double SECONDS = 240;
var W = REPO + "LARGERslicer/bin/Release/net7.0/";
var R = REPO + "tests/PathBench/bin/Release/net7.0/";
var alc = new System.Runtime.Loader.AssemblyLoadContext("pb-" + DateTime.Now.Ticks, true);
var files = new Dictionary<string, string> { { "LARGERslicer", W + "LARGERslicer.gha" }, { "Clipper2Lib", W + "Clipper2Lib.dll" }, { "PathBench", R + "PathBench.dll" } };
alc.Resolving += (ctx, name) => files.TryGetValue(name.Name, out var f) ? ctx.LoadFromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(f))) : null;
foreach (var k in new[] { "Clipper2Lib", "LARGERslicer" }) alc.LoadFromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(files[k])));
var rt = alc.LoadFromStream(new System.IO.MemoryStream(System.IO.File.ReadAllBytes(files["PathBench"])));
var m = rt.GetType("PathBench.B").GetMethod("Sweep");
string res;
try { res = (string)m.Invoke(null, new object[] { OUT, FILTER, START, SECONDS }); } catch (Exception e) { res = e.ToString(); }
alc.Unload();
Console.WriteLine(res);
