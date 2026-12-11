using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPropertyPanelState {
        readonly HashSet<string> collapsedCategories = new HashSet<string>();
        internal bool ByCategory { get; set; } = true;
        internal bool IsCollapsed(string category) {
            return collapsedCategories.Contains(category);
        }
        internal void Toggle(string category) {
            if(!collapsedCategories.Remove(category)) {
                collapsedCategories.Add(category);
            }
        }
    }
}
