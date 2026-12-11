using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.Utils;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorSession {
        readonly ModelApplicationBase model;
        readonly ModelDifferenceStore? store;
        readonly FastModelEditorHelper helper;
        readonly ModelEditorNodeService nodes;
        readonly ModelEditorPropertyService properties;
        readonly ModelEditorNodeOrdering ordering;
        readonly ModelEditorNodeFactory factory;
        readonly ModelEditorNodeMoves moves;
        readonly bool loadsAtLogon;
        readonly bool refusesCostlyCriteria;

        public ModelEditorSession(ModelApplicationBase model, ModelDifferenceStore? store, ModelEditorSessionOptions? options = null) {
            ArgumentNullException.ThrowIfNull(model);
            this.model = model;
            this.store = store;
            helper = options?.Helper ?? new FastModelEditorHelper();
            ReadOnly = options != null && options.ReadOnly;
            loadsAtLogon = options != null && options.LoadsAtLogon;
            refusesCostlyCriteria = options != null && options.RefusesCostlyCriteria;
            Validator = options?.Validator;
            nodes = new ModelEditorNodeService(helper);
            properties = new ModelEditorPropertyService(helper);
            ordering = new ModelEditorNodeOrdering(nodes);
            factory = new ModelEditorNodeFactory(nodes);
            moves = new ModelEditorNodeMoves(helper, nodes, ordering);
        }

        public ModelApplicationBase Model { get { return model; } }
        internal ModelDifferenceStore? Store { get { return store; } }
        public ModelEditorNodeService Nodes { get { return nodes; } }
        public ModelEditorPropertyService Properties { get { return properties; } }

        #region modified flag
        public bool ReadOnly { get; }
        public bool IsModified { get; private set; }
        public long ChangeCount { get; private set; }
        bool TryBeginChange() {
            if(ReadOnly) {
                return false;
            }
            IsModified = true;
            ChangeCount++;
            return true;
        }
        public bool MarkModified() {
            return TryBeginChange();
        }
        bool TryChange(Action change) {
            bool wasModified = IsModified;
            if(!TryBeginChange()) {
                return false;
            }
            try {
                change();
            }
            catch(DuplicateModelNodeIdException) {
                IsModified = wasModified;
                ChangeCount--;
                throw;
            }
            return true;
        }
        #endregion

        #region save and reload
        public bool CanSave { get { return IsModified && !ReadOnly; } }
        public bool Save() {
            LastSaveRefused = false;
            if(!CanSave) {
                return false;
            }
            if(FindValueNotInXml(out _, out _) != null) {
                LastSaveRefused = true;
                return false;
            }
            if(store != null) {
                store.SaveDifference(model.LastLayer);
                if(store is IModelDifferenceStoreWriteReport report && !report.LastSaveWritten) {
                    LastSaveRefused = true;
                    return false;
                }
            }
            IsModified = false;
            return true;
        }
        public bool LastSaveRefused { get; private set; }
        internal string? FindValueNotInXml(out string? nodePath, out string? language) {
            return ModelEditorLayerXml.FindValueNotInXml(model.LastLayer, out nodePath, out language);
        }
        static bool IsRemovalMark(ModelNode layerNode) {
            return layerNode.IsRemovedNode && !layerNode.IsNewNode;
        }
        public bool Reload() {
            if(ReadOnly) {
                return false;
            }
            ModelEditorHelper.RereadLastLayer((IModelApplication)model, store);
            IsModified = false;
            ChangeCount++;
            return true;
        }
        #endregion

        #region values
        public bool CanSetValue(ModelNode node, string propertyName) {
            return !ReadOnly && node != null && !string.IsNullOrEmpty(propertyName) && !properties.IsReadOnly(node, propertyName) && !IsOfTheApplicationsLayersOnly(node, propertyName);
        }
        internal bool CanSetValue(ModelNode node, ModelEditorPropertyInfo info) {
            return !ReadOnly && !info.IsReadOnly && !IsOfTheApplicationsLayersOnly(node, info.Name);
        }
        public bool SetValue(ModelNode node, string propertyName, object? value) {
            return TrySetValue(node, propertyName, value, out _);
        }
        internal bool TrySetValue(ModelNode node, string propertyName, object? value, out string? error) {
            error = null;
            bool isKey = properties.IsKey(node, propertyName);
            if(!CanSetValue(node, propertyName)) {
                return false;
            }
            if(isKey && !IsAddressableId(value as string)) {
                error = string.IsNullOrEmpty(value as string) ? null : ModelEditorTexts.KeyWithPathSeparatorAtAnEnd;
                return false;
            }
            error = ModelEditorValueRules.GetError(node, propertyName, value, refusesCostlyCriteria);
            return error == null && TryChange(() => node.SetValue(propertyName, value));
        }
        public bool CanClearValue(ModelNode node, string propertyName) {
            return CanClear(properties.IsKey(node, propertyName), properties.IsReadOnly(node, propertyName), properties.HasValueInEditedLayer(node, propertyName))
                && !IsOfTheApplicationsLayersOnly(node, propertyName);
        }
        internal bool CanClearValue(ModelNode node, ModelEditorPropertyInfo info) {
            return CanClear(info.IsKey, info.IsReadOnly, info.HasValueInEditedLayer) && !IsOfTheApplicationsLayersOnly(node, info.Name);
        }
        bool CanClear(bool isKey, bool isReadOnly, bool hasValueInEditedLayer) {
            return !ReadOnly && !isKey && !isReadOnly && hasValueInEditedLayer;
        }
        public bool ClearValue(ModelNode node, string propertyName) {
            return CanClearValue(node, propertyName) && TryChange(() => node.ClearValue(propertyName, CurrentAspect));
        }
        #endregion

        #region what the application's own layers only hold
        const string ChartSettingTypeName = "SettingTypeName";
        internal bool IsOfTheApplicationsLayersOnly(ModelNode? node, string propertyName) {
            return loadsAtLogon && (IsAppliedAtTheFirstSetupOnly(node, propertyName) || NamesATypeTheViewMakes(node, propertyName));
        }
        static bool IsAppliedAtTheFirstSetupOnly(ModelNode? node, string propertyName) {
            return (node is IModelMember { IsCustom: true } && propertyName is nameof(IModelMember.Type) or nameof(IModelMember.IsCalculated) or nameof(IModelMember.Expression))
                || node is IModelImageSource;
        }
        internal static bool NamesATypeTheViewMakes(ModelNode? node, string propertyName) {
            return (node is IModelControlDetailItem && propertyName == nameof(IModelControlDetailItem.ControlTypeName))
                || (node is IModelListView && propertyName == ChartSettingTypeName);
        }
        bool TakesNoNodeOfTheApplicationsLayersOnly(ModelNode? list) {
            return loadsAtLogon && list is IModelBOModelClassMembers or IModelImageSources;
        }
        bool IsOfTheApplicationsLayersOnly(Type nodeType) {
            return loadsAtLogon && typeof(IModelControlDetailItem).IsAssignableFrom(nodeType);
        }
        bool HasNodeOfTheApplicationsLayersOnly(ModelNode[]? nodesToAdd) {
            if(nodesToAdd == null) {
                return false;
            }
            foreach(ModelNode node in nodesToAdd) {
                if(node != null && IsOfTheApplicationsLayersOnly(node.GetType())) {
                    return true;
                }
            }
            return false;
        }
        IReadOnlyDictionary<string, Type> WithoutTypesOfTheApplicationsLayersOnly(IReadOnlyDictionary<string, Type> types) {
            if(!loadsAtLogon) {
                return types;
            }
            Dictionary<string, Type> result = new Dictionary<string, Type>();
            foreach(KeyValuePair<string, Type> item in types) {
                if(!IsOfTheApplicationsLayersOnly(item.Value)) {
                    result.Add(item.Key, item.Value);
                }
            }
            return result;
        }
        Type? FindCreatableType(ModelNode parent, Type type) {
            Type? result = TakesNoNodeOfTheApplicationsLayersOnly(parent) || ModelEditorNodePaths.TakesNoChildWithinTheBound(parent) ? null : nodes.FindCreatableType(parent, type);
            return result != null && IsOfTheApplicationsLayersOnly(result) ? null : result;
        }
        #endregion

        #region nodes
        public bool CanResetDifferences(params ModelNode[] targetNodes) {
            return !ReadOnly && CanShowDifferences(targetNodes);
        }
        public bool CanShowDifferences(params ModelNode[] targetNodes) {
            if(targetNodes == null) {
                return false;
            }
            foreach(ModelNode node in targetNodes) {
                if(nodes.IsModified(node)) {
                    return true;
                }
            }
            return false;
        }
        public string GetDifferencesXml(params ModelNode[] targetNodes) {
            return GetDifferencesXml(CurrentAspect, targetNodes);
        }
        public string GetDifferencesXml(string aspect, params ModelNode[]? targetNodes) {
            return ModelEditorDifferences.Write(model, aspect, targetNodes);
        }
        public bool ResetDifferences(params ModelNode[] targetNodes) {
            return CanResetDifferences(targetNodes) && TryChange(() => {
                foreach(ModelNode node in targetNodes) {
                    node?.Undo();
                }
            });
        }
        public IReadOnlyDictionary<string, Type> GetCreatableTypes(ModelNode node) {
            return ReadOnly || TakesNoNodeOfTheApplicationsLayersOnly(node) || ModelEditorNodePaths.TakesNoChildWithinTheBound(node)
                ? ReadOnlyDictionary<string, Type>.Empty : WithoutTypesOfTheApplicationsLayersOnly(nodes.GetCreatableTypes(node));
        }
        public bool CanAddNode(ModelNode parent, Type type) {
            return !ReadOnly && FindCreatableType(parent, type) != null;
        }
        static bool IsAddressableId([NotNullWhen(true)] string? id) {
            return !string.IsNullOrEmpty(id) && !id.StartsWith('\\') && !id.EndsWith('\\');
        }
        public ModelNode? AddNode(ModelNode parent, Type type, string? id = null) {
            if(id != null && (!IsAddressableId(id) || ModelEditorValueRules.GetXmlCharacterError(id) != null)) {
                return null;
            }
            Type? creatableType = ReadOnly ? null : FindCreatableType(parent, type);
            if(creatableType == null || (id != null && typeof(IModelMember).IsAssignableFrom(creatableType) && ModelEditorValueRules.GetMemberNameError(parent.Parent as IModelClass, id) != null)) {
                return null;
            }
            ModelNode? added = null;
            return TryChange(() => added = factory.AddNode(parent, creatableType, id)) ? added : null;
        }
        public bool CanDeleteNode(ModelNode node) {
            return node != null && helper.CanDeleteNode(node, ReadOnly);
        }
        public bool CanDeleteNodes(params ModelNode[] targetNodes) {
            if(ReadOnly || targetNodes == null || targetNodes.Length == 0) {
                return false;
            }
            foreach(ModelNode node in targetNodes) {
                if(!CanDeleteNode(node)) {
                    return false;
                }
            }
            return true;
        }
        public bool DeleteNodes(params ModelNode[] targetNodes) {
            return CanDeleteNodes(targetNodes) && TryChange(() => factory.Delete(targetNodes));
        }
        public bool CanCloneNode(ModelNode node) {
            return !ReadOnly && node != null && node.Parent != null && !nodes.TakesNoNewChildren(node.Parent) && !TakesNoNodeOfTheApplicationsLayersOnly(node.Parent)
                && !IsOfTheApplicationsLayersOnly(node.GetType()) && !ModelEditorNodePaths.TakesNoChildWithinTheBound(node.Parent) && helper.CanAddNode(node.Parent, node);
        }
        public bool CanCloneNodes(params ModelNode[] targetNodes) {
            if(ReadOnly || !CanCopyNodes(targetNodes)) {
                return false;
            }
            foreach(ModelNode node in targetNodes) {
                if(!CanCloneNode(node)) {
                    return false;
                }
            }
            return true;
        }
        public IList<ModelNode> CloneNodes(params ModelNode[] targetNodes) {
            List<ModelNode> result = new List<ModelNode>();
            if(!CanCloneNodes(targetNodes) || IsAnyDeeperThanTheBound(targetNodes) || !TryBeginChange()) {
                return result;
            }
            foreach(ModelNode node in ordering.SortByPosition(targetNodes)) {
                result.Add(factory.CloneInto(node.Parent, node));
            }
            return result;
        }
        static bool IsAnyDeeperThanTheBound(ModelNode[] targetNodes) {
            foreach(ModelNode node in targetNodes) {
                if(ModelEditorNodePaths.IsDeeperThanTheBound(node.Parent, new[] { node })) {
                    return true;
                }
            }
            return false;
        }
        public bool CanCopyNodes(params ModelNode[] targetNodes) {
            return AreOneLevel(targetNodes);
        }
        public bool CanPasteNodes(ModelNode target, params ModelNode[] copiedNodes) {
            return !ReadOnly && target != null && copiedNodes != null && copiedNodes.Length > 0 && !nodes.TakesNoNewChildren(target) && !TakesNoNodeOfTheApplicationsLayersOnly(target)
                && !HasNodeOfTheApplicationsLayersOnly(copiedNodes) && !ModelEditorNodePaths.TakesNoChildWithinTheBound(target) && !ModelEditorNodePaths.IsAtOrBelowAny(target, copiedNodes)
                && helper.CanAddNode(target, copiedNodes);
        }
        public IList<ModelNode> PasteNodes(ModelNode target, params ModelNode[] copiedNodes) {
            List<ModelNode> result = new List<ModelNode>();
            if(!CanPasteNodes(target, copiedNodes) || ModelEditorNodePaths.IsDeeperThanTheBound(target, copiedNodes) || !TryBeginChange()) {
                return result;
            }
            foreach(ModelNode source in copiedNodes) {
                result.Add(factory.CloneInto(target, source));
            }
            return result;
        }
        static bool AreOneLevel(ModelNode[] targetNodes) {
            return ModelEditorNodePaths.GetCommonParent(targetNodes) != null;
        }
        public bool CanGenerateContent(ModelNode node) {
            if(ReadOnly || !ModelEditorHelper.IsGenerateContentNode(node)) {
                return false;
            }
            return node is not IModelObjectView objectView || objectView.ModelClass != null;
        }
        public bool GenerateContent(ModelNode node) {
            return CanGenerateContent(node) && TryChange(() => ModelEditorHelper.GenerateContent(node));
        }
        #endregion

        #region reorder
        public bool CanMoveUp(params ModelNode[] targetNodes) {
            return !ReadOnly && ordering.CanMoveUp(targetNodes);
        }
        public bool CanMoveDown(params ModelNode[] targetNodes) {
            return !ReadOnly && ordering.CanMoveDown(targetNodes);
        }
        public void GetMoves(ModelNode[] targetNodes, out bool canMoveUp, out bool canMoveDown) {
            canMoveUp = false;
            canMoveDown = false;
            if(!ReadOnly) {
                ordering.GetMoves(targetNodes, out canMoveUp, out canMoveDown);
            }
        }
        public bool MoveUp(params ModelNode[] targetNodes) {
            return CanMoveUp(targetNodes) && TryChange(() => ordering.MoveUp(targetNodes));
        }
        public bool MoveDown(params ModelNode[] targetNodes) {
            return CanMoveDown(targetNodes) && TryChange(() => ordering.MoveDown(targetNodes));
        }
        #endregion

        #region drops
        public bool CanMoveNodesInto([NotNullWhen(true)] ModelNode? target, params ModelNode[] draggedNodes) {
            return !ReadOnly && !TakesNoNodeOfTheApplicationsLayersOnly(target) && !HasNodeOfTheApplicationsLayersOnly(draggedNodes) && moves.CanMoveInto(target, draggedNodes)
                && !ModelEditorNodePaths.TakesNoChildWithinTheBound(target);
        }
        public IList<ModelNode> MoveNodesInto(ModelNode? target, params ModelNode[] draggedNodes) {
            if(!CanMoveNodesInto(target, draggedNodes) || ModelEditorNodePaths.IsDeeperThanTheBound(target, draggedNodes) || !TryBeginChange()) {
                return new List<ModelNode>();
            }
            return moves.MoveInto(target, draggedNodes);
        }
        public bool CanMoveNodesInVirtualTree(ModelNode target, params ModelNode[] draggedNodes) {
            return !ReadOnly && moves.CanMoveInVirtualTree(target, draggedNodes);
        }
        public bool MoveNodesInVirtualTree(ModelNode target, params ModelNode[] draggedNodes) {
            return CanMoveNodesInVirtualTree(target, draggedNodes) && TryChange(() => moves.MoveInVirtualTree(target, draggedNodes));
        }
        public bool CanReorderNodes(ModelNode parent, ModelNode? target, bool insertAfter, params ModelNode[] draggedNodes) {
            return !ReadOnly && ordering.CanReorder(parent, target, insertAfter, draggedNodes);
        }
        public bool ReorderNodes(ModelNode parent, ModelNode? target, bool insertAfter, params ModelNode[] draggedNodes) {
            return CanReorderNodes(parent, target, insertAfter, draggedNodes) && TryChange(() => ordering.Reorder(parent, target, insertAfter, draggedNodes));
        }
        #endregion

        #region validation
        public IModelEditorNodeValidator? Validator { get; }
        public ModelEditorValidationResult Validate(ModelNode node) {
            if(node == null || Validator == null) {
                return ModelEditorValidationResult.NotValidated;
            }
            return Validator.Validate(node) ?? ModelEditorValidationResult.NotValidated;
        }
        internal ModelNode? FindInvalidNode(out bool notInModel) {
            notInModel = false;
            if(Validator == null) {
                return null;
            }
            Stack<KeyValuePair<ModelNode, ModelNode?>> layerNodes = new Stack<KeyValuePair<ModelNode, ModelNode?>>();
            layerNodes.Push(new KeyValuePair<ModelNode, ModelNode?>(model.LastLayer, null));
            while(layerNodes.Count > 0) {
                (ModelNode layerNode, ModelNode? parent) = layerNodes.Pop();
                ModelNode? node = parent == null ? model : parent.GetNode(layerNode.Id);
                if(node == null) {
                    notInModel = true;
                    return layerNode;
                }
                if(!Validate(node).IsValid) {
                    return node;
                }
                _ = node.NodeCount;
                for(int index = layerNode.NodeCountInThisLayer - 1; index >= 0; index--) {
                    ModelNode child = layerNode.GetNodeInThisLayer(index);
                    if(!IsRemovalMark(child)) {
                        layerNodes.Push(new KeyValuePair<ModelNode, ModelNode?>(child, node));
                    }
                }
            }
            return null;
        }
        #endregion

        public IReadOnlyDictionary<string, string> GetUnusableNodesXml() {
            Dictionary<string, string> result = new Dictionary<string, string>();
            foreach(KeyValuePair<string, string> aspect in ModelEditorAspects.WriteByAspect(ModelEditorHelper.GetFullUnusableModel(model), model)) {
                result.Add(ModelEditorAspects.GetLanguage(aspect.Key), aspect.Value);
            }
            return result;
        }
        public bool HasUnusableNodes {
            get { return ModelEditorHelper.GetUnusableModel(model)?.HasModification == true; }
        }
        internal List<string> GetLanguagesTheStoreKept() {
            List<string> result = new List<string>();
            ModelApplicationBase layer = model.LastLayer;
            if(store == null || !HasUnusableNodes) {
                return result;
            }
            List<KeyValuePair<string, string>> written = ModelEditorAspects.WriteByAspect(layer, layer);
            List<KeyValuePair<string, string>>? stored = null;
            for(int index = 0; index < layer.AspectCount; index++) {
                string aspect = layer.GetAspect(index);
                if(HasAspect(written, aspect)) {
                    continue;
                }
                if(stored == null) {
                    ModelApplicationBase storedLayer = layer.CreatorInstance.CreateModelApplication();
                    storedLayer.Id = layer.Id;
                    store.Load(storedLayer);
                    stored = ModelEditorAspects.WriteByAspect(storedLayer, storedLayer);
                }
                if(HasAspect(stored, aspect)) {
                    result.Add(ModelEditorAspects.GetLanguage(aspect));
                }
            }
            return result;
        }
        static bool HasAspect(List<KeyValuePair<string, string>> xmlByAspect, string aspect) {
            foreach(KeyValuePair<string, string> item in xmlByAspect) {
                if(item.Key == aspect) {
                    return true;
                }
            }
            return false;
        }

        #region aspects
        public IList<string> AspectNames { get { return ModelEditorHelper.GetAspectNames(model); } }
        public string CurrentAspect {
            get { return ModelEditorAspects.GetLanguage(model.CurrentAspect); }
            set {
                model.SetCurrentAspect(value == CaptionHelper.DefaultLanguage ? string.Empty : value);
            }
        }
        #endregion
    }
}
