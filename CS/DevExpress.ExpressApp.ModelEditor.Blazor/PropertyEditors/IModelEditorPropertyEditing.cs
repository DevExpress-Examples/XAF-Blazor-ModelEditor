using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using DevExpress.ExpressApp.Utils;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public interface IModelEditorPropertyEditing {
        bool OffersWinFormsImageSets { get; }
        Task SetTextAsync(ModelEditorPropertyRow row, string? text);
        Task SetValueAsync(ModelEditorPropertyRow row, object? value);
        Task SetItemAsync(ModelEditorPropertyRow row, ModelEditorLookupItem item);
        IReadOnlyList<ModelEditorLookupItem> LoadItems(ModelEditorPropertyRow row);
        IList<ModelEditorMember> LoadMembers(Type type);
        IReadOnlyList<ModelEditorImage> LoadImages(ImagePickerMode mode);
        string? FindImageName(string? name, ImagePickerMode mode);
        ModelEditorImage? FindImage(string? name, ImagePickerMode mode);
        Task<bool> GoToCalculatedSourceAsync(ModelEditorPropertyRow row);
        Task GoToValueAsync(ModelEditorPropertyRow row);
        Task ClearValueAsync(ModelEditorPropertyRow row);
        void EditCriteria(ModelEditorPropertyRow row);
    }
}
