using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    interface IModelEditorKeyboardCommands {
        Task SaveAsync();
        Task CopyAsync(int row, int generation);
        Task PasteAsync(int row, int generation);
        Task DeleteAsync(int row, int generation);
        Task GoBackAsync();
        Task GoForwardAsync();
        Task MoveUpAsync(int row, int generation);
        Task MoveDownAsync(int row, int generation);
        Task ExpandAsync(int row, int generation);
        Task CollapseAsync(int row, int generation);
    }
}
