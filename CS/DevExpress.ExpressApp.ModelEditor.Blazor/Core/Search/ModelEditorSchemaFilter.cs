using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorSchemaFilter {
        readonly ModelEditorSchemaNode root;
        readonly Dictionary<int, ModelEditorSchemaNode> uncheckedTypes = new Dictionary<int, ModelEditorSchemaNode>();

        public ModelEditorSchemaFilter(ModelEditorSchemaNode root) {
            ArgumentNullException.ThrowIfNull(root);
            this.root = root;
        }
        public bool IsEmpty { get { return uncheckedTypes.Count == 0; } }
        public bool IsChecked(ModelEditorSchemaNode node) {
            if(node == null) {
                return false;
            }
            if(node.Parent == null) {
                foreach(ModelEditorSchemaNode child in node.Children) {
                    if(IsChecked(child)) {
                        return true;
                    }
                }
                return false;
            }
            for(ModelEditorSchemaNode type = node; type.Parent != null; type = type.Parent) {
                if(uncheckedTypes.ContainsKey(type.PathId)) {
                    return false;
                }
            }
            return true;
        }
        public void SetChecked(ModelEditorSchemaNode node, bool value) {
            if(node == null) {
                return;
            }
            if(node.Parent == null) {
                uncheckedTypes.Clear();
                if(!value) {
                    foreach(ModelEditorSchemaNode child in node.Children) {
                        uncheckedTypes.Add(child.PathId, child);
                    }
                }
                return;
            }
            if(!value) {
                uncheckedTypes[node.PathId] = node;
                return;
            }
            List<ModelEditorSchemaNode> path = new List<ModelEditorSchemaNode>();
            for(ModelEditorSchemaNode type = node; type.Parent != null; type = type.Parent) {
                path.Insert(0, type);
            }
            int firstUnchecked = path.FindIndex(type => uncheckedTypes.ContainsKey(type.PathId));
            if(firstUnchecked >= 0) {
                for(int index = firstUnchecked; index < path.Count - 1; index++) {
                    uncheckedTypes.Remove(path[index].PathId);
                    foreach(ModelEditorSchemaNode sibling in path[index].Children) {
                        if(sibling != path[index + 1]) {
                            uncheckedTypes[sibling.PathId] = sibling;
                        }
                    }
                }
            }
            foreach(KeyValuePair<int, ModelEditorSchemaNode> type in uncheckedTypes) {
                if(type.Value == node || node.IsAbove(type.Value)) {
                    uncheckedTypes.Remove(type.Key);
                }
            }
        }
        internal ModelEditorSchemaNode Root { get { return root; } }
        internal bool Excludes(int pathId) {
            return uncheckedTypes.ContainsKey(pathId);
        }
    }
}
