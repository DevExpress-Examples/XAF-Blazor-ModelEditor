using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorValidationMessage {
        public ModelEditorValidationMessage(string? propertyName, string? message) {
            PropertyName = propertyName ?? string.Empty;
            Message = message ?? string.Empty;
        }
        public string PropertyName { get; }
        public string Message { get; }
    }
}
