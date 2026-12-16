using System.Collections.Generic;
using System.Threading.Tasks;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public abstract partial class ModelEditorComponentBase {
        private protected List<KeyValuePair<string, string>>? Layers { get; private set; }
        private protected string? EditedLayer { get; private set; }
        private protected string? LayerNotice { get; private set; }
        ModelEditorLayerBox? layerBox;
        void InitializeLayers(BlazorApplication application) {
            LayerNotice = ModelEditorApplicationContext.Of(application)?.GetNotice();
            ModelEditingTarget target = ModelEditorBridge.GetModelEditingTarget(application) ?? ModelEditingTarget.OwnDifferences;
            if(target.Kind is ModelEditingTargetKind.ModuleLayer or ModelEditingTargetKind.UserDifferences) {
                return;
            }
            layerBox = ModelEditorLayerBox.Create(application);
            if(layerBox == null) {
                return;
            }
            Layers = new List<KeyValuePair<string, string>>();
            foreach(ModelEditorLayerBox.Item item in layerBox.Items) {
                Layers.Add(new KeyValuePair<string, string>(item.Id, item.Caption));
            }
            EditedLayer = target.IsForEveryUser ? target.LayerId : layerBox.OwnLayer?.Id;
        }
        private protected string? GetLayerToolTip(string? layerId) {
            return layerBox?.Find(layerId)?.ToolTip;
        }
        private protected int LayerBoxVersion { get; private set; }
        private protected async Task OpenLayerAsync(string? layerId) {
            ModelEditorLayerBox.Item? item = layerId == null || layerId == EditedLayer ? null : layerBox?.Find(layerId);
            if(item == null) {
                return;
            }
            string? confirmation = layerBox!.GetConfirmation(layerId);
            if(confirmation == null || await ConfirmAsync(confirmation)) {
                string? path = Presenter?.Selected?.NodePath;
                NavigationManager.NavigateTo(ModelEditorPageAddress.GetPageAddress(path, ReturnAddress, item.Target), forceLoad: true);
            }
            LayerBoxVersion++;
            StateHasChanged();
        }
    }
}
