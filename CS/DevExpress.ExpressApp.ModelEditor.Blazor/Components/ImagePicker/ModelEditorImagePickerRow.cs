using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorImagePickerRow {
        internal ModelEditorImagePickerRow(string category, int categoryItemCount, bool isFirst, ModelEditorImagePickerItem[] items) {
            Category = category;
            CategoryItemCount = categoryItemCount;
            IsFirst = isFirst;
            Items = items;
        }
        public string Category { get; }
        internal int CategoryItemCount { get; }
        internal bool IsFirst { get; }
        internal ModelEditorImagePickerItem[] Items { get; }
    }
}
