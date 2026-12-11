using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorSearchResult {
        internal ModelEditorSearchResult(ModelEditorSearchNode root, IReadOnlyList<ModelEditorSearchNode> matches) {
            Root = root;
            Matches = matches;
        }
        public ModelEditorSearchNode Root { get; }
        public IReadOnlyList<ModelEditorSearchNode> Matches { get; }
    }
}
