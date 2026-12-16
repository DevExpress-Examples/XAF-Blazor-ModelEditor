using System.Collections.Generic;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    internal sealed class ModelEditorLayerBox {
        internal sealed class Item {
            internal Item(ModelEditorLayer layer, string? userName) {
                Layer = layer;
                Caption = GetLayerCaption(layer, userName);
                ToolTip = GetLayerToolTip(layer);
                Target = ModelEditorPageTarget.ForLayer(layer.IsOwnDifferences ? null : layer.Id);
            }
            public ModelEditorLayer Layer { get; }
            public string Id { get { return Layer.Id; } }
            public string Caption { get; }
            public string ToolTip { get; }
            public ModelEditorPageTarget Target { get; }
        }
        readonly List<Item> items = new List<Item>();

        ModelEditorLayerBox(List<ModelEditorLayer> layers, string? userName) {
            for(int i = layers.Count - 1; i >= 0; i--) {
                items.Add(new Item(layers[i], userName));
            }
        }
        internal static ModelEditorLayerBox? Create(BlazorApplication application) {
            if(!ModelEditorPermissions.MayEditOtherLayers(application)) {
                return null;
            }
            List<ModelEditorLayer> layers = ModelEditorPermissions.GetEditableLayers(application);
            return layers.Exists(layer => !layer.IsOwnDifferences) ? new ModelEditorLayerBox(layers, application.Security?.UserName) : null;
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
        static string GetLayerCaption(ModelEditorLayer layer, string? userName) {
            if(layer.IsOwnDifferences) {
                return ModelEditorTexts.FormatUserLayer(userName);
            }
            string name = GetLayerName(layer);
            return layer.IsApplicationLayer && layer.Id != ModelEditorLayer.ApplicationLayerId ? ModelEditorTexts.FormatLayerAfterRestart(name) : name;
        }
        static string GetLayerToolTip(ModelEditorLayer layer) {
            if(layer.IsOwnDifferences) {
                return ModelEditorTexts.UserLayerHint;
            }
            if(layer.Id == ModelEditorLayer.ApplicationLayerId) {
                return ModelEditorTexts.ApplicationLayerHint;
            }
            return layer.IsApplicationLayer ? ModelEditorTexts.OtherApplicationLayerHint : ModelEditorTexts.SharedLayerHint;
        }
    }
}
