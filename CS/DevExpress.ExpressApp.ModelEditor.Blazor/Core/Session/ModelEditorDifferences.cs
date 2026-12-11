using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorDifferences {
        internal static string Write(ModelApplicationBase model, string aspect, ModelNode[]? targetNodes) {
            int aspectIndex = model.GetAspectIndex(aspect);
            StringBuilder result = new StringBuilder();
            HashSet<ModelNode> targets = new HashSet<ModelNode>(targetNodes ?? Array.Empty<ModelNode>());
            ModelXmlWriter writer = new ModelXmlWriter();
            foreach(ModelNode node in targets) {
                if(node == null || HasAncestorIn(node, targets)) {
                    continue;
                }
                ModelNode layerNode = ModelEditorHelper.GetNodeInLayer(node, model.LastLayer);
                string? xml = layerNode != null ? writer.WriteToString(layerNode, aspectIndex) : null;
                if(HasDifferences(xml, layerNode)) {
                    result.AppendLine(xml);
                }
            }
            return result.ToString();
        }
        static bool HasDifferences(string? xml, ModelNode? layerNode) {
            if(string.IsNullOrEmpty(xml)) {
                return false;
            }
            using(XmlReader reader = DevExpress.Utils.SafeXml.CreateReader(new StringReader(xml))) {
                reader.MoveToContent();
                if(!reader.IsEmptyElement) {
                    return true;
                }
                return reader.AttributeCount > (reader.GetAttribute(layerNode!.KeyValueName) != null ? 1 : 0);
            }
        }
        static bool HasAncestorIn(ModelNode node, HashSet<ModelNode> nodes) {
            for(ModelNode parent = node.Parent; parent != null; parent = parent.Parent) {
                if(nodes.Contains(parent)) {
                    return true;
                }
            }
            return false;
        }
    }
}
