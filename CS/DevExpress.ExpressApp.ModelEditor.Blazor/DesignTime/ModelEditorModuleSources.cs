using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.AmbientContext;
using DevExpress.ExpressApp.Core;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.NodeGenerators;
using DevExpress.ExpressApp.ModelEditor.Internal;
using Microsoft.Extensions.DependencyInjection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorModuleSources {
        public static ModelEditorModelSource Create(XafApplication application, Type moduleType) {
            ArgumentNullException.ThrowIfNull(application);
            ArgumentNullException.ThrowIfNull(moduleType);
            ModelEditorProjects? projects = ModelEditorProjects.Of(application);
            if(projects == null) {
                throw CreateNotInSolutionException(moduleType);
            }
            ModuleBase module = ModuleFactory.WithEmptyDiffs.CreateModule(moduleType);
            ProjectModelStore? store = projects.CreateModuleStore(module);
            if(store == null) {
                throw CreateNotInSolutionException(moduleType);
            }
            ApplicationModelManager manager = CreateModelManager(application, module, projects, store, out ApplicationModulesManager modulesManager);
            ModelEditingTarget target = ModelEditingTarget.ForModule(moduleType);
            string storedDifferences = ModelEditorModelSource.ReadStoredDifferences(manager, target.LayerId, store);
            ModelApplicationBase model = ModelEditorBridge.CreateLiveModelApplication(manager, new ModelApplicationBase[] { manager.CreateLayerByStore(target.LayerId, store) });
            return new ModelEditorModelSource(manager, store, target, storedDifferences, model, modulesManager);
        }
        static InvalidOperationException CreateNotInSolutionException(Type moduleType) {
            return new InvalidOperationException($"The '{moduleType.FullName}' module is no module of the application's solution.");
        }
        static ApplicationModelManager CreateModelManager(XafApplication application, ModuleBase module, ModelEditorProjects projects, ModelStoreBase store, out ApplicationModulesManager modulesManager) {
            ApplicationModulesManager modules = new ApplicationModulesManager(new ControllersManager(), string.Empty);
            ModelEditorBridge.UseOwnTypesCache(modules);
            if(application.Security?.GetBusinessClasses() != null) {
                modules.Security = application.Security;
            }
            foreach(Type requiredModuleType in module.RequiredModuleTypes) {
                modules.AddModule(requiredModuleType);
            }
            modules.AddModule(module);
            ValueManagerContext.RunIsolated(() => modules.Load(application.TypesInfo, false));
            modulesManager = modules;
            ModelNodeGenerationRegistry registry = application.ServiceProvider?.GetService<ModelNodeGenerationRegistry>()
                ?? new ModelNodeGenerationRegistry(application.TypesInfo, new ModelNodeGenerationParameters() { UseNodeFiltering = false });
            ApplicationModelManager manager = new ApplicationModelManager(null, true, registry);
            ModelEditorBridge.SetActivatesProcessResources(manager, false);
            manager.NeedCollectCustomMembersFromModel = false;
            ModelEditorBridge.SetModuleStores(manager, item => item == module ? null : projects.CreateModuleStore(item));
            List<string> aspects = ModelEditorBridge.GetModelEditorAspects(application, store);
            manager.Setup(application.TypesInfo, modulesManager.DomainComponents, modulesManager.Modules, modulesManager.ControllersManager.Controllers, Type.EmptyTypes, aspects, null, null);
            return manager;
        }
    }
}
