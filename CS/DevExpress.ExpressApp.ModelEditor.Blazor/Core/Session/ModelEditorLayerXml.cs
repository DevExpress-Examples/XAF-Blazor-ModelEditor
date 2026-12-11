using System.Collections.Generic;
using System.IO;
using System.Xml;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorLayerXml {
        internal static string? FindValueNotInXml(ModelApplicationBase layer, out string? nodePath, out string? language) {
            nodePath = null;
            language = null;
            foreach(KeyValuePair<string, string> aspect in ModelEditorAspects.WriteByAspect(layer, layer)) {
                string? error = FindValueNotInXml(layer, aspect.Value, out nodePath);
                if(error != null) {
                    language = ModelEditorAspects.GetLanguage(aspect.Key);
                    return error;
                }
            }
            return null;
        }
        static string? FindValueNotInXml(ModelApplicationBase layer, string xml, out string? nodePath) {
            nodePath = null;
            XmlReaderSettings settings = new XmlReaderSettings { CheckCharacters = false, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = true };
            List<KeyValuePair<string, List<KeyValuePair<string, string>>>> elements = new List<KeyValuePair<string, List<KeyValuePair<string, string>>>>();
            using XmlReader reader = XmlReader.Create(new StringReader(xml), settings);
            while(reader.Read()) {
                if(reader.NodeType != XmlNodeType.Element) {
                    continue;
                }
                elements.RemoveRange(reader.Depth, elements.Count - reader.Depth);
                List<KeyValuePair<string, string>> attributes = new List<KeyValuePair<string, string>>();
                string? error = null;
                string elementName = reader.Name;
                if(reader.MoveToFirstAttribute()) {
                    do {
                        attributes.Add(new KeyValuePair<string, string>(reader.Name, reader.Value));
                        string? characterError = error == null ? ModelEditorValueRules.GetXmlCharacterError(reader.Value) : null;
                        if(characterError != null) {
                            error = reader.Name + ": " + characterError;
                        }
                    } while(reader.MoveToNextAttribute());
                    reader.MoveToElement();
                }
                elements.Add(new KeyValuePair<string, List<KeyValuePair<string, string>>>(elementName, attributes));
                if(error != null) {
                    nodePath = ModelEditorHelper.GetModelNodePath(FindLayerNode(layer, elements));
                    return error;
                }
            }
            return null;
        }
        static ModelNode FindLayerNode(ModelApplicationBase layer, List<KeyValuePair<string, List<KeyValuePair<string, string>>>> elements) {
            ModelNode node = layer;
            for(int index = 1; index < elements.Count; index++) {
                ModelNode? child = null;
                foreach(KeyValuePair<string, string> attribute in elements[index].Value) {
                    ModelNode? candidate = node.GetNodeInThisLayer(attribute.Value);
                    if(candidate != null && candidate.KeyValueName == attribute.Key) {
                        child = candidate;
                        break;
                    }
                }
                child ??= node.GetNodeInThisLayer(elements[index].Key);
                if(child == null) {
                    break;
                }
                node = child;
            }
            return node;
        }
    }
}
