using System;
using System.Threading.Tasks;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Blazor.Layout;
using LayoutEditor = DevExpress.ExpressApp.Blazor.Layout.LayoutEditor.LayoutEditor;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorPreviewLayout {
        readonly IModelEditorPreviewHost host;
        readonly Action changed;
        BlazorLayoutManager? layoutManager;
        internal ModelEditorPreviewLayout(IModelEditorPreviewHost host, Action changed) {
            this.host = host;
            this.changed = changed;
        }
        internal bool Customizing { get; private set; }
        internal bool CanCustomize { get { return layoutManager != null && layoutManager.CustomizationFormEnabled; } }
        internal void Hook(View? view, bool readOnly) {
            if(view is DetailView detailView && detailView.LayoutManager is BlazorLayoutManager blazorLayoutManager) {
                layoutManager = blazorLayoutManager;
                ModelEditorBlazorBridge.SetLayoutCustomizationEnabled(blazorLayoutManager, "ModelEditor", !readOnly);
                ModelEditorBlazorBridge.AddLayoutEditorCreated(blazorLayoutManager, LayoutManager_LayoutEditorCreated);
                ModelEditorBlazorBridge.AddLayoutChanged(blazorLayoutManager, LayoutManager_LayoutChanged);
            }
        }
        internal void Unhook() {
            if(layoutManager != null) {
                ModelEditorBlazorBridge.RemoveLayoutEditorCreated(layoutManager, LayoutManager_LayoutEditorCreated);
                ModelEditorBlazorBridge.RemoveLayoutChanged(layoutManager, LayoutManager_LayoutChanged);
                LayoutEditor layoutEditor = ModelEditorBlazorBridge.GetLayoutEditor(layoutManager);
                if(layoutEditor != null) {
                    ModelEditorBlazorBridge.RemoveCustomizationModeChanged(layoutEditor, LayoutEditor_CustomizationModeChanged);
                }
                layoutManager = null;
            }
            Customizing = false;
        }
        internal Task ToggleCustomizationAsync() {
            LayoutEditor? layoutEditor = layoutManager != null ? ModelEditorBlazorBridge.GetLayoutEditor(layoutManager) : null;
            return layoutEditor != null ? layoutEditor.ToggleCustomizationMode(!layoutEditor.CustomizationMode) : Task.CompletedTask;
        }
        void LayoutManager_LayoutEditorCreated(object? sender, EventArgs e) {
            LayoutEditor? layoutEditor = layoutManager != null ? ModelEditorBlazorBridge.GetLayoutEditor(layoutManager) : null;
            if(layoutEditor == null) {
                return;
            }
            ModelEditorBlazorBridge.RemoveCustomizationModeChanged(layoutEditor, LayoutEditor_CustomizationModeChanged);
            ModelEditorBlazorBridge.AddCustomizationModeChanged(layoutEditor, LayoutEditor_CustomizationModeChanged);
        }
        void LayoutEditor_CustomizationModeChanged(object? sender, EventArgs e) {
            bool customizing = ((LayoutEditor)sender!).CustomizationMode;
            if(customizing != Customizing) {
                Customizing = customizing;
                _ = host.InvokeAsync(() => {
                    host.Render();
                    return Task.CompletedTask;
                });
            }
        }
        void LayoutManager_LayoutChanged(object? sender, EventArgs e) {
            changed();
        }
    }
}
