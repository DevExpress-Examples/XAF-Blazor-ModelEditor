using System.Security;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Localization;
using DevExpress.ExpressApp.ModelEditor.Blazor.Internal;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.SystemModule {
    public abstract class EditModelControllerBase : WindowController {
        public const string EditModelActionId = "EditModel";
        readonly SimpleAction editModelAction;

        protected EditModelControllerBase() {
            TargetWindowType = WindowType.Main;
            editModelAction = new SimpleAction(this, EditModelActionId, PredefinedCategory.Tools) {
                Caption = "Edit Model",
                ImageName = ModelEditorImageNames.EditModel,
                Shortcut = "CtrlShiftF1"
            };
            editModelAction.Execute += EditModelAction_Execute;
        }
        public SimpleAction EditModelAction {
            get { return editModelAction; }
        }
        void EditModelAction_Execute(object? sender, SimpleActionExecuteEventArgs e) {
            EditModel();
        }
        protected virtual void EditModel() {
            EditModel(null);
        }
        public void EditModel(string? focusedNodePath) {
#pragma warning disable XAF0035
            if(SecuritySystem.AllowReloadPermissions) {
#pragma warning restore XAF0035
                Application?.Security?.ReloadPermissions();
            }
            if(Application?.Security is IRequestSecurity security) {
                bool granted = IsModelEditingGrantedAfterReload(security);
                if(IsModelEditorAvailable) {
                    Active.SetItemValue("Security", granted);
                }
                if(!granted) {
                    throw new SecurityException(SystemExceptionLocalizer.GetExceptionMessage(ExceptionId.PermissionIsDenied));
                }
            }
            ShowModelEditor(focusedNodePath);
        }
        protected abstract void ShowModelEditor(string? focusedNodePath);
        protected virtual bool IsModelEditorAvailable { get { return true; } }
        protected virtual bool IsModelEditingGranted(IRequestSecurity security) {
            return security.IsGranted(new ModelOperationPermissionRequest());
        }
        private protected virtual bool IsModelEditingGrantedAfterReload(IRequestSecurity security) {
            return IsModelEditingGranted(security);
        }
        void UpdateActivity() {
            if(IsModelEditorAvailable && Application?.Security is IRequestSecurity security) {
                Active.SetItemValue("Security", IsModelEditingGranted(security));
            }
        }
        protected override void OnWindowChanging(Window? window) {
            base.OnWindowChanging(window);
            UpdateActivity();
        }
    }
}
