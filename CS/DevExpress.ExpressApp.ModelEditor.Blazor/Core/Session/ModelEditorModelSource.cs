using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorModelSource {
        readonly ApplicationModelManager manager;

        internal ModelEditorModelSource(ApplicationModelManager manager, ModelDifferenceStore? store, ModelEditingTarget target, string storedDifferences, ModelApplicationBase model, ApplicationModulesManager? modulesManager = null) {
            this.manager = manager;
            ModulesManager = modulesManager;
            Store = store;
            Target = target;
            StoredDifferences = storedDifferences;
            Model = model;
        }
        public static ModelEditorModelSource Create(XafApplication application) {
            ArgumentNullException.ThrowIfNull(application);
            if(!ModelEditorBridge.IsEditingModel(application)) {
                throw new InvalidOperationException("The Model Editor edits the model of an application that edits its model (XafApplication.IsEditingModel).");
            }
            ModelEditingTarget target = ModelEditorBridge.GetModelEditingTarget(application) ?? ModelEditingTarget.OwnDifferences;
            if(target.Kind == ModelEditingTargetKind.ModuleLayer) {
                return ModelEditorModuleSources.Create(application, target.ModuleType);
            }
            ApplicationModelManager manager = ((IApplicationModelManagerProvider)application).GetModelManager() ?? throw new InvalidOperationException("The application must be set up.");
            ModelDifferenceStore? store = FindStore(application, target);
            string storedDifferences = ReadStoredDifferences(manager, target.LayerId, store);
            return new ModelEditorModelSource(manager, store, target, storedDifferences, (ModelApplicationBase)application.Model);
        }
        static ModelDifferenceStore? FindStore(XafApplication application, ModelEditingTarget target) {
            if(target.Kind == ModelEditingTargetKind.ApplicationLayer) {
                if(!ModelEditorLayers.Get(application).CanEditApplicationLayers) {
                    return null;
                }
                return Find(ModelEditorStores.GetApplicationStores(application), target.LayerId);
            }
            CreateCustomModelDifferenceStoreEventArgs args = ModelEditorStores.CreateUserStores(application);
            return target.Kind == ModelEditingTargetKind.SharedLayer ? Find(ModelEditorStores.GetSharedStores(args), target.LayerId) : ModelEditorStores.GetUserStore(args);
        }
        static ModelDifferenceStore? Find(IEnumerable<KeyValuePair<string, ModelDifferenceStore>> layers, string layerId) {
            foreach(KeyValuePair<string, ModelDifferenceStore> layer in layers) {
                if(layer.Key == layerId) {
                    return layer.Value;
                }
            }
            return null;
        }
        public ModelApplicationBase Model { get; }
        public ModelDifferenceStore? Store { get; }
        public ModelEditingTarget Target { get; }
        public string LayerId { get { return Target.LayerId; } }
        internal ApplicationModelManager Manager { get { return manager; } }
        internal ApplicationModulesManager? ModulesManager { get; }
        public string StoredDifferences { get; }
        public string ReadStoredDifferences() {
            return ReadStoredDifferences(manager, LayerId, Store);
        }
        internal static string ReadStoredDifferences(ApplicationModelManager manager, string layerId, ModelDifferenceStore? store) {
            if(store == null) {
                return string.Empty;
            }
            return WriteDifferences(manager.CreateLayerByStore(layerId, store));
        }
        static string WriteDifferences(ModelApplicationBase layer) {
            List<KeyValuePair<string, string>> aspects = ModelEditorAspects.WriteByAspect(layer, layer);
            aspects.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
            StringBuilder result = new StringBuilder();
            foreach(KeyValuePair<string, string> aspect in aspects) {
                result.Append(aspect.Key).Append('\n').Append(aspect.Value).Append('\n');
            }
            return result.ToString();
        }
        public bool CanEdit {
            get { return Store != null && Model.LastLayer?.Id == LayerId; }
        }
    }
}
