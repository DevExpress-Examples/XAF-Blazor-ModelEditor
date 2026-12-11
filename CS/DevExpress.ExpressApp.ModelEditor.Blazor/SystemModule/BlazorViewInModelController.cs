using DevExpress.ExpressApp.Blazor;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.SystemModule {
    public class BlazorViewInModelController : ViewInModelControllerBase {
        BlazorWindow? activeWindow;

        void MainWindow_ActiveMdiWindowChanged(object? sender, ActiveMdiWindowChangedEventArgs e) {
            SetActiveWindow(e.ActiveWindow);
        }
        void SetActiveWindow(BlazorWindow? window) {
            activeWindow?.ViewChanged -= ActiveWindow_ViewChanged;
            activeWindow = window;
            activeWindow?.ViewChanged += ActiveWindow_ViewChanged;
            UpdateActionContent(activeWindow?.View);
        }
        void ActiveWindow_ViewChanged(object? sender, ViewChangedEventArgs e) {
            UpdateActionContent(activeWindow?.View);
        }
        protected override void SubscribeToWindow() {
            base.SubscribeToWindow();
            if(Window is BlazorWindow mainWindow && ((BlazorApplication)Application).IsTabbedMdi()) {
                mainWindow.ActiveMdiWindowChanged += MainWindow_ActiveMdiWindowChanged;
                SetActiveWindow(mainWindow.ActiveWindow);
            }
        }
        protected override void UnsubscribeFromWindow() {
            if(Window is BlazorWindow mainWindow) {
                mainWindow.ActiveMdiWindowChanged -= MainWindow_ActiveMdiWindowChanged;
            }
            SetActiveWindow(null);
            base.UnsubscribeFromWindow();
        }
    }
}
