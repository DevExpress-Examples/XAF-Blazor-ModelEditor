using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorSchemaNode {
        readonly ModelEditorNodeSearch search;
        List<ModelEditorSchemaNode>? children;

        internal ModelEditorSchemaNode(ModelEditorNodeSearch search, ModelEditorSchemaNode? parent, Type type, int pathId) {
            this.search = search;
            Parent = parent;
            Type = type;
            PathId = pathId;
            Name = ModelApplicationCreator.GetDefaultXmlName(type);
        }
        public ModelEditorSchemaNode? Parent { get; }
        public Type Type { get; }
        public string Name { get; }
        internal int PathId { get; }
        public IReadOnlyList<ModelEditorSchemaNode> Children {
            get { return children ??= search.CreateSchemaChildren(this); }
        }
        public bool HasChildren { get { return Children.Count > 0; } }
        internal bool IsAbove(ModelEditorSchemaNode node) {
            for(ModelEditorSchemaNode? parent = node.Parent; parent != null; parent = parent.Parent) {
                if(parent == this) {
                    return true;
                }
            }
            return false;
        }
    }
}
