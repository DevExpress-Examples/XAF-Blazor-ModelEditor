using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.DomainLogics;
using DevExpress.ExpressApp.Model.NodeGenerators;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.Utils.Reflection;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorNodeService {
        public const string DefaultImageName = "ModelEditor_Default";

        static readonly ConcurrentDictionary<Type, string> imageNames = new ConcurrentDictionary<Type, string>();

        static readonly ConcurrentDictionary<Type, (bool IsVirtualTree, Type? ChildrenProviderType)> childrenProviderTypes = new ConcurrentDictionary<Type, (bool IsVirtualTree, Type? ChildrenProviderType)>();
        static readonly ConcurrentDictionary<Type, IModelVirtualTreeChildrenProvider> childrenProviders = new ConcurrentDictionary<Type, IModelVirtualTreeChildrenProvider>();
        static readonly ConcurrentDictionary<Type, Type?> hideChildrenCalculatorTypes = new ConcurrentDictionary<Type, Type?>();
        static readonly ConcurrentDictionary<Type, IModelNodeIsVisible> browsableCalculators = new ConcurrentDictionary<Type, IModelNodeIsVisible>();
        readonly Dictionary<Type, IModelIsVisible> hideChildrenCalculators = new Dictionary<Type, IModelIsVisible>();
        readonly FastModelEditorHelper helper;

        public ModelEditorNodeService(FastModelEditorHelper helper) {
            ArgumentNullException.ThrowIfNull(helper);
            this.helper = helper;
        }

        public bool IsVirtualTreeNode([NotNullWhen(true)] ModelNode? node) {
            return node != null && GetVirtualTree(node.GetType()).IsVirtualTree;
        }
        static (bool IsVirtualTree, Type? ChildrenProviderType) GetVirtualTree(Type nodeType) {
            return childrenProviderTypes.GetOrAdd(nodeType, static type => {
                if(ModelEditorAttributes<ModelVirtualTreeAttribute>.Of(type).Length == 0) {
                    return (false, null);
                }
                ModelVirtualTreeGetChildrenAttribute? getChildren = ModelEditorAttributes<ModelVirtualTreeGetChildrenAttribute>.FirstOf(type);
                return (true, getChildren != null && typeof(IModelVirtualTreeChildrenProvider).IsAssignableFrom(getChildren.ChildrenProviderType)
                    ? getChildren.ChildrenProviderType
                    : null);
            });
        }
        internal static IModelVirtualTreeParentLogic? GetVirtualTreeParentLogic(ModelNode node) {
            Type? logicType = ModelEditorAttributes<ModelVirtualTreeParentAttribute>.FirstOf(node.GetType())?.LogicType;
            return logicType != null && typeof(IModelVirtualTreeParentLogic).IsAssignableFrom(logicType) ? (IModelVirtualTreeParentLogic)Activator.CreateInstance(logicType)! : null;
        }
        public bool IsVisible(ModelNode node) {
            if(node == null) {
                return false;
            }
            ModelEditorBrowsableAttribute[] attributes = ModelEditorAttributes<ModelEditorBrowsableAttribute>.Of(node.GetType());
            if(attributes.Length == 0) {
                return true;
            }
            bool visible = false;
            foreach(ModelEditorBrowsableAttribute attribute in attributes) {
                visible = attribute.Visible;
                if(visible) {
                    break;
                }
                if(attribute.VisibilityCalculatorType != null) {
                    IModelNodeIsVisible calculator = browsableCalculators.GetOrAdd(attribute.VisibilityCalculatorType, static type => (IModelNodeIsVisible)Activator.CreateInstance(type)!);
                    visible = calculator.IsVisible(node);
                }
            }
            return visible;
        }
        public static bool IsTypeVisible(Type nodeType) {
            ModelEditorBrowsableAttribute[] attributes = ModelEditorAttributes<ModelEditorBrowsableAttribute>.Of(nodeType);
            if(attributes.Length == 0) {
                return true;
            }
            foreach(ModelEditorBrowsableAttribute attribute in attributes) {
                if(attribute.Visible || attribute.VisibilityCalculatorType != null) {
                    return true;
                }
            }
            return false;
        }
        public IList<ModelNode> GetChildren(ModelNode? node) {
            List<ModelNode> result = new List<ModelNode>();
            if(node == null) {
                return result;
            }
            foreach(ModelNode child in EnumerateVisibleChildren(node)) {
                result.Add(child);
            }
            return result;
        }
        IEnumerable<ModelNode> EnumerateVisibleChildren(ModelNode node) {
            (bool isVirtualTree, Type? providerType) = GetVirtualTree(node.GetType());
            if(isVirtualTree) {
                if(providerType != null && AreVirtualTreeChildrenVisible(node)) {
                    IModelVirtualTreeChildrenProvider provider = childrenProviders.GetOrAdd(providerType, static type => (IModelVirtualTreeChildrenProvider)Activator.CreateInstance(type)!);
                    IEnumerable<IModelNode> children = provider.GetChildren(node);
                    if(children != null) {
                        foreach(IModelNode child in children) {
                            yield return (ModelNode)child;
                        }
                    }
                }
                yield break;
            }
            IEnumerable<ModelNode> modelChildren = ModelEditorBridge.HasListItems(node) ? node.GetNodes() : ModelEditorBridge.EnumeratePropertyChildNodes(node);
            foreach(ModelNode child in modelChildren) {
                if(IsVisible(child)) {
                    yield return child;
                }
            }
        }
        bool AreVirtualTreeChildrenVisible(ModelNode node) {
            Type? calculatorType = hideChildrenCalculatorTypes.GetOrAdd(node.GetType(), static type => {
                foreach(ModelVirtualTreeHideChildrenAttribute attribute in ModelEditorAttributes<ModelVirtualTreeHideChildrenAttribute>.Of(type)) {
                    if(attribute.VisibilityCalculatorType != null && typeof(IModelIsVisible).IsAssignableFrom(attribute.VisibilityCalculatorType)) {
                        return attribute.VisibilityCalculatorType;
                    }
                }
                return null;
            });
            if(calculatorType == null) {
                return true;
            }
            if(!hideChildrenCalculators.TryGetValue(calculatorType, out IModelIsVisible? calculator)) {
                calculator = (IModelIsVisible)Activator.CreateInstance(calculatorType)!;
                hideChildrenCalculators.Add(calculatorType, calculator);
            }
            return calculator.IsVisible(node, null);
        }
        public IList<ModelNode> GetSortedChildren(ModelNode? node) {
            return SortByIndexAndText(GetChildren(node), helper.GetModelNodeDisplayValue);
        }
        internal void GetSortedChildren(ModelNode node, List<ModelNode> children, List<string> texts) {
            IList<ModelNode> nodes = GetChildren(node);
            string[] nodeTexts = new string[nodes.Count];
            int[] order = GetIndexAndTextOrder(nodes, helper.GetModelNodeDisplayValue, nodeTexts);
            children.Clear();
            texts.Clear();
            foreach(int i in order) {
                children.Add(nodes[i]);
                texts.Add(nodeTexts[i]);
            }
        }
        static List<ModelNode> SortByIndexAndText(IList<ModelNode> nodes, Func<ModelNode, string> getText) {
            int[] order = GetIndexAndTextOrder(nodes, getText, new string[nodes.Count]);
            List<ModelNode> result = new List<ModelNode>(nodes.Count);
            foreach(int i in order) {
                result.Add(nodes[i]);
            }
            return result;
        }
        static int[] GetIndexAndTextOrder(IList<ModelNode> nodes, Func<ModelNode, string> getText, string[] texts) {
            int?[] indexes = new int?[nodes.Count];
            int[] order = new int[nodes.Count];
            for(int i = 0; i < nodes.Count; i++) {
                indexes[i] = nodes[i].Index;
                texts[i] = getText(nodes[i]);
                order[i] = i;
            }
            Array.Sort(order, (left, right) => {
                int result = ModelEditorBridge.CompareIndexValues(indexes[left], indexes[right]);
                return result != 0 ? result : Comparer<string>.Default.Compare(texts[left], texts[right]);
            });
            return order;
        }
        public bool IsModified([NotNullWhen(true)] ModelNode? node) {
            if(node == null) {
                return false;
            }
            if(node.Parent != null) {
                return node.HasModification;
            }
            foreach(ModelValueInfo value in node.NodeInfo.ValuesInfo) {
                if(value.Name != ModelValueNames.Id && node.IsValueModified(value.Name)) {
                    return true;
                }
            }
            foreach(ModelNode child in GetChildren(node)) {
                if(child.HasModification) {
                    return true;
                }
            }
            return false;
        }
        public bool HasChildren(ModelNode node) {
            if(node == null) {
                return false;
            }
            if(!GetVirtualTree(node.GetType()).IsVirtualTree && ModelEditorBridge.HasListItems(node)) {
                return node.NodeCount > 0;
            }
            using(IEnumerator<ModelNode> children = EnumerateVisibleChildren(node).GetEnumerator()) {
                return children.MoveNext();
            }
        }
        [return: NotNullIfNotNull(nameof(node))]
        public string? GetDisplayValue(ModelNode? node) {
            return node != null ? helper.GetModelNodeDisplayValue(node) : null;
        }
        public string GetImageName(ModelNode node) {
            if(node == null) {
                return DefaultImageName;
            }
            return imageNames.GetOrAdd(node.GetType(), static nodeType => {
                foreach(Type implementedInterface in TypeHelper.GetInterfaces(nodeType)) {
                    ImageNameAttribute[] attributes = AttributeHelper.GetAttributes<ImageNameAttribute>(implementedInterface, true);
                    if(attributes != null && attributes.Length > 0) {
                        return attributes[0].ImageName;
                    }
                }
                return DefaultImageName;
            });
        }
        public string GetPath(ModelNode node) {
            return ModelEditorHelper.GetModelNodePath(node);
        }
        public ModelNode? FindNearestByPath(ModelNode root, string path) {
            return ModelEditorHelper.FindNodeByPath(path, root);
        }
        public ModelNode? FindByPath(ModelNode root, string path) {
            return ModelEditorHelper.FindNodeByPath(path, root, false, false);
        }

        #region creatable types
        public IReadOnlyDictionary<string, Type> GetCreatableTypes(ModelNode node) {
            if(node == null || TakesNoNewChildren(node)) {
                return ReadOnlyDictionary<string, Type>.Empty;
            }
            Dictionary<string, Type> result = new Dictionary<string, Type>();
            foreach(KeyValuePair<string, Type> item in helper.GetChildNodeTypes(node)) {
                if(CanAddTypeByFilterAttribute(node, item.Value) && CanAddTypeByRequiredPathAttribute(node, item.Value)) {
                    result.Add(item.Key, item.Value);
                }
            }
            return result;
        }
        public bool TakesNoNewChildren(ModelNode? node) {
            return IsVirtualTreeNode(node) && !AreVirtualTreeChildrenVisible(node);
        }
        public Type? FindCreatableType(ModelNode parent, Type type) {
            if(parent == null || type == null) {
                return null;
            }
            foreach(Type creatableType in GetCreatableTypes(parent).Values) {
                if(creatableType == type || type.IsAssignableFrom(creatableType)) {
                    return creatableType;
                }
            }
            return null;
        }
        static bool CanAddTypeByFilterAttribute(ModelNode targetNode, Type newItemType) {
            foreach(ModelVirtualTreeCreatableItemsFilterAttribute attribute in ModelEditorAttributes<ModelVirtualTreeCreatableItemsFilterAttribute>.Of(newItemType)) {
                if(attribute.FilteredTypes != null) {
                    foreach(Type filteredType in attribute.FilteredTypes) {
                        if(filteredType.IsInstanceOfType(targetNode)) {
                            return false;
                        }
                    }
                }
                if(attribute.FilteredTypesName != null && Array.IndexOf(attribute.FilteredTypesName, targetNode.GetType().Name) >= 0) {
                    return false;
                }
            }
            return true;
        }
        static bool CanAddTypeByRequiredPathAttribute(ModelNode targetNode, Type newItemType) {
            ModelVirtualTreeCreatableItemsRequiredPathFilterAttribute[] attributes = ModelEditorAttributes<ModelVirtualTreeCreatableItemsRequiredPathFilterAttribute>.Of(newItemType);
            if(attributes.Length == 0) {
                return true;
            }
            bool canAdd = true;
            foreach(ModelVirtualTreeCreatableItemsRequiredPathFilterAttribute attribute in attributes) {
                canAdd = !attribute.AllowNew;
                ModelNode parent = targetNode;
                int maxDepth = 50;
                while(parent != null && maxDepth > 0) {
                    if((attribute.ParentNodeType != null && attribute.ParentNodeType.IsInstanceOfType(parent)) ||
                        (attribute.ParentNodeTypeName != null && attribute.ParentNodeTypeName == parent.GetType().Name)) {
                        canAdd = attribute.AllowNew;
                        break;
                    }
                    parent = parent.Parent;
                    maxDepth--;
                }
            }
            return canAdd;
        }
        #endregion

        #region grouping
        internal const string ActionsNodeId = "Actions";

        string GetGroupModeText(ModelNode node) {
            if(node is IModelObjectView objectView && objectView.ModelClass != null) {
                IModelClass viewClass = objectView.ModelClass;
                string id = objectView.Id;
                if(node is IModelDetailView && id == viewClass.DefaultDetailView?.Id) {
                    return "1";
                }
                if(node is IModelListView && id == viewClass.DefaultListView?.Id) {
                    return "2";
                }
                return id.StartsWith(ModelNodesGeneratorSettings.GetIdPrefix(viewClass.TypeInfo.Type), StringComparison.Ordinal) ? "A" + id : "X" + id;
            }
            return helper.GetModelNodeDisplayValue(node);
        }

        public bool CanGroup([NotNullWhen(true)] ModelNode? node) {
            return node != null && ModelEditorGroupingHelper.Instance.IsNodeGroupPathCalculatorRegistered(node);
        }
        public bool IsGroupedByDefault([NotNullWhen(true)] ModelNode? node) {
            return CanGroup(node) && node.Id != ActionsNodeId;
        }
        public string[] GetGroupPath(ModelNode node) {
            return ModelEditorGroupingHelper.Instance.GetGroupPath(node);
        }
        public IList<ModelEditorNodeGroup> GetGroupedChildren(ModelNode? node) {
            Dictionary<string, ModelEditorNodeGroup> groups = new Dictionary<string, ModelEditorNodeGroup>(StringComparer.Ordinal);
            List<ModelEditorNodeGroup> topLevel = new List<ModelEditorNodeGroup>();
            foreach(ModelNode child in GetChildren(node)) {
                string[] groupPath = GetGroupPath(child);
                ModelEditorNodeGroup? current = null;
                string key = string.Empty;
                for(int level = 0; level < groupPath.Length; level++) {
                    key += "\\" + groupPath[level];
                    if(!groups.TryGetValue(key, out ModelEditorNodeGroup? group)) {
                        string[] path = new string[level + 1];
                        Array.Copy(groupPath, path, level + 1);
                        group = new ModelEditorNodeGroup(groupPath[level], path);
                        groups.Add(key, group);
                        if(current == null) {
                            topLevel.Add(group);
                        }
                        else {
                            current.AddGroup(group);
                        }
                    }
                    current = group;
                }
                current?.AddNode(child);
            }
            foreach(ModelEditorNodeGroup group in groups.Values) {
                group.Sort(nodes => SortByIndexAndText(nodes, GetGroupModeText));
            }
            topLevel.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            return topLevel;
        }
        #endregion
    }
}
