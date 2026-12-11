using System;
using System.ComponentModel;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.Security;
using Microsoft.Extensions.DependencyInjection;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorRoles {
        public static bool HasSecuritySystem(XafApplication application) {
            ArgumentNullException.ThrowIfNull(application);
            return ModelEditorBridge.HasSecuritySystem(application);
        }
        static bool IsGranted(XafApplication application, IPermissionRequest request, bool reloadPermissions) {
            ArgumentNullException.ThrowIfNull(application);
            ISecurityStrategyBase security = application.Security;
            if(security == null) {
                return true;
            }
#pragma warning disable XAF0035
            if(reloadPermissions && SecuritySystem.AllowReloadPermissions) {
#pragma warning restore XAF0035
                security.ReloadPermissions();
                if(security.IsAuthenticated && security is SecurityStrategy strategy && strategy.UserType != null) {
                    using IObjectSpace? objectSpace = CreateNonsecuredObjectSpace(application, strategy.UserType);
                    if(objectSpace != null) {
                        return IsActiveUser(objectSpace, strategy.UserType, strategy.UserId)
                            && strategy.CreateSelectDataSecurity(objectSpace).IsGranted(request)
                            && SecuritySystem.IsGranted(strategy, request);
                    }
                }
            }
            return security.IsAuthenticated && SecuritySystem.IsGranted(security as IRequestSecurity, request);
        }
        static bool IsActiveUser(IObjectSpace objectSpace, Type userType, object? userId) {
            object? user = userId != null ? objectSpace.GetObjectByKey(userType, userId) : null;
            return user != null && !objectSpace.IsDeletedObject(user) && (user is not ISecurityUser securityUser || securityUser.IsActive);
        }
        static IObjectSpace? CreateNonsecuredObjectSpace(XafApplication application, Type userType) {
            IObjectSpace? result = application.ServiceProvider?.GetService<INonSecuredObjectSpaceFactory>()?.CreateNonSecuredObjectSpace(userType);
            if(result == null && application.GetObjectSpaceProvider(userType) is INonsecuredObjectSpaceProvider provider) {
                result = provider.CreateNonsecuredObjectSpace();
            }
            return result;
        }
        public static bool IsAdministrator(XafApplication application, bool reloadPermissions) {
            return IsGranted(application, new AdministrativePermissionRequest(), reloadPermissions);
        }
        internal static bool IsAdministratorWhenAnswered(XafApplication application) {
            try {
                return IsAdministrator(application, false);
            }
            catch(Exception e) {
                ModelEditorErrors.LogWithoutMessages(e, "The security system did not answer the Model Editor's AdministrativePermissionRequest (" + e.GetType().FullName + "): the user is taken for no administrator of the editor.");
                return false;
            }
        }
        static bool IsAdministratorAsked(XafApplication application, bool reloadPermissions) {
            return reloadPermissions ? IsAdministrator(application, true) : IsAdministratorWhenAnswered(application);
        }
        public static bool GrantsEditing(XafApplication application, ModelEditingTarget target, bool reloadPermissions) {
            ArgumentNullException.ThrowIfNull(target);
            if(target.Kind == ModelEditingTargetKind.OwnDifferences) {
                return IsGranted(application, new ModelOperationPermissionRequest(), reloadPermissions);
            }
            if(target.Kind is ModelEditingTargetKind.ApplicationLayer or ModelEditingTargetKind.ModuleLayer
                && !ModelEditorLayers.AreApplicationLayersEditable(application)) {
                return false;
            }
            if(!IsAdministratorAsked(application, reloadPermissions)) {
                return false;
            }
            return target.Kind != ModelEditingTargetKind.SharedLayer || ModelEditorLayers.Get(application).Find(target.LayerId) != null;
        }
        public static ModelEditingTarget? FindUserTarget(XafApplication application, string? userKey, out string? userName) {
            ArgumentNullException.ThrowIfNull(application);
            userName = null;
            Type? userType = application.Security?.UserType;
            if(userType == null || string.IsNullOrEmpty(userKey)) {
                return null;
            }
            using IObjectSpace objectSpace = application.CreateObjectSpace(userType);
            object user;
            try {
                user = objectSpace.GetObjectByKey(userType, objectSpace.GetObjectKey(userType, userKey));
            }
            catch(Exception e) when(e is FormatException or InvalidCastException or OverflowException or ArgumentException) {
                return null;
            }
            if(user == null) {
                return null;
            }
            userName = (user as ISecurityUser)?.UserName;
            return ModelEditingTarget.ForUser(objectSpace.GetKeyValue(user));
        }
        public static bool GrantsEditingUsersModels(XafApplication application, bool reloadPermissions) {
            return IsAdministratorAsked(application, reloadPermissions) && ModelEditorLayers.Get(application).KeepsEachUsersDifferences;
        }
    }
}
