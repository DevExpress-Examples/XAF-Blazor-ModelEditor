using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorMergeOutcome {
        public ModelEditorMergeResult? Result { get; internal set; }
        public string? Error { get; internal set; }
        public string? Notice { get; internal set; }
        public bool ReloadsPage { get; internal set; }
        public IReadOnlyDictionary<string, string> StayedTexts { get; internal set; } = ReadOnlyDictionary<string, string>.Empty;
    }
}
