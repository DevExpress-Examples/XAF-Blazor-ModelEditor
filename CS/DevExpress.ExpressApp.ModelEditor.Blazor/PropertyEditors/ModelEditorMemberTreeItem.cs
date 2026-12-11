using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorMemberTreeItem {
        readonly ModelEditorPropertyEditorContext context;
        readonly Type memberType;
        IReadOnlyList<ModelEditorMemberTreeItem>? children;

        ModelEditorMemberTreeItem(ModelEditorPropertyEditorContext context, ModelEditorMember member, string? parentPath) {
            this.context = context;
            memberType = member.MemberType;
            Name = member.Name;
            HasChildren = member.CanExpand;
            Path = parentPath == null ? member.Name : parentPath + "." + member.Name;
        }
        internal static List<ModelEditorMemberTreeItem> Create(ModelEditorPropertyEditorContext context, Type type, string? parentPath) {
            List<ModelEditorMemberTreeItem> result = new List<ModelEditorMemberTreeItem>();
            foreach(ModelEditorMember member in context.LoadMembers(type)) {
                result.Add(new ModelEditorMemberTreeItem(context, member, parentPath));
            }
            return result;
        }
        public string Name { get; }
        public bool HasChildren { get; }
        public IEnumerable<ModelEditorMemberTreeItem> Children {
            get { return children ??= HasChildren ? Create(context, memberType, Path) : Array.Empty<ModelEditorMemberTreeItem>(); }
        }
        internal string Path { get; }
    }
}
