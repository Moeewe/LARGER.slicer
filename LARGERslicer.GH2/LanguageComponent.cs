using System;
using Grasshopper2.Components;
using Grasshopper2.UI;
using Grasshopper2.UI.Icon;
using GrasshopperIO;

namespace LARGERslicer.GH2
{
    /// <summary>
    /// Chooses the language of LARGER.slicer (as in Grasshopper 1). The choice belongs to the user, not to the file:
    /// it is kept on this computer. The input only acts when it is changed here; opening a file with another value
    /// changes nothing.
    /// </summary>
    [IoId("b7a4c2e9-5d18-4f63-9e0b-8c3d71f2a645")]
    public sealed class LanguageComponent : Component
    {
        public LanguageComponent() : base(Io.Name("Language", "Chooses the language of LARGER.slicer: Automatic (the interface language of Grasshopper), English or German. Components placed from now on and the open document change at once; the tab and the search change after a restart of Rhino. The choice is kept on this computer for every document; a file opened from someone else keeps the language chosen here. Names typed by hand stay as they are. Messages while calculating are still English.", Io.Utilities, 0)) { }
        public LanguageComponent(IReader reader) : base(reader) { }
        protected override IIcon IconInternal => Io.Icon("LanguageIcon");

        private static int Index => Lang.Setting == Lang.German ? 2 : Lang.Setting == Lang.English ? 1 : 0;

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddInteger("Language", "Lang", "0 = Automatic (as Grasshopper), 1 = English, 2 = Deutsch. Acts when changed here; a file opened from someone else does not change your choice.").Set(Index).Choices("Automatic (as Grasshopper)", "English", "Deutsch");
        }

        protected override void AddOutputs(OutputAdder outputs)
        {
            outputs.AddText("Info", "Info", "The language in use and where it comes from.");
            outputs.AddText("Code", "Code", "The language in use as a code: en or de.");
        }

        private int _last = int.MinValue;

        protected override void Process(IDataAccess access)
        {
            access.GetItem(0, out int k);
            if (_last != int.MinValue && k != _last) Lang.Set(k == 2 ? Lang.German : k == 1 ? Lang.English : Lang.Auto);
            _last = k;
            bool de = Lang.IsGerman;
            string from = Lang.Setting == Lang.Auto ? Lang.T("Automatic: as the interface language of Grasshopper.") : Lang.T("Chosen here; kept on this computer.");
            access.SetItem(0, (de ? "Deutsch" : "English") + ". " + from + " " + Lang.T("The tab and the search change after a restart."));
            access.SetItem(1, Lang.Current);
            Io.Label(this, de ? "Deutsch" : "English");
        }
    }
}
