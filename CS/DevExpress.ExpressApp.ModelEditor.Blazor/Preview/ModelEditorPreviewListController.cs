using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Editors;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Blazor.Templates.Toolbar.ActionControls;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.ExpressApp.Templates;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPreviewListController : ViewController<ListView> {
        internal const string DetailViewActionId = "ModelEditorDetailView";
        internal const string ListViewActionId = "ModelEditorListView";
        const string Category = "ModelEditorPreview";
        const string NestedListKey = "NestedList";
        const string DetailViewKey = "DetailView";
        readonly SimpleAction detailViewAction;
        readonly SimpleAction listViewAction;
        ActionControlsSiteController? siteController;
        DxGridListEditorBase? grid;
        ListView? view;

        public ModelEditorPreviewListController() {
            detailViewAction = new SimpleAction(this, DetailViewActionId, Category) {
                Caption = ModelEditorTexts.DetailView,
                ToolTip = ModelEditorTexts.DetailViewHint,
                ImageName = ModelEditorImageNames.PreviewDetailView,
                PaintStyle = ActionItemPaintStyle.CaptionAndImage
            };
            detailViewAction.Execute += (sender, e) => GoTo(GetDetailViewId());
            listViewAction = new SimpleAction(this, ListViewActionId, Category) {
                Caption = ModelEditorTexts.ListView,
                ToolTip = ModelEditorTexts.ListViewHint,
                ImageName = ModelEditorImageNames.PreviewListView,
                PaintStyle = ActionItemPaintStyle.CaptionAndImage
            };
            listViewAction.Execute += (sender, e) => GoTo(View.Id);
        }
        public SimpleAction DetailViewAction { get { return detailViewAction; } }
        public SimpleAction ListViewAction { get { return listViewAction; } }
        protected override void OnFrameAssigned() {
            base.OnFrameAssigned();
            listViewAction.Active[NestedListKey] = Frame is NestedFrame;
            siteController = Frame.GetController<ActionControlsSiteController>();
            siteController?.CustomizeContainerActions += SiteController_CustomizeContainerActions;
        }
        protected override void OnActivated() {
            base.OnActivated();
            detailViewAction.Active[DetailViewKey] = GetDetailViewId() != null;
            if(Frame.Context != TemplateContext.LookupControl && Frame.Context != TemplateContext.LookupWindow) {
                view = View;
                view.EditorChanged += View_EditorChanged;
                ObserveGrid();
            }
        }
        protected override void OnDeactivated() {
            view?.EditorChanged -= View_EditorChanged;
            view = null;
            ForgetGrid();
            base.OnDeactivated();
        }
        void View_EditorChanged(object? sender, EventArgs e) {
            ForgetGrid();
            ObserveGrid();
        }
        void ObserveGrid() {
            grid = View?.Editor is DxGridListEditorBase editor && ModelEditorBlazorBridge.AddGridLayoutChanged(editor, Grid_LayoutChanged) ? editor : null;
        }
        void ForgetGrid() {
            if(grid != null) {
                ModelEditorBlazorBridge.RemoveGridLayoutChanged(grid, Grid_LayoutChanged);
                grid = null;
            }
        }
        void Grid_LayoutChanged(object? sender, EventArgs e) {
            ModelEditorWindows.Of((BlazorApplication)Application)?.OnPreviewGridChanged(View);
        }
        string? GetDetailViewId() {
            return View?.Model?.DetailView?.Id;
        }
        void GoTo(string? viewId) {
            if(viewId != null) {
                ModelEditorWindows.Of((BlazorApplication)Application)?.GoToView(View, viewId);
            }
        }
        void SiteController_CustomizeContainerActions(object? sender, CustomizeContainerActionsEventArgs e) {
            bool nested = Frame is NestedFrame;
            string category = nested ? nameof(PredefinedCategory.Unspecified) : nameof(PredefinedCategory.RecordsNavigation);
            if(e.Category != category || e.Container is not DxToolbarGroupActionControlContainer || e.ContainerActions is not IList<ActionBase> actions) {
                return;
            }
            if(nested) {
                actions.Add(detailViewAction);
                actions.Add(listViewAction);
            }
            else {
                actions.Insert(0, listViewAction);
                actions.Insert(0, detailViewAction);
            }
        }
        protected override void Dispose(bool disposing) {
            if(disposing && siteController != null) {
                siteController.CustomizeContainerActions -= SiteController_CustomizeContainerActions;
                siteController = null;
            }
            base.Dispose(disposing);
        }
    }
}
