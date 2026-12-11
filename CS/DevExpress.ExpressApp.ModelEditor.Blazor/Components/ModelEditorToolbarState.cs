using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed record ModelEditorToolbarState {
        public static readonly ModelEditorToolbarState None = new ModelEditorToolbarState();
        public ModelEditorCommandState Commands { get; init; } = ModelEditorCommandState.None;
        public string Language { get; init; } = string.Empty;
        public bool OffersMerge { get; init; }
        public bool Grouped { get; init; }
        public bool Previewing { get; init; }
        public bool PreviewUnavailable { get; init; }
        public bool PreviewShows { get; init; }
        public bool CustomizingLayout { get; init; }
        public bool CanCustomizeLayout { get; init; }
        public bool ShowModelTree { get; init; }
        public bool ShowNavigation { get; init; }
    }
}
