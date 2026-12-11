using System;
using System.Collections.Generic;
using System.IO;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorStores {
        internal static IEnumerable<KeyValuePair<string, ModelDifferenceStore>> GetApplicationStores(XafApplication application) {
            foreach(KeyValuePair<string, ModelStoreBase> item in ModelEditorBridge.GetApplicationDifferenceStoresToEdit(application)) {
                if(item.Value is ModelDifferenceStore store && !store.ReadOnly) {
                    yield return new KeyValuePair<string, ModelDifferenceStore>(ModelEditingTarget.GetApplicationLayerId(item.Key), store);
                }
            }
        }
        internal static CreateCustomModelDifferenceStoreEventArgs CreateUserStores(XafApplication application) {
            CreateCustomModelDifferenceStoreEventArgs args = new CreateCustomModelDifferenceStoreEventArgs();
            ModelEditorBridge.CreateUserModelDifferenceStore(application, args);
            ReleaseOtherUser(application, args);
            return args;
        }
        internal static void ReleaseOtherUser(XafApplication application, CreateCustomModelDifferenceStoreEventArgs args) {
            if(args.Store is IUsersModelDifferenceStore store && !(ModelEditorBridge.IsEditingModel(application)
                && ModelEditorBridge.GetModelEditingTarget(application)?.Kind == ModelEditingTargetKind.UserDifferences)) {
                store.SetUser(null);
            }
        }
        internal static ModelDifferenceStore? GetUserStore(CreateCustomModelDifferenceStoreEventArgs args) {
            return args.Store != null && !args.Store.ReadOnly ? args.Store : null;
        }
        internal static HashSet<string> GetApplicationLayerIdsOfSeveralStores(XafApplication application) {
            return GetIdsOfSeveralStores(ModelEditorBridge.GetApplicationDifferenceStoresToEdit(application), ModelEditingTarget.GetApplicationLayerId);
        }
        internal static HashSet<string> GetSharedLayerIdsOfSeveralStores(CreateCustomModelDifferenceStoreEventArgs args) {
            return GetIdsOfSeveralStores(ModelEditorBridge.GetExtraDifferenceStores(args), id => id);
        }
        static HashSet<string> GetIdsOfSeveralStores(IEnumerable<KeyValuePair<string, ModelStoreBase>> stores, Func<string, string> getLayerId) {
            HashSet<string> found = new HashSet<string>();
            HashSet<string> result = new HashSet<string>();
            foreach(KeyValuePair<string, ModelStoreBase> item in stores) {
                if(item.Value is ModelDifferenceStore) {
                    string layerId = getLayerId(item.Key);
                    if(!string.IsNullOrEmpty(layerId) && !found.Add(layerId)) {
                        result.Add(layerId);
                    }
                }
            }
            return result;
        }
        internal static string? FindReadOnlyFile(IEnumerable<string> files) {
            foreach(string file in files) {
                if(File.Exists(file) && (File.GetAttributes(file) & FileAttributes.ReadOnly) != 0) {
                    return file;
                }
            }
            return null;
        }
        internal static IEnumerable<KeyValuePair<string, ModelDifferenceStore>> GetSharedStores(CreateCustomModelDifferenceStoreEventArgs args) {
            foreach(KeyValuePair<string, ModelStoreBase> item in ModelEditorBridge.GetExtraDifferenceStores(args)) {
                if(item.Value is ModelDifferenceStore store && !store.ReadOnly && !string.IsNullOrEmpty(item.Key) && item.Key != ModelEditorBridge.UserDifferencesLayerId) {
                    yield return new KeyValuePair<string, ModelDifferenceStore>(item.Key, store);
                }
            }
        }
    }
}
