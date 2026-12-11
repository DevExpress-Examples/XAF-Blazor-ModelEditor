using System;
using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorImagePickerTilesBase : ModelEditorImagePickerPartBase {
        ModelEditorImagePickerRow? renderedRow;
        bool selectionChanged;

        [Parameter] public ModelEditorImagePickerRow Row { get; set; } = null!;

        private protected override void Subscribe(ModelEditorImagePickerBase picker) {
            picker.SelectionChanged += OnSelectionChanged;
        }
        private protected override void Unsubscribe(ModelEditorImagePickerBase picker) {
            picker.SelectionChanged -= OnSelectionChanged;
        }
        protected override bool ShouldRender() {
            return Row != renderedRow || selectionChanged;
        }
        protected override void OnAfterRender(bool firstRender) {
            renderedRow = Row;
            selectionChanged = false;
        }
        void OnSelectionChanged(string? previous, string? current) {
            foreach(ModelEditorImagePickerItem item in Row.Items) {
                if(string.Equals(item.Name, previous, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Name, current, StringComparison.OrdinalIgnoreCase)) {
                    selectionChanged = true;
                    StateHasChanged();
                    return;
                }
            }
        }
    }
}
