using System;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorMergeResult {
        readonly Action<bool>? restore;
        internal ModelEditorMergeResult(ModelEditorMergeStatus status, int mergedNodes, string? readOnlyFile = null, string? changedFile = null, Action<bool>? restore = null) {
            Status = status;
            MergedNodes = mergedNodes;
            ReadOnlyFile = readOnlyFile;
            ChangedFile = changedFile;
            this.restore = restore;
        }
        public void Restore(bool editedLayerFiles) {
            restore?.Invoke(editedLayerFiles);
        }
        public ModelEditorMergeStatus Status { get; }
        public int MergedNodes { get; }
        public string? ReadOnlyFile { get; }
        public string? ChangedFile { get; }
    }
}
