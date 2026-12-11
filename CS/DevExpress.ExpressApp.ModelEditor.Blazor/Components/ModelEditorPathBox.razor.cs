using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorPathBoxBase : ModelEditorPartBase<(string? Text, string Language)> {
        string? takenText;

        [Parameter] public string? Text { get; set; }
        [Parameter] public string Language { get; set; } = string.Empty;
        [Parameter] public Func<string?, Task> Go { get; set; } = null!;
        private protected string? BoxText { get; set; }

        protected override void OnParametersSet() {
            if(Text != takenText) {
                takenText = Text;
                BoxText = Text;
            }
        }
        private protected override (string? Text, string Language) Shown { get { return (takenText, Language); } }
        private protected Task GoAsync() {
            return Go(BoxText);
        }
        private protected Task OnKeyDownAsync(KeyboardEventArgs e) {
            return e.Key == "Enter" ? GoAsync() : Task.CompletedTask;
        }
    }
}
