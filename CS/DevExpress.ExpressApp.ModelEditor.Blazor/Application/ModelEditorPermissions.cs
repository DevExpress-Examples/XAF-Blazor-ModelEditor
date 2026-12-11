using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.ModelEditor.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    internal static class ModelEditorPermissions {
        internal static bool CanEdit(BlazorApplication application, ModelEditingTarget target, bool reloadPermissions) {
            return !IsOffWithoutSecuritySystem(application) && GetOffOption(application, target.Kind) == null
                && ModelEditorRoles.GrantsEditing(application, target, reloadPermissions);
        }
        internal static List<ModelEditorLayer> GetEditableLayers(BlazorApplication application) {
            List<ModelEditorLayer> result = new List<ModelEditorLayer>();
            foreach(ModelEditorLayer layer in ModelEditorLayers.Get(application).All) {
                if(CanEdit(application, layer.Target, false)) {
                    result.Add(layer);
                }
            }
            return result;
        }
        internal static bool MayEditOtherLayers(BlazorApplication application) {
            return (GetOffOption(application, ModelEditingTargetKind.SharedLayer) == null || GetOffOption(application, ModelEditingTargetKind.ApplicationLayer) == null)
                && ModelEditorRoles.IsAdministratorWhenAnswered(application);
        }
        internal static bool CanEditUsersModels(BlazorApplication application, bool reloadPermissions) {
            return GetOffOption(application, ModelEditingTargetKind.UserDifferences) == null && ModelEditorRoles.GrantsEditingUsersModels(application, reloadPermissions);
        }
        internal static bool IsOffWithoutSecuritySystem(BlazorApplication application) {
            if(ModelEditorRoles.HasSecuritySystem(application)) {
                return false;
            }
            IServiceProvider services = application.ServiceProvider;
            if(services?.GetService<IOptions<ModelEditorOptions>>()?.Value.EnableWithoutSecuritySystem == true) {
                return false;
            }
            return !ModelEditorDesignTime.IsOn(application);
        }
        internal static string? GetOffOption(BlazorApplication application, ModelEditingTargetKind kind) {
            if(kind == ModelEditingTargetKind.OwnDifferences) {
                return null;
            }
            ModelEditorOptions? options = application.ServiceProvider?.GetService<IOptions<ModelEditorOptions>>()?.Value;
            if(kind == ModelEditingTargetKind.UserDifferences) {
                return options?.EnableUserModelEditing == false ? nameof(ModelEditorOptions.EnableUserModelEditing) : null;
            }
            if(kind == ModelEditingTargetKind.SharedLayer) {
                return options?.EnableSharedModelEditing == false ? nameof(ModelEditorOptions.EnableSharedModelEditing) : null;
            }
            return (options?.EnableApplicationModelEditing ?? ModelEditorDesignTime.IsOn(application)) ? null : nameof(ModelEditorOptions.EnableApplicationModelEditing);
        }
        internal static void EnsureCanEdit(BlazorApplication application, bool reloadPermissions) {
            EnsureCanEdit(application, ModelEditorBridge.GetModelEditingTarget(application) ?? ModelEditingTarget.OwnDifferences, reloadPermissions);
        }
        internal static void EnsureCanEdit(BlazorApplication application, ModelEditingTarget target, bool reloadPermissions) {
            if(!IsSameTarget(ModelEditorBridge.GetModelEditingTarget(application) ?? ModelEditingTarget.OwnDifferences, target) || !CanEdit(application, target, reloadPermissions)) {
                throw new UserFriendlyException(ModelEditorApplicationContext.Of(application)?.GetRefusal() ?? ModelEditorTexts.NoPermission);
            }
        }
        static bool IsSameTarget(ModelEditingTarget current, ModelEditingTarget target) {
            return current.Kind == target.Kind && current.LayerId == target.LayerId && Equals(current.UserId, target.UserId) && current.ModuleType == target.ModuleType;
        }
        internal static void EnsureCanMergeInto(BlazorApplication application, ModelEditorMergeTarget target) {
            if(!CanEdit(application, ModelEditingTarget.ForModule(target.ModuleType), true)) {
                throw new UserFriendlyException(ModelEditorTexts.FormatModuleRefused(target.ModuleName));
            }
        }
    }
}
