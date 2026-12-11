using System.ComponentModel;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorLayer {
        public const string ApplicationLayerId = ModelEditingTarget.ApplicationLayerId;
        internal ModelEditorLayer(string id, string? projectFile = null) {
            Id = id;
            Target = ModelEditingTarget.ForLayer(id);
            ProjectFile = projectFile;
        }
        public string Id { get; }
        public bool IsOwnDifferences { get { return Target.Kind == ModelEditingTargetKind.OwnDifferences; } }
        public bool IsApplicationLayer { get { return Target.Kind == ModelEditingTargetKind.ApplicationLayer; } }
        public string? ProjectFile { get; }
        public ModelEditingTarget Target { get; }
    }
}
