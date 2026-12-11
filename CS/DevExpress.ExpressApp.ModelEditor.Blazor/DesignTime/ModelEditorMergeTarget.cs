using System;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorMergeTarget {
        readonly Func<ModelEditorModelSource> createModuleSource;
        ModelEditorModelSource? moduleSource;

        public ModelEditorMergeTarget(Type moduleType, ModelDifferenceStore store, Func<ModelEditorModelSource> createModuleSource) {
            ModuleType = moduleType;
            Store = store;
            this.createModuleSource = createModuleSource;
        }
        public Type ModuleType { get; }
        public string ModuleName { get { return ModuleType.Assembly.GetName().Name!; } }
        public string FileName { get { return Store.Name; } }
        internal ModelDifferenceStore Store { get; }
        internal ModelEditorModelSource ModuleSource {
            get { return moduleSource ??= createModuleSource(); }
        }
        internal void DropModuleSource() {
            moduleSource = null;
        }
    }
}
