using System;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.ModelEditor.Blazor.Internal;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.SystemModule {
    public class BlazorEditUserModelController : ViewController<ListView> {
        public const string EditUserModelActionId = "EditUserModel";
        readonly SimpleAction editUserModelAction;
        public BlazorEditUserModelController() {
            editUserModelAction = new SimpleAction(this, EditUserModelActionId, PredefinedCategory.Edit) {
                Caption = "Edit Model",
                ToolTip = "Edit the application model of the selected user",
                ImageName = ModelEditorImageNames.EditModel,
                SelectionDependencyType = SelectionDependencyType.RequireSingleObject
            };
            editUserModelAction.Execute += EditUserModelAction_Execute;
            TargetViewNesting = Nesting.Root;
        }
        public SimpleAction EditUserModelAction {
            get { return editUserModelAction; }
        }
        protected override void OnViewChanging(View? view) {
            base.OnViewChanging(view);
            BlazorApplication? application = Application as BlazorApplication;
            Type? userType = application?.Security?.UserType;
            TemplateContext context = Frame?.Context ?? TemplateContext.Undefined;
            bool usersList = view != null && view.IsRoot && userType != null && view.ObjectTypeInfo != null && userType.IsAssignableFrom(view.ObjectTypeInfo.Type)
                && context != TemplateContext.PopupWindow && context != TemplateContext.LookupWindow && context != TemplateContext.FindPopupWindow
                && ModelEditorApplicationContext.Of(application) == null;
            Active.SetItemValue("UsersList", usersList);
            if(usersList) {
                ISecurityStrategyBase security = application!.Security;
                Active.SetItemValue("Security", security is IRequestSecurity && security.IsAuthenticated && ModelEditorPermissions.CanEditUsersModels(application, false));
            }
        }
        void EditUserModelAction_Execute(object? sender, SimpleActionExecuteEventArgs e) {
            if(e.SelectedObjects.Count != 1) {
                return;
            }
            string userKey = View.ObjectSpace.GetKeyValueAsString(e.SelectedObjects[0]);
            BlazorApplication application = (BlazorApplication)Application;
            if(!ModelEditorPermissions.CanEditUsersModels(application, true)) {
                throw new System.Security.SecurityException(DevExpress.ExpressApp.Localization.SystemExceptionLocalizer.GetExceptionMessage(DevExpress.ExpressApp.Localization.ExceptionId.PermissionIsDenied));
            }
            BlazorEditModelController.OpenPage(application, null, ModelEditorPageTarget.ForUser(userKey));
        }
    }
}
