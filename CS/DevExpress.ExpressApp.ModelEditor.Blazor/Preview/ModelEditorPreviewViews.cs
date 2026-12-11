using System;
using System.ComponentModel;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.Utils;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorPreviewViews {
        public static View? CreateView(XafApplication application, string viewId, out IObjectSpace? objectSpace) {
            objectSpace = null;
            IModelView? model = viewId != null ? application.Model.Views[viewId] : null;
            if(model is IModelObjectView objectView && objectView.ModelClass != null && (model is IModelDetailView or IModelListView)) {
                Type type = objectView.ModelClass.TypeInfo.Type;
                objectSpace = application.CreateObjectSpace(type);
                try {
                    if(model is IModelDetailView && application.Security is IRequestSecurity security
                        && !SecuritySystem.IsGranted(security, new PermissionRequest(objectSpace, type, SecurityOperations.Create))) {
                        throw new UserFriendlyException(ModelEditorTexts.ViewAccessDenied);
                    }
                    return model is IModelListView listView
                        ? application.CreateListView(listView, application.CreateCollectionSource(objectSpace, type, viewId), true)
                        : application.CreateDetailView(objectSpace, viewId, true, objectSpace.CreateObject(type));
                }
                catch {
                    objectSpace.Dispose();
                    objectSpace = null;
                    throw;
                }
            }
            return null;
        }
        internal static Window? CreatePreviewWindow(BlazorApplication application, string viewId, ModelEditorPreviewGuard guard) {
            View? view = CreateView(application, viewId, out IObjectSpace? objectSpace);
            if(view == null) {
                objectSpace?.Dispose();
                return null;
            }
            try {
                EnsureCanShow(application, view);
            }
            catch {
                view.Dispose();
                objectSpace?.Dispose();
                throw;
            }
            return CreatePreviewWindow(application, view, guard);
        }
        internal static void EnsureCanShow(BlazorApplication application, View view) {
            EnsureMainWindow(application);
            ModelEditorBlazorBridge.EnsureCanShow(application, view);
        }
        internal static void EnsureMainWindow(BlazorApplication application) {
            if(application.MainWindow == null) {
                application.CreateMainWindow();
            }
        }
        internal static void SaveGridSettings(ListView view, ModelNode model) {
            const string pageIndex = nameof(DevExpress.ExpressApp.Blazor.SystemModule.IModelListViewBlazor.PageIndex);
            bool stored = model.IsValueModified(pageIndex);
            object? page = stored ? model.GetValue(pageIndex) : null;
            view.Editor.SaveModel();
            if(stored) {
                if(!Equals(model.GetValue(pageIndex), page)) {
                    model.SetValue(pageIndex, page);
                }
            }
            else if(model.IsValueModified(pageIndex)) {
                model.ClearValue(pageIndex);
            }
        }
        internal static Window CreatePreviewWindow(BlazorApplication application, View view, ModelEditorPreviewGuard guard) {
            guard.Guard(view.ObjectSpace);
            try {
                return ModelEditorBlazorBridge.CreatePreviewWindow(application, view);
            }
            catch {
                view.Dispose();
                throw;
            }
        }
    }
}
