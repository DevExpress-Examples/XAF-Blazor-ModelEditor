using System;
using System.ComponentModel;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorApplicationContext {
        readonly BlazorApplication application;

        public ModelEditorApplicationContext(BlazorApplication application, bool canEditModel = false, ModelEditorPageTarget? target = null) {
            this.application = application;
            CanEditModel = canEditModel;
            PageTarget = target ?? ModelEditorPageTarget.OwnDifferences;
            FoundTarget = PageTarget.Kind == ModelEditingTargetKind.OwnDifferences ? ModelEditingTarget.OwnDifferences : null;
        }
        internal BlazorApplication Application { get { return application; } }
        public static ModelEditorApplicationContext? Of(BlazorApplication? application) {
            return ModelEditorApplicationState.Get(application)?.Context;
        }
        public static ModelEditorApplicationContext? CreateForEditorCircuit(BlazorApplication application) {
            IServiceProvider serviceProvider = application.ServiceProvider;
            if(serviceProvider == null || !ModelEditorPageAddress.IsModelEditorCircuit(serviceProvider)) {
                return null;
            }
            ModelEditorBridge.SetModelEditorProjects(application, ModelEditorDesignTime.GetProjects(serviceProvider));
            return new ModelEditorApplicationContext(application, target: ModelEditorPageTarget.FromAddress(ModelEditorPageAddress.GetCircuitAddress(serviceProvider)));
        }
        public ModelEditorPageTarget PageTarget { get; }
        public string? EditedUserName { get; private set; }
        internal ModelEditingTarget? FoundTarget { get; private set; }

        public bool CanEditModel { get; private set; }
        internal string? UnreadableDifferences { get; private set; }
        internal void AskCanEditModel() {
            ModelEditorBridge.SetModelEditingTarget(application, null);
            EditedUserName = null;
            UnreadableDifferences = null;
            ModelEditingTarget? target;
            switch(PageTarget.Kind) {
                case ModelEditingTargetKind.ModuleLayer:
                    target = FindModule();
                    if(target != null && FindModuleReadOnlyFile(target) != null) {
                        target = null;
                    }
                    break;
                case ModelEditingTargetKind.UserDifferences:
                    target = FindUserTarget();
                    break;
                case ModelEditingTargetKind.SharedLayer:
                case ModelEditingTargetKind.ApplicationLayer:
                    target = ModelEditorRoles.IsAdministratorWhenAnswered(application) ? ModelEditorLayers.Get(application).Find(PageTarget.LayerId)?.Target : GetNamedLayer();
                    break;
                default:
                    target = ModelEditingTarget.OwnDifferences;
                    break;
            }
            FoundTarget = target;
            CanEditModel = target != null && ModelEditorPermissions.CanEdit(application, target, false);
            ModelEditorBridge.SetModelEditingTarget(application, CanEditModel ? target : null);
        }
        internal bool RefuseUnreadableTarget() {
            ModelEditingTarget? target = ModelEditorBridge.GetModelEditingTarget(application);
            if(!CanEditModel || target == null) {
                return false;
            }
            UnreadableDifferences = ModelEditorTargetStores.FindUnreadable(application, target);
            if(UnreadableDifferences == null) {
                return false;
            }
            CanEditModel = false;
            ModelEditorBridge.SetModelEditingTarget(application, null);
            return true;
        }
        ModelEditingTarget? GetNamedLayer() {
            return ModelEditingTarget.IsModuleLayerId(PageTarget.LayerId) ? null : ModelEditingTarget.ForLayer(PageTarget.LayerId);
        }
        ModelEditingTarget? FindModule() {
            ModelEditorProjects? projects = ModelEditorProjects.Of(application);
            if(projects == null) {
                return null;
            }
            foreach(ModuleBase module in application.Modules) {
                Type type = module.GetType();
                if(string.Equals(type.Assembly.GetName().Name, PageTarget.ModuleName, StringComparison.OrdinalIgnoreCase) && projects.GetModuleFolder(module) != null) {
                    return ModelEditingTarget.ForModule(type);
                }
            }
            return null;
        }
        string? FindModuleReadOnlyFile(ModelEditingTarget module) {
            return ModelEditorProjects.Of(application)?.CreateModuleStore(application.Modules.FindModule(module.ModuleType))?.FindReadOnlyFile();
        }
        ModelEditingTarget? FindUserTarget() {
            EditedUserName = PageTarget.UserKey;
            if(!ModelEditorPermissions.CanEditUsersModels(application, false)) {
                return null;
            }
            ModelEditingTarget? target = ModelEditorRoles.FindUserTarget(application, PageTarget.UserKey, out string? userName);
            EditedUserName = userName ?? PageTarget.UserKey;
            return target;
        }
        internal string GetRefusal() {
            if(UnreadableDifferences != null) {
                return ModelEditorTexts.FormatTargetDoesNotLoad(UnreadableDifferences);
            }
            if(ModelEditorPermissions.IsOffWithoutSecuritySystem(application)) {
                return ModelEditorTexts.OffWithoutSecuritySystem;
            }
            string? offOption = ModelEditorPermissions.GetOffOption(application, PageTarget.Kind);
            if(offOption != null) {
                return PageTarget.Kind == ModelEditingTargetKind.UserDifferences ? ModelEditorTexts.FormatUserModelEditingOff(EditedUserName ?? PageTarget.UserKey, offOption)
                    : ModelEditorTexts.FormatLayerEditingOff(PageTarget.Kind == ModelEditingTargetKind.ModuleLayer ? PageTarget.ModuleName : PageTarget.LayerId, offOption);
            }
            switch(PageTarget.Kind) {
                case ModelEditingTargetKind.ModuleLayer:
                    ModelEditingTarget? module = FindModule();
                    if(ModelEditorBridge.GetModelEditorProjects(application) != null && module == null) {
                        return ModelEditorTexts.FormatModuleNotFound(PageTarget.ModuleName);
                    }
                    string? moduleReadOnlyFile = module != null ? FindModuleReadOnlyFile(module) : null;
                    return moduleReadOnlyFile != null && ModelEditorPermissions.CanEdit(application, module!, false)
                        ? ModelEditorTexts.FormatLayerFileReadOnly(PageTarget.ModuleName, moduleReadOnlyFile)
                        : ModelEditorTexts.FormatModuleRefused(PageTarget.ModuleName);
                case ModelEditingTargetKind.UserDifferences:
                    return FoundTarget == null && ModelEditorPermissions.CanEditUsersModels(application, false)
                        ? ModelEditorTexts.FormatUserNotFound(PageTarget.UserKey)
                        : ModelEditorTexts.FormatUserModelRefused(EditedUserName ?? PageTarget.UserKey);
                case ModelEditingTargetKind.SharedLayer:
                case ModelEditingTargetKind.ApplicationLayer:
                    if(!ModelEditorRoles.IsAdministratorWhenAnswered(application)) {
                        return ModelEditorTexts.FormatLayerRefused(PageTarget.LayerId);
                    }
                    ModelEditorLayers layers = ModelEditorLayers.Get(application);
                    if(layers.IsOfSeveralStores(PageTarget.LayerId)) {
                        return ModelEditorTexts.FormatLayerOfSeveralStores(PageTarget.LayerId);
                    }
                    string? readOnlyFile = layers.FindReadOnlyFile(PageTarget.LayerId);
                    if(readOnlyFile != null && ModelEditorPermissions.CanEdit(application, ModelEditingTarget.ForLayer(PageTarget.LayerId), false)) {
                        return ModelEditorTexts.FormatLayerFileReadOnly(PageTarget.LayerId, readOnlyFile);
                    }
                    return readOnlyFile == null && layers.Find(PageTarget.LayerId) == null
                        && (layers.CanEditApplicationLayers || !ModelEditingTarget.IsApplicationLayerId(PageTarget.LayerId))
                        ? ModelEditorTexts.FormatLayerNotFound(PageTarget.LayerId)
                        : ModelEditorTexts.FormatLayerRefused(PageTarget.LayerId);
                default:
                    return ModelEditorTexts.NoPermission;
            }
        }
        internal string? GetNotice() {
            ModelEditingTarget target = ModelEditorBridge.GetModelEditingTarget(application);
            switch(target?.Kind) {
                case ModelEditingTargetKind.ModuleLayer:
                    return ModelEditorTexts.FormatModuleLayerNotice(target.ModuleType.Assembly.GetName().Name,
                        ModelEditorProjects.Of(application)!.CreateModuleStore(application.Modules.FindModule(target.ModuleType))!.FileName);
                case ModelEditingTargetKind.UserDifferences:
                    return ModelEditorTexts.FormatUserModelNotice(EditedUserName);
                case ModelEditingTargetKind.SharedLayer:
                case ModelEditingTargetKind.ApplicationLayer:
                    ModelEditorLayer? layer = ModelEditorLayers.Get(application).Find(target.LayerId);
                    if(layer == null) {
                        return null;
                    }
                    if(layer.ProjectFile != null) {
                        return ModelEditorTexts.FormatProjectLayerNotice(layer.ProjectFile);
                    }
                    return layer.IsApplicationLayer ? ModelEditorTexts.FormatApplicationLayerNotice(ModelEditorLayerBox.GetLayerName(layer)) : ModelEditorTexts.FormatSharedLayerNotice(ModelEditorLayerBox.GetLayerName(layer));
                default:
                    return null;
            }
        }
        internal void OnUserDifferencesLoaded(UserModelDifferenceVersions.Holder? versions, long allSavesAtLoad) {
            if(!CanEditModel) {
                Source = null;
                AllSavesAtLoad = 0;
                DifferencesAtLoad = null;
                return;
            }
            Source = ModelEditorModelSource.Create(application);
            if(Source.Target.Kind == ModelEditingTargetKind.UserDifferences) {
                ModelEditorTexts.TakeNoTextOfTheLastLayer(Source.Model);
            }
            AllSavesAtLoad = allSavesAtLoad;
            bool savedMeanwhile = versions != null && versions.AllSaves != allSavesAtLoad;
            DifferencesAtLoad = savedMeanwhile ? null : Source.StoredDifferences;
        }
        public ModelEditorModelSource? Source { get; private set; }
        internal long AllSavesAtLoad { get; private set; }
        public string? DifferencesAtLoad { get; private set; }
    }
}
