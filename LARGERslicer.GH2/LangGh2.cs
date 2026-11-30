using System;
using System.Linq;
using Grasshopper2.Components;
using Grasshopper2.Doc;
using Grasshopper2.UI;
using Grasshopper2.UI.Canvas;

namespace LARGERslicer.GH2
{
    /// <summary>
    /// Grasshopper 2 side of <see cref="Lang"/>. "Automatic" follows the interface language of Grasshopper 2.
    /// New components get their texts in the chosen language when they are made (Io.Name and the inputs and outputs,
    /// see <see cref="Relabel"/>); the tab and the search show the language of the start, so a change there needs a
    /// restart. Grasshopper 2 keeps the names in the file: an opened document is renamed like in Grasshopper 1 -
    /// a name or info that is the English or German text of the table becomes the one of the current language.
    /// </summary>
    internal static class LangGh2
    {
        private static Canvas _canvas;
        private static Document _document;
        private static bool _started;

        /// <summary>Called by the plug-in when Grasshopper 2 loads it.</summary>
        public static void Start()
        {
            if (_started) return;
            _started = true;
            Lang.HostIsGerman = HostIsGerman;
            Lang.Changed += () => { try { Relabel(_canvas?.Document); } catch { } };
            Rhino.RhinoApp.Idle += (s, e) => Watch();
        }

        private static bool HostIsGerman()
        {
            try { return Grasshopper2.Settings.PrimaryUiLanguage == Grasshopper2.Localisation.Language.German; }
            catch { }
            try { return Lang.IsGermanLcid(Rhino.ApplicationSettings.AppearanceSettings.LanguageIdentifier); }
            catch { return false; }
        }

        /// <summary>Follows the canvas and the document it shows (checked when Rhino is idle; cheap).</summary>
        private static void Watch()
        {
            try
            {
                var canvas = Editor.Instance?.Canvas;
                if (canvas == null) return;
                if (!ReferenceEquals(canvas, _canvas))
                {
                    if (_canvas != null) _canvas.DocumentChanged -= Changed;
                    canvas.DocumentChanged += Changed;
                    _canvas = canvas;
                }
                if (!ReferenceEquals(canvas.Document, _document)) Changed(canvas, EventArgs.Empty);
            }
            catch { }
        }

        private static void Changed(object sender, EventArgs e)
        {
            var doc = _canvas?.Document;
            if (ReferenceEquals(doc, _document)) return;
            if (_document != null) _document.Objects.ObjectAdded -= Added;
            _document = doc;
            if (doc == null) return;
            doc.Objects.ObjectAdded += Added;
            Relabel(doc);
        }

        private static void Added(object sender, AfterAddObjectEventArgs e) => Relabel(e.Object);

        public static void Relabel(Document doc)
        {
            if (doc == null) return;
            foreach (var o in doc.Objects.ActiveObjects.ToList()) Relabel(o);
            try { _canvas?.Invalidate(); } catch { }
        }

        /// <summary>Renames a LARGER component and its inputs and outputs (texts of the table only).</summary>
        public static void Relabel(IDocumentObject o)
        {
            if (o == null || o.GetType().Assembly != typeof(LangGh2).Assembly) return;
            try
            {
                Rename(o);
                if (o is Component c)
                {
                    foreach (var p in c.Parameters.Inputs) Rename(p);
                    foreach (var p in c.Parameters.Outputs) Rename(p);
                }
            }
            catch { }
        }

        private static void Rename(IDocumentObject o)
        {
            var n = o.Nomen;
            string name = Lang.Relabel(n.Name, null), info = Lang.Relabel(n.Info, null);
            if (name != null || info != null) o.ModifyNameAndInfo(name, info);
        }
    }
}
