using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorNodePaths {
        internal const int MaxDepth = 64;
        internal static int GetDepth(ModelNode node) {
            int result = 0;
            for(ModelNode parent = node.Parent; parent != null; parent = parent.Parent) {
                result++;
            }
            return result;
        }
        internal static bool TakesNoChildWithinTheBound(ModelNode? target) {
            return target != null && GetDepth(target) >= MaxDepth;
        }
        internal static bool IsDeeperThanTheBound(ModelNode target, ModelNode[] nodes) {
            int height = MaxDepth - GetDepth(target) - 1;
            if(height < 0) {
                return true;
            }
            foreach(ModelNode node in nodes) {
                if(node != null && IsHigherThan(node, height)) {
                    return true;
                }
            }
            return false;
        }
        static bool IsHigherThan(ModelNode node, int height) {
            Stack<KeyValuePair<ModelNode, int>> pending = new Stack<KeyValuePair<ModelNode, int>>();
            pending.Push(new KeyValuePair<ModelNode, int>(node, 0));
            while(pending.Count > 0) {
                KeyValuePair<ModelNode, int> current = pending.Pop();
                ModelNode[] children = current.Key.GetNodes();
                if(current.Value == height) {
                    if(children.Length > 0) {
                        return true;
                    }
                    continue;
                }
                foreach(ModelNode child in children) {
                    pending.Push(new KeyValuePair<ModelNode, int>(child, current.Value + 1));
                }
            }
            return false;
        }
        internal static bool IsSame(ModelNode left, ModelNode right) {
            if(ReferenceEquals(left, right)) {
                return true;
            }
            if(left.Id != right.Id || left.Parent == null || right.Parent == null) {
                return false;
            }
            return ModelEditorHelper.GetModelNodePath(left.Parent) == ModelEditorHelper.GetModelNodePath(right.Parent);
        }
        internal static ModelNode? GetCommonParent(ModelNode[] targetNodes) {
            if(targetNodes == null || targetNodes.Length == 0) {
                return null;
            }
            ModelNode? parent = null;
            string? parentPath = null;
            foreach(ModelNode node in targetNodes) {
                if(node == null || node.Parent == null) {
                    return null;
                }
                if(parent == null) {
                    parent = node.Parent;
                    parentPath = ModelEditorHelper.GetModelNodePath(parent);
                }
                else if(parentPath != ModelEditorHelper.GetModelNodePath(node.Parent)) {
                    return null;
                }
            }
            return parent;
        }
        public static IList<ModelNode> WithoutNested(ModelNode[] targetNodes) {
            return WithoutNested(targetNodes, GetModelParent);
        }
        internal static List<ModelNode> WithoutNested(ModelNode[] targetNodes, Func<ModelNode, ModelNode?> getParent) {
            HashSet<string> paths = new HashSet<string>();
            foreach(ModelNode node in targetNodes) {
                paths.Add(ModelEditorHelper.GetModelNodePath(node));
            }
            List<ModelNode> result = new List<ModelNode>();
            HashSet<string> taken = new HashSet<string>();
            foreach(ModelNode node in targetNodes) {
                if(!HasAncestorAmong(node, paths, getParent) && taken.Add(ModelEditorHelper.GetModelNodePath(node))) {
                    result.Add(node);
                }
            }
            return result;
        }
        internal static bool HasNestedOrRepeated(ModelNode[] targetNodes, Func<ModelNode, ModelNode?> getParent) {
            return WithoutNested(targetNodes, getParent).Count < targetNodes.Length;
        }
        internal static bool IsAncestorOrSelf(ModelNode node, ModelNode target, Func<ModelNode, ModelNode?> getParent) {
            foreach(ModelNode current in SelfAndAncestors(target, getParent)) {
                if(IsSame(current, node)) {
                    return true;
                }
            }
            return false;
        }
        internal static bool IsAtOrBelowAny(ModelNode target, ModelNode[] nodes) {
            foreach(ModelNode node in nodes) {
                if(node != null && IsAncestorOrSelf(node, target, GetModelParent)) {
                    return true;
                }
            }
            return false;
        }
        internal static IEnumerable<ModelNode> SelfAndAncestors(ModelNode node, Func<ModelNode, ModelNode?> getParent) {
            foreach((ModelNode current, string _) in SelfAndAncestorPaths(node, getParent)) {
                yield return current;
            }
        }
        internal static ModelNode? GetModelParent(ModelNode node) {
            return node.Parent;
        }
        static bool HasAncestorAmong(ModelNode node, HashSet<string> paths, Func<ModelNode, ModelNode?> getParent) {
            ModelNode? parent = getParent(node);
            if(parent == null) {
                return false;
            }
            foreach((ModelNode _, string path) in SelfAndAncestorPaths(parent, getParent)) {
                if(paths.Contains(path)) {
                    return true;
                }
            }
            return false;
        }
        static IEnumerable<(ModelNode Node, string Path)> SelfAndAncestorPaths(ModelNode node, Func<ModelNode, ModelNode?> getParent) {
            HashSet<string> passed = new HashSet<string>();
            for(ModelNode? current = node; current != null; current = getParent(current)) {
                string path = ModelEditorHelper.GetModelNodePath(current);
                if(!passed.Add(path)) {
                    yield break;
                }
                yield return (current, path);
            }
        }
    }
}
