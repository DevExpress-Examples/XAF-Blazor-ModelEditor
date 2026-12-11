using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorLookupEditorBase : ModelEditorPropertyEditorBase {
        ModelEditorPropertyRow? itemsRow;
        IReadOnlyList<ModelEditorLookupItem>? items;

        private protected IReadOnlyList<ModelEditorLookupItem> Items {
            get {
                if(items == null || itemsRow != Row) {
                    items = Row.CurrentItem != null ? new[] { Row.CurrentItem } : Array.Empty<ModelEditorLookupItem>();
                    itemsRow = Row;
                }
                return items;
            }
        }
        private protected void OnDropDownVisibleChanged(bool visible) {
            if(visible) {
                items = Context.LoadItems();
                itemsRow = Row;
            }
        }
        private protected Task OnItemChanged(ModelEditorLookupItem item) {
            return Equals(item, Row.CurrentItem) ? Task.CompletedTask : Context.SetItem(item);
        }
    }
}
