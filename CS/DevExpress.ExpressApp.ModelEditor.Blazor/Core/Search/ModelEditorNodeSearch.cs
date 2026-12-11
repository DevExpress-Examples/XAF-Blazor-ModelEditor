using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorNodeSearch {
        const int RootPathId = 0;
        readonly ModelEditorNodeService nodes;
        readonly ModelNode root;
        readonly Dictionary<(int, Type), int> pathIds = new Dictionary<(int, Type), int>();
        readonly List<int> pathParents = new List<int> { -1 };
        TreeRead? read;
        ModelEditorSchemaNode? schema;

        public ModelEditorNodeSearch(ModelEditorNodeService nodes, ModelNode root) {
            ArgumentNullException.ThrowIfNull(nodes);
            ArgumentNullException.ThrowIfNull(root);
            this.nodes = nodes;
            this.root = root;
        }
        public ModelNode Root { get { return root; } }
        public int ReadNodeCount { get { return read != null ? read.Count : 0; } }
        public Exception? ReadError { get; private set; }
        public void Reset() {
            read = null;
            ReadError = null;
        }
        public ModelEditorSearchResult? Find(string text, ModelEditorSchemaFilter? filter = null) {
            if(string.IsNullOrEmpty(text)) {
                return null;
            }
            if(filter != null && filter.Root != GetSchema()) {
                throw new ArgumentException("The filter is of another search's schema.", nameof(filter));
            }
            TreeRead tree = ReadTree();
            int count = tree.Count;
            bool[]? excludedPathIds = filter != null && !filter.IsEmpty ? GetExcludedPathIds(filter) : null;
            bool[]? excluded = excludedPathIds != null ? new bool[count] : null;
            bool[] inResult = new bool[count];
            bool[] matched = new bool[count];
            inResult[0] = true;
            int matchCount = 0;
            for(int position = 0; position < count; position++) {
                int parent = tree.Parents[position];
                if(excluded != null && parent >= 0 && (excluded[parent] || excludedPathIds![tree.PathIds[position]])) {
                    excluded[position] = true;
                    continue;
                }
                string nodeText = tree.Texts[position];
                if(nodeText != null && nodeText.Contains(text, StringComparison.OrdinalIgnoreCase)) {
                    matched[position] = true;
                    matchCount++;
                    for(int above = position; above >= 0 && !inResult[above]; above = tree.Parents[above]) {
                        inResult[above] = true;
                    }
                }
            }
            ModelEditorSearchNode[] made = new ModelEditorSearchNode[count];
            List<ModelEditorSearchNode> matches = new List<ModelEditorSearchNode>(matchCount);
            for(int position = 0; position < count; position++) {
                if(!inResult[position]) {
                    continue;
                }
                int parent = tree.Parents[position];
                ModelEditorSearchNode node = new ModelEditorSearchNode(parent >= 0 ? made[parent] : null, tree.Nodes[position], tree.Texts[position], matched[position]);
                made[position] = node;
                if(node.IsMatch) {
                    matches.Add(node);
                }
            }
            return new ModelEditorSearchResult(made[0], matches);
        }
        bool[] GetExcludedPathIds(ModelEditorSchemaFilter filter) {
            bool[] result = new bool[pathParents.Count];
            for(int pathId = RootPathId + 1; pathId < result.Length; pathId++) {
                result[pathId] = filter.Excludes(pathId) || result[pathParents[pathId]];
            }
            return result;
        }

        #region reading the tree
        sealed class TreeRead {
            public List<ModelNode> Nodes { get; } = new List<ModelNode>();
            public List<string> Texts { get; } = new List<string>();
            public List<int> Parents { get; } = new List<int>();
            public List<int> PathIds { get; } = new List<int>();
            public int Count { get { return Nodes.Count; } }
            public void Add(ModelNode node, string text, int parent, int pathId) {
                Nodes.Add(node);
                Texts.Add(text);
                Parents.Add(parent);
                PathIds.Add(pathId);
            }
        }
        readonly struct PendingNode {
            public PendingNode(ModelNode node, string text, int parent, int pathId, int depth, TypeRun run) {
                Node = node;
                Text = text;
                Parent = parent;
                PathId = pathId;
                Depth = depth;
                Run = run;
            }
            public ModelNode Node { get; }
            public string Text { get; }
            public int Parent { get; }
            public int PathId { get; }
            public int Depth { get; }
            public TypeRun Run { get; }
        }
        sealed class TypeRun {
            public TypeRun(Type type, TypeRun? previous) {
                Type = type;
                Previous = previous;
            }
            public Type Type { get; }
            public TypeRun? Previous { get; }
            public bool Contains(Type type) {
                for(TypeRun? run = this; run != null; run = run.Previous) {
                    if(run.Type == type) {
                        return true;
                    }
                }
                return false;
            }
        }
        TreeRead ReadTree() {
            if(read != null) {
                return read;
            }
            TreeRead result = new TreeRead();
            List<ModelNode> children = new List<ModelNode>();
            List<string> childTexts = new List<string>();
            Stack<PendingNode> pending = new Stack<PendingNode>();
            pending.Push(new PendingNode(root, nodes.GetDisplayValue(root), -1, RootPathId, 0, new TypeRun(root.GetType(), null)));
            while(pending.Count > 0) {
                PendingNode current = pending.Pop();
                int position = result.Count;
                result.Add(current.Node, current.Text, current.Parent, current.PathId);
                if(current.Depth >= ModelEditorNodePaths.MaxDepth) {
                    continue;
                }
                try {
                    nodes.GetSortedChildren(current.Node, children, childTexts);
                }
                catch(Exception e) {
                    Tracing.Tracer.LogError(e);
                    ReadError ??= e;
                    children.Clear();
                    childTexts.Clear();
                }
                bool startsRuns = ModelEditorBridge.HasListItems(current.Node) || nodes.IsVirtualTreeNode(current.Node);
                for(int index = children.Count - 1; index >= 0; index--) {
                    ModelNode child = children[index];
                    Type type = child.GetType();
                    if(!startsRuns && current.Run.Contains(type)) {
                        continue;
                    }
                    TypeRun run = new TypeRun(type, startsRuns ? null : current.Run);
                    int pathId = child.Parent == current.Node ? GetPathId(current.PathId, type) : GetPathId(child);
                    pending.Push(new PendingNode(child, childTexts[index], position, pathId, current.Depth + 1, run));
                }
            }
            read = result;
            return result;
        }
        int GetPathId(ModelNode node) {
            return node.Parent == null ? RootPathId : GetPathId(GetPathId(node.Parent), node.GetType());
        }
        int GetPathId(int parentPathId, Type type) {
            if(!pathIds.TryGetValue((parentPathId, type), out int result)) {
                result = pathParents.Count;
                pathParents.Add(parentPathId);
                pathIds.Add((parentPathId, type), result);
            }
            return result;
        }
        #endregion

        #region schema
        public ModelEditorSchemaNode GetSchema() {
            return schema ??= new ModelEditorSchemaNode(this, null, root.GetType(), RootPathId);
        }
        internal List<ModelEditorSchemaNode> CreateSchemaChildren(ModelEditorSchemaNode parent) {
            List<ModelEditorSchemaNode> result = new List<ModelEditorSchemaNode>();
            ModelNodeInfo info = root.CreatorInstance.GetNodeInfo(parent.Type);
            if(info == null) {
                return result;
            }
            HashSet<Type> listed = new HashSet<Type>();
            foreach(KeyValuePair<string, Type> child in info.GetChildrenTypes()) {
                Type type = child.Value;
                if(!listed.Add(type) || IsTypeAbove(parent, type) || !ModelEditorNodeService.IsTypeVisible(type)) {
                    continue;
                }
                BrowsableAttribute browsable = ModelEditorHelper.GetPropertyAttribute<BrowsableAttribute>(parent.Type, child.Key);
                if(browsable != null && !browsable.Browsable) {
                    continue;
                }
                result.Add(new ModelEditorSchemaNode(this, parent, type, GetPathId(parent.PathId, type)));
            }
            result.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));
            return result;
        }
        static bool IsTypeAbove(ModelEditorSchemaNode node, Type type) {
            for(ModelEditorSchemaNode? above = node; above != null; above = above.Parent) {
                if(above.Type == type) {
                    return true;
                }
            }
            return false;
        }
        #endregion
    }
}
