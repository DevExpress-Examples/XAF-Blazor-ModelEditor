using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public interface IModelEditorHostFactory {
        ModelEditorHost GetOrCreateHost();
    }
}
