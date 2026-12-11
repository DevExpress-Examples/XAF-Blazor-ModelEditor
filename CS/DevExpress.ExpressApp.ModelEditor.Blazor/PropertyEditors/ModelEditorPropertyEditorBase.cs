using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorPropertyEditorBase : ComponentBase {
        [Parameter] public ModelEditorPropertyEditorContext Context { get; set; } = null!;
        private protected ModelEditorPropertyRow Row { get { return Context.Row; } }
        bool sameContext;
        public override Task SetParametersAsync(ParameterView parameters) {
            sameContext = Context != null && parameters.TryGetValue(nameof(Context), out ModelEditorPropertyEditorContext? context) && ReferenceEquals(context, Context);
            return base.SetParametersAsync(parameters);
        }
        protected override bool ShouldRender() {
            bool result = !sameContext;
            sameContext = false;
            return result;
        }
    }
}
