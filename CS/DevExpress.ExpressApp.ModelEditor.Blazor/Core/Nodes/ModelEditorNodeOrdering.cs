using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorNodeOrdering {
        readonly ModelEditorNodeService nodes;

        public ModelEditorNodeOrdering(ModelEditorNodeService nodes) {
            this.nodes = nodes;
        }
        static int IndexOf(IList<ModelNode> siblings, ModelNode node) {
            for(int index = 0; index < siblings.Count; index++) {
                if(ModelEditorNodePaths.IsSame(siblings[index], node)) {
                    return index;
                }
            }
            return -1;
        }
        static bool IsVisibleByIndex(ModelNode node) {
            return node.Index is not < 0;
        }
        static int[] PositionsOf(IList<ModelNode> siblings, ModelNode[] targetNodes) {
            int[] result = new int[targetNodes.Length];
            Dictionary<ModelNode, int>? byReference = null;
            if(targetNodes.Length > 4) {
                byReference = new Dictionary<ModelNode, int>(siblings.Count, ReferenceEqualityComparer.Instance);
                for(int position = 0; position < siblings.Count; position++) {
                    byReference[siblings[position]] = position;
                }
            }
            for(int index = 0; index < targetNodes.Length; index++) {
                result[index] = byReference != null && byReference.TryGetValue(targetNodes[index], out int position) ? position : IndexOf(siblings, targetNodes[index]);
            }
            return result;
        }
        static bool AreIndexesShown(ModelNode[] targetNodes) {
            foreach(ModelNode node in targetNodes) {
                if(!ModelEditorPropertyService.IsIndexVisible(node)) {
                    return false;
                }
            }
            return true;
        }
        static int[]? FindPositions(IList<ModelNode> siblings, ModelNode[] targetNodes) {
            int[] positions = PositionsOf(siblings, targetNodes);
            foreach(int position in positions) {
                if(position < 0) {
                    return null;
                }
            }
            return positions;
        }
        static bool[] Mark(int count, int[] positions) {
            bool[] result = new bool[count];
            foreach(int position in positions) {
                if(position >= 0) {
                    result[position] = true;
                }
            }
            return result;
        }

        #region up and down
        IList<ModelNode>? GetReorderableSiblings(ModelNode[] targetNodes, out int[]? positions) {
            positions = null;
            ModelNode? parent = ModelEditorNodePaths.GetCommonParent(targetNodes);
            if(parent == null || !AreIndexesShown(targetNodes)) {
                return null;
            }
            IList<ModelNode> siblings = nodes.GetSortedChildren(parent);
            positions = FindPositions(siblings, targetNodes);
            return positions != null && siblings.Count > targetNodes.Length ? siblings : null;
        }
        public void GetMoves(ModelNode[] targetNodes, out bool canMoveUp, out bool canMoveDown) {
            IList<ModelNode>? siblings = GetReorderableSiblings(targetNodes, out int[]? positions);
            canMoveUp = siblings != null && CanMoveUp(positions!);
            canMoveDown = siblings != null && CanMoveDown(siblings, positions!);
        }
        public bool CanMoveUp(ModelNode[] targetNodes) {
            IList<ModelNode>? siblings = GetReorderableSiblings(targetNodes, out int[]? positions);
            return siblings != null && CanMoveUp(positions!);
        }
        static bool CanMoveUp(int[] positions) {
            int[] sorted = (int[])positions.Clone();
            Array.Sort(sorted);
            if(sorted[0] != 0) {
                return true;
            }
            for(int index = 0; index < sorted.Length - 1; index++) {
                if(sorted[index + 1] - sorted[index] > 1) {
                    return true;
                }
            }
            return false;
        }
        public bool CanMoveDown(ModelNode[] targetNodes) {
            IList<ModelNode>? siblings = GetReorderableSiblings(targetNodes, out int[]? positions);
            return siblings != null && CanMoveDown(siblings, positions!);
        }
        static bool CanMoveDown(IList<ModelNode> siblings, int[] positions) {
            foreach(int position in positions) {
                if(!IsVisibleByIndex(siblings[position]) || position >= siblings.Count - 1 || !IsVisibleByIndex(siblings[position + 1])) {
                    return false;
                }
            }
            return true;
        }
        public void MoveUp(ModelNode[] targetNodes) {
            List<ModelNode> order = GetSortedSiblings(targetNodes, out bool[] selected);
            for(int position = 1; position < order.Count; position++) {
                if(selected[position] && !selected[position - 1]) {
                    Swap(order, selected, position - 1);
                }
            }
            Renumber(order, selected);
        }
        public void MoveDown(ModelNode[] targetNodes) {
            List<ModelNode> order = GetSortedSiblings(targetNodes, out bool[] selected);
            for(int position = order.Count - 2; position >= 0; position--) {
                if(selected[position] && !selected[position + 1] && IsVisibleByIndex(order[position + 1])) {
                    Swap(order, selected, position);
                }
            }
            Renumber(order, selected);
        }
        List<ModelNode> GetSortedSiblings(ModelNode[] targetNodes, out bool[] selected) {
            List<ModelNode> result = new List<ModelNode>(nodes.GetSortedChildren(targetNodes[0].Parent));
            selected = Mark(result.Count, PositionsOf(result, targetNodes));
            return result;
        }
        static void Swap(List<ModelNode> order, bool[] selected, int position) {
            (order[position], order[position + 1]) = (order[position + 1], order[position]);
            (selected[position], selected[position + 1]) = (selected[position + 1], selected[position]);
        }
        #endregion

        #region between siblings
        public bool CanReorder(ModelNode? parent, ModelNode? target, bool insertAfter, ModelNode[] draggedNodes) {
            return GetReorderedChildren(parent, target, insertAfter, draggedNodes, out _) != null;
        }
        public bool Reorder(ModelNode? parent, ModelNode? target, bool insertAfter, ModelNode[] draggedNodes) {
            List<ModelNode>? order = GetReorderedChildren(parent, target, insertAfter, draggedNodes, out bool[]? moved);
            if(order == null) {
                return false;
            }
            Renumber(order, moved!);
            return true;
        }
        List<ModelNode>? GetReorderedChildren(ModelNode? parent, ModelNode? target, bool insertAfter, ModelNode[] draggedNodes, out bool[]? moved) {
            moved = null;
            if(parent == null || target == null || draggedNodes == null || draggedNodes.Length == 0 || !IsVisibleByIndex(target) || !AreIndexesShown(draggedNodes)) {
                return null;
            }
            IList<ModelNode> children = nodes.GetSortedChildren(parent);
            int[]? positions = FindPositions(children, draggedNodes);
            if(positions == null) {
                return null;
            }
            bool[] dragged = new bool[children.Count];
            foreach(int position in positions) {
                if(dragged[position]) {
                    return null;
                }
                dragged[position] = true;
            }
            int targetPosition = IndexOf(children, target);
            if(targetPosition < 0 || dragged[targetPosition]) {
                return null;
            }
            List<ModelNode> block = new List<ModelNode>();
            List<ModelNode> result = new List<ModelNode>(children.Count);
            for(int position = 0; position < children.Count; position++) {
                (dragged[position] ? block : result).Add(children[position]);
            }
            int blockStart = result.IndexOf(children[targetPosition]) + (insertAfter ? 1 : 0);
            result.InsertRange(blockStart, block);
            bool changed = false;
            for(int position = 0; position < children.Count && !changed; position++) {
                changed = !ReferenceEquals(result[position], children[position]);
            }
            if(!changed) {
                return null;
            }
            moved = new bool[result.Count];
            for(int position = blockStart; position < blockStart + block.Count; position++) {
                moved[position] = true;
            }
            return result;
        }
        #endregion

        static void Renumber(List<ModelNode> order, bool[] moved) {
            int lastMoved = Array.LastIndexOf(moved, true);
            int index = 0;
            for(int position = 0; position < order.Count; position++) {
                ModelNode node = order[position];
                int? nodeIndex = node.Index;
                if(!moved[position]) {
                    if(nodeIndex < 0) {
                        continue;
                    }
                    if(position > lastMoved && !nodeIndex.HasValue) {
                        break;
                    }
                }
                if(nodeIndex != index) {
                    node.Index = index;
                }
                index++;
            }
        }
        internal List<ModelNode> SortByPosition(ModelNode[] targetNodes) {
            int[] positions = PositionsOf(nodes.GetSortedChildren(targetNodes[0].Parent), targetNodes);
            int[] order = new int[targetNodes.Length];
            for(int index = 0; index < order.Length; index++) {
                order[index] = index;
            }
            Array.Sort(order, (left, right) => positions[left].CompareTo(positions[right]));
            List<ModelNode> result = new List<ModelNode>(targetNodes.Length);
            foreach(int index in order) {
                result.Add(targetNodes[index]);
            }
            return result;
        }
    }
}
