using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorImagePickerDetailsBase : ModelEditorImagePickerPartBase {
        private protected override void Subscribe(ModelEditorImagePickerBase picker) {
            picker.SelectionChanged += OnSelectionChanged;
        }
        private protected override void Unsubscribe(ModelEditorImagePickerBase picker) {
            picker.SelectionChanged -= OnSelectionChanged;
        }
        void OnSelectionChanged(string? previous, string? current) {
            StateHasChanged();
        }
    }
}
