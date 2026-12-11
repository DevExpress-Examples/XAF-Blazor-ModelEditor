using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorKeyboard {
        readonly IModelEditorKeyboardCommands commands;
        internal ModelEditorKeyboard(IModelEditorKeyboardCommands commands) {
            this.commands = commands;
        }
        [JSInvokable]
        public Task Save() {
            return commands.SaveAsync();
        }
        [JSInvokable]
        public Task Copy(int row = -1, int generation = 0) {
            return commands.CopyAsync(row, generation);
        }
        [JSInvokable]
        public Task Paste(int row = -1, int generation = 0) {
            return commands.PasteAsync(row, generation);
        }
        [JSInvokable]
        public Task Delete(int row = -1, int generation = 0) {
            return commands.DeleteAsync(row, generation);
        }
        [JSInvokable]
        public Task GoBack() {
            return commands.GoBackAsync();
        }
        [JSInvokable]
        public Task GoForward() {
            return commands.GoForwardAsync();
        }
        [JSInvokable]
        public Task MoveUp(int row = -1, int generation = 0) {
            return commands.MoveUpAsync(row, generation);
        }
        [JSInvokable]
        public Task MoveDown(int row = -1, int generation = 0) {
            return commands.MoveDownAsync(row, generation);
        }
        [JSInvokable]
        public Task Expand(int row, int generation = 0) {
            return commands.ExpandAsync(row, generation);
        }
        [JSInvokable]
        public Task Collapse(int row, int generation = 0) {
            return commands.CollapseAsync(row, generation);
        }
    }
}
