using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorSearchNode {
        List<ModelEditorSearchNode>? children;

        internal ModelEditorSearchNode(ModelEditorSearchNode? parent, ModelNode node, string text, bool isMatch) {
            Parent = parent;
            Node = node;
            Text = text;
            IsMatch = isMatch;
            if(parent != null) {
                (parent.children ??= new List<ModelEditorSearchNode>()).Add(this);
            }
        }
        public ModelEditorSearchNode? Parent { get; }
        public ModelNode Node { get; }
        public string Text { get; }
        public bool IsMatch { get; }
        public IReadOnlyList<ModelEditorSearchNode> Children { get { return (IReadOnlyList<ModelEditorSearchNode>?)children ?? Array.Empty<ModelEditorSearchNode>(); } }
    }
}
