using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorTreeItem {
        readonly Func<ModelEditorTreeItem, IReadOnlyList<ModelEditorTreeItem>> childrenLoader;
        IReadOnlyList<ModelEditorTreeItem>? children;

        public ModelEditorTreeItem(ModelEditorTreeItem? parent, int generation, string key, ModelNode? node, ModelEditorNodeGroup? group, string text, string imageName, bool hasChildren,
            Func<ModelEditorTreeItem, IReadOnlyList<ModelEditorTreeItem>> childrenLoader) {
            Parent = parent;
            Generation = generation;
            Key = key;
            Node = node;
            Group = group;
            Text = text;
            ImageName = imageName;
            HasChildren = hasChildren;
            this.childrenLoader = childrenLoader;
        }
        public string Text { get; internal set; }
        public bool HasChildren { get; }
        public ModelEditorTreeItem? Parent { get; }
        public int Generation { get; }
        public string Key { get; }
        public string ImageName { get; }
        public bool IsModified { get; set; }
        [MemberNotNullWhen(true, nameof(Group))]
        [MemberNotNullWhen(false, nameof(Node))]
        public bool IsGroup { get { return Group != null; } }
        public ModelNode? Node { get; }
        public string? NodePath { get { return IsGroup ? null : Key; } }
        public ModelEditorNodeGroup? Group { get; }
        public IReadOnlyList<ModelEditorTreeItem>? LoadedChildren { get { return children; } }
        internal ModelEditorTreeItem? NodeItem {
            get {
                ModelEditorTreeItem? item = this;
                while(item != null && item.IsGroup) {
                    item = item.Parent;
                }
                return item;
            }
        }
        public IReadOnlyList<ModelEditorTreeItem> Children {
            get { return children ??= childrenLoader(this); }
        }
    }
}
