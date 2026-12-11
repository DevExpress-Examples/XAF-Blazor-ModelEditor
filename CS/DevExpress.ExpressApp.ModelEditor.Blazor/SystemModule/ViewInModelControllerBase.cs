using System;
using System.ComponentModel;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.ModelEditor.Blazor.Internal;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.SystemModule {
    public abstract class ViewInModelControllerBase : WindowController {
        public const string ViewInModelActionId = "ViewInModel";
        protected const string ViewNodeIdPrefix = @"Views\";
        protected const string ClassNodeIdPrefix = @"BOModel\";
        const string ViewNodeItemId = "ViewInModelView";
        const string ClassNodeItemId = "ViewInModelClass";
        const string ViewNodeCaption = "'{0}' View Node";
        const string ClassNodeCaption = "'{0}' Class Node";
        protected const string ChoiceActionItemActiveReason = "No view";
        readonly ChoiceActionItem viewNodeItem;
        readonly ChoiceActionItem classNodeItem;
        EditModelControllerBase? editModelController;
        SimpleAction? editModelAction;

        protected ViewInModelControllerBase() {
            TargetWindowType = WindowType.Main;
            ViewInModelAction = new SingleChoiceAction(this, ViewInModelActionId, PredefinedCategory.Tools) {
                Caption = "View in Model",
                ImageName = ModelEditorImageNames.EditModel,
                Shortcut = "CtrlShiftF2",
                ItemType = SingleChoiceActionItemType.ItemIsOperation
            };
            ViewInModelAction.Execute += ViewInModelAction_Execute;
            viewNodeItem = new ChoiceActionItem(ViewNodeItemId, ViewNodeCaption, null);
            ViewInModelAction.Items.Add(viewNodeItem);
            classNodeItem = new ChoiceActionItem(ClassNodeItemId, ClassNodeCaption, null);
            ViewInModelAction.Items.Add(classNodeItem);
            DeactivateOwnItems();
        }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SingleChoiceAction ViewInModelAction { get; }
        protected EditModelControllerBase? EditModelController {
            get { return editModelController ??= Window?.GetController<EditModelControllerBase>(); }
        }
        SimpleAction? EditModelAction {
            get { return editModelAction ??= EditModelController?.EditModelAction; }
        }
        protected virtual bool OpensWithoutEditModel { get { return false; } }
        public virtual void ViewInModel(string? focusedNodePath) {
            EditModelController?.EditModel(focusedNodePath);
        }
        protected virtual void UpdateActionContent(View? view) {
            DeactivateItems();
            if(view == null) {
                return;
            }
            ITypeInfo objectTypeInfo = view.ObjectTypeInfo;
            IModelClass? classModel = objectTypeInfo != null ? Application.Model.BOModel?.FindClass(objectTypeInfo.Type) : null;
            string? classCaption = GetClassCaption(objectTypeInfo, classModel);
            SetItem(viewNodeItem, ViewNodeCaption, classCaption ?? view.Caption, ViewNodeIdPrefix + view.Id);
            if(objectTypeInfo != null) {
                SetItem(classNodeItem, ClassNodeCaption, classCaption, ClassNodeIdPrefix + objectTypeInfo.FullName);
            }
        }
        protected static string? GetClassCaption(ITypeInfo? typeInfo, IModelClass? classModel) {
            return classModel != null ? classModel.Caption : typeInfo?.Name;
        }
        protected void SetItem(ChoiceActionItem item, string defaultCaption, string? name, string nodePath) {
            ArgumentNullException.ThrowIfNull(item);
            item.Caption = FormatItemCaption(GetItemCaptionFormat(item, defaultCaption), defaultCaption, name);
            item.Data = nodePath;
            item.Active.SetItemValue(ChoiceActionItemActiveReason, true);
        }
        static string FormatItemCaption(string format, string defaultCaption, string? name) {
            if(format != defaultCaption && ModelEditorValueRules.IsTooWide(format)) {
                Tracing.Tracer.LogWarning("The caption '{0}' of View in Model's item pads or repeats a value to more than {1} characters: the default caption is shown.", format, ModelEditorValueRules.MaxFormatWidth);
                return string.Format(defaultCaption, name);
            }
            try {
                return string.Format(format, name);
            }
            catch(FormatException e) {
                Tracing.Tracer.LogWarning("The caption '{0}' of View in Model's item does not format ({1}): the default caption is shown.", format, e.Message);
                return string.Format(defaultCaption, name);
            }
        }
        string GetItemCaptionFormat(ChoiceActionItem item, string defaultCaption) {
            return GetChoiceActionItemModel(item.Id)?.Caption ?? defaultCaption;
        }
        protected virtual void DeactivateItems() {
            DeactivateOwnItems();
        }
        void DeactivateOwnItems() {
            viewNodeItem.Active.SetItemValue(ChoiceActionItemActiveReason, false);
            classNodeItem.Active.SetItemValue(ChoiceActionItemActiveReason, false);
        }
        IModelChoiceActionItem? GetChoiceActionItemModel(string id) {
            IModelChoiceActionItems? itemsModel = ViewInModelAction.Model?.ChoiceActionItems;
            return itemsModel?[id];
        }
        void ViewInModelAction_Execute(object? sender, SingleChoiceActionExecuteEventArgs e) {
            ViewInModel(e.SelectedChoiceActionItem.Data as string);
        }
        void EditModelAction_Changed(object? sender, ActionChangedEventArgs e) {
            UpdateActionStatus();
        }
        void UpdateActionStatus() {
            if(EditModelController != null) {
                Active.SetItemValue("EditModelController", EditModelController.Active);
            }
            else if(!OpensWithoutEditModel) {
                Active.SetItemValue("EditModelController", false);
            }
            if(EditModelAction != null) {
                ViewInModelAction.Active.SetItemValue("EditModelAction", EditModelAction.Active);
                ViewInModelAction.Enabled.SetItemValue("EditModelAction", EditModelAction.Enabled);
            }
        }
        void Window_ViewChanged(object? sender, ViewChangedEventArgs e) {
            UpdateActionContent(Window.View);
        }
        protected virtual void SubscribeToWindow() {
            Window.ViewChanged += Window_ViewChanged;
            EditModelAction?.Changed += EditModelAction_Changed;
        }
        protected virtual void UnsubscribeFromWindow() {
            Window.ViewChanged -= Window_ViewChanged;
            EditModelAction?.Changed -= EditModelAction_Changed;
        }
        protected override void OnActivated() {
            base.OnActivated();
            SubscribeToWindow();
            UpdateActionStatus();
        }
        protected override void OnDeactivated() {
            base.OnDeactivated();
            UnsubscribeFromWindow();
            UpdateActionContent(null);
        }
    }
}
