using System;
using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorImagePickerPartBase : ComponentBase, IDisposable {
        ModelEditorImagePickerBase? subscribed;

        [Parameter] public ModelEditorImagePickerBase Picker { get; set; } = null!;

        protected override void OnParametersSet() {
            if(subscribed != Picker) {
                Unsubscribe();
                subscribed = Picker;
                Subscribe(subscribed);
            }
        }
        private protected abstract void Subscribe(ModelEditorImagePickerBase picker);
        private protected abstract void Unsubscribe(ModelEditorImagePickerBase picker);
        void Unsubscribe() {
            if(subscribed != null) {
                Unsubscribe(subscribed);
                subscribed = null;
            }
        }
        public void Dispose() {
            Unsubscribe();
        }
    }
}
