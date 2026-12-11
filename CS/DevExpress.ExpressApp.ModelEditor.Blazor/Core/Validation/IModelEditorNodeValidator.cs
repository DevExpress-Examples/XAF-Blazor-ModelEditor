using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public interface IModelEditorNodeValidator {
        ModelEditorValidationResult Validate(ModelNode node);
    }
}
