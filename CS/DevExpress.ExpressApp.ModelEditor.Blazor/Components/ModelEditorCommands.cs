using System.Collections.Generic;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorCommands {
        internal static readonly ModelEditorCommandItem GoToNavigation = new ModelEditorCommandItem(ModelEditorCommand.GoToNavigation, () => ModelEditorTexts.GoToNavigation, ModelEditorImageNames.GoToNavigation) {
            Hint = () => ModelEditorTexts.GoToNavigationHint,
            Enabled = state => state.Commands.CanGoToNavigation
        };
        internal static readonly ModelEditorCommandItem Back = new ModelEditorCommandItem(ModelEditorCommand.Back, () => ModelEditorTexts.Back, ModelEditorImageNames.Back) {
            Hint = () => ModelEditorTexts.BackHint,
            Shortcut = ModelEditorShortcuts.Back,
            Enabled = state => state.Commands.CanGoBack
        };
        internal static readonly ModelEditorCommandItem Forward = new ModelEditorCommandItem(ModelEditorCommand.Forward, () => ModelEditorTexts.Forward, ModelEditorImageNames.Forward) {
            Hint = () => ModelEditorTexts.ForwardHint,
            Shortcut = ModelEditorShortcuts.Forward,
            Enabled = state => state.Commands.CanGoForward
        };
        internal static readonly ModelEditorCommandItem Save = new ModelEditorCommandItem(ModelEditorCommand.Save, () => ModelEditorTexts.Save, ModelEditorImageNames.Save) {
            Shortcut = ModelEditorShortcuts.Save,
            Enabled = state => state.Commands.CanSave,
            IsPrimary = true
        };
        internal static readonly ModelEditorCommandItem Reload = new ModelEditorCommandItem(ModelEditorCommand.Reload, () => ModelEditorTexts.Reload, ModelEditorImageNames.Reload) {
            Enabled = state => state.Commands.CanReload
        };
        internal static readonly ModelEditorCommandItem Add = new ModelEditorCommandItem(ModelEditorCommand.Add, () => ModelEditorTexts.Add, ModelEditorImageNames.Add) {
            Enabled = state => state.Commands.CreatableTypes.Count > 0
        };
        internal static readonly ModelEditorCommandItem Delete = new ModelEditorCommandItem(ModelEditorCommand.Delete, () => ModelEditorTexts.Delete, ModelEditorImageNames.Delete) {
            Shortcut = ModelEditorShortcuts.Delete,
            Enabled = state => state.Commands.CanDelete
        };
        internal static readonly ModelEditorCommandItem Clone = new ModelEditorCommandItem(ModelEditorCommand.Clone, () => ModelEditorTexts.Clone, ModelEditorImageNames.Clone) {
            Enabled = state => state.Commands.CanClone
        };
        internal static readonly ModelEditorCommandItem Copy = new ModelEditorCommandItem(ModelEditorCommand.Copy, () => ModelEditorTexts.Copy, ModelEditorImageNames.Copy) {
            Shortcut = ModelEditorShortcuts.Copy,
            Enabled = state => state.Commands.CanCopy
        };
        internal static readonly ModelEditorCommandItem Paste = new ModelEditorCommandItem(ModelEditorCommand.Paste, () => ModelEditorTexts.Paste, ModelEditorImageNames.Paste) {
            Shortcut = ModelEditorShortcuts.Paste,
            Enabled = state => state.Commands.CanPaste
        };
        internal static readonly ModelEditorCommandItem ResetDifferences = new ModelEditorCommandItem(ModelEditorCommand.ResetDifferences, () => ModelEditorTexts.ResetDifferences, ModelEditorImageNames.ResetDifferences) {
            Enabled = state => state.Commands.CanResetDifferences
        };
        internal static readonly ModelEditorCommandItem ShowDifferences = new ModelEditorCommandItem(ModelEditorCommand.ShowDifferences, () => ModelEditorTexts.ShowDifferences, ModelEditorImageNames.ShowDifferences) {
            Hint = () => ModelEditorTexts.ShowDifferencesHint,
            Enabled = state => state.Commands.CanShowDifferences
        };
        internal static readonly ModelEditorCommandItem ShowUnusableNodes = new ModelEditorCommandItem(ModelEditorCommand.ShowUnusableNodes, () => ModelEditorTexts.ShowUnusableNodes, ModelEditorImageNames.ShowUnusableNodes) {
            Hint = () => ModelEditorTexts.ShowUnusableNodesHint,
            AdaptivePriority = 1
        };
        internal static readonly ModelEditorCommandItem MergeDifferences = new ModelEditorCommandItem(ModelEditorCommand.MergeDifferences, () => ModelEditorTexts.MergeDifferences, ModelEditorImageNames.MergeDifferences) {
            Hint = () => ModelEditorTexts.MergeDifferencesHint,
            Enabled = state => state.Commands.CanMerge,
            Shown = state => state.OffersMerge,
            AdaptivePriority = 1
        };
        internal static readonly ModelEditorCommandItem GenerateContent = new ModelEditorCommandItem(ModelEditorCommand.GenerateContent, () => ModelEditorTexts.GenerateContent, ModelEditorImageNames.GenerateContent) {
            Enabled = state => state.Commands.CanGenerateContent,
            AdaptivePriority = 1
        };
        internal static readonly ModelEditorCommandItem MoveUp = new ModelEditorCommandItem(ModelEditorCommand.MoveUp, () => ModelEditorTexts.MoveUp, ModelEditorImageNames.MoveUp) {
            Shortcut = ModelEditorShortcuts.MoveUp,
            Enabled = state => state.Commands.CanMoveUp
        };
        internal static readonly ModelEditorCommandItem MoveDown = new ModelEditorCommandItem(ModelEditorCommand.MoveDown, () => ModelEditorTexts.MoveDown, ModelEditorImageNames.MoveDown) {
            Shortcut = ModelEditorShortcuts.MoveDown,
            Enabled = state => state.Commands.CanMoveDown
        };
        internal static readonly ModelEditorCommandItem Grouping = new ModelEditorCommandItem(ModelEditorCommand.Grouping, () => ModelEditorTexts.Grouping, ModelEditorImageNames.Grouping) {
            Checked = state => state.Grouped,
            GroupName = "xaf-me-grouping"
        };
        internal static readonly ModelEditorCommandItem CollapseAll = new ModelEditorCommandItem(ModelEditorCommand.CollapseAll, () => ModelEditorTexts.CollapseAll, ModelEditorImageNames.CollapseAll) {
            Hint = () => ModelEditorTexts.CollapseAllHint
        };
        internal static readonly ModelEditorCommandItem Preview = new ModelEditorCommandItem(ModelEditorCommand.Preview, () => ModelEditorTexts.Preview, ModelEditorImageNames.Preview) {
            Enabled = state => !state.PreviewUnavailable,
            Checked = state => state.Previewing,
            GroupName = "xaf-me-preview"
        };
        internal static readonly ModelEditorCommandItem RefreshPreview = new ModelEditorCommandItem(ModelEditorCommand.RefreshPreview, () => ModelEditorTexts.RefreshPreview, ModelEditorImageNames.RefreshPreview) {
            Enabled = state => state.PreviewShows,
            AdaptivePriority = 1
        };
        internal static readonly ModelEditorCommandItem CustomizeLayout = new ModelEditorCommandItem(ModelEditorCommand.CustomizeLayout, () => ModelEditorTexts.CustomizeLayout, ModelEditorImageNames.CustomizeLayout) {
            Enabled = state => state.PreviewShows && state.CanCustomizeLayout,
            Checked = state => state.CustomizingLayout,
            GroupName = "xaf-me-customize-layout"
        };
        internal static readonly ModelEditorCommandItem ModelTree = new ModelEditorCommandItem(ModelEditorCommand.ModelTree, () => ModelEditorTexts.ModelTree, ModelEditorImageNames.ModelTree) {
            Checked = state => state.ShowModelTree,
            GroupName = "xaf-me-model-tree"
        };
        internal static readonly ModelEditorCommandItem Navigation = new ModelEditorCommandItem(ModelEditorCommand.Navigation, () => ModelEditorTexts.Navigation, ModelEditorImageNames.Navigation) {
            Checked = state => state.ShowNavigation,
            GroupName = "xaf-me-navigation"
        };
        internal static readonly ModelEditorCommandItem Close = new ModelEditorCommandItem(ModelEditorCommand.Close, () => ModelEditorTexts.Close, ModelEditorImageNames.Close) {
            Hint = () => ModelEditorTexts.CloseHint,
            AdaptivePriority = -1
        };

        internal static readonly IReadOnlyList<IReadOnlyList<ModelEditorCommandItem>> Toolbar = new IReadOnlyList<ModelEditorCommandItem>[] {
            new[] { GoToNavigation },
            new[] { Back, Forward },
            new[] { Save, Reload },
            new[] { Add, Delete, Clone, Copy, Paste, ResetDifferences, ShowDifferences, ShowUnusableNodes, MergeDifferences, GenerateContent },
            new[] { MoveUp, MoveDown },
            new[] { Grouping, CollapseAll },
            new[] { Preview, RefreshPreview, CustomizeLayout },
            new[] { ModelTree, Navigation },
            new[] { Close }
        };
        internal static readonly IReadOnlyList<IReadOnlyList<ModelEditorCommandItem>> TreeMenu = new IReadOnlyList<ModelEditorCommandItem>[] {
            new[] { Add, Delete, Clone, Copy, Paste },
            new[] { ResetDifferences, ShowDifferences, MergeDifferences, GenerateContent },
            new[] { MoveUp, MoveDown }
        };
        internal static IEnumerable<(ModelEditorCommandItem Item, bool BeginGroup)> Shown(IReadOnlyList<IReadOnlyList<ModelEditorCommandItem>> groups, ModelEditorToolbarState state) {
            for(int groupIndex = 0; groupIndex < groups.Count; groupIndex++) {
                bool beginGroup = groupIndex > 0;
                foreach(ModelEditorCommandItem item in groups[groupIndex]) {
                    if(item.IsShown(state)) {
                        yield return (item, beginGroup);
                        beginGroup = false;
                    }
                }
            }
        }
    }
}
