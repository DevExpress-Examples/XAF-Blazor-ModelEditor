using System.ComponentModel;
using System.Net;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorDescriptionBase : ComponentBase {
        string? rowsKey;
        string? propertyDescription;
        [Parameter] public string? NodeDescription { get; set; }
        [Parameter] public string? RowsKey { get; set; }
        protected override void OnParametersSet() {
            if(RowsKey != rowsKey) {
                rowsKey = RowsKey;
                propertyDescription = null;
            }
        }
        internal void ShowProperty(string description) {
            if(description != propertyDescription) {
                propertyDescription = description;
                StateHasChanged();
            }
        }
        protected string? Text { get { return string.IsNullOrEmpty(propertyDescription) ? NodeDescription : propertyDescription; } }
        public static MarkupString ToMarkup(string? text) {
            string encoded = WebUtility.HtmlEncode(text ?? string.Empty);
            return new MarkupString(encoded
                .Replace("&lt;b&gt;", "<b>")
                .Replace("&lt;/b&gt;", "</b>")
                .Replace("&lt;br&gt;", "<br>"));
        }
    }
}
