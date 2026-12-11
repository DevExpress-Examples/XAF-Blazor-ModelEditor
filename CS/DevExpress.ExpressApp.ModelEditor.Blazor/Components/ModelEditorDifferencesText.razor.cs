using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorDifferencesTextBase : ModelEditorPartBase<(ModelEditorDifferencesWindow Window, string Aspect, IReadOnlyList<string> Aspects, int Rows)> {
        [Parameter] public ModelEditorDifferencesWindow Window { get; set; } = null!;
        [Parameter] public IReadOnlyList<string> Aspects { get; set; } = null!;
        [Parameter] public int Rows { get; set; }
        [Parameter] public EventCallback<string> ShowIn { get; set; }
        internal ElementReference Element { get; private protected set; }

        private protected override (ModelEditorDifferencesWindow Window, string Aspect, IReadOnlyList<string> Aspects, int Rows) Shown {
            get { return (Window, Window.Aspect, Aspects, Rows); }
        }
    }
}
