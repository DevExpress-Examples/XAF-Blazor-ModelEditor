using System.Collections.Generic;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    internal sealed class ModelEditorLayerBox {
        internal sealed class Item {
            internal Item(ModelEditorLayer layer) {
                Layer = layer;
                Caption = GetLayerCaption(layer);
                Target = ModelEditorPageTarget.ForLayer(layer.IsOwnDifferences ? null : layer.Id);
            }
            public ModelEditorLayer Layer { get; }
            public string Id { get { return Layer.Id; } }
            public string Caption { get; }
            public ModelEditorPageTarget Target { get; }
        }
        readonly List<Item> items = new List<Item>();

        ModelEditorLayerBox(List<ModelEditorLayer> layers) {
            for(int i = layers.Count - 1; i >= 0; i--) {
                items.Add(new Item(layers[i]));
            }
        }
        internal static ModelEditorLayerBox? Create(BlazorApplication application) {
            if(!ModelEditorPermissions.MayEditOtherLayers(application)) {
                return null;
            }
            List<ModelEditorLayer> layers = ModelEditorPermissions.GetEditableLayers(application);
            return layers.Exists(layer => !layer.IsOwnDifferences) ? new ModelEditorLayerBox(layers) : null;
        }
        internal IReadOnlyList<Item> Items { get { return items; } }
        internal Item? OwnLayer { get { return items.Find(item => item.Layer.IsOwnDifferences); } }
        internal Item? Find(string? id) {
            return items.Find(item => item.Id == id);
        }
        internal string? GetConfirmation(string? id) {
            ModelEditorLayer? layer = Find(id)?.Layer;
            return layer != null && layer.IsApplicationLayer ? ModelEditorTexts.FormatApplicationLayerConfirmation(GetLayerName(layer)) : null;
        }
        internal static string GetLayerName(ModelEditorLayer layer) {
            if(layer.IsOwnDifferences) {
                return ModelEditorTexts.UserLayer;
            }
            if(layer.Id == ModelEditorLayer.ApplicationLayerId) {
                return ModelEditorTexts.ApplicationLayer;
            }
            return layer.IsApplicationLayer ? ModelEditingTarget.GetApplicationStoreId(layer.Id) : layer.Id;
        }
        static string GetLayerCaption(ModelEditorLayer layer) {
            string name = GetLayerName(layer);
            return layer.IsApplicationLayer ? ModelEditorTexts.FormatLayerAfterRestart(name) : name;
        }
    }
}
