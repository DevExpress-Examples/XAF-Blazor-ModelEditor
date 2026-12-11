using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DevExpress.Blazor;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorTreeLists {
        internal static int IndexOf(DxTreeList treeList, object item) {
            int count = treeList.GetVisibleRowCount();
            for(int index = 0; index < count; index++) {
                if(ReferenceEquals(treeList.GetDataItem(index), item)) {
                    return index;
                }
            }
            return -1;
        }
        internal static async Task<int> ExpandToAsync<T>(DxTreeList treeList, T item, Func<T, T?> getParent) where T : class {
            List<T> ancestors = new List<T>();
            for(T? parent = getParent(item); parent != null; parent = getParent(parent)) {
                ancestors.Insert(0, parent);
            }
            foreach(T ancestor in ancestors) {
                int ancestorIndex = IndexOf(treeList, ancestor);
                if(ancestorIndex < 0) {
                    return -1;
                }
                if(!treeList.IsRowExpanded(ancestorIndex)) {
                    treeList.ExpandRow(ancestorIndex);
                    await treeList.WaitForDataLoadAsync();
                }
            }
            return IndexOf(treeList, item);
        }
    }
}
