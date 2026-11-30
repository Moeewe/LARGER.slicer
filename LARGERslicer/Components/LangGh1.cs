using System;
using System.Collections.Generic;
using System.Linq;
using Grasshopper;
using Grasshopper.Kernel;

namespace LARGERslicer.Components
{
    /// <summary>
    /// Grasshopper 1 side of <see cref="Lang"/>: turns the names and descriptions of the LARGER components on the
    /// tab, in the search and on the canvas into the chosen language.
    /// The components themselves keep English in their code. Their labels are renamed
    /// - in the tab and search (the object proxies) once all plug-ins are loaded,
    /// - in a document when it is opened, when objects are added (placed, pasted) and after a solution
    ///   (inputs a component adds later), and
    /// - everywhere at once when the language is changed.
    /// Only a label that is the English or German text of its place changes; a name typed by the user stays.
    /// </summary>
    public static class LangGh1
    {
        private sealed class Labels
        {
            public string Name, Nick, Info;
            public string[][] In, Out; // name, nick, description
        }

        private static readonly Dictionary<Type, Labels> _english = new Dictionary<Type, Labels>();
        private static readonly HashSet<GH_Document> _docs = new HashSet<GH_Document>();
        private static bool _hooked, _proxies;

        /// <summary>Called once while Grasshopper loads the plug-in.</summary>
        public static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            Lang.HostIsGerman = () => Lang.IsGermanLcid(Rhino.ApplicationSettings.AppearanceSettings.LanguageIdentifier);
            try { Instances.DocumentServer.DocumentAdded += (s, doc) => Watch(doc); } catch { }
            try { Instances.CanvasCreated += c => RelabelProxies(); } catch { }
            Lang.Changed += () =>
            {
                RelabelProxies();
                try { foreach (var d in Instances.DocumentServer.Cast<object>().OfType<GH_Document>().ToList()) RelabelDocument(d); } catch { }
                try { Instances.RedrawCanvas(); } catch { }
            };
        }

        private static void Watch(GH_Document doc)
        {
            if (doc == null) return;
            if (!_proxies) RelabelProxies();
            if (_docs.Add(doc))
            {
                doc.ObjectsAdded += (s, e) => { foreach (var o in e.Objects) Relabel(o); };
                doc.SolutionEnd += (s, e) => { try { RelabelDocument(doc, false); } catch { } };
            }
            RelabelDocument(doc);
        }

        private static bool Ours(object o) => o != null && o.GetType().Assembly == typeof(LangGh1).Assembly;

        /// <summary>The texts the code gives a component (English), from a fresh copy of it.</summary>
        private static Labels EnglishOf(Type t)
        {
            lock (_english)
            {
                if (_english.TryGetValue(t, out var l)) return l;
                try
                {
                    var o = Activator.CreateInstance(t) as IGH_DocumentObject;
                    if (o != null)
                    {
                        l = new Labels { Name = o.Name, Nick = o.NickName, Info = o.Description };
                        if (o is IGH_Component c)
                        {
                            l.In = c.Params.Input.Select(p => new[] { p.Name, p.NickName, p.Description }).ToArray();
                            l.Out = c.Params.Output.Select(p => new[] { p.Name, p.NickName, p.Description }).ToArray();
                        }
                    }
                }
                catch { l = null; }
                _english[t] = l;
                return l;
            }
        }

        /// <summary>Renames the tab and search entries of the LARGER components.</summary>
        public static void RelabelProxies()
        {
            try
            {
                foreach (var px in Instances.ComponentServer.ObjectProxies)
                {
                    if (px?.Type == null || px.Type.Assembly != typeof(LangGh1).Assembly) continue;
                    var en = EnglishOf(px.Type);
                    if (en == null) continue;
                    var d = px.Desc;
                    d.Name = Pick(en.Name);
                    d.NickName = Pick(en.Nick);
                    d.Description = Pick(en.Info);
                }
                _proxies = true;
            }
            catch { }
        }

        private static string Pick(string english) => Lang.T(english);

        public static void RelabelDocument(GH_Document doc, bool redraw = true)
        {
            if (doc == null) return;
            bool any = false;
            foreach (var o in doc.Objects.ToList()) any |= Relabel(o);
            if (any && redraw) try { Instances.RedrawCanvas(); } catch { }
        }

        /// <summary>Renames one object of the document; true when a label changed.</summary>
        public static bool Relabel(IGH_DocumentObject o)
        {
            if (!Ours(o)) return false;
            bool changed = false;
            try
            {
                var en = EnglishOf(o.GetType());
                changed |= Set(o.Name, en?.Name, v => o.Name = v);
                changed |= Set(o.NickName, en?.Nick, v => o.NickName = v);
                changed |= Set(o.Description, en?.Info, v => o.Description = v);
                if (o is IGH_Component c)
                {
                    changed |= Params(c.Params.Input, en?.In);
                    changed |= Params(c.Params.Output, en?.Out);
                }
                if (changed) o.Attributes?.ExpireLayout();
            }
            catch { }
            return changed;
        }

        private static bool Params(List<IGH_Param> list, string[][] en)
        {
            bool changed = false;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                string[] e = en != null && i < en.Length ? en[i] : null;
                changed |= Set(p.Name, e?[0], v => p.Name = v);
                changed |= Set(p.NickName, e?[1], v => p.NickName = v);
                changed |= Set(p.Description, e?[2], v => p.Description = v);
            }
            return changed;
        }

        /// <summary>Puts the text of the current language: first as the text of this place, else any text of the table.</summary>
        private static bool Set(string current, string english, Action<string> put)
        {
            string v = Lang.Relabel(current, english);
            if (v == null && english != null) v = Lang.Relabel(current, null);
            if (v == null) return false;
            put(v);
            return true;
        }
    }
}
