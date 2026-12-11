using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.MultiTenancy;
using Microsoft.Extensions.DependencyInjection;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorLayers {
        readonly List<ModelEditorLayer> layers;
        readonly Dictionary<string, string> readOnlyFiles;
        readonly HashSet<string> idsOfSeveralStores;

        ModelEditorLayers(List<ModelEditorLayer> layers, Dictionary<string, string> readOnlyFiles, HashSet<string> idsOfSeveralStores, bool keepsEachUsersDifferences, bool canEditApplicationLayers) {
            this.layers = layers;
            this.readOnlyFiles = readOnlyFiles;
            this.idsOfSeveralStores = idsOfSeveralStores;
            KeepsEachUsersDifferences = keepsEachUsersDifferences;
            CanEditApplicationLayers = canEditApplicationLayers;
        }
        sealed class Cache {
            public UserStoresInfo? UserStoresAtLoad;
            public ModelEditorLayers? Layers;
        }
        static readonly ConditionalWeakTable<XafApplication, Cache> caches = new ConditionalWeakTable<XafApplication, Cache>();
        public static ModelEditorLayers Get(XafApplication application) {
            ArgumentNullException.ThrowIfNull(application);
            Cache cache = caches.GetOrCreateValue(application);
            return cache.Layers ??= Create(application, cache.UserStoresAtLoad);
        }
        public static void OnUserDifferencesLoading(object? sender, CreateCustomModelDifferenceStoreEventArgs e) {
            ModelEditorStores.ReleaseOtherUser((XafApplication)sender!, e);
            Cache cache = caches.GetOrCreateValue((XafApplication)sender!);
            cache.UserStoresAtLoad = UserStoresInfo.Describe(e);
            cache.Layers = null;
        }
        public static void Reset(XafApplication application) {
            if(caches.TryGetValue(application, out Cache? cache)) {
                cache.Layers = null;
            }
        }
        internal static bool AreApplicationLayersEditable(XafApplication application) {
            return !IsOfTenant(application) && (ModelEditorRoles.HasSecuritySystem(application) || ModelEditorDesignTime.IsOn(application));
        }
        static bool IsOfTenant(XafApplication application) {
            return application.ServiceProvider?.GetService<ITenantProvider>()?.TenantId != null;
        }
        static ModelEditorLayers Create(XafApplication application, UserStoresInfo? userStores) {
            bool ofTenant = IsOfTenant(application);
            bool canEditApplicationLayers = AreApplicationLayersEditable(application);
            List<ModelEditorLayer> result = new List<ModelEditorLayer>();
            Dictionary<string, string> readOnlyFiles = new Dictionary<string, string>();
            HashSet<string> idsOfSeveralStores = new HashSet<string>();
            if(canEditApplicationLayers) {
                HashSet<string> applicationIdsOfSeveralStores = ModelEditorStores.GetApplicationLayerIdsOfSeveralStores(application);
                foreach(KeyValuePair<string, ModelDifferenceStore> layer in ModelEditorStores.GetApplicationStores(application)) {
                    if(applicationIdsOfSeveralStores.Contains(layer.Key)) {
                        LogSeveralStores(layer.Key);
                        idsOfSeveralStores.Add(layer.Key);
                        continue;
                    }
                    string? readOnlyFile = FindReadOnlyFile(layer.Value);
                    if(readOnlyFile == null) {
                        result.Add(new ModelEditorLayer(layer.Key, (layer.Value as ProjectModelStore)?.FileName));
                    }
                    else {
                        readOnlyFiles[layer.Key] = readOnlyFile;
                    }
                }
            }
            userStores ??= UserStoresInfo.Describe(ModelEditorStores.CreateUserStores(application));
            idsOfSeveralStores.UnionWith(userStores.IdsOfSeveralStores);
            foreach(string layerId in userStores.LayerIds) {
                if(ofTenant && !userStores.DatabaseLayerIds.Contains(layerId)) {
                    Tracing.Tracer.LogText("The Model Editor does not list the '{0}' layer for every user to a user of a tenant: its store is not a ModelDifferenceDbStore, which keeps it in the tenant's database.", layerId);
                    continue;
                }
                result.Add(new ModelEditorLayer(layerId));
            }
            if(userStores.HasStore) {
                result.Add(new ModelEditorLayer(ModelEditorBridge.UserDifferencesLayerId));
            }
            return new ModelEditorLayers(result, readOnlyFiles, idsOfSeveralStores, userStores.KeepsEachUsersDifferences, canEditApplicationLayers);
        }
        static void LogSeveralStores(string layerId) {
            Tracing.Tracer.LogWarning("The Model Editor does not list the '{0}' layer: more than one store of the application loads differences under that id, and the load of the layer, its save and the tenant rule could each take another one.", layerId);
        }
        static string? FindReadOnlyFile(ModelDifferenceStore store) {
            if(store is ProjectModelStore projectStore) {
                return projectStore.FindReadOnlyFile();
            }
            return store is FileModelStore fileStore ? ModelEditorStores.FindReadOnlyFile(ModelEditorBridge.GetDifferenceFiles(fileStore)) : null;
        }
        public string? FindReadOnlyFile(string? layerId) {
            return layerId != null && readOnlyFiles.TryGetValue(layerId, out string? file) ? file : null;
        }
        internal bool IsOfSeveralStores(string? layerId) {
            return layerId != null && idsOfSeveralStores.Contains(layerId);
        }
        public IReadOnlyList<ModelEditorLayer> All { get { return layers; } }
        public ModelEditorLayer? Find(string? id) {
            return layers.Find(layer => layer.Id == id);
        }
        public bool KeepsEachUsersDifferences { get; }
        public bool CanEditApplicationLayers { get; }

        internal sealed class UserStoresInfo {
            UserStoresInfo(List<string> layerIds, HashSet<string> databaseLayerIds, List<string> idsOfSeveralStores, bool hasStore, bool keepsEachUsersDifferences) {
                LayerIds = layerIds;
                IdsOfSeveralStores = idsOfSeveralStores;
                DatabaseLayerIds = databaseLayerIds;
                HasStore = hasStore;
                KeepsEachUsersDifferences = keepsEachUsersDifferences;
            }
            internal static UserStoresInfo Describe(CreateCustomModelDifferenceStoreEventArgs args) {
                List<string> layerIds = new List<string>();
                HashSet<string> databaseLayerIds = new HashSet<string>();
                List<string> severalStoresLayerIds = new List<string>();
                HashSet<string> idsOfSeveralStores = ModelEditorStores.GetSharedLayerIdsOfSeveralStores(args);
                foreach(KeyValuePair<string, ModelDifferenceStore> layer in ModelEditorStores.GetSharedStores(args)) {
                    if(ModelEditingTarget.IsApplicationLayerId(layer.Key) || ModelEditingTarget.IsModuleLayerId(layer.Key)) {
                        Tracing.Tracer.LogWarning("The Model Editor does not list the '{0}' layer for every user: the id is the one of a layer of the application's own or of a module's.", layer.Key);
                    }
                    else if(idsOfSeveralStores.Contains(layer.Key)) {
                        LogSeveralStores(layer.Key);
                        severalStoresLayerIds.Add(layer.Key);
                    }
                    else {
                        layerIds.Add(layer.Key);
                        if(layer.Value is ModelDifferenceDbStore) {
                            databaseLayerIds.Add(layer.Key);
                        }
                    }
                }
                ModelDifferenceStore? userStore = ModelEditorStores.GetUserStore(args);
                bool keepsEachUsersDifferences = userStore is IUsersModelDifferenceStore usersStore && usersStore.KeepsEachUsersDifferences;
                return new UserStoresInfo(layerIds, databaseLayerIds, severalStoresLayerIds, userStore != null, keepsEachUsersDifferences);
            }
            internal List<string> LayerIds { get; }
            internal List<string> IdsOfSeveralStores { get; }
            internal HashSet<string> DatabaseLayerIds { get; }
            internal bool HasStore { get; }
            internal bool KeepsEachUsersDifferences { get; }
        }
    }
}
