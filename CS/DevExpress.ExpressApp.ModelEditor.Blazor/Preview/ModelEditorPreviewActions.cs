using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Blazor.Templates.ActionControls;
using DevExpress.ExpressApp.Core;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.SystemModule;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorPreviewActions {
        public const string DisabledReason = "ModelEditorPreview";
        internal const string OwnWindowDisabledReason = "ModelEditorWindow";
        const string DialogCloseActionId = "DialogClose";
        static readonly HashSet<string> enabledActionIds = new HashSet<string> {
            "ShowNavigationItem",
            ListViewProcessCurrentObjectController.ListViewShowObjectActionId,
            DialogController.DialogCancelActionId,
            ModelEditorPreviewListController.DetailViewActionId,
            ModelEditorPreviewListController.ListViewActionId
        };
        static readonly HashSet<string> ownWindowActionIds = new HashSet<string> {
            DialogController.DialogOkActionId,
            DialogController.DialogCancelActionId
        };
        internal static bool StaysEnabled(ActionBase action) {
            return action.Id != null && (enabledActionIds.Contains(action.Id)
                || (action.Id == DialogCloseActionId && action.Controller?.GetType() == typeof(DevExpress.ExpressApp.Blazor.SystemModule.LookupSearchDialogController)));
        }
        public sealed class ControlTakeover : IActionControlTakeover {
            readonly ModelEditorApplicationState state;
            public ControlTakeover(ModelEditorApplicationState state) {
                this.state = state;
            }
            public bool TakesOver(ActionBase action) {
                state.Windows?.DisableInPreviewOrOwnFrame(action);
                return IsTakenOver(action);
            }
            public void Execute(ActionBase action, ChoiceActionItem? item) {
                IModelAction? node = FindNode(action);
                if(node == null) {
                    return;
                }
                IModelNode target = (IModelNode?)FindItemNode(node, item) ?? node;
                state.Windows?.GoToPath(action.Controller?.Frame, ModelEditorHelper.GetModelNodePath((ModelNode)target));
            }
            public IDisposable? EnableDialogButtonsOnly() {
                return state.Context?.CanEditModel == true ? state.Windows!.EnableDialogButtonsOnly() : null;
            }
            internal static bool IsTakenOver(ActionBase action) {
                return action.Enabled.Contains(DisabledReason) && action is not ActionUrl && FindNode(action) != null;
            }
            static IModelAction? FindNode(ActionBase action) {
                return action.Application?.Model?.ActionDesign?.Actions?[action.Id];
            }
            static IModelChoiceActionItem? FindItemNode(IModelAction node, ChoiceActionItem? item) {
                if(item == null) {
                    return null;
                }
                IModelChoiceActionItems? items = item.ParentItem != null ? FindItemNode(node, item.ParentItem)?.ChoiceActionItems : node.ChoiceActionItems;
                return items?[item.Id];
            }
        }
        static readonly EventHandler<CustomizeControlEventArgs> customizeControl = Action_CustomizeControl;
        static void Action_CustomizeControl(object? sender, CustomizeControlEventArgs e) {
            if(e.Control is ActionControlBase control && ControlTakeover.IsTakenOver((ActionBase)sender!)) {
                ModelEditorBlazorBridge.SetAsksNoConfirmation(control, true);
            }
        }
        static readonly EventHandler<ActionManipulationEventArgs> actionAdded = Actions_ActionAdded;
        static readonly EventHandler<ActionManipulationEventArgs> ownWindowActionAdded = Actions_OwnWindowActionAdded;
        static void Actions_ActionAdded(object? sender, ActionManipulationEventArgs e) {
            Disable(e.Action, false);
        }
        static void Actions_OwnWindowActionAdded(object? sender, ActionManipulationEventArgs e) {
            Disable(e.Action, true);
        }
        internal static void Disable(Frame frame, bool ownWindow) {
            EventHandler<ActionManipulationEventArgs> added = ownWindow ? ownWindowActionAdded : actionAdded;
            foreach(Controller controller in frame.Controllers) {
                controller.Actions.ActionAdded -= added;
                controller.Actions.ActionAdded += added;
                foreach(ActionBase action in controller.Actions) {
                    Disable(action, ownWindow);
                }
            }
        }
        internal static void Disable(ActionBase action, bool ownWindow) {
            if(ownWindow) {
                if(action.Id == null || !ownWindowActionIds.Contains(action.Id)) {
                    action.Enabled.SetItemValue(OwnWindowDisabledReason, false);
                }
            }
            else if(!StaysEnabled(action)) {
                action.Enabled.SetItemValue(DisabledReason, false);
                action.CustomizeControl -= customizeControl;
                action.CustomizeControl += customizeControl;
            }
        }
    }
}
