using System;
using DevExpress.Data.Filtering.Helpers;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorCriteriaLexer : CriteriaLexer {
        public ModelEditorCriteriaLexer(string text) : base(text) { }
        protected override object? ExtractUserValue(string tag, string data) {
            try {
                return base.ExtractUserValue(tag, data);
            }
            catch(Exception) {
                return null;
            }
        }
    }
}
