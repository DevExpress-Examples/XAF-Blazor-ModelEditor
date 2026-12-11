using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Templates;
using DevExpress.ExpressApp.Blazor.Templates.Navigation.ActionControls;
using DevExpress.ExpressApp.SystemModule;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorPreviewNavigation {
        readonly BlazorApplication application;
        ShowNavigationItemActionControl? control;
        RenderFragment? content;
        ModelEditorModelVersion? itemsVersion;
        bool refreshItems;
        internal ModelEditorPreviewNavigation(BlazorApplication application) {
            this.application = application;
        }
        internal object? Key { get; private set; }
        internal void MarkItemsOutdated() {
            refreshItems = true;
        }
        internal void ForgetContent() {
            content = null;
        }
        internal RenderFragment? GetContent(ModelEditorModelVersion version) {
            bool recreateItems = control == null || refreshItems || version != itemsVersion;
            ShowNavigationItemActionControl? found = GetApplicationNavigation(recreateItems);
            refreshItems = false;
            if(found != control || content == null) {
                control = found;
                content = found?.GetComponentContent();
                Key = new object();
            }
            itemsVersion = version;
            return content;
        }
        ShowNavigationItemActionControl? GetApplicationNavigation(bool recreateItems) {
            ModelEditorPreviewViews.EnsureMainWindow(application);
            Window mainWindow = application.MainWindow!;
            mainWindow.CreateTemplate();
            if(recreateItems) {
                mainWindow.GetController<ShowNavigationItemController>()?.RecreateNavigationItems();
            }
            return (mainWindow.Template as ApplicationWindowTemplateBase)?.ShowNavigationItemActionControl;
        }
    }
}
