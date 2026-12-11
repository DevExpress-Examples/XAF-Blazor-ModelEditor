using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public abstract partial class ModelEditorComponentBase : IModelEditorKeyboardCommands {
        DotNetObjectReference<ModelEditorKeyboard>? keyboard;
        Task RegisterKeyboardAsync() {
            if(keyboard != null || Presenter == null) {
                return Task.CompletedTask;
            }
            keyboard = DotNetObjectReference.Create(new ModelEditorKeyboard(this));
            return Scripts.RegisterModelEditorShortcutsAsync(RootElement, keyboard);
        }
        void UnregisterKeyboard() {
            if(keyboard != null) {
                _ = Scripts.UnregisterModelEditorShortcutsAsync(RootElement);
                keyboard.Dispose();
                keyboard = null;
            }
        }
        bool HasWindowsOver() {
            return Confirmations.IsOpen || DifferencesWindow != null || MergeShown || Confirmations.ShowsPopups;
        }
        bool AcceptsShortcuts { get { return !HasWindowsOver(); } }
        Task RunShortcutAsync(Func<ModelEditorCommandState, bool> isOffered, Func<ModelEditorPresenter, ModelEditorTreeChange> run) {
            return RunShortcutAsync(presenter => isOffered(presenter.Commands) ? run(presenter) : ModelEditorTreeChange.None);
        }
        Task RunShortcutAsync(Func<ModelEditorPresenter, ModelEditorTreeChange> run) {
            return InvokeAsync(() => AcceptsShortcuts ? RunAsync(run) : Task.CompletedTask);
        }
        Task RunTreeShortcutAsync(int row, int generation, Func<ModelEditorCommandState, bool> isOffered, Func<ModelEditorPresenter, ModelEditorTreeChange> run) {
            return RunShortcutAsync(presenter => RunOnRow(presenter, row, generation, isOffered, () => run(presenter)));
        }
        ModelEditorTreeChange RunOnRow(ModelEditorPresenter presenter, int row, int generation, Func<ModelEditorCommandState, bool> isOffered, Func<ModelEditorTreeChange> run) {
            ModelEditorTreeChange focus = SelectRowFromKeyboard(presenter, row, generation);
            ModelEditorTreeChange change = isOffered(presenter.Commands) ? run() : ModelEditorTreeChange.None;
            return change != ModelEditorTreeChange.None ? change : focus;
        }
        ModelEditorTreeChange SelectRowFromKeyboard(ModelEditorPresenter presenter, int row, int generation) {
            ModelEditorTreeBase? tree = Tree;
            return tree != null && presenter.SelectFromKeyboard(tree.GetRow(row, generation), tree.SelectedItems) ? ModelEditorTreeChange.Focus : ModelEditorTreeChange.None;
        }
        Task IModelEditorKeyboardCommands.SaveAsync() {
            return RunShortcutAsync(commands => commands.CanSave, presenter => presenter.Save());
        }
        Task IModelEditorKeyboardCommands.CopyAsync(int row, int generation) {
            return RunTreeShortcutAsync(row, generation, commands => commands.CanCopy, presenter => presenter.Copy());
        }
        Task IModelEditorKeyboardCommands.PasteAsync(int row, int generation) {
            return InvokeAsync(() => AcceptsShortcuts && Presenter != null
                ? RunUnlessChangeRunningAsync(presenter => RunOnRow(presenter, row, generation, commands => commands.CanPaste, () => presenter.Paste())) : Task.CompletedTask);
        }
        Task IModelEditorKeyboardCommands.DeleteAsync(int row, int generation) {
            return InvokeAsync(async () => {
                if(!AcceptsShortcuts || Presenter == null) {
                    return;
                }
                if(row >= 0) {
                    await RunAsync(presenter => SelectRowFromKeyboard(presenter, row, generation));
                }
                if(AcceptsShortcuts && Presenter != null && Presenter.Commands.CanDelete) {
                    await DeleteAsync();
                }
            });
        }
        Task IModelEditorKeyboardCommands.GoBackAsync() {
            return RunShortcutAsync(presenter => presenter.GoBack());
        }
        Task IModelEditorKeyboardCommands.GoForwardAsync() {
            return RunShortcutAsync(presenter => presenter.GoForward());
        }
        Task IModelEditorKeyboardCommands.MoveUpAsync(int row, int generation) {
            return RunTreeShortcutAsync(row, generation, commands => commands.CanMoveUp, presenter => presenter.MoveUp());
        }
        Task IModelEditorKeyboardCommands.MoveDownAsync(int row, int generation) {
            return RunTreeShortcutAsync(row, generation, commands => commands.CanMoveDown, presenter => presenter.MoveDown());
        }
        Task IModelEditorKeyboardCommands.ExpandAsync(int row, int generation) {
            return SetExpandedFromKeyboardAsync(row, generation, true);
        }
        Task IModelEditorKeyboardCommands.CollapseAsync(int row, int generation) {
            return SetExpandedFromKeyboardAsync(row, generation, false);
        }
        Task SetExpandedFromKeyboardAsync(int row, int generation, bool expand) {
            return RunShortcutAsync(presenter => {
                ModelEditorTreeItem? item = Tree?.GetRow(row, generation) ?? presenter.Selected;
                if(Tree == null || !presenter.IsOfCurrentTree(item)) {
                    return ModelEditorTreeChange.None;
                }
                ModelEditorTreeChange change = presenter.SelectFromKeyboard(item, Tree.SelectedItems) ? ModelEditorTreeChange.Focus : ModelEditorTreeChange.None;
                if(Tree.SetExpanded(item, expand, row)) {
                    return change;
                }
                ModelEditorTreeItem? next = !expand ? item.Parent : item.HasChildren && item.Children.Count > 0 ? item.Children[0] : null;
                return presenter.SelectFromKeyboard(next, Tree.SelectedItems) ? ModelEditorTreeChange.Focus : change;
            });
        }
    }
}
