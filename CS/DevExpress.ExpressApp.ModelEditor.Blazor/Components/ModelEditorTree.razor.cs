using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorTreeBase : ModelEditorPartBase {
        bool renderRequested;
        TaskCompletionSource? rendered;
        int focusingFromCode;
        object? clickedItem;
        int focusChangesPending;
        int lastGeneration;

        [Parameter] public IReadOnlyList<ModelEditorTreeItem> Roots { get; set; } = null!;
        [Parameter] public EventCallback<ModelEditorTreeItem> FocusedItemChanged { get; set; }
        [Parameter] public EventCallback<IReadOnlyList<ModelEditorTreeItem>> SelectionChanged { get; set; }
        [Parameter] public bool AllowDragRows { get; set; }
        [Parameter] public EventCallback<ModelEditorTreeDrop> ItemsDropped { get; set; }
        [Parameter] public Action<ModelEditorTreeItem, IContextMenuItemCollection>? FillContextMenu { get; set; }
        [Inject] IModelEditorScripts Scripts { get; set; } = null!;
        private protected sealed class TreeListBuffer {
            public required IReadOnlyList<ModelEditorTreeItem> Data { get; init; }
            public int Generation { get; set; }
            public DxTreeList? TreeList { get; set; }
            public ElementReference Element { get; set; }
            public IReadOnlyList<object> Selection { get; set; } = Array.Empty<object>();
        }
        readonly List<TreeListBuffer> buffers = new List<TreeListBuffer>();
        private protected IReadOnlyList<TreeListBuffer> Buffers { get { return buffers; } }
        private protected TreeListBuffer Front { get; private set; } = null!;
        DxTreeList? TreeList { get { return Front?.TreeList; } }

        protected override void OnInitialized() {
            Front = new TreeListBuffer { Data = Roots, Generation = ++lastGeneration };
            buffers.Add(Front);
        }
        protected override bool ShouldRender() {
            if(!renderRequested) {
                return false;
            }
            renderRequested = false;
            return true;
        }
        protected override void OnAfterRender(bool firstRender) {
            TaskCompletionSource? completion = rendered;
            rendered = null;
            completion?.TrySetResult();
        }
        Task RenderAsync() {
            rendered ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Task task = rendered.Task;
            renderRequested = true;
            StateHasChanged();
            return task;
        }
        public async Task ReloadAsync(IReadOnlyList<ModelEditorTreeItem> roots, ModelEditorTreeItem? focus, IReadOnlyList<ModelEditorTreeItem> selection) {
            HashSet<string> expanded = GetExpandedKeys();
            focusingFromCode++;
            TreeListBuffer back = new TreeListBuffer { Data = roots, Selection = selection, Generation = ++lastGeneration };
            try {
                buffers.Add(back);
                await RenderAsync();
                DxTreeList treeList = back.TreeList!;
                await treeList.WaitForDataLoadAsync();
                for(int index = 0; index < treeList.GetVisibleRowCount(); index++) {
                    if(treeList.GetDataItem(index) is ModelEditorTreeItem item && item.HasChildren && expanded.Contains(item.Key) && !treeList.IsRowExpanded(index)) {
                        treeList.ExpandRow(index);
                        await treeList.WaitForDataLoadAsync();
                    }
                }
                await WaitForRenderedAsync(back);
                await Scripts.CopyScrollPositionAsync(Front.Element, back.Element);
                await WaitForRenderedAsync(back);
                await FocusCoreAsync(treeList, focus);
                await WaitForRenderedAsync(back);
                await Scripts.HandOverFocusAsync(Front.Element, back.Element);
                buffers.Remove(Front);
                Front = back;
                await RenderAsync();
            }
            finally {
                if(Front != back) {
                    buffers.Remove(Front);
                    Front = back;
                    renderRequested = true;
                    StateHasChanged();
                }
                focusingFromCode--;
            }
        }
        Task WaitForRenderedAsync(TreeListBuffer buffer) {
            return Scripts.WaitForQuietElementAsync(buffer.Element);
        }
        HashSet<string> GetExpandedKeys() {
            HashSet<string> result = new HashSet<string>();
            if(TreeList == null) {
                return result;
            }
            int count = TreeList.GetVisibleRowCount();
            for(int index = 0; index < count; index++) {
                if(TreeList.IsRowExpanded(index) && TreeList.GetDataItem(index) is ModelEditorTreeItem item) {
                    result.Add(item.Key);
                }
            }
            return result;
        }
        public ModelEditorTreeItem? GetRow(int visibleIndex) {
            DxTreeList? treeList = TreeList;
            return treeList != null && visibleIndex >= 0 && visibleIndex < treeList.GetVisibleRowCount() ? treeList.GetDataItem(visibleIndex) as ModelEditorTreeItem : null;
        }
        internal ModelEditorTreeItem? GetRow(int visibleIndex, int generation) {
            return Front != null && Front.Generation == generation ? GetRow(visibleIndex) : null;
        }
        void StartNewGeneration() {
            if(Front != null) {
                Front.Generation = ++lastGeneration;
            }
        }
        internal bool SetExpanded(ModelEditorTreeItem item, bool expanded, int visibleIndex = -1) {
            DxTreeList? treeList = TreeList;
            if(treeList == null || item == null || !item.HasChildren) {
                return false;
            }
            int index = GetRow(visibleIndex) == item ? visibleIndex : treeList.GetFocusedRowIndex();
            if(index < 0 || !ReferenceEquals(treeList.GetDataItem(index), item)) {
                index = ModelEditorTreeLists.IndexOf(treeList, item);
            }
            if(index < 0 || treeList.IsRowExpanded(index) == expanded) {
                return false;
            }
            if(expanded) {
                treeList.ExpandRow(index);
            }
            else {
                treeList.CollapseRow(index);
            }
            StartNewGeneration();
            renderRequested = true;
            StateHasChanged();
            return true;
        }
        internal async Task<bool> CollapseAllAsync() {
            DxTreeList? treeList = TreeList;
            if(treeList == null) {
                return false;
            }
            focusingFromCode++;
            StartNewGeneration();
            try {
                treeList.CollapseAll();
                for(int index = treeList.GetVisibleRowCount() - 1; index >= 0; index--) {
                    if(treeList.GetDataItem(index) is ModelEditorTreeItem item && item.Parent == null && item.HasChildren) {
                        treeList.ExpandRow(index);
                        await treeList.WaitForDataLoadAsync();
                    }
                }
            }
            finally {
                focusingFromCode--;
            }
            return true;
        }
        internal Task RenderRowsAsync() {
            return RenderAsync();
        }
        public async Task FocusAsync(ModelEditorTreeItem? item, IReadOnlyList<ModelEditorTreeItem> selection) {
            focusingFromCode++;
            try {
                if(await FocusCoreAsync(TreeList, item)) {
                    StartNewGeneration();
                }
                if(Front != null) {
                    Front.Selection = selection;
                    await RenderAsync();
                }
            }
            finally {
                focusingFromCode--;
            }
        }
        static async Task<bool> FocusCoreAsync(DxTreeList? treeList, ModelEditorTreeItem? item) {
            if(item == null || treeList == null) {
                return false;
            }
            int rows = treeList.GetVisibleRowCount();
            int focused = treeList.GetFocusedRowIndex();
            int index = await ModelEditorTreeLists.ExpandToAsync(treeList, item, row => row.Parent);
            if(index >= 0) {
                treeList.SetFocusedRowIndex(index);
                treeList.MakeRowVisible(index);
            }
            return index != focused || treeList.GetVisibleRowCount() != rows;
        }
        private protected static Task LoadChildrenAsync(TreeListChildrenLoadingOnDemandEventArgs args) {
            args.Children = ((ModelEditorTreeItem)args.Parent).Children;
            return Task.CompletedTask;
        }
        public IReadOnlyList<ModelEditorTreeItem> SelectedItems { get { return ToItems(Front?.Selection); } }
        static List<ModelEditorTreeItem> ToItems(IReadOnlyList<object>? items) {
            List<ModelEditorTreeItem> result = new List<ModelEditorTreeItem>();
            foreach(object item in items ?? Array.Empty<object>()) {
                if(item is ModelEditorTreeItem row) {
                    result.Add(row);
                }
            }
            return result;
        }
        private protected async Task OnFocusedRowChanged(TreeListFocusedRowChangedEventArgs args) {
            object? clicked = clickedItem;
            clickedItem = null;
            if(focusingFromCode > 0 || args.DataItem is not ModelEditorTreeItem item) {
                return;
            }
            TreeListBuffer buffer = Front;
            bool selectAlone = false;
            if(ReferenceEquals(clicked, item)) {
                focusChangesPending++;
                try {
                    await Task.Yield();
                }
                finally {
                    focusChangesPending--;
                }
                if(buffer != Front) {
                    return;
                }
            }
            else if(!(buffer.Selection.Count == 1 && ReferenceEquals(buffer.Selection[0], item))) {
                selectAlone = true;
                buffer.Selection = new object[] { item };
            }
            await FocusedItemChanged.InvokeAsync(item);
            if(selectAlone && buffer == Front) {
                await RenderAsync();
            }
        }
        private protected void OnRowClick(TreeListRowClickEventArgs args) {
            clickedItem = args.TreeList.GetDataItem(args.VisibleIndex);
        }
        private protected Task OnSelectionChanged(TreeListBuffer buffer, IReadOnlyList<object>? items) {
            buffer.Selection = items ?? Array.Empty<object>();
            if(buffer != Front || focusingFromCode > 0 || focusChangesPending > 0) {
                return Task.CompletedTask;
            }
            return SelectionChanged.InvokeAsync(ToItems(buffer.Selection));
        }
        private protected void OnCustomizeContextMenu(TreeListCustomizeContextMenuEventArgs args) {
            args.Items.Clear();
            if(args.Context is TreeListDataRowCommandContext context && context.DataItem is ModelEditorTreeItem item) {
                FillContextMenu?.Invoke(item, args.Items);
            }
        }
        private protected Task OnItemsDropped(TreeListBuffer buffer, TreeListItemsDroppedEventArgs args) {
            ModelEditorTreeDrop? drop = buffer == Front ? ToDrop(args) : null;
            return drop != null ? ItemsDropped.InvokeAsync(drop) : Task.CompletedTask;
        }
        static ModelEditorTreeDrop? ToDrop(TreeListItemsDroppedEventArgs args) {
            ModelEditorDropPosition position;
            switch(args.DropPosition) {
                case TreeListItemDropPosition.Inside:
                    position = ModelEditorDropPosition.Inside;
                    break;
                case TreeListItemDropPosition.Before:
                    position = ModelEditorDropPosition.Before;
                    break;
                case TreeListItemDropPosition.After:
                    position = ModelEditorDropPosition.After;
                    break;
                default:
                    return null;
            }
            if(args.TargetItem is not ModelEditorTreeItem target) {
                return null;
            }
            List<ModelEditorTreeItem> rows = new List<ModelEditorTreeItem>();
            foreach(object item in args.DroppedItems) {
                if(item is ModelEditorTreeItem row) {
                    rows.Add(row);
                }
            }
            return new ModelEditorTreeDrop(rows, target, position);
        }
    }
}
