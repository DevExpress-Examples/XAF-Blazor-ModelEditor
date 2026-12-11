using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorTargetStores {
        internal static string? FindUnreadable(XafApplication application, ModelEditingTarget target) {
            ApplicationModelManager? manager = ((IApplicationModelManagerProvider)application).GetModelManager();
            if(manager == null) {
                return null;
            }
            ModelStoreBase? store = null;
            try {
                foreach(KeyValuePair<string, ModelStoreBase> layer in GetStores(application, target)) {
                    store = layer.Value;
                    manager.CreateLayerByStore(layer.Key, store);
                }
            }
            catch(Exception e) {
                ModelEditorErrors.LogWithoutMessages(e, "The Model Editor did not open the '" + target.LayerId + "' target: its stored differences do not load ("
                    + e.GetType().FullName + ").");
                return Describe(store, target);
            }
            return null;
        }
        static List<KeyValuePair<string, ModelStoreBase>> GetStores(XafApplication application, ModelEditingTarget target) {
            List<KeyValuePair<string, ModelStoreBase>> result = new List<KeyValuePair<string, ModelStoreBase>>();
            switch(target.Kind) {
                case ModelEditingTargetKind.ApplicationLayer:
                    HashSet<ModuleBase> visited = new HashSet<ModuleBase>();
                    foreach(ModuleBase module in application.Modules) {
                        AddModuleStores(application, module, visited, result);
                    }
                    foreach(KeyValuePair<string, ModelStoreBase> item in ModelEditorBridge.GetApplicationDifferenceStoresToEdit(application)) {
                        if(item.Value == null) {
                            continue;
                        }
                        string layerId = ModelEditingTarget.GetApplicationLayerId(item.Key);
                        result.Add(new KeyValuePair<string, ModelStoreBase>(layerId, item.Value));
                        if(layerId == target.LayerId) {
                            break;
                        }
                    }
                    break;
                case ModelEditingTargetKind.ModuleLayer:
                    AddModuleStores(application, application.Modules.FindModule(target.ModuleType), new HashSet<ModuleBase>(), result);
                    break;
                case ModelEditingTargetKind.UserDifferences:
                    ModelDifferenceStore? userStore = ModelEditorStores.GetUserStore(ModelEditorStores.CreateUserStores(application));
                    if(userStore != null) {
                        result.Add(new KeyValuePair<string, ModelStoreBase>(target.LayerId, userStore));
                    }
                    break;
            }
            return result;
        }
        static void AddModuleStores(XafApplication application, ModuleBase? module, HashSet<ModuleBase> visited, List<KeyValuePair<string, ModelStoreBase>> stores) {
            if(module == null || !visited.Add(module)) {
                return;
            }
            foreach(Type requiredType in module.RequiredModuleTypes) {
                AddModuleStores(application, application.Modules.FindModule(requiredType), visited, stores);
            }
            ProjectModelStore? store = ModelEditorProjects.Of(application)?.CreateModuleStore(module);
            if(store != null) {
                stores.Add(new KeyValuePair<string, ModelStoreBase>(ModelEditingTarget.GetModuleLayerId(module.GetType()), store));
            }
        }
        static string Describe(ModelStoreBase? store, ModelEditingTarget target) {
            if(store is FileModelStore fileStore) {
                string file = FindUnreadableFile(ModelEditorBridge.GetDifferenceFiles(fileStore)) ?? fileStore.Name;
                return store is ProjectModelStore ? file : Path.GetFileName(file);
            }
            return target.Kind == ModelEditingTargetKind.UserDifferences ? ModelEditorTexts.TheUsersStoredDifferences : ModelEditorTexts.TheLayersFiles;
        }
        static string? FindUnreadableFile(List<string> files) {
            foreach(string file in files) {
                if(!File.Exists(file)) {
                    continue;
                }
                try {
                    using XmlReader reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
                    while(reader.Read()) {
                    }
                }
                catch(Exception e) when(e is XmlException or IOException or UnauthorizedAccessException) {
                    return file;
                }
            }
            return null;
        }
    }
}
