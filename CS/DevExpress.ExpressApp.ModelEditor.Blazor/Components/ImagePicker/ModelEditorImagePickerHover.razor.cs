using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorImagePickerHoverBase : ModelEditorImagePickerPartBase {
        private protected ModelEditorImagePickerItem? Item { get; private set; }
        private protected string? Target { get; private set; }
        private protected IReadOnlyList<ModelEditorImagePickerPreview> Previews { get; private set; } = Array.Empty<ModelEditorImagePickerPreview>();
        private protected IReadOnlyList<int> Sizes { get; private set; } = Array.Empty<int>();
        private protected bool HasCaptions { get; private set; }

        private protected override void Subscribe(ModelEditorImagePickerBase picker) {
            picker.HoverChanged += OnHoverChanged;
        }
        private protected override void Unsubscribe(ModelEditorImagePickerBase picker) {
            picker.HoverChanged -= OnHoverChanged;
        }
        void OnHoverChanged(ModelEditorImagePickerItem? item, int token) {
            Item = item;
            if(item != null) {
                Target = "[data-xaf-me-gallery-hover='" + token + "']";
                Previews = Picker.Pictures.GetPreviews(item);
                Sizes = Previews.SelectMany(preview => preview.Images).Select(image => image.Size).Distinct().Order().ToList();
                HasCaptions = Previews.Any(preview => !string.IsNullOrEmpty(preview.Caption));
            }
            StateHasChanged();
        }
        private protected static string? GetUrl(ModelEditorImagePickerPreview preview, int size) {
            return preview.Images.FirstOrDefault(image => image.Size == size)?.Url;
        }
    }
}
