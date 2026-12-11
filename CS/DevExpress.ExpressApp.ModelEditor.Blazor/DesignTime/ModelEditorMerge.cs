using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorMerge {
        public static IReadOnlyList<ModelEditorMergeTarget> GetTargets(XafApplication application, ModelEditorModelSource source) {
            ArgumentNullException.ThrowIfNull(application);
            ArgumentNullException.ThrowIfNull(source);
            List<ModelEditorMergeTarget> result = new List<ModelEditorMergeTarget>();
            IReadOnlyList<KeyValuePair<ModuleBase, ModelStoreBase>> moduleStores = ModelEditorBridge.GetModuleStoresRead(source.Manager);
            if(source.Target.Kind != ModelEditingTargetKind.ApplicationLayer || moduleStores == null) {
                return result;
            }
            foreach(KeyValuePair<ModuleBase, ModelStoreBase> item in moduleStores) {
                if(item.Value is ModelDifferenceStore store && !store.ReadOnly && ModelEditorBridge.GetModuleLayerById(source.Model, store.Name) != null) {
                    Type moduleType = item.Key.GetType();
                    result.Add(new ModelEditorMergeTarget(moduleType, store, () => ModelEditorModuleSources.Create(application, moduleType)));
                }
            }
            return result;
        }
        public static ModelEditorMergeResult Merge(ModelEditorSession session, ModelEditorMergeTarget target, IReadOnlyList<ModelNode> nodes) {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(nodes);
            if(session.ReadOnly) {
                throw new InvalidOperationException("A read-only Model Editor session merges nothing: a merge takes the differences out of its layer.");
            }
            ProjectModelStore? moduleStore = target.Store as ProjectModelStore;
            ProjectModelStore? layerStore = session.Store as ProjectModelStore;
            string? changedFile = moduleStore != null && moduleStore.ChangedSinceRead() ? moduleStore.FileName
                : layerStore != null && layerStore.ChangedSinceRead() ? layerStore.FileName : null;
            if(changedFile != null) {
                return new ModelEditorMergeResult(ModelEditorMergeStatus.FileChanged, 0, changedFile: changedFile);
            }
            string? readOnlyFile = moduleStore?.FindReadOnlyFile() ?? layerStore?.FindReadOnlyFile();
            if(readOnlyFile != null) {
                return new ModelEditorMergeResult(ModelEditorMergeStatus.FileReadOnly, 0, readOnlyFile);
            }
            ProjectModelStore.FilesSnapshot? moduleFiles = moduleStore?.TakeFilesSnapshot();
            ProjectModelStore.FilesSnapshot? layerFiles = layerStore?.TakeFilesSnapshot();
            ModelApplicationBase? targetLayer = null;
            int mergedNodes = 0;
            bool moving = false;
            try {
                ModelEditorModelSource moduleSource = target.ModuleSource;
                ModelNodeMoveInfo moveInfo = new ModelNodeMoveInfo(moduleSource.Model, moduleSource.ModulesManager);
                List<KeptReference> keptReferences = new List<KeptReference>();
                foreach(ModelNode node in nodes) {
                    if(!moveInfo.DoesNodeExist(node) && (node.Parent == null || !moveInfo.ShouldMoveNode(node.Parent.NodeInfo, node.NodeInfo))) {
                        continue;
                    }
                    moving = true;
                    TakeReferencesTheModuleDoesNotResolve(node, moduleSource.Model, keptReferences);
                    ModelApplicationBase layer = ModelEditorHelper.MoveNodeToOtherLayer(node, target.Store.Name, moveInfo);
                    if(layer != null) {
                        targetLayer = layer;
                        mergedNodes++;
                    }
                }
                foreach(KeptReference kept in keptReferences) {
                    ModelEditorHelper.FindNodeByPath(kept.Path, session.Model, false, false)?.SetValue(kept.Name, (object)kept.Value);
                }
                if(targetLayer != null) {
                    session.MarkModified();
                    target.Store.SaveDifference(targetLayer);
                }
            }
            catch {
                if(moving) {
                    session.MarkModified();
                }
                target.DropModuleSource();
                try {
                    moduleFiles?.Restore();
                }
                catch(Exception restoreError) {
                    Tracing.Tracer.LogError(restoreError);
                }
                throw;
            }
            return new ModelEditorMergeResult(ModelEditorMergeStatus.Merged, mergedNodes, restore: editedLayerFiles => {
                target.DropModuleSource();
                moduleFiles?.Restore();
                if(editedLayerFiles) {
                    layerFiles?.Restore();
                }
            });
        }
        sealed class KeptReference {
            public KeptReference(string path, string name, ModelNode value) {
                Path = path;
                Name = name;
                Value = value;
            }
            public string Path { get; }
            public string Name { get; }
            public ModelNode Value { get; }
        }
        static void TakeReferencesTheModuleDoesNotResolve(ModelNode node, ModelApplicationBase moduleModel, List<KeptReference> kept) {
            Stack<ModelNode> pending = new Stack<ModelNode>();
            pending.Push(node);
            while(pending.Count > 0) {
                ModelNode current = pending.Pop();
                if(!current.HasModification) {
                    continue;
                }
                string path = ModelEditorHelper.GetModelNodePath(current);
                ModelNode? moduleNode = ModelEditorHelper.FindNodeByPath(path, moduleModel, false, false);
                foreach(ModelValueInfo valueInfo in current.NodeInfo.ValuesInfo) {
                    if(valueInfo.CanPersistentPathBeUsed && !string.IsNullOrEmpty(valueInfo.PersistentPath) && current.IsValueModified(valueInfo.Name)
                        && current.GetValue(valueInfo.Name) is ModelNode referenced && !Resolves(moduleNode, moduleModel, valueInfo.PersistentPath, referenced.Id)) {
                        kept.Add(new KeptReference(path, valueInfo.Name, referenced));
                        current.ClearValue(valueInfo.Name);
                    }
                }
                foreach(ModelNode child in current.GetNodes()) {
                    pending.Push(child);
                }
            }
        }
        const string RootPathStart = "Application.";
        static bool Resolves(ModelNode? moduleNode, ModelApplicationBase moduleModel, string persistentPath, string id) {
            ModelNode? start = moduleNode ?? (persistentPath.StartsWith(RootPathStart, StringComparison.Ordinal) ? moduleModel : null);
            if(start == null) {
                return true;
            }
            object? list = ModelNodePersistentPathHelper.FindValueByPath(start, persistentPath);
            return list is ModelNode listNode ? listNode.GetNode(id) != null : list is IModelList modelList && modelList[id] != null;
        }
    }
}
