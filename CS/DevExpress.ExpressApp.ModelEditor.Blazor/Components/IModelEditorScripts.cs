using System.ComponentModel;
using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public interface IModelEditorScripts {
        Task InvokeVoidAsync(string identifier, params object[] args);
        Task<T> InvokeAsync<T>(string identifier, params object[] args);
    }
}
