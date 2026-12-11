using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPropertyRow {
        public ModelEditorPropertyRow(string rowsKey, string name) {
            RowsKey = rowsKey;
            Name = name;
        }
        internal string RowsKey { get; }
        public string Name { get; }
        public string Description { get; init; } = string.Empty;
        public Type? PropertyType { get; init; }
        public object? Value { get; init; }
        public string? Text { get; init; }
        public bool IsReadOnly { get; init; }
        public bool IsRequired { get; init; }
        public bool IsKey { get; init; }
        public bool HasValueInEditedLayer { get; init; }
        public bool CanClear { get; init; }
        public bool HasLookup { get; init; }
        public bool IsFlagsEnum { get; init; }
        public bool CanEditAsText { get; init; }
        public bool IsMultiline { get; init; }
        public ModelEditorLookupItem? CurrentItem { get; init; }
        public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
        public string? ValueNodePath { get; init; }
        public string? CalculatedSourcePath { get; init; }
        public string? CalculatedSourceProperty { get; init; }
        public string Category { get; init; } = string.Empty;
        public bool IsLocalizable { get; init; }
        public Type? CriteriaObjectType { get; init; }
        public Type? MemberPathClass { get; init; }
        public bool IsImageName { get; init; }
        internal Type UnderlyingType { get { return PropertyType == null ? typeof(object) : Nullable.GetUnderlyingType(PropertyType) ?? PropertyType; } }
        internal bool IsNullable { get { return PropertyType == null || !PropertyType.IsValueType || Nullable.GetUnderlyingType(PropertyType) != null; } }
    }
}
