using System.ComponentModel;
using DevExpress.ExpressApp.Model;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorSessionOptions {
        public bool ReadOnly { get; set; }
        public IModelEditorNodeValidator? Validator { get; set; }
        public FastModelEditorHelper? Helper { get; set; }
        internal bool LoadsAtLogon { get; set; }
        internal bool RefusesCostlyCriteria { get; set; }
    }
}
