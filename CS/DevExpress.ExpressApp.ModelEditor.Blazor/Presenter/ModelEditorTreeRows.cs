using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorTreeRows {
        readonly ModelEditorNodeService nodes;
        readonly Action<Exception> reportError;
        readonly Func<ModelEditorTreeItem, IReadOnlyList<ModelEditorTreeItem>> loadChildren;

        public ModelEditorTreeRows(ModelEditorNodeService nodes, Action<Exception> reportError) {
            this.nodes = nodes;
            this.reportError = reportError;
            loadChildren = LoadChildren;
        }
        public bool Grouped { get; set; } = true;
        public IReadOnlyList<ModelEditorTreeItem> BuildRoots(ModelNode root, int generation) {
            return new List<ModelEditorTreeItem> { CreateItem(null, generation, root) };
        }
        ModelEditorTreeItem CreateItem(ModelEditorTreeItem? parent, int generation, ModelNode node, string? text = null) {
            return new ModelEditorTreeItem(parent, generation, nodes.GetPath(node), node, null, text ?? nodes.GetDisplayValue(node), nodes.GetImageName(node), nodes.HasChildren(node), loadChildren) {
                IsModified = nodes.IsModified(node)
            };
        }
        ModelEditorTreeItem CreateGroupItem(ModelEditorTreeItem parent, ModelEditorNodeGroup group) {
            string key = parent.Key + "|" + string.Join("\\", group.Path);
            return new ModelEditorTreeItem(parent, parent.Generation, key, null, group, GetGroupText(group.Name), ModelEditorNodeService.DefaultImageName, group.Groups.Count > 0 || group.Nodes.Count > 0, loadChildren);
        }
        internal static string GetGroupText(string groupName) {
            return groupName == ModelEditorGroupingHelper.UnspecifiedGroupName ? ModelEditorTexts.UnspecifiedGroup : groupName;
        }
        List<ModelEditorTreeItem> LoadChildren(ModelEditorTreeItem item) {
            List<ModelEditorTreeItem> result = new List<ModelEditorTreeItem>();
            try {
                if(item.IsGroup) {
                    foreach(ModelEditorNodeGroup group in item.Group.Groups) {
                        result.Add(CreateGroupItem(item, group));
                    }
                    foreach(ModelNode node in item.Group.Nodes) {
                        result.Add(CreateItem(item, item.Generation, node));
                    }
                }
                else if(Grouped && nodes.IsGroupedByDefault(item.Node)) {
                    foreach(ModelEditorNodeGroup group in nodes.GetGroupedChildren(item.Node)) {
                        result.Add(CreateGroupItem(item, group));
                    }
                }
                else {
                    List<ModelNode> children = new List<ModelNode>();
                    List<string> texts = new List<string>();
                    nodes.GetSortedChildren(item.Node, children, texts);
                    for(int i = 0; i < children.Count; i++) {
                        result.Add(CreateItem(item, item.Generation, children[i], texts[i]));
                    }
                }
            }
            catch(Exception e) {
                reportError(e);
                result.Clear();
            }
            return result;
        }
        public ModelEditorTreeItem? FindItem(IReadOnlyList<ModelEditorTreeItem> roots, ModelNode target) {
            List<ModelNode> chain = new List<ModelNode>();
            for(ModelNode? node = target; node != null; node = node.Parent) {
                chain.Add(node);
            }
            chain.Reverse();
            ModelEditorTreeItem? item = roots[0];
            for(int i = 1; i < chain.Count && item != null; i++) {
                string path = nodes.GetPath(chain[i]);
                item = FindChild(item, chain[i], path) ?? FindInVirtualTree(item, path);
            }
            return item;
        }
        public ModelEditorTreeItem? FindItem(IReadOnlyList<ModelEditorTreeItem> roots, ModelNode target, ModelNode? shownUnder) {
            ModelEditorTreeItem? parent = shownUnder != null ? FindItem(roots, shownUnder) : null;
            if(parent != null && !parent.IsGroup) {
                string path = nodes.GetPath(target);
                foreach(ModelEditorTreeItem candidate in parent.Children) {
                    if(candidate.Key == path) {
                        return candidate;
                    }
                }
            }
            return FindItem(roots, target);
        }
        public IReadOnlyList<ModelEditorTreeItem> FindItems(IReadOnlyList<ModelEditorTreeItem> roots, IEnumerable<ModelNode> targets, ModelNode? shownUnder) {
            List<ModelEditorTreeItem> result = new List<ModelEditorTreeItem>();
            ModelEditorTreeItem? siblingsParent = null;
            Dictionary<string, ModelEditorTreeItem>? siblings = null;
            foreach(ModelNode target in targets) {
                if(siblings == null || !siblings.TryGetValue(nodes.GetPath(target), out ModelEditorTreeItem? item)) {
                    item = FindItem(roots, target, shownUnder);
                    if(item == null) {
                        continue;
                    }
                    if(item.Parent != null && item.Parent != siblingsParent) {
                        siblingsParent = item.Parent;
                        siblings = new Dictionary<string, ModelEditorTreeItem>();
                        foreach(ModelEditorTreeItem sibling in siblingsParent.Children) {
                            siblings.TryAdd(sibling.Key, sibling);
                        }
                    }
                }
                result.Add(item);
            }
            return result;
        }
        ModelEditorTreeItem? FindInVirtualTree(ModelEditorTreeItem parent, string path) {
            if(parent.IsGroup || !nodes.IsVirtualTreeNode(parent.Node)) {
                return null;
            }
            foreach(ModelEditorTreeItem candidate in parent.Children) {
                if(candidate.Key == path) {
                    return candidate;
                }
                ModelEditorTreeItem? found = FindInVirtualTree(candidate, path);
                if(found != null) {
                    return found;
                }
            }
            return null;
        }
        static ModelEditorTreeItem? FindChild(ModelEditorTreeItem parent, ModelNode child, string childPath) {
            foreach(ModelEditorTreeItem candidate in parent.Children) {
                if(candidate.IsGroup) {
                    foreach(ModelNode node in candidate.Group.AllNodes()) {
                        if(node.Id == child.Id) {
                            return FindChild(candidate, child, childPath);
                        }
                    }
                }
                else if(candidate.Key == childPath) {
                    return candidate;
                }
            }
            return null;
        }
        public bool HasSameRows(IReadOnlyList<ModelEditorTreeItem> roots, ModelNode root) {
            return HaveSameRows(roots, BuildRoots(root, roots.Count > 0 ? roots[0].Generation : 0));
        }
        static bool HaveSameRows(IReadOnlyList<ModelEditorTreeItem> shown, IReadOnlyList<ModelEditorTreeItem> current) {
            if(shown.Count != current.Count) {
                return false;
            }
            for(int i = 0; i < shown.Count; i++) {
                ModelEditorTreeItem item = shown[i];
                ModelEditorTreeItem now = current[i];
                if(item.Key != now.Key || item.HasChildren != now.HasChildren || item.IsGroup != now.IsGroup
                    || (!item.IsGroup && !ReferenceEquals(item.Node, now.Node))) {
                    return false;
                }
                if(item.LoadedChildren != null) {
                    if(!HaveSameRows(item.LoadedChildren, now.Children)) {
                        return false;
                    }
                }
                else if(item.IsGroup && !HaveSameNodes(item.Group, now.Group!)) {
                    return false;
                }
            }
            return true;
        }
        static bool HaveSameNodes(ModelEditorNodeGroup shown, ModelEditorNodeGroup current) {
            if(shown.Nodes.Count != current.Nodes.Count || shown.Groups.Count != current.Groups.Count) {
                return false;
            }
            for(int i = 0; i < shown.Nodes.Count; i++) {
                if(!ReferenceEquals(shown.Nodes[i], current.Nodes[i])) {
                    return false;
                }
            }
            for(int i = 0; i < shown.Groups.Count; i++) {
                if(shown.Groups[i].Name != current.Groups[i].Name || !HaveSameNodes(shown.Groups[i], current.Groups[i])) {
                    return false;
                }
            }
            return true;
        }
        public bool RefreshAllMarks(IReadOnlyList<ModelEditorTreeItem> items) {
            bool changed = false;
            foreach(ModelEditorTreeItem item in items) {
                if(!item.IsGroup) {
                    bool modified = nodes.IsModified(item.Node);
                    if(modified != item.IsModified) {
                        item.IsModified = modified;
                        changed = true;
                    }
                }
                if(item.LoadedChildren != null && RefreshAllMarks(item.LoadedChildren)) {
                    changed = true;
                }
            }
            return changed;
        }
        public bool RefreshMarks(ModelEditorTreeItem row) {
            bool changed = false;
            for(ModelEditorTreeItem? item = row; item != null; item = item.Parent) {
                if(item.IsGroup) {
                    continue;
                }
                bool modified = nodes.IsModified(item.Node);
                if(modified == item.IsModified) {
                    if(modified) {
                        break;
                    }
                    continue;
                }
                item.IsModified = modified;
                changed = true;
            }
            return changed;
        }
        public ModelEditorTextRefresh RefreshTexts(IReadOnlyList<ModelEditorTreeItem> roots) {
            List<KeyValuePair<ModelEditorTreeItem, string>> changes = new List<KeyValuePair<ModelEditorTreeItem, string>>();
            CollectTextChanges(roots, changes);
            if(changes.Count == 0) {
                return ModelEditorTextRefresh.None;
            }
            HashSet<ModelEditorTreeItem> parents = new HashSet<ModelEditorTreeItem>();
            foreach(KeyValuePair<ModelEditorTreeItem, string> change in changes) {
                ModelEditorTreeItem? parent = change.Key.Parent;
                if(parent == null) {
                    continue;
                }
                if(!parent.IsGroup && nodes.IsVirtualTreeNode(parent.Node)) {
                    return ModelEditorTextRefresh.Reordered;
                }
                parents.Add(parent);
            }
            Dictionary<ModelEditorTreeItem, IList<ModelEditorNodeGroup>> groupsOfCollections = new Dictionary<ModelEditorTreeItem, IList<ModelEditorNodeGroup>>();
            foreach(ModelEditorTreeItem parent in parents) {
                if(parent.IsGroup ? !ShowsInGroupOrder(parent, groupsOfCollections) : !ShowsInModelOrder(parent)) {
                    return ModelEditorTextRefresh.Reordered;
                }
            }
            foreach(KeyValuePair<ModelEditorTreeItem, string> change in changes) {
                change.Key.Text = change.Value;
            }
            return ModelEditorTextRefresh.Changed;
        }
        void CollectTextChanges(IReadOnlyList<ModelEditorTreeItem> items, List<KeyValuePair<ModelEditorTreeItem, string>> changes) {
            foreach(ModelEditorTreeItem item in items) {
                if(!item.IsGroup) {
                    string text = nodes.GetDisplayValue(item.Node);
                    if(text != item.Text) {
                        changes.Add(new KeyValuePair<ModelEditorTreeItem, string>(item, text));
                    }
                }
                if(item.LoadedChildren != null) {
                    CollectTextChanges(item.LoadedChildren, changes);
                }
            }
        }
        bool ShowsInGroupOrder(ModelEditorTreeItem groupRow, Dictionary<ModelEditorTreeItem, IList<ModelEditorNodeGroup>> groupsOfCollections) {
            ModelEditorTreeItem? collection = groupRow.NodeItem;
            if(collection == null) {
                return false;
            }
            if(!groupsOfCollections.TryGetValue(collection, out IList<ModelEditorNodeGroup>? groups)) {
                groups = nodes.GetGroupedChildren(collection.Node);
                groupsOfCollections.Add(collection, groups);
            }
            ModelEditorNodeGroup? group = FindGroup(groups, groupRow.Group!.Path, 0);
            if(group == null || groupRow.LoadedChildren == null) {
                return false;
            }
            int index = 0;
            foreach(ModelEditorTreeItem row in groupRow.LoadedChildren) {
                if(row.IsGroup) {
                    continue;
                }
                if(index >= group.Nodes.Count || nodes.GetPath(group.Nodes[index]) != row.Key) {
                    return false;
                }
                index++;
            }
            return index == group.Nodes.Count;
        }
        static ModelEditorNodeGroup? FindGroup(IEnumerable<ModelEditorNodeGroup> groups, IReadOnlyList<string> path, int level) {
            foreach(ModelEditorNodeGroup group in groups) {
                if(group.Name == path[level]) {
                    return level == path.Count - 1 ? group : FindGroup(group.Groups, path, level + 1);
                }
            }
            return null;
        }
        bool ShowsInModelOrder(ModelEditorTreeItem parent) {
            IReadOnlyList<ModelEditorTreeItem>? shown = parent.LoadedChildren;
            IList<ModelNode> sorted = nodes.GetSortedChildren(parent.Node);
            if(shown == null || sorted.Count != shown.Count) {
                return false;
            }
            for(int i = 0; i < sorted.Count; i++) {
                if(nodes.GetPath(sorted[i]) != shown[i].Key) {
                    return false;
                }
            }
            return true;
        }
    }
}
