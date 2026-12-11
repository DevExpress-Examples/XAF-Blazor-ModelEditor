using System.Diagnostics.CodeAnalysis;
using DevExpress.ExpressApp.Utils;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorWinFormsEditors {
        internal const string ImageGallery = "DevExpress.ExpressApp.Win.Core.ModelEditor.ImageGalleryModelEditorControl";
        internal const string Criteria = "DevExpress.ExpressApp.Win.Core.ModelEditor.CriteriaModelEditorControl";
        internal const string Expression = "DevExpress.ExpressApp.Win.Core.ModelEditor.ExpressionModelEditorControl";
        internal static readonly string MultilineString = GetTypeName(Constants.MultilineStringEditorType);
        internal static bool Is(string? editorTypeName, string editor) {
            return GetTypeName(editorTypeName) == editor;
        }
        [return: NotNullIfNotNull(nameof(assemblyQualifiedName))]
        internal static string? GetTypeName(string? assemblyQualifiedName) {
            if(assemblyQualifiedName == null) {
                return null;
            }
            int comma = assemblyQualifiedName.IndexOf(',');
            return (comma < 0 ? assemblyQualifiedName : assemblyQualifiedName[..comma]).Trim();
        }
    }
}
