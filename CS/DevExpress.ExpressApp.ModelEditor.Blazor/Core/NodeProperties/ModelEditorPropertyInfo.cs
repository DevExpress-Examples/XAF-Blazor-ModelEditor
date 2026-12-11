using System;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPropertyInfo {
        internal ModelEditorPropertyInfo(string name) {
            Name = name;
        }
        public string Name { get; }
        public Type? PropertyType { get; internal init; }
        public object? Value { get; internal init; }
        public string? Text { get; internal init; }
        public string Description { get; internal init; } = string.Empty;
        public bool IsReadOnly { get; internal init; }
        public bool IsRequired { get; internal init; }
        public bool IsKey { get; internal init; }
        public bool HasValueInEditedLayer { get; internal init; }
        public ModelNode? ReferencedNode { get; internal init; }
        public bool HasLookup { get; internal init; }
        public bool CanEditAsText { get; internal init; }
        public string? EditorTypeName { get; internal init; }
        public string Category { get; internal init; } = string.Empty;
        public bool IsLocalizable { get; internal init; }
        public bool IsImageName {
            get { return PropertyType == typeof(string) && ModelEditorWinFormsEditors.Is(EditorTypeName, ModelEditorWinFormsEditors.ImageGallery); }
        }
        public bool IsMultiline {
            get {
                return ModelEditorWinFormsEditors.Is(EditorTypeName, ModelEditorWinFormsEditors.MultilineString) || ModelEditorWinFormsEditors.Is(EditorTypeName, ModelEditorWinFormsEditors.Criteria)
                    || ModelEditorWinFormsEditors.Is(EditorTypeName, ModelEditorWinFormsEditors.Expression);
            }
        }
        public bool IsFlagsEnum {
            get {
                Type? type = PropertyType == null ? null : Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;
                return type != null && type.IsEnum && type.IsDefined(typeof(FlagsAttribute), false);
            }
        }
    }
}
