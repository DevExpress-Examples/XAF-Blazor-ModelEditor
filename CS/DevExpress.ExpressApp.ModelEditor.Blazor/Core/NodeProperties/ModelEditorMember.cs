using System;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorMember {
        internal ModelEditorMember(string name, Type memberType, bool canExpand) {
            Name = name;
            MemberType = memberType;
            CanExpand = canExpand;
        }
        public string Name { get; }
        public Type MemberType { get; }
        public bool CanExpand { get; }
    }
}
