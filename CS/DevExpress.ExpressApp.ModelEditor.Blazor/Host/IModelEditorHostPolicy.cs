using System;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public interface IModelEditorHostPolicy {
        void EnsureCanEdit();
        void EnsureCanMergeInto(ModelEditorMergeTarget target);
        void BeforeSave();
        string? RestoreAfterFailedSave(Exception exception) {
            return null;
        }
        string? GetSaveNotice();
        IDisposable? AllowCommits();
    }
}
