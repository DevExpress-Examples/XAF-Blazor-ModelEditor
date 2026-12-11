using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorClipboard {
        internal IReadOnlyList<string> Paths { get; private set; } = Array.Empty<string>();
        internal ModelNode[] TypeSamples { get; private set; } = Array.Empty<ModelNode>();
        internal bool IsEmpty { get { return TypeSamples.Length == 0; } }
        internal void Keep(IReadOnlyList<string> paths, ModelNode[] typeSamples) {
            Paths = paths;
            TypeSamples = typeSamples;
        }
        internal void Clear() {
            Paths = Array.Empty<string>();
            TypeSamples = Array.Empty<ModelNode>();
        }
    }
}
