using System.Collections.Generic;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Utils;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorAspects {
        internal static string GetLanguage(string? aspect) {
            return string.IsNullOrEmpty(aspect) ? CaptionHelper.DefaultLanguage : aspect;
        }
        internal static List<KeyValuePair<string, string>> WriteByAspect(ModelNode node, ModelApplicationBase aspects) {
            ModelXmlWriter writer = new ModelXmlWriter();
            List<KeyValuePair<string, string>> result = new List<KeyValuePair<string, string>>();
            for(int aspectIndex = 0; aspectIndex < aspects.AspectCount; aspectIndex++) {
                string xml = writer.WriteToString(node, aspectIndex);
                if(!string.IsNullOrEmpty(xml)) {
                    result.Add(new KeyValuePair<string, string>(aspects.GetAspect(aspectIndex), xml));
                }
            }
            return result;
        }
    }
}
