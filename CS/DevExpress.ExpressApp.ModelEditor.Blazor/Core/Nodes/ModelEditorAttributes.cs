using System;
using System.Collections.Concurrent;
using DevExpress.ExpressApp.Utils.Reflection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorAttributes<TAttribute> where TAttribute : Attribute {
        static readonly ConcurrentDictionary<Type, TAttribute[]> attributes = new ConcurrentDictionary<Type, TAttribute[]>();
        internal static TAttribute[] Of(Type type) {
            return attributes.GetOrAdd(type, static key => AttributeHelper.GetAttributesConsideringInterfaces<TAttribute>(key, true) ?? Array.Empty<TAttribute>());
        }
        internal static TAttribute? FirstOf(Type type) {
            TAttribute[] result = Of(type);
            return result.Length > 0 ? result[0] : null;
        }
    }
}
