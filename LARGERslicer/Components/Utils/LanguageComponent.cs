using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using LARGERslicer.Utils;

namespace LARGERslicer.Components
{
    /// <summary>
    /// Chooses the language of LARGER.slicer: Automatic (as Rhino), English or German. The choice belongs to the
    /// user, not to the file: it is kept on this computer and is the same in every document, so opening a file
    /// someone saved in another language does not change it. Names, descriptions, inputs, outputs and the setting
    /// rows change at once, on the canvas and in the tab.
    /// </summary>
    public class LanguageComponent : GH_Component, IOptionRows
    {
        public LanguageComponent()
          : base("Language", "Language",
              "Chooses the language of LARGER.slicer: Automatic (the language of Rhino), English or German. Names, descriptions, inputs, outputs and the settings on the components change at once. The choice is kept on this computer for every document; a file opened from someone else keeps the language chosen here. Names typed by hand stay as they are. Messages while calculating are still English.",
              "LARGER", "Utilities")
        { }

        private static readonly string[] Choices = { "Automatic (as Rhino)", "English", "Deutsch" };

        private List<OptionRow> _rows;
        public List<OptionRow> Rows => _rows ?? (_rows = new List<OptionRow>
        {
            new OptionRow
            {
                Kind = RowKind.Choice, Label = "Language", Items = Choices, Input = -1, External = true,
                Get = () => Lang.Setting == Lang.German ? 2 : Lang.Setting == Lang.English ? 1 : 0,
                Put = v =>
                {
                    int k = (int)Math.Round(v);
                    Lang.Set(k == 2 ? Lang.German : k == 1 ? Lang.English : Lang.Auto);
                    ExpireSolution(true);
                },
            },
        });

        public override void CreateAttributes() { m_attributes = new OptionAttributes(this); }

        protected override void RegisterInputParams(GH_InputParamManager pManager) { }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("Info", "Info", "The language in use and where it comes from.", GH_ParamAccess.item);
            pManager.AddTextParameter("Code", "Code", "The language in use as a code: en or de.", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            bool de = Lang.IsGerman;
            string from = Lang.Setting == Lang.Auto ? Lang.T("Automatic: as the language of Rhino.") : Lang.T("Chosen here; kept on this computer.");
            DA.SetData(0, (de ? "Deutsch" : "English") + ". " + from);
            DA.SetData(1, Lang.Current);
            Message = de ? "Deutsch" : "English";
        }

        protected override System.Drawing.Bitmap Icon => IconHelper.Load("LanguageIcon.png", this);
        public override GH_Exposure Exposure => GH_Exposure.primary;
        public override Guid ComponentGuid => new Guid("6d2f8e3a-91b4-4c57-a0e6-3f7b2c19d8e4");
    }
}
