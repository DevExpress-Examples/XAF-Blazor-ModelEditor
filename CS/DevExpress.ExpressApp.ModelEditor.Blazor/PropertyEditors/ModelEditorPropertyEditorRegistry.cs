using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPropertyEditorRegistry {
        public static readonly ModelEditorPropertyEditorRegistry Default = CreateDefault();
        readonly List<(Func<ModelEditorPropertyRow, bool> Condition, Type ComponentType)> registrations = new List<(Func<ModelEditorPropertyRow, bool>, Type)>();

        ModelEditorPropertyEditorRegistry() { }
        void Register(Func<ModelEditorPropertyRow, bool> condition, Type componentType) {
            registrations.Add((condition, componentType));
        }
        public Type GetEditorType(ModelEditorPropertyRow row) {
            foreach((Func<ModelEditorPropertyRow, bool> condition, Type componentType) in registrations) {
                if(condition(row)) {
                    return componentType;
                }
            }
            return typeof(ModelEditorReadOnlyEditor);
        }
        static ModelEditorPropertyEditorRegistry CreateDefault() {
            ModelEditorPropertyEditorRegistry result = new ModelEditorPropertyEditorRegistry();
            result.Register(row => row.UnderlyingType == typeof(bool), typeof(ModelEditorCheckEditor));
            result.Register(row => row.IsFlagsEnum, typeof(ModelEditorFlagsEditor));
            result.Register(row => row.HasLookup, typeof(ModelEditorLookupEditor));
            result.Register(row => row.IsReadOnly, typeof(ModelEditorReadOnlyEditor));
            result.Register(row => row.IsImageName, typeof(ModelEditorImageEditor));
            result.Register(row => row.IsMultiline, typeof(ModelEditorMemoEditor));
            result.Register(row => row.MemberPathClass != null, typeof(ModelEditorMemberPathEditor));
            result.Register(row => row.UnderlyingType == typeof(System.Drawing.Color), typeof(ModelEditorColorEditor));
            result.Register(row => row.CanEditAsText, typeof(ModelEditorTextEditor));
            return result;
        }
    }
}
