using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorSearchItem {
        List<ModelEditorSearchItem>? children;

        internal ModelEditorSearchItem(ModelEditorSearchItem? parent, int generation, ModelNode node, string text, string imageName, bool isMatch) {
            Parent = parent;
            Generation = generation;
            Node = node;
            Text = text;
            ImageName = imageName;
            IsMatch = isMatch;
            if(parent != null) {
                (parent.children ??= new List<ModelEditorSearchItem>()).Add(this);
            }
        }
        public string Text { get; internal set; }
        public bool HasChildren { get { return children != null; } }
        public ModelEditorSearchItem? Parent { get; }
        public int Generation { get; }
        public ModelNode Node { get; }
        public string ImageName { get; }
        public bool IsMatch { get; }
        public IReadOnlyList<ModelEditorSearchItem> Children { get { return (IReadOnlyList<ModelEditorSearchItem>?)children ?? System.Array.Empty<ModelEditorSearchItem>(); } }
    }
}
