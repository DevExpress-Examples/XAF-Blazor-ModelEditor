using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorSearchBase : ModelEditorPartBase, IDisposable {
        bool renderRequested;
        int renderedVersion = -1;
        bool renderedSchemaFiltered;
        IReadOnlyList<ModelEditorSearchItem>? shownRoots;
        CancellationTokenSource? pendingSearch;
        int nextMatch;
        int previousMatch = -1;
        bool goToFirstMatch;
        bool firstMatchPending;
        bool expandSchemaRoot;

        [Parameter] public IReadOnlyList<ModelEditorSearchItem> Roots { get; set; } = Array.Empty<ModelEditorSearchItem>();
        [Parameter] public IReadOnlyList<ModelEditorSearchItem> Matches { get; set; } = Array.Empty<ModelEditorSearchItem>();
        [Parameter] public string Text { get; set; } = string.Empty;
        [Parameter] public int Version { get; set; }
        [Parameter] public bool Outdated { get; set; }
        [Parameter] public bool ReadsModel { get; set; }
        [Parameter] public bool SchemaFiltered { get; set; }
        [Parameter] public Func<ModelEditorSchemaNode?>? GetSchema { get; set; }
        [Parameter] public Func<ModelEditorSchemaNode, bool> IsChecked { get; set; } = null!;
        [Parameter] public EventCallback<string> Search { get; set; }
        [Parameter] public EventCallback Closed { get; set; }
        [Parameter] public EventCallback<ModelEditorSearchItem> ItemChosen { get; set; }
        [Parameter] public Func<ModelEditorSchemaNode, bool, Task>? CheckedChanged { get; set; }

        public int SearchDelay { get; set; } = 300;
        private protected string BoxText { get; private set; } = string.Empty;
        private protected bool Searching { get; private set; }
        private protected bool SchemaVisible { get; private set; }
        private protected IReadOnlyList<ModelEditorSchemaNode> SchemaRoots { get; private set; } = Array.Empty<ModelEditorSchemaNode>();
        private protected DxTreeList? SchemaTreeList { get; set; }
        private protected DxTreeList? ResultsTreeList { get; set; }
        protected ModelEditorSearchItem? Current { get; private set; }

        protected override void OnParametersSet() {
            if(!ReferenceEquals(Roots, shownRoots)) {
                shownRoots = Roots;
                Current = null;
                nextMatch = 0;
                previousMatch = -1;
            }
            if(Version != renderedVersion) {
                Searching = false;
            }
            if(Version != renderedVersion && goToFirstMatch) {
                goToFirstMatch = false;
                firstMatchPending = true;
            }
        }
        protected override bool ShouldRender() {
            if(!renderRequested && Version == renderedVersion && SchemaFiltered == renderedSchemaFiltered) {
                return false;
            }
            renderRequested = false;
            renderedVersion = Version;
            renderedSchemaFiltered = SchemaFiltered;
            return true;
        }
        protected override async Task OnAfterRenderAsync(bool firstRender) {
            if(expandSchemaRoot && SchemaTreeList != null) {
                expandSchemaRoot = false;
                await SchemaTreeList.WaitForDataLoadAsync();
                if(SchemaTreeList.GetVisibleRowCount() > 0 && !SchemaTreeList.IsRowExpanded(0)) {
                    SchemaTreeList.ExpandRow(0);
                }
            }
            if(firstMatchPending) {
                firstMatchPending = false;
                if(Matches.Count > 0) {
                    await ChooseAsync(Matches[0]);
                }
            }
        }

        #region the box
        private protected void OnBoxTextChanged(string? text) {
            text ??= string.Empty;
            renderRequested |= (text.Length == 0) != (BoxText.Length == 0);
            BoxText = text;
            CancelPendingSearch();
            CancellationTokenSource cancellation = new CancellationTokenSource();
            pendingSearch = cancellation;
            _ = SearchLaterAsync(text.Length == 0 ? 0 : SearchDelay, cancellation, text.Length == 1);
        }
        async Task SearchLaterAsync(int delay, CancellationTokenSource cancellation, bool oneLetter = false) {
            try {
                await Task.Delay(delay, cancellation.Token);
            }
            catch(OperationCanceledException) {
                return;
            }
            if(oneLetter) {
                await InvokeAsync(() => cancellation == pendingSearch && Roots.Count > 0 ? Search.InvokeAsync(string.Empty) : Task.CompletedTask);
                return;
            }
            await InvokeAsync(() => cancellation == pendingSearch ? SearchNowAsync() : Task.CompletedTask);
        }
        async Task SearchNowAsync() {
            CancelPendingSearch();
            string text = BoxText;
            if(text.Length > 0 && ReadsModel) {
                Searching = true;
                renderRequested = true;
                StateHasChanged();
                await Task.Yield();
            }
            await Search.InvokeAsync(text);
        }
        void CancelPendingSearch() {
            CancellationTokenSource? cancellation = pendingSearch;
            pendingSearch = null;
            if(cancellation != null) {
                cancellation.Cancel();
                cancellation.Dispose();
            }
        }
        bool IsSearchPending { get { return pendingSearch != null || BoxText != Text; } }
        private protected async Task OnKeyDownAsync(KeyboardEventArgs args) {
            switch(args.Key) {
                case "Enter":
                case "ArrowDown":
                    if(IsSearchPending || (Outdated && args.Key == "Enter")) {
                        goToFirstMatch = BoxText.Length > 0;
                        await SearchNowAsync();
                    }
                    else {
                        await MoveAsync(true);
                    }
                    break;
                case "ArrowUp":
                    if(IsSearchPending) {
                        await SearchNowAsync();
                    }
                    else {
                        await MoveAsync(false);
                    }
                    break;
                case "Escape":
                    await CloseAsync();
                    break;
            }
        }
        private protected Task RefreshSearchAsync() {
            goToFirstMatch = false;
            return SearchNowAsync();
        }
        private protected Task OnResultKeyDownAsync(KeyboardEventArgs args) {
            return args.Key == "Escape" ? CloseAsync() : Task.CompletedTask;
        }
        private protected Task CloseAsync() {
            CancelPendingSearch();
            goToFirstMatch = false;
            renderRequested = true;
            BoxText = string.Empty;
            return Closed.InvokeAsync();
        }
        #endregion

        #region the result
        private protected static void LoadResultChildren(TreeListChildrenLoadingEventArgs args) {
            args.Children = ((ModelEditorSearchItem)args.Parent).Children;
        }
        private protected void CustomizeResultElement(TreeListCustomizeElementEventArgs args) {
            if(args.ElementType == TreeListElementType.DataRow && Current != null && ReferenceEquals(args.TreeList.GetDataItem(args.VisibleIndex), Current)) {
                args.CssClass = string.IsNullOrEmpty(args.CssClass) ? CurrentRowClass : args.CssClass + " " + CurrentRowClass;
            }
        }
        const string CurrentRowClass = "xaf-me-search-current";
        async Task MoveAsync(bool down) {
            int index = down ? nextMatch : previousMatch;
            if(index >= 0 && index < Matches.Count) {
                await ChooseAsync(Matches[index]);
            }
        }
        private protected async Task ChooseAsync(ModelEditorSearchItem item) {
            if(item == null || !ReferenceEquals(Roots, shownRoots)) {
                return;
            }
            int match = IndexOfMatch(FirstMatchFrom(item));
            if(match >= 0) {
                previousMatch = match - 1;
                nextMatch = item.IsMatch ? match + 1 : match;
            }
            Current = item;
            renderRequested = true;
            StateHasChanged();
            await MakeVisibleAsync(item);
            await ItemChosen.InvokeAsync(item);
        }
        static ModelEditorSearchItem? FirstMatchFrom(ModelEditorSearchItem item) {
            if(item.IsMatch) {
                return item;
            }
            foreach(ModelEditorSearchItem child in item.Children) {
                ModelEditorSearchItem? found = FirstMatchFrom(child);
                if(found != null) {
                    return found;
                }
            }
            return null;
        }
        int IndexOfMatch(ModelEditorSearchItem? item) {
            for(int index = 0; item != null && index < Matches.Count; index++) {
                if(ReferenceEquals(Matches[index], item)) {
                    return index;
                }
            }
            return -1;
        }
        async Task MakeVisibleAsync(ModelEditorSearchItem item) {
            DxTreeList? treeList = ResultsTreeList;
            if(treeList == null) {
                return;
            }
            await treeList.WaitForDataLoadAsync();
            int index = await ModelEditorTreeLists.ExpandToAsync(treeList, item, found => found.Parent);
            if(index >= 0) {
                treeList.MakeRowVisible(index);
            }
        }
        #endregion

        #region the schema
        private protected void ToggleSchema() {
            SchemaVisible = !SchemaVisible;
            if(SchemaVisible) {
                ModelEditorSchemaNode? schema = GetSchema?.Invoke();
                SchemaRoots = schema != null ? new[] { schema } : Array.Empty<ModelEditorSchemaNode>();
                expandSchemaRoot = true;
            }
            renderRequested = true;
        }
        private protected static Task LoadSchemaChildrenAsync(TreeListChildrenLoadingOnDemandEventArgs args) {
            args.Children = ((ModelEditorSchemaNode)args.Parent).Children;
            return Task.CompletedTask;
        }
        private protected async Task OnCheckedAsync(ModelEditorSchemaNode type, ChangeEventArgs args) {
            if(CheckedChanged != null) {
                await CheckedChanged(type, args.Value is true);
            }
            renderRequested = true;
        }
        #endregion

        public void Dispose() {
            CancelPendingSearch();
        }
    }
}
