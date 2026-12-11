using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public sealed partial class ModelEditorPresenter {
        public ModelEditorTreeChange Drop(IReadOnlyList<ModelEditorTreeItem> items, ModelEditorTreeItem target, ModelEditorDropPosition position) {
            string cannotDrop = ModelEditorTexts.CannotDrop;
            return RunGuarded(() => {
                if(!IsOfCurrentTree(target) || items == null || items.Count == 0 || OfThisTree(items) == null) {
                    return ModelEditorTreeChange.None;
                }
                ModelNode[] dragged = new ModelNode[items.Count];
                bool inVirtualTree = IsChildOfVirtualTreeNode(items[0]);
                for(int index = 0; index < items.Count; index++) {
                    ModelEditorTreeItem item = items[index];
                    if(item.IsGroup || (item.Parent != null && item.Parent.IsGroup) || IsChildOfVirtualTreeNode(item) != inVirtualTree) {
                        Error = cannotDrop;
                        return ModelEditorTreeChange.None;
                    }
                    dragged[index] = item.Node;
                }
                if(position != ModelEditorDropPosition.Inside && IsInPlace(items, target, position == ModelEditorDropPosition.After)) {
                    return ModelEditorTreeChange.None;
                }
                if(position == ModelEditorDropPosition.Inside && items.All(item => item.Parent == target)) {
                    return ModelEditorTreeChange.None;
                }
                ModelNode? shownUnder = null;
                IList<ModelNode>? moved = position == ModelEditorDropPosition.Inside
                    ? DropInto(target, dragged, inVirtualTree, ref shownUnder)
                    : DropNextTo(target, items, dragged, inVirtualTree, position == ModelEditorDropPosition.After, ref shownUnder);
                if(moved == null) {
                    return Refuse(cannotDrop);
                }
                return Rebuild(moved[0], moved, shownUnder);
            });
        }
        static bool IsInPlace(IReadOnlyList<ModelEditorTreeItem> items, ModelEditorTreeItem target, bool insertAfter) {
            ModelEditorTreeItem? parentItem = target.Parent;
            IReadOnlyList<ModelEditorTreeItem>? siblings = parentItem?.LoadedChildren;
            HashSet<ModelEditorTreeItem> dropped = new HashSet<ModelEditorTreeItem>(items);
            if(dropped.Contains(target)) {
                return true;
            }
            if(siblings == null) {
                return false;
            }
            foreach(ModelEditorTreeItem item in items) {
                if(item.Parent != parentItem) {
                    return false;
                }
            }
            List<ModelEditorTreeItem> order = new List<ModelEditorTreeItem>(siblings.Count);
            List<ModelEditorTreeItem> block = new List<ModelEditorTreeItem>(items.Count);
            foreach(ModelEditorTreeItem sibling in siblings) {
                (dropped.Contains(sibling) ? block : order).Add(sibling);
            }
            order.InsertRange(order.IndexOf(target) + (insertAfter ? 1 : 0), block);
            for(int index = 0; index < siblings.Count; index++) {
                if(order[index] != siblings[index]) {
                    return false;
                }
            }
            return true;
        }
        IList<ModelNode>? DropInto(ModelEditorTreeItem target, ModelNode[] dragged, bool inVirtualTree, ref ModelNode? shownUnder) {
            if(inVirtualTree) {
                shownUnder = target.Node;
                return !target.IsGroup && Session.MoveNodesInVirtualTree(target.Node, dragged) ? dragged : null;
            }
            IList<ModelNode> moved = Session.MoveNodesInto(target.NodeItem?.Node, dragged);
            return moved.Count > 0 ? moved : null;
        }
        IList<ModelNode>? DropNextTo(ModelEditorTreeItem target, IReadOnlyList<ModelEditorTreeItem> items, ModelNode[] dragged, bool inVirtualTree, bool insertAfter, ref ModelNode? shownUnder) {
            ModelEditorTreeItem? parentItem = target.Parent;
            if(parentItem == null || target.IsGroup) {
                return null;
            }
            bool sameParent = items.All(item => item.Parent == parentItem);
            if(parentItem.IsGroup) {
                IList<ModelNode>? intoCollection = sameParent || inVirtualTree ? null : Session.MoveNodesInto(parentItem.NodeItem?.Node, dragged);
                return intoCollection != null && intoCollection.Count > 0 ? intoCollection : null;
            }
            ModelNode parent = parentItem.Node;
            shownUnder = inVirtualTree ? parent : null;
            if(sameParent) {
                return Session.ReorderNodes(parent, target.Node, insertAfter, dragged) ? dragged : null;
            }
            IList<ModelNode>? moved = inVirtualTree ? (Session.MoveNodesInVirtualTree(parent, dragged) ? dragged : null) : Session.MoveNodesInto(parent, dragged);
            if(moved == null || moved.Count == 0) {
                return null;
            }
            ModelNode[] movedNodes = moved.ToArray();
            if(Session.CanReorderNodes(parent, target.Node, insertAfter, movedNodes)) {
                Session.ReorderNodes(parent, target.Node, insertAfter, movedNodes);
            }
            return moved;
        }
    }
}
