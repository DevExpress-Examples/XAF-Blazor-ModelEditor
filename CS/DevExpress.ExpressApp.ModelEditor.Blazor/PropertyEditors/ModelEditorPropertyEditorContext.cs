using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using DevExpress.ExpressApp.Utils;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPropertyEditorContext {
        readonly IModelEditorPropertyEditing editing;
        public ModelEditorPropertyEditorContext(ModelEditorPropertyRow row, IModelEditorPropertyEditing editing) {
            Row = row;
            this.editing = editing;
        }
        internal ModelEditorPropertyRow Row { get; }
        internal bool OffersWinFormsImageSets { get { return editing.OffersWinFormsImageSets; } }
        internal Task SetText(string? text) {
            return editing.SetTextAsync(Row, text);
        }
        internal Task SetValue(object? value) {
            return editing.SetValueAsync(Row, value);
        }
        internal Task SetItem(ModelEditorLookupItem item) {
            return editing.SetItemAsync(Row, item);
        }
        internal IReadOnlyList<ModelEditorLookupItem> LoadItems() {
            return editing.LoadItems(Row);
        }
        internal IList<ModelEditorMember> LoadMembers(Type type) {
            return editing.LoadMembers(type);
        }
        internal IReadOnlyList<ModelEditorImage> LoadImages(ImagePickerMode mode) {
            return editing.LoadImages(mode);
        }
        internal string? FindImageName(string? name, ImagePickerMode mode) {
            return editing.FindImageName(name, mode);
        }
        internal ModelEditorImage? FindImage(string? name, ImagePickerMode mode) {
            return editing.FindImage(name, mode);
        }
    }
}
