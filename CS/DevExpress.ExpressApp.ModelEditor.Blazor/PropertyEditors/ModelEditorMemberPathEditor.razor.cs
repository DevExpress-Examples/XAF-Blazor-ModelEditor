using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorMemberPathEditorBase : ModelEditorPropertyEditorBase {
        private protected bool DropDownVisible { get; private set; }
        private protected IReadOnlyList<ModelEditorMemberTreeItem>? Roots { get; private set; }

        private protected void ToggleDropDown() {
            DropDownVisible = !DropDownVisible;
            if(DropDownVisible) {
                Roots = ModelEditorMemberTreeItem.Create(Context, Row.MemberPathClass!, null);
            }
        }
        private protected Task OnNodeClick(object dataItem) {
            if(dataItem is not ModelEditorMemberTreeItem item) {
                return Task.CompletedTask;
            }
            DropDownVisible = false;
            return item.Path == Row.Text ? Task.CompletedTask : Context.SetText(item.Path);
        }
    }
}
