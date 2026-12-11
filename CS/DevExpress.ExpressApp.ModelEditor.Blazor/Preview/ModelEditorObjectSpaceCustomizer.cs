using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorObjectSpaceCustomizer : DevExpress.ExpressApp.Core.IObjectSpaceCustomizer, DevExpress.ExpressApp.Core.INonSecuredObjectSpaceCustomizer {
        readonly ModelEditorPreviewGuards guards;
        public ModelEditorObjectSpaceCustomizer(ModelEditorPreviewGuards guards) {
            this.guards = guards;
        }
        public void OnObjectSpaceCreated(IObjectSpace objectSpace) {
            guards.OnObjectSpaceCreated(objectSpace);
        }
        public void OnNonSecuredObjectSpaceCreated(IObjectSpace objectSpace) {
            guards.OnObjectSpaceCreated(objectSpace);
        }
    }
}
