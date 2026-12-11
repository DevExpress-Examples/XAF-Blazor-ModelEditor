using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public sealed partial class ModelEditorPresenter {
        public ModelEditorTreeChange Add(Type type) {
            return Command(node => Session.AddNode(node, type));
        }
        public string GetDeleteConfirmation() {
            IReadOnlyList<ModelEditorTreeItem> targets = TargetItems;
            ModelEditorTreeItem? bandColumn = targets.FirstOrDefault(item => !item.IsGroup && item.Node is IModelColumn && IsChildOfVirtualTreeNode(item));
            if(targets.Count > 1) {
                return bandColumn != null ? ModelEditorTexts.FormatConfirmDeleteNodesWithBandColumns(targets.Count) : ModelEditorTexts.FormatConfirmDeleteNodes(targets.Count);
            }
            return bandColumn != null ? ModelEditorTexts.FormatConfirmDeleteBandColumn(bandColumn.Text) : ModelEditorTexts.FormatConfirmDelete(targets.Count == 1 ? targets[0].Text : null);
        }
        public string GetResetDifferencesConfirmation() {
            IReadOnlyList<ModelEditorTreeItem> targets = TargetItems;
            return targets.Count > 1 ? ModelEditorTexts.FormatConfirmResetDifferencesOfNodes(targets.Count)
                : ModelEditorTexts.FormatConfirmResetDifferences(targets.Count == 1 ? targets[0].Text : null);
        }
        public ModelEditorTreeChange Delete(IReadOnlyList<ModelEditorTreeItem>? confirmedItems = null) {
            return TargetsCommand(targets => {
                ModelNode parent = targets.MinBy(ModelEditorNodePaths.GetDepth)!.Parent;
                return Session.DeleteNodes(targets) ? new[] { parent } : null;
            }, confirmedItems);
        }
        public ModelEditorTreeChange Clone() {
            return TargetsCommand(targets => {
                IList<ModelNode> clones = Session.CloneNodes(targets);
                return clones.Count > 0 ? clones : null;
            });
        }
        public ModelEditorTreeChange Copy() {
            return RunGuarded(() => {
                ModelNode[] targets = GetNodes(TargetItems);
                if(targets.Length > 0 && Session.CanCopyNodes(targets)) {
                    List<string> paths = new List<string>(targets.Length);
                    Dictionary<Type, ModelNode> types = new Dictionary<Type, ModelNode>();
                    foreach(ModelNode node in targets) {
                        paths.Add(Nodes.GetPath(node));
                        types.TryAdd(node.GetType(), node);
                    }
                    clipboard.Keep(paths, types.Values.ToArray());
                }
                RefreshCommands();
                return ModelEditorTreeChange.None;
            });
        }
        public ModelEditorTreeChange Paste() {
            string notFound = ModelEditorTexts.CopiedNodesNotFound;
            return RunGuarded(() => {
                ModelNode? target = GetSelectedNodeOrCollection();
                List<ModelNode> copied = new List<ModelNode>();
                foreach(string path in clipboard.Paths) {
                    ModelNode? node = Nodes.FindByPath(Session.Model, path);
                    if(node != null) {
                        copied.Add(node);
                    }
                }
                if(copied.Count == 0) {
                    clipboard.Clear();
                    return Refuse(notFound);
                }
                ModelNode[] copiedNodes = copied.ToArray();
                IList<ModelNode> pasted = target != null ? Session.PasteNodes(target, copiedNodes) : Array.Empty<ModelNode>();
                if(pasted.Count == 0) {
                    return Refuse(target != null && ModelEditorNodePaths.IsDeeperThanTheBound(target, copiedNodes) ? ModelEditorTexts.FormatPasteDeeperThanTheBound(ModelEditorNodePaths.MaxDepth) : null);
                }
                return Rebuild(pasted[0], pasted);
            });
        }
        public ModelEditorTreeChange ResetDifferences(IReadOnlyList<ModelEditorTreeItem>? confirmedItems = null) {
            return TargetsCommand(targets => Session.ResetDifferences(targets) ? FocusedFirst(targets) : null, confirmedItems);
        }
        public ModelEditorTreeChange GenerateContent() {
            return Command(node => Session.GenerateContent(node) ? node : null);
        }
        public ModelEditorTreeChange MoveUp() {
            return TargetsCommand(targets => Commands.CanMoveUp && Session.MoveUp(targets) ? FocusedFirst(targets) : null);
        }
        public ModelEditorTreeChange MoveDown() {
            return TargetsCommand(targets => Commands.CanMoveDown && Session.MoveDown(targets) ? FocusedFirst(targets) : null);
        }
        List<ModelNode> FocusedFirst(ModelNode[] targets) {
            List<ModelNode> result = new List<ModelNode>(targets);
            ModelNode? focused = Selected?.Node;
            int index = focused != null ? result.IndexOf(focused) : -1;
            if(index > 0) {
                result.RemoveAt(index);
                result.Insert(0, focused!);
            }
            return result;
        }
        bool IsChildOfVirtualTreeNode(ModelEditorTreeItem item) {
            return item.Parent != null && !item.Parent.IsGroup && Nodes.IsVirtualTreeNode(item.Parent.Node);
        }
        ModelEditorTreeChange TargetsCommand(Func<ModelNode[], IList<ModelNode>?> command, IReadOnlyList<ModelEditorTreeItem>? confirmedItems = null) {
            return RunGuarded(() => {
                IReadOnlyList<ModelEditorTreeItem>? items = confirmedItems != null ? OfThisTree(confirmedItems) : TargetItems;
                ModelNode[] targets = items != null ? GetNodes(items) : Array.Empty<ModelNode>();
                if(targets.Length == 0) {
                    return ModelEditorTreeChange.None;
                }
                IList<ModelNode>? toSelect = command(targets);
                if(toSelect == null) {
                    return Refuse();
                }
                return Rebuild(toSelect.Count > 0 ? toSelect[0] : null, toSelect);
            });
        }
        ModelEditorTreeChange Command(Func<ModelNode, ModelNode?> command) {
            return RunGuarded(() => {
                ModelNode? node = Selected?.Node;
                if(node == null) {
                    return ModelEditorTreeChange.None;
                }
                ModelNode? toSelect = command(node);
                if(toSelect == null) {
                    return Refuse();
                }
                return Rebuild(toSelect);
            });
        }
    }
}
