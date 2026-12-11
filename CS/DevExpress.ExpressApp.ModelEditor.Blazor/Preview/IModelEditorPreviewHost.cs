using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public interface IModelEditorPreviewHost {
        Task RunAsync(Func<ModelEditorTreeChange> change);
        Task InvokeAsync(Func<Task> work);
        void Render();
    }
}
