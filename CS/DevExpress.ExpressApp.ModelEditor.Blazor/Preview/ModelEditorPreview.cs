using System;
using System.ComponentModel;
using System.Threading.Tasks;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Model.Core;
using Microsoft.AspNetCore.Components;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPreview : IModelEditorPreviewTarget, IDisposable {
        readonly ModelEditorPresenter presenter;
        readonly BlazorApplication application;
        readonly IModelEditorPreviewHost host;
        readonly ModelEditorPreviewNavigation navigation;
        readonly ModelEditorPreviewLayout layout;
        ModelEditorPreviewGuard? guard;
        string? viewId;
        string? rowsKey;
        ModelEditorModelVersion? versionShown;
        View? viewToShow;
        bool externalChangeQueued;
        bool externalChangeCertain;

        public ModelEditorPreview(ModelEditorPresenter presenter, BlazorApplication application, IModelEditorPreviewHost host) {
            this.presenter = presenter;
            this.application = application;
            this.host = host;
            navigation = new ModelEditorPreviewNavigation(application);
            layout = new ModelEditorPreviewLayout(host, () => QueueExternalChange());
            Unavailable = !presenter.ShowsApplicationModel;
            Previewing = !Unavailable;
            ModelEditorApplicationContext context = ModelEditorApplicationContext.Of(application) ?? throw new InvalidOperationException("The preview shows the views of the Model Editor page's application.");
            if(Unavailable) {
                return;
            }
            guard = new ModelEditorPreviewGuard(context, this);
        }
        public bool Previewing { get; private set; }
        public bool Unavailable { get; }
        public bool Shows { get { return Previewing && (viewId != null || Navigation != null || Error != null); } }
        public RenderFragment? Navigation { get; private set; }
        public object? NavigationKey { get { return navigation.Key; } }
        public Window? Window { get { return guard?.Window; } }
        public View? View { get { return Window?.View; } }
        public RenderFragment? Content { get { return Window?.Template is IComponentContentHolder holder ? holder.ComponentContent : null; } }
        public string? Error { get; private set; }
        public bool CustomizingLayout { get { return layout.Customizing; } }
        public bool CanCustomizeLayout { get { return layout.CanCustomize; } }

        public ModelEditorTreeChange Update(ModelEditorTreeChange change) {
            bool outOfDate = rowsKey != presenter.RowsKey || presenter.ModelVersion != versionShown;
            if(Window != null && (viewToShow != null || outOfDate)) {
                ModelEditorTreeChange external = presenter.AcceptExternalChangeIfAny();
                if(external == ModelEditorTreeChange.Rebuild || (external == ModelEditorTreeChange.Texts && change == ModelEditorTreeChange.None)) {
                    change = external;
                }
            }
            View? view = viewToShow;
            if(view != null && Previewing && presenter.PreviewViewId == view.Id) {
                viewToShow = null;
                ShowInWindow(view);
                rowsKey = presenter.RowsKey;
                TakeModelAsShown();
                return change;
            }
            if(!Previewing || !outOfDate) {
                return change;
            }
            rowsKey = presenter.RowsKey;
            DisposeWindow();
            TakeModelAsShown();
            if(presenter.PreviewsNavigation) {
                try {
                    Navigation = navigation.GetContent(presenter.ModelVersion);
                }
                catch(Exception e) {
                    ShowError(e);
                }
                return change;
            }
            string? previewViewId = presenter.PreviewViewId;
            viewId = previewViewId;
            if(previewViewId != null) {
                OpenWindow(() => ModelEditorPreviewViews.CreatePreviewWindow(application, previewViewId, guard!));
            }
            return change;
        }
        public ModelEditorTreeChange Toggle() {
            if(Unavailable) {
                return ModelEditorTreeChange.None;
            }
            ModelEditorTreeChange change = Window != null ? presenter.AcceptExternalChangeIfAny() : ModelEditorTreeChange.None;
            Previewing = !Previewing;
            rowsKey = null;
            DisposeWindow();
            return change;
        }
        public void TurnOn() {
            if(!Previewing && !Unavailable) {
                Previewing = true;
                rowsKey = null;
            }
        }
        public void Refresh() {
            rowsKey = null;
            navigation.MarkItemsOutdated();
        }
        void TakeModelAsShown() {
            versionShown = presenter.ModelVersion;
        }
        public Task ToggleCustomizeLayoutAsync() {
            return layout.ToggleCustomizationAsync();
        }
        void OpenWindow(Func<Window?> createWindow) {
            try {
                Window? window = createWindow();
                if(window != null) {
                    guard!.Window = window;
                    window.ViewChanging += Window_ViewChanging;
                    window.ViewChanged += Window_ViewChanged;
                    if(window is BlazorWindow blazorWindow) {
                        blazorWindow.Closed += Window_Closed;
                    }
                    HookView();
                    presenter.RefreshEditedViews();
                    Navigation = navigation.GetContent(presenter.ModelVersion);
                }
            }
            catch(Exception e) {
                ShowError(e);
            }
        }
        void ShowError(Exception e) {
            Tracing.Tracer.LogError(e);
            DisposeWindow();
            Error = presenter.GetErrorText(e);
        }
        void HookView() {
            View? view = View;
            view?.CreateControls();
            layout.Hook(view, presenter.ReadOnly);
        }
        void UnhookView() {
            layout.Unhook();
        }
        bool IModelEditorPreviewTarget.ShowInPlace(View view) {
            string? path = presenter.GetPreviewPath(view.Id);
            if(path == null) {
                return false;
            }
            viewToShow?.Dispose();
            viewToShow = view;
            RunLater(() => presenter.GoToPath(path), after: () => {
                if(viewToShow == view) {
                    viewToShow = null;
                    view.Dispose();
                }
            });
            return true;
        }
        void RunLater(Func<ModelEditorTreeChange> change, Action? before = null, Action? after = null, TimeSpan delay = default, Action? failed = null) {
            _ = host.InvokeAsync(async () => {
                try {
                    await Task.Yield();
                    if(delay > TimeSpan.Zero) {
                        await Task.Delay(delay);
                    }
                    try {
                        before?.Invoke();
                        await host.RunAsync(change);
                    }
                    finally {
                        after?.Invoke();
                    }
                }
                catch(Exception e) {
                    failed?.Invoke();
                    presenter.ReportError(e);
                }
            });
        }
        bool IModelEditorPreviewTarget.GoToNode(View view) {
            return GoToView(view.Id, view);
        }
        bool IModelEditorPreviewTarget.GoToView(string viewId) {
            return GoToView(viewId, null);
        }
        bool GoToView(string viewId, View? dropped) {
            string? path = presenter.GetPreviewPath(viewId);
            if(path == null) {
                return false;
            }
            RunLater(() => {
                if(presenter.PreviewViewId == viewId) {
                    rowsKey = null;
                }
                return presenter.GoToPath(path);
            }, before: () => dropped?.Dispose());
            return true;
        }
        bool IModelEditorPreviewTarget.GoToPath(string path) {
            RunLater(() => presenter.GoToPath(path));
            return true;
        }
        public void ForgetNavigation() {
            navigation.ForgetContent();
        }
        void ShowInWindow(View view) {
            DisposeWindow();
            viewId = view.Id;
            OpenWindow(() => ModelEditorPreviewViews.CreatePreviewWindow(application, view, guard!));
        }
        void Window_ViewChanging(object? sender, ViewChangingEventArgs e) {
            UnhookView();
        }
        void Window_ViewChanged(object? sender, ViewChangedEventArgs e) {
            HookView();
            RunLater(() => {
                ModelEditorTreeChange change = presenter.AcceptExternalChangeIfAny();
                TakeModelAsShown();
                return change;
            });
        }
        void Window_Closed(object? sender, EventArgs e) {
            RunLater(() => {
                rowsKey = null;
                return ModelEditorTreeChange.None;
            });
        }
        void IModelEditorPreviewTarget.OnViewShown(View view) {
            presenter.RememberView(view.Id);
        }
        void IModelEditorPreviewTarget.OnGridChanged(ListView view) {
            if(presenter.ReadOnly || view?.Editor == null || view.Model is not ModelNode model) {
                return;
            }
            try {
                ModelEditorPreviewViews.SaveGridSettings(view, model);
            }
            catch(Exception e) {
                presenter.ReportError(e);
            }
            QueueExternalChange(whenChanged: true);
        }
        static readonly TimeSpan ExternalChangeDelay = TimeSpan.FromMilliseconds(150);
        void QueueExternalChange(bool whenChanged = false) {
            externalChangeCertain |= !whenChanged;
            if(externalChangeQueued) {
                return;
            }
            externalChangeQueued = true;
            RunLater(() => {
                externalChangeQueued = false;
                bool certain = externalChangeCertain;
                externalChangeCertain = false;
                ModelEditorTreeChange change = certain ? presenter.AcceptExternalChange() : presenter.AcceptExternalChangeIfAny();
                TakeModelAsShown();
                return change;
            }, delay: ExternalChangeDelay, failed: () => externalChangeQueued = false);
        }
        void DisposeWindow() {
            UnhookView();
            Window? window = Window;
            try {
                if(window != null) {
                    window.ViewChanging -= Window_ViewChanging;
                    window.ViewChanged -= Window_ViewChanged;
                    if(window is BlazorWindow blazorWindow) {
                        blazorWindow.Closed -= Window_Closed;
                    }
                    window.Dispose();
                }
            }
            finally {
                guard?.Window = null;
                viewId = null;
                Navigation = null;
                Error = null;
            }
        }
        public void Dispose() {
            viewToShow?.Dispose();
            viewToShow = null;
            try {
                DisposeWindow();
            }
            finally {
                guard?.Dispose();
                guard = null;
            }
        }
    }
}
