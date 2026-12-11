using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorEditedViews {
        readonly ModelEditorSession session;
        Dictionary<string, string?>? texts;
        internal ModelEditorEditedViews(ModelEditorSession session) {
            this.session = session;
        }
        internal void Refresh() {
            if(texts == null) {
                return;
            }
            foreach(string viewId in new List<string>(texts.Keys)) {
                texts[viewId] = Read(viewId);
            }
        }
        internal void Remember(string? viewId) {
            if(string.IsNullOrEmpty(viewId)) {
                return;
            }
            texts ??= new Dictionary<string, string?>();
            if(!texts.ContainsKey(viewId)) {
                texts[viewId] = Read(viewId);
            }
        }
        internal bool HaveChanged() {
            if(texts == null) {
                return false;
            }
            foreach(KeyValuePair<string, string?> view in texts) {
                string? text = view.Value != null ? Read(view.Key) : null;
                if(text != null && text != view.Value) {
                    return true;
                }
            }
            return false;
        }
        string? Read(string viewId) {
            try {
                ModelNode? view = session.Model.LastLayer.GetNodeInThisLayer("Views")?.GetNodeInThisLayer(viewId);
                return view != null ? new ModelXmlWriter().WriteToString(view, 0) : string.Empty;
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
                return null;
            }
        }
    }
}
