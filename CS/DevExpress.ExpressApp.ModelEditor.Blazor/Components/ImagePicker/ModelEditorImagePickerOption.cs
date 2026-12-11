using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed record ModelEditorImagePickerOption<T>(T Value, string Text) where T : notnull;
}
