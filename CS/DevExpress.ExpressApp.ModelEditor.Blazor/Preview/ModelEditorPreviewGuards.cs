using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPreviewGuards {
        readonly List<ModelEditorPreviewGuard> guards = new List<ModelEditorPreviewGuard>();
        volatile int count;
        public void Add(ModelEditorPreviewGuard guard) {
            lock(guards) {
                guards.Add(guard);
                count = guards.Count;
            }
        }
        internal void Remove(ModelEditorPreviewGuard guard) {
            lock(guards) {
                guards.Remove(guard);
                count = guards.Count;
            }
        }
        public void OnObjectSpaceCreated(IObjectSpace objectSpace) {
            if(count == 0) {
                return;
            }
            ModelEditorPreviewGuard[] current;
            lock(guards) {
                current = guards.ToArray();
            }
            foreach(ModelEditorPreviewGuard guard in current) {
                guard.Guard(objectSpace);
            }
        }
    }
}
