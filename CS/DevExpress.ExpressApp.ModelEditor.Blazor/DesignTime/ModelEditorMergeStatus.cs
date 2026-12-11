using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public enum ModelEditorMergeStatus {
        Merged,
        FileChanged,
        FileReadOnly
    }
}
