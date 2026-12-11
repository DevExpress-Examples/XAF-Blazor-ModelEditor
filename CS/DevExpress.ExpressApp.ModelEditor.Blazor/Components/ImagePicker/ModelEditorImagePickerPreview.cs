using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed record ModelEditorImagePickerPreview(string? Caption, IReadOnlyList<ModelEditorImagePickerSizedImage> Images);
}
