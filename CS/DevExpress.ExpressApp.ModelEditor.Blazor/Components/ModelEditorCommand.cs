using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public enum ModelEditorCommand {
        GoToNavigation,
        Back,
        Forward,
        Save,
        Reload,
        Add,
        Delete,
        Clone,
        Copy,
        Paste,
        ResetDifferences,
        ShowDifferences,
        ShowUnusableNodes,
        MergeDifferences,
        GenerateContent,
        MoveUp,
        MoveDown,
        Grouping,
        CollapseAll,
        Preview,
        RefreshPreview,
        CustomizeLayout,
        ModelTree,
        Navigation,
        Close
    }
}
