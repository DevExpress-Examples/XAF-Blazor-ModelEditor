using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorDifferencesWindow {
        internal ModelEditorDifferencesWindow(IReadOnlyDictionary<string, string> texts, string aspect, ModelEditorDifferencesKind kind) {
            Texts = texts;
            Aspect = aspect;
            Kind = kind;
        }
        internal static string GetStartAspect(IReadOnlyDictionary<string, string> texts, string aspect, IEnumerable<string> aspects) {
            return texts.ContainsKey(aspect) ? aspect : aspects.FirstOrDefault(texts.ContainsKey) ?? texts.Keys.First();
        }
        public IReadOnlyDictionary<string, string> Texts { get; }
        public ModelEditorDifferencesKind Kind { get; }
        public bool ShowsUnusableNodes { get { return Kind == ModelEditorDifferencesKind.UnusableNodes; } }
        public string Aspect { get; private set; }
        public bool? Copied { get; internal set; }
        public string? Text {
            get { return Texts.TryGetValue(Aspect, out string? text) ? text : null; }
        }
        public string Header {
            get {
                return Kind switch {
                    ModelEditorDifferencesKind.UnusableNodes => ModelEditorTexts.FormatUnusableNodesHeader(Aspect),
                    ModelEditorDifferencesKind.Stayed => ModelEditorTexts.MergeStayed,
                    _ => ModelEditorTexts.FormatDifferencesHeader(Aspect)
                };
            }
        }
        public string NoneText {
            get {
                return Kind switch {
                    ModelEditorDifferencesKind.UnusableNodes => ModelEditorTexts.FormatNoUnusableNodes(Aspect),
                    ModelEditorDifferencesKind.Stayed => ModelEditorTexts.FormatNothingStays(Aspect),
                    _ => ModelEditorTexts.FormatNoDifferences(Aspect)
                };
            }
        }
        public string InLanguagesText {
            get {
                return Kind switch {
                    ModelEditorDifferencesKind.UnusableNodes => ModelEditorTexts.UnusableNodesInLanguages,
                    ModelEditorDifferencesKind.Stayed => ModelEditorTexts.StaysInLanguages,
                    _ => ModelEditorTexts.DifferencesInLanguages
                };
            }
        }
        public IEnumerable<string> GetAspectsWithTexts(IEnumerable<string> aspects) {
            return aspects.Where(Texts.ContainsKey);
        }
        internal void ShowIn(string aspect) {
            Aspect = aspect;
            Copied = null;
        }
    }
}
