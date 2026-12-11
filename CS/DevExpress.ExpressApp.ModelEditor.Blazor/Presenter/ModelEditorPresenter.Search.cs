using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public sealed partial class ModelEditorPresenter {
        public string SearchText { get { return searchState.Text; } }
        public IReadOnlyList<ModelEditorSearchItem> SearchRoots { get { return searchState.Roots; } }
        public IReadOnlyList<ModelEditorSearchItem> SearchMatches { get { return searchState.Matches; } }
        public bool IsSearchOutdated { get { return searchState.IsOutdated; } }
        public bool SearchReadsModel { get { return searchState.ReadsModel; } }
        public int SearchVersion { get { return searchState.Version; } }
        public void Search(string? text) {
            ClearMessages();
            ShowSearchError(searchState.Find(text));
        }
        public void CloseSearch() {
            ClearMessages();
            searchState.Close();
        }
        void ShowSearchError(Exception? error) {
            if(error != null) {
                Error = GetErrorText(error);
            }
        }
        public ModelEditorTreeChange GoToSearchItem(ModelEditorSearchItem item) {
            if(item == null) {
                return ModelEditorTreeChange.None;
            }
            HighlightedProperty = null;
            return RunGuarded(() => {
                ModelNode? node = item.Node;
                ModelNode? parentNode = item.Parent?.Node;
                string path = Nodes.GetPath(node);
                if(item.Generation != generation) {
                    node = Nodes.FindByPath(Session.Model, path);
                    parentNode = parentNode != null ? Nodes.FindByPath(Session.Model, Nodes.GetPath(parentNode)) : null;
                }
                ModelNode? shownUnder = parentNode != null && Nodes.IsVirtualTreeNode(parentNode) ? parentNode : null;
                ModelEditorTreeItem? treeItem = node != null ? treeRows.FindItem(Roots, node, shownUnder) : null;
                if(treeItem == null) {
                    Error = ModelEditorTexts.FormatNotFound(path);
                    return ModelEditorTreeChange.None;
                }
                return FocusItem(treeItem);
            });
        }
        public ModelEditorSchemaNode Schema { get { return searchState.Schema; } }
        public bool IsSchemaFiltered { get { return searchState.IsSchemaFiltered; } }
        public bool IsSchemaChecked(ModelEditorSchemaNode type) {
            return searchState.IsSchemaChecked(type);
        }
        public void SetSchemaChecked(ModelEditorSchemaNode type, bool value) {
            ClearMessages();
            ShowSearchError(searchState.SetSchemaChecked(type, value));
        }
    }
}
