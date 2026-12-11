using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorDifferencesFooterBase : ModelEditorPartBase<(ModelEditorDifferencesWindow Window, string Aspect, bool? Copied, IReadOnlyList<string> Aspects)> {
        [Parameter] public ModelEditorDifferencesWindow Window { get; set; } = null!;
        [Parameter] public IReadOnlyList<string> Aspects { get; set; } = null!;
        [Parameter] public string InputId { get; set; } = null!;
        [Parameter] public EventCallback<string> ShowIn { get; set; }
        [Parameter] public EventCallback Copy { get; set; }

        private protected override (ModelEditorDifferencesWindow Window, string Aspect, bool? Copied, IReadOnlyList<string> Aspects) Shown {
            get { return (Window, Window.Aspect, Window.Copied, Aspects); }
        }
    }
}
