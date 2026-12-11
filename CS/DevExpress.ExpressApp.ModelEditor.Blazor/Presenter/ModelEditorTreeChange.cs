using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public enum ModelEditorTreeChange {
        None,
        Rebuild,
        Focus,
        Texts
    }
}
