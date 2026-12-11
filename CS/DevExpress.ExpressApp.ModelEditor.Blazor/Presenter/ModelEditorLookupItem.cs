using System;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorLookupItem : IEquatable<ModelEditorLookupItem> {
        internal ModelEditorLookupItem(object? value, string? text) {
            Value = value;
            Text = text;
        }
        public object? Value { get; }
        public string? Text { get; }
        public bool Equals(ModelEditorLookupItem? other) {
            return other != null && Equals(Value, other.Value);
        }
        public override bool Equals(object? obj) {
            return Equals(obj as ModelEditorLookupItem);
        }
        public override int GetHashCode() {
            return Value?.GetHashCode() ?? 0;
        }
    }
}
