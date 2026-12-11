using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorNodeFactory {
        const string CopySuffix = "_Copy";
        readonly ModelEditorNodeService nodes;

        public ModelEditorNodeFactory(ModelEditorNodeService nodes) {
            this.nodes = nodes;
        }

        public ModelNode AddNode(ModelNode parent, Type creatableType, string? id) {
            ModelNode list = FindListToAddTo(parent, creatableType);
            ModelNode added = list.AddNode(id, creatableType);
            ModelNode result = list[added.Id] ?? added;
            if(list != parent) {
                ModelEditorNodeService.GetVirtualTreeParentLogic(parent)?.SetParent(result, parent);
            }
            UpdateNewNode(result);
            return result;
        }
        static ModelNode FindListToAddTo(ModelNode parent, Type creatableType) {
            ModelVirtualTreeAddItemAttribute? addItem = ModelEditorAttributes<ModelVirtualTreeAddItemAttribute>.FirstOf(parent.GetType());
            if(addItem?.RealParentNode == null || !IsSupported(addItem, creatableType)) {
                return parent;
            }
            for(ModelNode node = parent.Parent; node != null; node = node.Parent) {
                if(addItem.RealParentNode.IsInstanceOfType(node)) {
                    return node;
                }
            }
            return parent;
        }
        static bool IsSupported(ModelVirtualTreeAddItemAttribute addItem, Type creatableType) {
            foreach(Type supportedType in addItem.SupportedTypes) {
                if(supportedType != null && supportedType.IsAssignableFrom(creatableType)) {
                    return true;
                }
            }
            return false;
        }
        public ModelNode CloneInto(ModelNode parent, ModelNode source) {
            ModelNode result = CloneWithFreeId(parent, source);
            UpdateNewNode(result);
            return result;
        }
        internal static ModelNode CloneWithFreeId(ModelNode parent, ModelNode source) {
            string id = source.Id;
            IModelClass? memberClass = source is IModelMember ? parent.Parent as IModelClass : null;
            while(parent[id] != null || (memberClass != null && ModelEditorValueRules.FindMemberOwner(memberClass, id) != null)) {
                id += CopySuffix;
            }
            ModelNode cloned = ModelEditorHelper.AddCloneNode(parent, source, id);
            return parent[cloned.Id] ?? cloned;
        }
        public void Delete(ModelNode[] targetNodes) {
            HashSet<ModelNode> deleted = new HashSet<ModelNode>();
            foreach(ModelNode node in ModelEditorNodePaths.WithoutNested(targetNodes)) {
                Delete(node, deleted);
            }
        }
        void Delete(ModelNode node, HashSet<ModelNode> deleted) {
            if(!deleted.Add(node)) {
                return;
            }
            if(nodes.IsVirtualTreeNode(node) && node.Parent != null) {
                IModelVirtualTreeParentLogic? logic = ModelEditorNodeService.GetVirtualTreeParentLogic(node);
                foreach(ModelNode child in nodes.GetChildren(node)) {
                    if(nodes.IsVirtualTreeNode(child)) {
                        Delete(child, deleted);
                    }
                    else {
                        logic?.SetParent(child, null);
                    }
                }
            }
            ((IModelNode)node).Remove();
        }
        static void UpdateNewNode(ModelNode node) {
            if(node is IModelMember member) {
                member.IsCustom = true;
                member.IsCalculated = true;
            }
        }
    }
}
