using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorPropertyPanelBase : ModelEditorPartBase<(IReadOnlyList<ModelEditorPropertyRow> Rows, string RowsKey, string? Hint, string? HighlightedProperty, string? NodeDescription)> {
        bool scrollToHighlightedRow;
        internal const string HighlightedRowId = "xaf-me-highlighted-row";

        [Parameter] public IReadOnlyList<ModelEditorPropertyRow> Rows { get; set; } = Array.Empty<ModelEditorPropertyRow>();
        [Parameter] public string RowsKey { get; set; } = string.Empty;
        [Parameter] public string? Hint { get; set; }
        [Parameter] public string? HighlightedProperty { get; set; }
        [Parameter] public string? NodeDescription { get; set; }
        [Parameter] public ModelEditorPropertyPanelState State { get; set; } = null!;
        [Parameter] public IModelEditorPropertyEditing Editing { get; set; } = null!;
        [Inject] IModelEditorScripts Scripts { get; set; } = null!;
        private protected ModelEditorDescriptionBase? Description { get; set; }

        private protected override (IReadOnlyList<ModelEditorPropertyRow> Rows, string RowsKey, string? Hint, string? HighlightedProperty, string? NodeDescription) Shown {
            get { return (Rows, RowsKey, Hint, HighlightedProperty, NodeDescription); }
        }
        protected override async Task OnAfterRenderAsync(bool firstRender) {
            if(scrollToHighlightedRow) {
                scrollToHighlightedRow = false;
                await Scripts.ScrollIntoViewByIdAsync(HighlightedRowId);
            }
        }
        private protected bool PropertiesByCategory { get { return State.ByCategory; } }
        private protected void SetPropertiesByCategory(bool byCategory) {
            State.ByCategory = byCategory;
            RequestRender();
        }
        private protected IEnumerable<ModelEditorPropertyRow> PropertyRows {
            get {
                if(PropertiesByCategory) {
                    return Rows;
                }
                List<ModelEditorPropertyRow> result = new List<ModelEditorPropertyRow>(Rows);
                result.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase));
                return result;
            }
        }
        private protected bool IsCollapsed(string category) {
            return State.IsCollapsed(category);
        }
        private protected void ToggleCategory(string category) {
            State.Toggle(category);
            RequestRender();
        }
        private protected void OnCategoryKeyDown(KeyboardEventArgs e, string category) {
            if(e.Key is "Enter" or " ") {
                ToggleCategory(category);
            }
        }
        internal async Task GoToCalculatedSourceAsync(ModelEditorPropertyRow row) {
            if(await Editing.GoToCalculatedSourceAsync(row)) {
                scrollToHighlightedRow = true;
                RequestRender();
                StateHasChanged();
            }
        }
        internal void ShowDescription(string description) {
            Description?.ShowProperty(description);
        }
    }
}
