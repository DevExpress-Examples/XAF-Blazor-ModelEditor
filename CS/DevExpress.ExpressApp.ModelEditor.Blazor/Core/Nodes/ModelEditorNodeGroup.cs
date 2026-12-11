using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorNodeGroup {
        readonly List<ModelEditorNodeGroup> groups = new List<ModelEditorNodeGroup>();
        readonly List<ModelNode> nodes = new List<ModelNode>();
        readonly string[] path;
        internal ModelEditorNodeGroup(string name, string[] path) {
            Name = name;
            this.path = path;
        }
        public string Name { get; }
        public IReadOnlyList<string> Path { get { return path; } }
        public IReadOnlyList<ModelEditorNodeGroup> Groups { get { return groups; } }
        public IReadOnlyList<ModelNode> Nodes { get { return nodes; } }
        internal void AddGroup(ModelEditorNodeGroup group) {
            groups.Add(group);
        }
        internal void AddNode(ModelNode node) {
            nodes.Add(node);
        }
        internal void Sort(Func<IList<ModelNode>, List<ModelNode>> sortNodes) {
            List<ModelNode> sorted = sortNodes(nodes);
            nodes.Clear();
            nodes.AddRange(sorted);
            groups.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        }
        public IEnumerable<ModelNode> AllNodes() {
            foreach(ModelNode node in nodes) {
                yield return node;
            }
            foreach(ModelEditorNodeGroup group in groups) {
                foreach(ModelNode node in group.AllNodes()) {
                    yield return node;
                }
            }
        }
    }
}
