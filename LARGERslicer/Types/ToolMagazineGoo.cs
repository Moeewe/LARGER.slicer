using Grasshopper.Kernel.Types;

namespace LARGERslicer.Types
{
    /// <summary>Grasshopper wrapper for the tool magazine (what is loaded into the machine).</summary>
    public class GH_ToolMagazine : GH_Goo<ToolMagazine>
    {
        public GH_ToolMagazine() { }
        public GH_ToolMagazine(ToolMagazine m) { Value = m; }
        public override bool IsValid => Value != null;
        public override string TypeName => "Tool Magazine";
        public override string TypeDescription => "Which cutter sits in which place of the CNC tool magazine";
        public override IGH_Goo Duplicate() => new GH_ToolMagazine(Value?.Copy());
        public override string ToString() => Value?.ToString() ?? "Empty tool magazine";
        public override bool CastFrom(object source)
        {
            if (source is ToolMagazine m) { Value = m; return true; }
            if (source is GH_ToolMagazine g) { Value = g.Value; return true; }
            return false;
        }
    }
}
