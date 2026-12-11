using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorSearchState {
        readonly ModelEditorSession session;
        readonly Func<int> getGeneration;
        ModelEditorNodeSearch? search;
        ModelEditorSchemaFilter? schemaFilter;
        internal ModelEditorSearchState(ModelEditorSession session, Func<int> getGeneration) {
            this.session = session;
            this.getGeneration = getGeneration;
        }
        ModelEditorNodeService Nodes { get { return session.Nodes; } }
        internal string Text { get; private set; } = string.Empty;
        internal IReadOnlyList<ModelEditorSearchItem> Roots { get; private set; } = Array.Empty<ModelEditorSearchItem>();
        internal IReadOnlyList<ModelEditorSearchItem> Matches { get; private set; } = Array.Empty<ModelEditorSearchItem>();
        internal bool IsOutdated { get; private set; }
        internal bool ReadsModel { get { return search == null || search.ReadNodeCount == 0; } }
        internal int Version { get; private set; }
        [MemberNotNull(nameof(search))]
        ModelEditorNodeSearch GetSearch() {
            if(search == null || search.Root != session.Model) {
                search = new ModelEditorNodeSearch(Nodes, session.Model);
                schemaFilter = new ModelEditorSchemaFilter(search.GetSchema());
            }
            return search;
        }
        internal Exception? Find(string? text) {
            Text = text ?? string.Empty;
            return Run();
        }
        internal void Close() {
            Find(string.Empty);
            search?.Reset();
        }
        Exception? Run() {
            Version++;
            IsOutdated = false;
            Roots = Array.Empty<ModelEditorSearchItem>();
            Matches = Array.Empty<ModelEditorSearchItem>();
            if(Text.Length == 0) {
                return null;
            }
            try {
                ModelEditorSearchResult result = GetSearch().Find(Text, schemaFilter)!;
                List<ModelEditorSearchItem> matches = new List<ModelEditorSearchItem>(result.Matches.Count);
                Roots = new[] { CreateItem(null, result.Root, matches, getGeneration()) };
                Matches = matches;
                return search.ReadError;
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
                return e;
            }
        }
        ModelEditorSearchItem CreateItem(ModelEditorSearchItem? parent, ModelEditorSearchNode node, List<ModelEditorSearchItem> matches, int generation) {
            ModelEditorSearchItem item = new ModelEditorSearchItem(parent, generation, node.Node, node.Text, Nodes.GetImageName(node.Node), node.IsMatch);
            if(item.IsMatch) {
                matches.Add(item);
            }
            foreach(ModelEditorSearchNode child in node.Children) {
                CreateItem(item, child, matches, generation);
            }
            return item;
        }
        internal void MarkOutdated() {
            search?.Reset();
            if(Roots.Count > 0 && !IsOutdated) {
                IsOutdated = true;
                Version++;
            }
        }
        internal void RefreshTexts(ModelNode node) {
            search?.Reset();
            if(IsOutdated || Roots.Count == 0) {
                return;
            }
            string text = Nodes.GetDisplayValue(node);
            bool changed = false;
            foreach(ModelEditorSearchItem root in Roots) {
                changed |= RefreshTexts(root, node, text);
            }
            if(changed) {
                Version++;
            }
        }
        static bool RefreshTexts(ModelEditorSearchItem item, ModelNode node, string text) {
            bool changed = false;
            if(item.Node == node && item.Text != text) {
                item.Text = text;
                changed = true;
            }
            foreach(ModelEditorSearchItem child in item.Children) {
                changed |= RefreshTexts(child, node, text);
            }
            return changed;
        }
        internal ModelEditorSchemaNode Schema { get { return GetSearch().GetSchema(); } }
        internal bool IsSchemaFiltered { get { return schemaFilter != null && !schemaFilter.IsEmpty; } }
        internal bool IsSchemaChecked(ModelEditorSchemaNode type) {
            return schemaFilter == null || schemaFilter.IsChecked(type);
        }
        internal Exception? SetSchemaChecked(ModelEditorSchemaNode type, bool value) {
            ModelEditorSchemaNode? root = type;
            while(root?.Parent != null) {
                root = root.Parent;
            }
            if(root == null || root != GetSearch().GetSchema()) {
                return null;
            }
            schemaFilter!.SetChecked(type, value);
            return Run();
        }
    }
}
