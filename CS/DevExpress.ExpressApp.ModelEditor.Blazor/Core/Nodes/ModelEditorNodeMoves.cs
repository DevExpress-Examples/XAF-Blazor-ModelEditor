using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorNodeMoves {
        readonly FastModelEditorHelper helper;
        readonly ModelEditorNodeService nodes;
        readonly ModelEditorNodeOrdering ordering;

        public ModelEditorNodeMoves(FastModelEditorHelper helper, ModelEditorNodeService nodes, ModelEditorNodeOrdering ordering) {
            this.helper = helper;
            this.nodes = nodes;
            this.ordering = ordering;
        }

        #region into a list
        public bool CanMoveInto([NotNullWhen(true)] ModelNode? target, ModelNode[] draggedNodes) {
            if(target == null || nodes.TakesNoNewChildren(target) || !HasNodes(draggedNodes) || ModelEditorNodePaths.HasNestedOrRepeated(draggedNodes, ModelEditorNodePaths.GetModelParent)) {
                return false;
            }
            foreach(ModelNode node in draggedNodes) {
                if(!helper.CanDeleteNode(node, false) || ModelEditorNodePaths.IsSame(node.Parent, target) || ModelEditorNodePaths.IsAncestorOrSelf(node, target, ModelEditorNodePaths.GetModelParent)) {
                    return false;
                }
            }
            return helper.CanDragNode(target, draggedNodes);
        }
        public IList<ModelNode> MoveInto(ModelNode target, ModelNode[] draggedNodes) {
            List<ModelNode> result = new List<ModelNode>();
            IEnumerable<ModelNode> ordered = ModelEditorNodePaths.GetCommonParent(draggedNodes) != null ? ordering.SortByPosition(draggedNodes) : draggedNodes;
            foreach(ModelNode node in ordered) {
                result.Add(ModelEditorNodeFactory.CloneWithFreeId(target, node));
                ((IModelNode)node).Remove();
            }
            return result;
        }
        #endregion

        #region in a virtual tree
        public bool CanMoveInVirtualTree(ModelNode target, ModelNode[] draggedNodes) {
            IModelVirtualTreeParentLogic? logic = nodes.IsVirtualTreeNode(target) ? ModelEditorNodeService.GetVirtualTreeParentLogic(target) : null;
            if(logic == null || !HasNodes(draggedNodes)) {
                return false;
            }
            Func<ModelNode, ModelNode?> getParent = node => (ModelNode)logic.GetParent(node);
            if(ModelEditorNodePaths.HasNestedOrRepeated(draggedNodes, getParent)) {
                return false;
            }
            ModelVirtualTreeDragDropItemAttribute[] accepted = ModelEditorAttributes<ModelVirtualTreeDragDropItemAttribute>.Of(target.GetType());
            ModelNode top = GetTop(target, getParent);
            foreach(ModelNode node in draggedNodes) {
                ModelNode? parent = getParent(node);
                if(!Accepts(accepted, node) || parent == null || ModelEditorNodePaths.IsSame(parent, target)
                    || !ModelEditorNodePaths.IsSame(GetTop(parent, getParent), top) || ModelEditorNodePaths.IsAncestorOrSelf(node, target, getParent)) {
                    return false;
                }
            }
            return true;
        }
        static bool Accepts(ModelVirtualTreeDragDropItemAttribute[] accepted, ModelNode node) {
            foreach(ModelVirtualTreeDragDropItemAttribute attribute in accepted) {
                if(attribute.SupportedTypes == null) {
                    continue;
                }
                foreach(Type type in attribute.SupportedTypes) {
                    if(type != null && type.IsInstanceOfType(node)) {
                        return true;
                    }
                }
            }
            return false;
        }
        static ModelNode GetTop(ModelNode node, Func<ModelNode, ModelNode?> getParent) {
            ModelNode result = node;
            foreach(ModelNode current in ModelEditorNodePaths.SelfAndAncestors(node, getParent)) {
                result = current;
            }
            return result;
        }
        public void MoveInVirtualTree(ModelNode target, ModelNode[] draggedNodes) {
            IModelVirtualTreeParentLogic logic = ModelEditorNodeService.GetVirtualTreeParentLogic(target)!;
            foreach(ModelNode node in draggedNodes) {
                logic.SetParent(node, target);
            }
        }
        #endregion

        static bool HasNodes(ModelNode[] draggedNodes) {
            if(draggedNodes == null || draggedNodes.Length == 0) {
                return false;
            }
            foreach(ModelNode node in draggedNodes) {
                if(node == null || node.Parent == null) {
                    return false;
                }
            }
            return true;
        }
    }
}
