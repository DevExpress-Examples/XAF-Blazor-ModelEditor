using System;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.ModelEditor.Blazor.Internal;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.Security;
using DevExpress.Persistent.Base;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.SystemModule {
    public class BlazorEditModelController : EditModelControllerBase {
        public const string ModelLayerActionId = "ModelLayer";
        readonly SingleChoiceAction modelLayerAction;
        public BlazorEditModelController() {
            modelLayerAction = new SingleChoiceAction(this, ModelLayerActionId, PredefinedCategory.Tools) {
                Caption = "Model Layer",
                ItemType = SingleChoiceActionItemType.ItemIsMode
            };
            modelLayerAction.Active.SetItemValue("Layers", false);
            modelLayerAction.SelectedItemChanged += ModelLayerAction_SelectedItemChanged;
        }
        public SingleChoiceAction ModelLayerAction {
            get { return modelLayerAction; }
        }
        protected override void OnWindowChanging(Window? window) {
            BlazorApplication? application = window?.Application as BlazorApplication;
            bool enabled = application != null && window!.IsMain;
            Active.SetItemValue("ModelEditor", enabled && ModelEditorApplicationContext.Of(application) == null);
            ISecurityStrategyBase? security = application?.Security;
            Active.SetItemValue("ModelEditorSecurity", application != null && (ModelEditorRoles.HasSecuritySystem(application)
                ? security is IRequestSecurity && security.IsAuthenticated : !ModelEditorPermissions.IsOffWithoutSecuritySystem(application)));
            layerBox = enabled && Active["ModelEditor"] && Active["ModelEditorSecurity"] ? ModelEditorLayerBox.Create(application!) : null;
            base.OnWindowChanging(window);
        }
        protected override bool IsModelEditingGranted(IRequestSecurity security) {
            return grantedAfterReload || layerBox != null || base.IsModelEditingGranted(security);
        }
        bool grantedAfterReload;
        private protected override bool IsModelEditingGrantedAfterReload(IRequestSecurity security) {
            if(!ModelEditorPermissions.CanEdit((BlazorApplication)Application, ModelEditingTarget.ForLayer(ChosenLayerId), true)) {
                return false;
            }
            grantedAfterReload = true;
            try {
                return IsModelEditingGranted(security);
            }
            finally {
                grantedAfterReload = false;
            }
        }
        string? ChosenLayerId {
            get { return modelLayerAction.Active ? modelLayerAction.SelectedItem?.Data as string : null; }
        }
        ModelEditorLayerBox? layerBox;
        protected override void OnActivated() {
            base.OnActivated();
            modelLayerAction.Items.Clear();
            if(layerBox != null) {
                foreach(ModelEditorLayerBox.Item layer in layerBox.Items) {
                    modelLayerAction.Items.Add(new ChoiceActionItem(layer.Id, layer.Caption, layer.Layer.IsOwnDifferences ? null : layer.Id) { ToolTip = layer.ToolTip });
                }
                ModelEditorLayerBox.Item? ownLayer = layerBox.OwnLayer;
                if(ownLayer != null) {
                    modelLayerAction.SelectedItem = modelLayerAction.Items.FindItemByID(ownLayer.Id);
                }
                else if(!ModelEditorPermissions.CanEdit((BlazorApplication)Application, ModelEditingTarget.OwnDifferences, false)) {
                    modelLayerAction.SelectedItem = modelLayerAction.Items[0];
                }
            }
            modelLayerAction.Active.SetItemValue("Layers", layerBox != null);
        }
        void ModelLayerAction_SelectedItemChanged(object? sender, EventArgs e) {
            string? confirmation = modelLayerAction.SelectedItem == null ? null : layerBox?.GetConfirmation(modelLayerAction.SelectedItem.Id);
            EditModelAction.ConfirmationMessage = confirmation;
            Frame?.GetController<ViewInModelControllerBase>()?.ViewInModelAction.ConfirmationMessage = confirmation;
        }
        protected override bool IsModelEditorAvailable { get { return Active["ModelEditor"] && Active["ModelEditorSecurity"]; } }
        protected override void ShowModelEditor(string? focusedNodePath) {
            OpenPage((BlazorApplication)Application, focusedNodePath, ModelEditorPageTarget.ForLayer(ChosenLayerId));
        }
        internal static void OpenPage(BlazorApplication application, string? nodePath, ModelEditorPageTarget target) {
            ModelEditorBlazorBridge.SaveModelChangesBeforeLeaving(application);
            NavigationManager navigation = application.ServiceProvider.GetRequiredService<NavigationManager>();
            string returnAddress = navigation.ToBaseRelativePath(navigation.Uri);
            navigation.NavigateTo(ModelEditorPageAddress.GetPageAddress(nodePath, returnAddress, target), forceLoad: true);
        }
    }
}
