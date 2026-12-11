using System.Collections.Generic;
using System.ComponentModel;
using IconLibraryIcon = DevExpress.IconLibrary.Icon;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorImagePickerItem {
        internal ModelEditorImagePickerItem(string name, string category, IReadOnlyList<ModelEditorImagePickerNote> notes, ModelEditorIcon? icon, ModelEditorImage? image) {
            Name = name;
            Category = category;
            Notes = notes;
            Icon = icon;
            Image = image;
        }
        public string Name { get; }
        public string Category { get; }
        public IReadOnlyList<ModelEditorImagePickerNote> Notes { get; }
        public ModelEditorIcon? Icon { get; }
        public ModelEditorImage? Image { get; }
        public string Text { get { return Icon != null ? Name[IconLibraryIcon.Prefix.Length..] : Image!.Text; } }
    }
}
