using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using DevExpress.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Utils;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.JSInterop;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract partial class ModelEditorComponentBase : ModelEditorPartBase, IDisposable, IModelEditorPropertyEditing, IModelEditorPreviewHost {
        readonly SemaphoreSlim actions = new SemaphoreSlim(1, 1);

        [Inject] internal IModelEditorHostFactory HostFactory { get; set; } = null!;
        [Inject] internal DevExpress.ExpressApp.Blazor.Services.IXafApplicationProvider ApplicationProvider { get; set; } = null!;
        [Inject] IModelEditorScripts Scripts { get; set; } = null!;
        [Inject] IServiceProvider ServiceProvider { get; set; } = null!;
        [Inject] NavigationManager NavigationManager { get; set; } = null!;
        const string MenuItemIconCssClass = "xaf-context-menu-item-icon";
        public ModelEditorPresenter? Presenter { get; private set; }
        private protected ModelEditorTreeBase? Tree { get; set; }
        private protected string? AccessError { get; private set; }
        private protected string? PathToGo { get; set; }
        [Parameter] public string? InitialPath { get; set; }
        [Parameter] public string? ReturnAddress { get; set; }
        private protected ModelEditorPreview? Preview { get; private set; }
        private protected bool ShowModelTree { get; private set; } = true;
        private protected bool ShowNavigation { get; private set; } = true;
        protected override void OnInitialized() {
            try {
                IHostEnvironment? environment = ServiceProvider.GetService<IHostEnvironment>();
                Presenter = new ModelEditorPresenter(HostFactory.GetOrCreateHost()) { ShowsErrorDetails = environment != null && environment.IsDevelopment() };
                Presenter.ErrorReported += Presenter_ErrorReported;
                Preview = new ModelEditorPreview(Presenter, ApplicationProvider.GetApplication(), this);
                InitializeLayers(ApplicationProvider.GetApplication());
            }
            catch(UserFriendlyException e) {
                Presenter?.ErrorReported -= Presenter_ErrorReported;
                Presenter = null;
                Preview?.Dispose();
                Preview = null;
                AccessError = e.Message;
            }
        }
        void Presenter_ErrorReported(object? sender, EventArgs e) {
            _ = InvokeAsync(StateHasChanged);
        }
        Task RunAsync(Func<ModelEditorTreeChange> action) {
            return RunAsync(_ => Task.FromResult(action()));
        }
        Task RunAsync(Func<ModelEditorPresenter, ModelEditorTreeChange> action) {
            return RunAsync(presenter => Task.FromResult(action(presenter)));
        }
        Task RunAsync(Action<ModelEditorPresenter> action) {
            return RunAsync(presenter => {
                action(presenter);
                return ModelEditorTreeChange.None;
            });
        }
        Task IModelEditorPreviewHost.RunAsync(Func<ModelEditorTreeChange> change) {
            return RunAsync(change);
        }
        Task IModelEditorPreviewHost.InvokeAsync(Func<Task> work) {
            return InvokeAsync(work);
        }
        void IModelEditorPreviewHost.Render() {
            StateHasChanged();
        }
        async Task RunAsync(Func<ModelEditorPresenter, Task<ModelEditorTreeChange>> action) {
            await actions.WaitAsync();
            try {
                ModelEditorPresenter? presenter = Presenter;
                if(presenter == null) {
                    return;
                }
                ModelEditorTreeChange change = await action(presenter);
                try {
                    change = Preview!.Update(change);
                }
                catch(Exception e) {
                    Presenter?.ReportError(e);
                }
                KeepFocusedNode();
                if(Tree != null) {
                    if(change == ModelEditorTreeChange.Rebuild) {
                        StateHasChanged();
                        await Tree.ReloadAsync(presenter.Roots, presenter.Selected, presenter.SelectedItems);
                    }
                    else if(change == ModelEditorTreeChange.Focus) {
                        await Tree.FocusAsync(presenter.Selected, presenter.SelectedItems);
                    }
                    else if(change == ModelEditorTreeChange.Texts) {
                        await Tree.RenderRowsAsync();
                    }
                }
            }
            catch(Exception e) {
                Presenter?.ReportError(e);
            }
            finally {
                actions.Release();
            }
            StateHasChanged();
        }
        private protected Task CollapseAllAsync() {
            return RunAsync(async presenter => {
                ModelEditorTreeItem? inView = presenter.Selected;
                while(inView?.Parent?.Parent != null) {
                    inView = inView.Parent;
                }
                if(Tree == null || !await Tree.CollapseAllAsync()) {
                    return ModelEditorTreeChange.None;
                }
                List<ModelEditorTreeItem> shown = new List<ModelEditorTreeItem>();
                foreach(ModelEditorTreeItem row in Tree.SelectedItems) {
                    if(row.Parent?.Parent == null) {
                        shown.Add(row);
                    }
                }
                presenter.SelectFromKeyboard(inView, shown);
                return ModelEditorTreeChange.Focus;
            });
        }
        private protected Task OnFocusedItemChanged(ModelEditorTreeItem item) {
            IReadOnlyList<ModelEditorTreeItem>? selection = Tree?.SelectedItems;
            return RunAsync(presenter => presenter.Select(item, selection));
        }
        private protected Task OnSelectionChanged(IReadOnlyList<ModelEditorTreeItem> items) {
            return RunAsync(presenter => presenter.SetSelection(items));
        }
        private protected Task OnItemsDropped(ModelEditorTreeDrop drop) {
            return RunAsync(presenter => presenter.Drop(drop.Items, drop.Target, drop.Position));
        }
        bool IModelEditorPropertyEditing.OffersWinFormsImageSets { get { return Presenter?.OffersWinFormsImageSets == true; } }
        Task IModelEditorPropertyEditing.SetTextAsync(ModelEditorPropertyRow row, string? text) {
            return RunAsync(presenter => presenter.SetText(row, text));
        }
        Task IModelEditorPropertyEditing.SetValueAsync(ModelEditorPropertyRow row, object? value) {
            return RunAsync(presenter => presenter.SetValue(row, value));
        }
        Task IModelEditorPropertyEditing.SetItemAsync(ModelEditorPropertyRow row, ModelEditorLookupItem item) {
            return RunAsync(presenter => presenter.SetItem(row, item));
        }
        IReadOnlyList<ModelEditorLookupItem> IModelEditorPropertyEditing.LoadItems(ModelEditorPropertyRow row) {
            return Presenter?.LoadItems(row) ?? Array.Empty<ModelEditorLookupItem>();
        }
        IList<ModelEditorMember> IModelEditorPropertyEditing.LoadMembers(Type type) {
            return Presenter?.LoadMembers(type) ?? Array.Empty<ModelEditorMember>();
        }
        IReadOnlyList<ModelEditorImage> IModelEditorPropertyEditing.LoadImages(ImagePickerMode mode) {
            return Presenter?.LoadImages(mode) ?? Array.Empty<ModelEditorImage>();
        }
        string? IModelEditorPropertyEditing.FindImageName(string? name, ImagePickerMode mode) {
            return Presenter?.FindImageName(name, mode);
        }
        ModelEditorImage? IModelEditorPropertyEditing.FindImage(string? name, ImagePickerMode mode) {
            return Presenter?.FindImage(name, mode);
        }
        async Task<bool> IModelEditorPropertyEditing.GoToCalculatedSourceAsync(ModelEditorPropertyRow row) {
            bool highlighted = false;
            await RunAsync(presenter => presenter.GoToCalculatedSource(row, out highlighted));
            return highlighted;
        }
        private protected ModelEditorPropertyPanelState PropertyPanelState { get; } = new ModelEditorPropertyPanelState();
        private protected string? PropertyPanelHint {
            get { return Presenter!.Selected == null ? ModelEditorTexts.SelectNode : Presenter.Selected.IsGroup ? Presenter.Status : null; }
        }
        private protected ElementReference RootElement { get; set; }
        private protected ElementReference SplitterElement { get; set; }
        protected override async Task OnAfterRenderAsync(bool firstRender) {
            await RegisterKeyboardAsync();
            if(firstRender && Presenter != null) {
                Started = StartAsync();
                await Started;
            }
        }
        public Task Started { get; private set; } = Task.CompletedTask;
        async Task StartAsync() {
            await Scripts.InitModelEditorSplitterAsync(SplitterElement);
            if(!string.IsNullOrWhiteSpace(InitialPath)) {
                PathToGo = InitialPath;
                await RunAsync(presenter => {
                    keepsFocusedNode = true;
                    return presenter.StartHistoryAtTheSelectedNode(presenter.GoToPath(PathToGo));
                });
            }
            else {
                string? lastPath = await Scripts.LoadModelEditorNodeAsync();
                await RunAsync(presenter => {
                    keepsFocusedNode = true;
                    return presenter.StartHistoryAtTheSelectedNode(presenter.GoToStartNode(lastPath));
                });
            }
        }
        void IModelEditorPropertyEditing.EditCriteria(ModelEditorPropertyRow row) {
            criteriaEditor?.Dispose();
            criteriaEditor = null;
            try {
                criteriaEditor = ModelEditorBlazorBridge.ShowCriteriaEditor(ApplicationProvider.GetApplication(),
                    DevExpress.ExpressApp.Blazor.Editors.CriteriaPropertyEditor.UseAsDefaultCriteriaEditor,
                    () => (row.CriteriaObjectType, row.Value as string),
                    criteria => _ = InvokeAsync(() => RunAsync(presenter => presenter.SetValue(row, criteria))));
            }
            catch(Exception e) {
                Presenter!.ReportError(e);
            }
        }
        IDisposable? criteriaEditor;
        Task IModelEditorPropertyEditing.GoToValueAsync(ModelEditorPropertyRow row) {
            return RunAsync(presenter => presenter.GoToValue(row));
        }
        Task IModelEditorPropertyEditing.ClearValueAsync(ModelEditorPropertyRow row) {
            return RunAsync(presenter => presenter.ClearValue(row));
        }
        private protected Task OverwriteAsync() {
            return RunAsync(presenter => presenter.Overwrite());
        }
        protected async Task ReloadAsync() {
            bool confirmed = false;
            bool modifiedMeanwhile;
            do {
                if(!confirmed && Presenter != null && Presenter.IsModified) {
                    if(!await ConfirmAsync(ModelEditorTexts.ConfirmReload)) {
                        return;
                    }
                    confirmed = true;
                }
                bool asked = confirmed;
                modifiedMeanwhile = false;
                await RunAsync(presenter => {
                    if(!asked && presenter.IsModified) {
                        modifiedMeanwhile = true;
                        return ModelEditorTreeChange.None;
                    }
                    return presenter.Reload();
                });
            }
            while(modifiedMeanwhile);
        }
        bool changeRunning;
        async Task RunUnlessChangeRunningAsync(Func<ModelEditorPresenter, ModelEditorTreeChange> action) {
            if(changeRunning) {
                return;
            }
            changeRunning = true;
            try {
                await RunAsync(action);
            }
            finally {
                changeRunning = false;
            }
        }
        private protected Task AddAsync(Type type) {
            return RunUnlessChangeRunningAsync(presenter => presenter.Add(type));
        }
        private protected async Task DeleteAsync() {
            IReadOnlyList<ModelEditorTreeItem>? targets = Presenter?.TargetItems;
            if(Presenter == null || !await ConfirmAsync(Presenter.GetDeleteConfirmation())) {
                return;
            }
            await RunAsync(presenter => presenter.Delete(targets));
        }
        private protected Task PasteAsync() {
            return RunUnlessChangeRunningAsync(presenter => presenter.Paste());
        }
        private protected async Task ResetDifferencesAsync() {
            IReadOnlyList<ModelEditorTreeItem>? targets = Presenter?.TargetItems;
            if(Presenter == null || !await ConfirmAsync(Presenter.GetResetDifferencesConfirmation())) {
                return;
            }
            await RunAsync(presenter => presenter.ResetDifferences(targets));
        }
        ModelEditorConfirmations? confirmations;
        ModelEditorConfirmations Confirmations {
            get { return confirmations ??= new ModelEditorConfirmations(ServiceProvider, () => ModelEditorTexts.GetApplicationTitle(ApplicationProvider.GetApplication())); }
        }
        Task<bool> ConfirmAsync(string message) {
            return Confirmations.AskAsync(message);
        }
        private protected ModelEditorToolbarState ToolbarState {
            get {
                return new ModelEditorToolbarState {
                    Commands = Presenter!.Commands,
                    Language = Presenter.CurrentAspect,
                    OffersMerge = Presenter.MergeTargets.Count > 0,
                    Grouped = Presenter.Grouped,
                    Previewing = Preview!.Previewing,
                    PreviewUnavailable = Preview.Unavailable,
                    PreviewShows = Preview.Shows,
                    CustomizingLayout = Preview.CustomizingLayout,
                    CanCustomizeLayout = Preview.CanCustomizeLayout,
                    ShowModelTree = ShowModelTree,
                    ShowNavigation = ShowNavigation
                };
            }
        }
        public void FillTreeContextMenu(ModelEditorTreeItem item, IContextMenuItemCollection items) {
            if(Presenter == null || Confirmations.IsOpen || !Presenter.IsOfCurrentTree(item)) {
                return;
            }
            if(Presenter.SelectForContextMenu(item)) {
                _ = RunAsync(() => ModelEditorTreeChange.Focus);
            }
            ModelEditorToolbarState state = ToolbarState;
            foreach((ModelEditorCommandItem command, bool beginGroup) in ModelEditorCommands.Shown(ModelEditorCommands.TreeMenu, state)) {
                IContextMenuItem menuItem = command.Command == ModelEditorCommand.Add ? AddMenu(items, state) : AddMenuItem(items, command, state);
                if(beginGroup) {
                    menuItem.BeginGroup = true;
                }
            }
        }
        IContextMenuItem AddMenu(IContextMenuItemCollection items, ModelEditorToolbarState state) {
            IContextMenuItem add = items.AddCustomItem(ModelEditorCommands.Add.Text());
            add.IconUrl = GetImageUrl(ModelEditorCommands.Add.Image);
            add.IconCssClass = MenuItemIconCssClass;
            add.Enabled = ModelEditorCommands.Add.IsEnabled(state);
            foreach(KeyValuePair<string, Type> pair in state.Commands.CreatableTypes) {
                Type type = pair.Value;
                add.Items.AddCustomItem(pair.Key, () => AddAsync(type));
            }
            return add;
        }
        IContextMenuItem AddMenuItem(IContextMenuItemCollection items, ModelEditorCommandItem command, ModelEditorToolbarState state) {
            ModelEditorCommand id = command.Command;
            IContextMenuItem item = items.AddCustomItem(command.Text(), () => ExecuteAsync(id), command.IsEnabled(state));
            item.IconUrl = GetImageUrl(command.Image);
            item.IconCssClass = MenuItemIconCssClass;
            if(command.Shortcut != null) {
                item.Attributes = new Dictionary<string, object> { [ModelEditorShortcuts.MenuAttribute] = command.Shortcut };
            }
            return item;
        }
        private protected Task SetAspectAsync(string aspect) {
            return RunAsync(presenter => presenter.SetAspect(aspect));
        }
        private protected Task GoToPathAsync(string? path) {
            return RunAsync(presenter => presenter.GoToPath(path));
        }
        private protected Task ExecuteAsync(ModelEditorCommand command) {
            switch(command) {
                case ModelEditorCommand.GoToNavigation:
                    return GoToNavigationAsync();
                case ModelEditorCommand.Back:
                    return RunAsync(presenter => presenter.GoBack());
                case ModelEditorCommand.Forward:
                    return RunAsync(presenter => presenter.GoForward());
                case ModelEditorCommand.Save:
                    return RunAsync(presenter => presenter.Save());
                case ModelEditorCommand.Reload:
                    return ReloadAsync();
                case ModelEditorCommand.Delete:
                    return DeleteAsync();
                case ModelEditorCommand.Clone:
                    return RunUnlessChangeRunningAsync(presenter => presenter.Clone());
                case ModelEditorCommand.Copy:
                    return RunAsync(presenter => presenter.Copy());
                case ModelEditorCommand.Paste:
                    return PasteAsync();
                case ModelEditorCommand.ResetDifferences:
                    return ResetDifferencesAsync();
                case ModelEditorCommand.ShowDifferences:
                    return ShowDifferencesAsync();
                case ModelEditorCommand.ShowUnusableNodes:
                    return ShowUnusableNodesAsync();
                case ModelEditorCommand.MergeDifferences:
                    ShowMerge();
                    StateHasChanged();
                    return Task.CompletedTask;
                case ModelEditorCommand.GenerateContent:
                    return RunAsync(presenter => presenter.GenerateContent());
                case ModelEditorCommand.MoveUp:
                    return RunAsync(presenter => presenter.MoveUp());
                case ModelEditorCommand.MoveDown:
                    return RunAsync(presenter => presenter.MoveDown());
                case ModelEditorCommand.Grouping:
                    return RunAsync(presenter => presenter.ToggleGrouping());
                case ModelEditorCommand.CollapseAll:
                    return CollapseAllAsync();
                case ModelEditorCommand.Preview:
                    return RunAsync(() => Preview!.Toggle());
                case ModelEditorCommand.RefreshPreview:
                    return RunAsync(() => {
                        Preview!.Refresh();
                        return ModelEditorTreeChange.None;
                    });
                case ModelEditorCommand.CustomizeLayout:
                    return Preview!.ToggleCustomizeLayoutAsync();
                case ModelEditorCommand.ModelTree:
                    ShowModelTree = !ShowModelTree;
                    StateHasChanged();
                    return Task.CompletedTask;
                case ModelEditorCommand.Navigation:
                    ShowNavigation = !ShowNavigation;
                    StateHasChanged();
                    return Task.CompletedTask;
                case ModelEditorCommand.Close:
                    Close();
                    return Task.CompletedTask;
                default:
                    return Task.CompletedTask;
            }
        }
        string? keptPath;
        bool keepsFocusedNode;
        void KeepFocusedNode() {
            string? path = Presenter?.Selected?.NodePath;
            if(!keepsFocusedNode || path == null || path == keptPath) {
                return;
            }
            keptPath = path;
            _ = Scripts.KeepModelEditorNodeAsync(path);
        }
        private protected void Close() {
            NavigationManager.NavigateTo(ModelEditorPageAddress.GetReturnAddress(NavigationManager, ReturnAddress), forceLoad: true);
        }
        private protected Task GoToNavigationAsync() {
            return RunAsync(presenter => {
                ModelEditorTreeChange change = presenter.GoToNavigation();
                if(presenter.PreviewsNavigation) {
                    Preview!.TurnOn();
                }
                return change;
            });
        }
        private protected Task SearchAsync(string text) {
            return RunAsync(presenter => presenter.Search(text));
        }
        private protected Task CloseSearchAsync() {
            return RunAsync(presenter => presenter.CloseSearch());
        }
        private protected Task GoToSearchItemAsync(ModelEditorSearchItem item) {
            return RunAsync(presenter => presenter.GoToSearchItem(item));
        }
        private protected ModelEditorSchemaNode? GetSearchSchema() {
            return Presenter?.Schema;
        }
        private protected bool IsSchemaChecked(ModelEditorSchemaNode type) {
            return Presenter == null || Presenter.IsSchemaChecked(type);
        }
        private protected Task SetSchemaCheckedAsync(ModelEditorSchemaNode type, bool value) {
            return RunAsync(presenter => presenter.SetSchemaChecked(type, value));
        }
        private protected void OnPreviewError(Exception e) {
            LogRenderError(e);
        }
        private protected void OnNavigationError(Exception e) {
            LogRenderError(e);
            Preview?.ForgetNavigation();
        }
        Exception? renderErrorLogged;
        void LogRenderError(Exception e) {
            if(!ReferenceEquals(e, renderErrorLogged)) {
                renderErrorLogged = e;
                Tracing.Tracer.LogError(e);
            }
        }
        public void Dispose() {
            Presenter?.ErrorReported -= Presenter_ErrorReported;
            criteriaEditor?.Dispose();
            criteriaEditor = null;
            UnregisterKeyboard();
            try {
                Preview?.Dispose();
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
            }
            finally {
                Preview = null;
                Presenter = null;
            }
        }
    }
}
