using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public interface IModelEditorPreviewTarget {
        bool ShowInPlace(View view);
        bool GoToNode(View view);
        bool GoToView(string viewId);
        bool GoToPath(string path);
        void OnGridChanged(ListView view);
        void OnViewShown(View view);
    }
}
