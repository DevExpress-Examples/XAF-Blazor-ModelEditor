using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed partial class ModelEditorPresenter {
        readonly ModelEditorHost host;
        readonly ModelEditorTreeRows treeRows;
        int generation;
        int focusChanges;
        ModelNode? rowsNode;
        IReadOnlyList<ModelEditorTreeItem> selection = Array.Empty<ModelEditorTreeItem>();
        readonly ModelEditorNavigationHistory history = new ModelEditorNavigationHistory();
        readonly ModelEditorEditedViews editedViews;
        readonly ModelEditorImageLists images;
        readonly ModelEditorSearchState searchState;
        readonly ModelEditorClipboard clipboard = new ModelEditorClipboard();
        public bool ShowsApplicationModel { get { return host.Target.Kind != ModelEditingTargetKind.ModuleLayer; } }
        public bool OffersWinFormsImageSets { get { return host.OffersWinFormsImageSets; } }
        public ModelEditorPresenter(ModelEditorHost host) {
            this.host = host;
            treeRows = new ModelEditorTreeRows(Nodes, ReportError);
            editedViews = new ModelEditorEditedViews(host.Session);
            images = new ModelEditorImageLists(ReportError);
            searchState = new ModelEditorSearchState(host.Session, () => generation);
            Aspects = new List<string>(Session.AspectNames);
            CurrentAspect = Session.CurrentAspect;
            generation = 1;
            Roots = treeRows.BuildRoots(Session.Model, generation);
            Refresh();
        }

        ModelEditorSession Session { get { return host.Session; } }
        ModelEditorNodeService Nodes { get { return Session.Nodes; } }
        ModelEditorPropertyService Properties { get { return Session.Properties; } }
        public IReadOnlyList<ModelEditorTreeItem> Roots { get; private set; }
        public ModelEditorTreeItem? Selected { get; private set; }
        public IReadOnlyList<ModelEditorTreeItem> SelectedItems { get { return selection; } }
        public IReadOnlyList<ModelEditorTreeItem> TargetItems {
            get {
                if(selection.Count > 0) {
                    return selection;
                }
                return Selected != null ? new[] { Selected } : Array.Empty<ModelEditorTreeItem>();
            }
        }
        public IReadOnlyList<ModelEditorPropertyRow> Rows { get; private set; } = Array.Empty<ModelEditorPropertyRow>();
        public string RowsKey { get; private set; } = string.Empty;
        public ModelEditorCommandState Commands { get; private set; } = ModelEditorCommandState.None;
        public string? NodeDescription { get; private set; }
        public string Status { get; private set; } = string.Empty;
        public string? Error { get; private set; }
        public bool ShowsErrorDetails { get; set; }
        public string GetErrorText(Exception exception) {
            return ModelEditorErrors.GetText(exception, ShowsErrorDetails);
        }
        public string? Message { get; private set; }
        public int ValidationMessageCount { get; private set; }
        public bool IsModified { get { return Session.IsModified; } }
        public ModelEditorModelVersion ModelVersion { get { return new ModelEditorModelVersion(Session.ChangeCount, CurrentAspect); } }
        public bool ReadOnly { get { return Session.ReadOnly; } }
        public bool Grouped { get { return treeRows.Grouped; } }
        public IReadOnlyList<string> Aspects { get; private set; }
        public string CurrentAspect { get; private set; }
        public string? PreviewViewId {
            get {
                ModelNode? node = Selected?.Node;
                IModelObjectView? view = node != null ? GetPreviewedView(node) : null;
                return view != null ? ((ModelNode)view).Id : null;
            }
        }
        public string? GetPreviewPath(string? viewId) {
            if(viewId == null) {
                return null;
            }
            ModelNode? node = GetPreviewNode(((IModelApplication)Session.Model).Views?[viewId]);
            return node != null ? Nodes.GetPath(node) : null;
        }
        static IModelObjectView? GetPreviewedView(ModelNode node) {
            IModelObjectView? view = node is IModelViewLayout && node.Parent is IModelDetailView detailView ? detailView
                : node is IModelColumns && node.Parent is IModelListView listView ? listView
                : null;
            return view?.ModelClass != null ? view : null;
        }
        static ModelNode? GetPreviewNode(IModelView? view) {
            return view is IModelDetailView detailView && detailView.ModelClass != null ? (ModelNode)detailView.Layout
                : view is IModelListView listView && listView.ModelClass != null ? (ModelNode)listView.Columns
                : null;
        }
        ModelEditorTreeChange Rebuild(ModelNode? toSelect, IList<ModelNode>? selectedNodes = null, ModelNode? shownUnder = null, bool modelChanged = true) {
            IReadOnlyList<ModelEditorTreeItem> roots = treeRows.BuildRoots(Session.Model, generation + 1);
            ModelEditorTreeItem? found = toSelect != null ? treeRows.FindItem(roots, toSelect, shownUnder) : null;
            ModelEditorTreeItem selected = found ?? roots[0];
            IReadOnlyList<ModelEditorTreeItem>? foundSelection = selectedNodes != null && selectedNodes.Count > 1 && found != null ? treeRows.FindItems(roots, selectedNodes, shownUnder) : null;
            generation++;
            Roots = roots;
            SetSelected(selected, found != null ? toSelect : null);
            selection = foundSelection != null && foundSelection.Count > 1 ? foundSelection : new[] { selected };
            Refresh();
            if(modelChanged) {
                searchState.MarkOutdated();
            }
            return ModelEditorTreeChange.Rebuild;
        }
        void SetSelected(ModelEditorTreeItem item, ModelNode? node, bool record = true) {
            bool sameNode = node != null && ReferenceEquals(node, rowsNode);
            if(!sameNode) {
                focusChanges++;
                RowsKey = item.Key + "#" + focusChanges.ToString(CultureInfo.InvariantCulture);
            }
            Selected = item;
            if(record) {
                Record(item, sameNode);
            }
        }
        void Record(ModelEditorTreeItem item, bool sameNode) {
            string? path = item.NodePath;
            if(path == null) {
                return;
            }
            if(sameNode) {
                history.ReplaceCurrent(path);
            }
            else {
                history.Record(path);
            }
        }
        bool IsOffHistory { get { return Selected?.NodePath == null; } }
        internal ModelEditorTreeChange StartHistoryAtTheSelectedNode(ModelEditorTreeChange change) {
            history.Clear();
            string? path = Selected?.NodePath;
            if(path != null) {
                history.Record(path);
            }
            RefreshCommands();
            return change;
        }
        public ModelEditorTreeChange GoBack() {
            return GoInHistory(true);
        }
        public ModelEditorTreeChange GoForward() {
            return GoInHistory(false);
        }
        ModelEditorTreeChange GoInHistory(bool back) {
            bool fromCurrent = back && IsOffHistory;
            if(!(back ? history.CanGoBack(fromCurrent) : history.CanGoForward)) {
                return ModelEditorTreeChange.None;
            }
            HighlightedProperty = null;
            return RunGuarded(() => {
                ModelEditorTreeItem? target = null;
                bool Find(string path) {
                    target = FindItemByPath(path);
                    return target != null;
                }
                if(!(back ? history.GoBack(Find, fromCurrent) : history.GoForward(Find))) {
                    RefreshCommands();
                    return ModelEditorTreeChange.None;
                }
                return FocusItem(target!, record: false);
            });
        }
        ModelEditorTreeChange FocusItem(ModelEditorTreeItem item, bool record = true) {
            SetSelected(item, item.Node, record);
            selection = new[] { item };
            Refresh();
            return ModelEditorTreeChange.Focus;
        }
        ModelNode? GetSelectedNodeOrCollection() {
            return Selected?.NodeItem?.Node;
        }
        public void Select(ModelEditorTreeItem item, IReadOnlyList<ModelEditorTreeItem>? selectedItems = null) {
            if(!IsOfCurrentTree(item)) {
                return;
            }
            IReadOnlyList<ModelEditorTreeItem> newSelection = (selectedItems != null ? OfThisTree(selectedItems) : null) ?? new[] { item };
            bool selectionChanged = !AreSameItems(selection, newSelection);
            selection = newSelection;
            if(item == Selected) {
                if(selectionChanged) {
                    RefreshCommands();
                }
                return;
            }
            HighlightedProperty = null;
            SetSelected(item, item.Node);
            ClearMessages();
            Refresh();
        }
        public bool IsOfCurrentTree([NotNullWhen(true)] ModelEditorTreeItem? item) {
            return item != null && item.Generation == generation;
        }
        public bool SelectForContextMenu(ModelEditorTreeItem item) {
            if(!IsOfCurrentTree(item) || item == Selected) {
                return false;
            }
            Select(item, selection.Contains(item) ? selection : null);
            return true;
        }
        public bool SelectFromKeyboard(ModelEditorTreeItem? item, IReadOnlyList<ModelEditorTreeItem>? shownSelection = null) {
            if(!IsOfCurrentTree(item)) {
                return false;
            }
            IReadOnlyList<ModelEditorTreeItem> items = shownSelection != null && shownSelection.Contains(item) ? shownSelection : new[] { item };
            if(item == Selected && AreSameItems(selection, items)) {
                return false;
            }
            Select(item, items);
            return true;
        }
        public void SetSelection(IReadOnlyList<ModelEditorTreeItem>? items) {
            IReadOnlyList<ModelEditorTreeItem>? newSelection = OfThisTree(items ?? Array.Empty<ModelEditorTreeItem>());
            if(newSelection == null || AreSameItems(selection, newSelection)) {
                return;
            }
            selection = newSelection;
            RefreshCommands();
        }
        IReadOnlyList<ModelEditorTreeItem>? OfThisTree(IReadOnlyList<ModelEditorTreeItem> items) {
            foreach(ModelEditorTreeItem item in items) {
                if(!IsOfCurrentTree(item)) {
                    return null;
                }
            }
            return items;
        }
        static bool AreSameItems(IReadOnlyList<ModelEditorTreeItem> left, IReadOnlyList<ModelEditorTreeItem> right) {
            if(left.Count != right.Count) {
                return false;
            }
            for(int index = 0; index < left.Count; index++) {
                if(left[index] != right[index]) {
                    return false;
                }
            }
            return true;
        }
        public bool PreviewsNavigation {
            get {
                ModelNode? node = Selected?.Node;
                return node is IModelNavigationItems && node.Parent is IModelRootNavigationItems;
            }
        }
        public const string NavigationItemsPath = @"NavigationItems\Items";
        public ModelEditorTreeChange GoToStartNode(string? lastPath) {
            foreach(string? path in new[] { lastPath, NavigationItemsPath }) {
                if(NamesNode(path)) {
                    if(TryGoToPath(path, out ModelEditorTreeChange change)) {
                        return change;
                    }
                    Error = null;
                }
            }
            return ModelEditorTreeChange.None;
        }
        bool NamesNode([NotNullWhen(true)] string? path) {
            if(string.IsNullOrWhiteSpace(path)) {
                return false;
            }
            try {
                return Nodes.FindByPath(Session.Model, path.Trim()) != null;
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
                return false;
            }
        }
        int navigationItemsGeneration;
        bool navigationItemsShown;
        bool ShowsNavigationItems {
            get {
                if(navigationItemsGeneration != generation) {
                    navigationItemsShown = FindItemByPath(NavigationItemsPath) != null;
                    navigationItemsGeneration = generation;
                }
                return navigationItemsShown;
            }
        }
        public ModelEditorTreeChange GoToNavigation() {
            return ShowsNavigationItems ? GoToPath(NavigationItemsPath) : ModelEditorTreeChange.None;
        }
        ModelEditorTreeItem? FindItemByPath(string path) {
            ModelNode? node = Nodes.FindByPath(Session.Model, path);
            return node != null ? treeRows.FindItem(Roots, node) : null;
        }
        public ModelEditorTreeChange GoToPath(string? path) {
            TryGoToPath(path, out ModelEditorTreeChange change);
            return change;
        }
        bool TryGoToPath(string? path, out ModelEditorTreeChange change) {
            HighlightedProperty = null;
            if(string.IsNullOrWhiteSpace(path)) {
                change = ModelEditorTreeChange.None;
                return false;
            }
            string notFound = ModelEditorTexts.FormatNotFound(path);
            ModelEditorTreeItem? item = null;
            ClearMessages();
            change = RunGuarded(() => {
                item = FindItemByPath(path.Trim());
                if(item == null) {
                    Error = notFound;
                    return ModelEditorTreeChange.None;
                }
                return FocusItem(item);
            }, out Exception? failure);
            return item != null && failure == null;
        }
        public ModelEditorTreeChange ToggleGrouping() {
            return RunGuarded(() => {
                treeRows.Grouped = !treeRows.Grouped;
                try {
                    return Rebuild(GetSelectedNodeOrCollection(), modelChanged: false);
                }
                catch {
                    treeRows.Grouped = !treeRows.Grouped;
                    throw;
                }
            });
        }
        public ModelEditorTreeChange SetAspect(string aspect) {
            return RunGuarded(() => {
                Session.CurrentAspect = aspect;
                CurrentAspect = Session.CurrentAspect;
                return Rebuild(GetSelectedNodeOrCollection());
            });
        }
        ModelEditorTreeChange Refuse(string? error = null) {
            Refresh();
            if(error != null) {
                Error = error;
            }
            return ModelEditorTreeChange.None;
        }
        static ModelEditorTreeChange ToTreeChange(ModelEditorTextRefresh texts, bool marksChanged) {
            return texts == ModelEditorTextRefresh.Changed || marksChanged ? ModelEditorTreeChange.Texts : ModelEditorTreeChange.None;
        }
        void ClearMessages() {
            Error = null;
            Message = null;
        }
        ModelEditorTreeChange RunGuarded(Func<ModelEditorTreeChange> operation) {
            ClearMessages();
            return RunGuarded(operation, out _);
        }
        ModelEditorTreeChange RunGuarded(Func<ModelEditorTreeChange> operation, out Exception? failure) {
            failure = null;
            try {
                return operation();
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
                failure = e;
                ModelEditorTreeChange result = RebuildAfterError();
                Error = GetErrorText(e);
                return result;
            }
        }
        ModelEditorTreeChange RebuildAfterError() {
            try {
                return Rebuild(GetSelectedNodeOrCollection());
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
                Refresh();
                return ModelEditorTreeChange.None;
            }
        }
        internal void ReportError(Exception e) {
            Tracing.Tracer.LogError(e);
            Error = GetErrorText(e);
            ErrorReported?.Invoke(this, EventArgs.Empty);
        }
        public event EventHandler? ErrorReported;
    }
}
