using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorLookup {
        readonly Func<object, string?> getItemText;
        internal ModelEditorLookup(IReadOnlyList<object> items, bool hasNoneEntry, Func<object, string?> getItemText) {
            Items = items;
            HasNoneEntry = hasNoneEntry;
            this.getItemText = getItemText;
        }
        public IReadOnlyList<object> Items { get; }
        public bool HasNoneEntry { get; }
        public string? GetItemText(object item) {
            return getItemText(item);
        }
    }
}
