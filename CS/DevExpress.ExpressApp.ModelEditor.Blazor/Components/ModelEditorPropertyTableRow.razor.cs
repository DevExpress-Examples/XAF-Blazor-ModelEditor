using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorPropertyTableRowBase : ModelEditorPartBase<(ModelEditorPropertyRow Row, bool Highlighted)> {
        ModelEditorPropertyRow? editorRow;
        [Parameter] public ModelEditorPropertyRow Row { get; set; } = null!;
        [Parameter] public bool Highlighted { get; set; }
        [Parameter] public ModelEditorPropertyPanelBase Panel { get; set; } = null!;
        private protected Dictionary<string, object> EditorParameters { get; private set; } = null!;

        private protected override (ModelEditorPropertyRow Row, bool Highlighted) Shown {
            get { return (Row, Highlighted); }
        }
        protected override void OnParametersSet() {
            if(!ReferenceEquals(editorRow, Row)) {
                editorRow = Row;
                EditorParameters = new Dictionary<string, object> {
                    { nameof(ModelEditorPropertyEditorBase.Context), new ModelEditorPropertyEditorContext(Row, Panel.Editing) }
                };
            }
        }
        private protected static (string? ImageName, string? Text) GetNameMark(ModelEditorPropertyRow row) {
            if(row.IsLocalizable) {
                return (ModelEditorImageNames.LocalizableProperty, ModelEditorTexts.LocalizableProperty);
            }
            if(row.IsKey) {
                return (ModelEditorImageNames.KeyProperty, ModelEditorTexts.KeyProperty);
            }
            if(row.IsRequired) {
                return (ModelEditorImageNames.RequiredProperty, ModelEditorTexts.RequiredProperty);
            }
            return (null, null);
        }
        private protected string? RowClass {
            get {
                string? result = Row.HasValueInEditedLayer ? "xaf-me-modified" : null;
                if(Highlighted) {
                    result = result == null ? "xaf-me-highlighted" : result + " xaf-me-highlighted";
                }
                return result;
            }
        }
        private protected EventCallback<FocusEventArgs> ShowDescriptionOnFocus {
            get {
                ModelEditorPropertyPanelBase panel = Panel;
                string description = Row.Description;
                return ModelEditorNoRender.Callback<FocusEventArgs>(() => panel.ShowDescription(description));
            }
        }
        private protected Task GoToCalculatedSourceAsync() {
            return Panel.GoToCalculatedSourceAsync(Row);
        }
        private protected Task OnCalculatedSourceKeyDownAsync(KeyboardEventArgs e) {
            return e.Key == "Enter" ? GoToCalculatedSourceAsync() : Task.CompletedTask;
        }
        private protected Task GoToValueAsync() {
            return Panel.Editing.GoToValueAsync(Row);
        }
        private protected Task ClearValueAsync() {
            return Panel.Editing.ClearValueAsync(Row);
        }
        private protected void EditCriteria() {
            Panel.Editing.EditCriteria(Row);
        }
    }
}
