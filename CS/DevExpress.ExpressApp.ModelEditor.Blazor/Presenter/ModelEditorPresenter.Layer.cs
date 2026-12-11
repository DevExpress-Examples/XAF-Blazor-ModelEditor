using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public sealed partial class ModelEditorPresenter {
        const int DifferencesTextLimit = 500000;
        public IReadOnlyDictionary<string, string> GetDifferencesTexts() {
            ModelNode[] nodes = GetNodes(TargetItems);
            return Session.CanShowDifferences(nodes) ? GetDifferencesTexts(nodes) : new Dictionary<string, string>();
        }
        Dictionary<string, string> GetDifferencesTexts(ModelNode[] nodes) {
            Dictionary<string, string> result = new Dictionary<string, string>();
            foreach(string aspect in Aspects) {
                string text = Session.GetDifferencesXml(aspect, nodes);
                if(string.IsNullOrWhiteSpace(text)) {
                    continue;
                }
                result.Add(aspect, CutText(text));
            }
            return result;
        }
        public IReadOnlyDictionary<string, string> GetUnusableNodesTexts() {
            Dictionary<string, string> result = new Dictionary<string, string>();
            foreach(KeyValuePair<string, string> pair in Session.GetUnusableNodesXml()) {
                result.Add(pair.Key, CutText(pair.Value));
            }
            if(result.Count == 0) {
                Message = ModelEditorTexts.NoUnusableNodes;
            }
            else if(Message == ModelEditorTexts.NoUnusableNodes) {
                Message = null;
            }
            return result;
        }
        static string CutText(string text) {
            return text.Length > DifferencesTextLimit
                ? string.Concat(text.AsSpan(0, DifferencesTextLimit), Environment.NewLine, ModelEditorTexts.FormatDifferencesCut(text.Length - DifferencesTextLimit))
                : text;
        }
        public void RefreshEditedViews() {
            editedViews.Refresh();
        }
        public void RememberView(string? viewId) {
            editedViews.Remember(viewId);
        }
        public ModelEditorTreeChange AcceptExternalChangeIfAny() {
            return editedViews.HaveChanged() ? AcceptExternalChange() : ModelEditorTreeChange.None;
        }
        public ModelEditorTreeChange AcceptExternalChange() {
            ModelNode[]? selectedNodes = selection.Count > 1 ? GetNodes(selection) : null;
            ModelEditorTreeChange result = RunGuarded(() => {
                if(!Session.MarkModified()) {
                    return ModelEditorTreeChange.None;
                }
                return RefreshTree(GetSelectedNodeOrCollection(), selectedNodes);
            }, out _);
            editedViews.Refresh();
            return result;
        }
        ModelEditorTreeChange RefreshTree(ModelNode? toSelect, IList<ModelNode>? selectedNodes) {
            if(!treeRows.HasSameRows(Roots, Session.Model)) {
                return Rebuild(toSelect, selectedNodes);
            }
            bool marksChanged = treeRows.RefreshAllMarks(Roots);
            ModelEditorTextRefresh texts = treeRows.RefreshTexts(Roots);
            if(texts == ModelEditorTextRefresh.Reordered) {
                return Rebuild(toSelect, selectedNodes);
            }
            Refresh();
            searchState.MarkOutdated();
            return ToTreeChange(texts, marksChanged);
        }
        public bool SaveConflict { get; private set; }
        public ModelEditorTreeChange Save() {
            return Save(false, out _);
        }
        public ModelEditorTreeChange Overwrite() {
            return Save(true, out _);
        }
        public IReadOnlyList<ModelEditorMergeTarget> MergeTargets { get { return host.MergeTargets; } }
        public ModelEditorMergeOutcome MergeOutcome { get; private set; } = new ModelEditorMergeOutcome();
        public void ClearMergeOutcome() {
            MergeOutcome = new ModelEditorMergeOutcome();
        }
        public ModelEditorTreeChange Merge(ModelEditorMergeTarget target) {
            ModelNode[] nodes = GetNodes(TargetItems);
            ClearMergeOutcome();
            ModelEditorMergeOutcome outcome = MergeOutcome;
            if(Session.IsModified) {
                Error = outcome.Error = ModelEditorTexts.MergeSaveFirst;
                return ModelEditorTreeChange.None;
            }
            bool refused = false;
            ClearMessages();
            ModelEditorTreeChange change = RunGuarded(() => {
                ModelEditorTreeChange? invalid = GoToInvalidNode();
                if(invalid != null) {
                    refused = true;
                    return invalid.Value;
                }
                ModelEditorMergeResult merged = host.Merge(target, nodes);
                outcome.Result = merged;
                return merged.MergedNodes > 0 ? Rebuild(GetSelectedNodeOrCollection()) : ModelEditorTreeChange.None;
            }, out Exception? failure);
            ModelEditorMergeResult? result = outcome.Result;
            if(refused) {
                outcome.Error = Error;
            }
            else if(result == null) {
                string? reason = failure != null ? GetErrorText(failure) : null;
                if(Session.IsModified) {
                    UndoMerge(reason, false);
                }
                else {
                    outcome.Error = reason;
                }
            }
            else if(result.Status == ModelEditorMergeStatus.FileChanged) {
                Error = outcome.Error = ModelEditorTexts.FormatMergeFileChanged(result.ChangedFile);
            }
            else if(result.Status == ModelEditorMergeStatus.FileReadOnly) {
                Error = outcome.Error = ModelEditorTexts.FormatMergeFileReadOnly(result.ReadOnlyFile);
            }
            else if(result.MergedNodes > 0) {
                Save(false, out ModelEditorSaveResult? saveResult);
                outcome.Notice = host.LastSaveNotice;
                if(Session.IsModified) {
                    UndoMerge(Error ?? ModelEditorTexts.SaveRefused, saveResult == null);
                }
            }
            if(outcome.Result?.Status == ModelEditorMergeStatus.Merged) {
                try {
                    outcome.StayedTexts = GetDifferencesTexts(nodes);
                }
                catch(Exception e) {
                    Tracing.Tracer.LogError(e);
                    Error = GetErrorText(e);
                }
            }
            return change;
        }
        void UndoMerge(string? reason, bool editedLayerFiles) {
            ModelEditorMergeOutcome outcome = MergeOutcome;
            ModelEditorMergeResult? result = outcome.Result;
            SaveConflict = false;
            ClearMessages();
            RunGuarded(() => {
                result?.Restore(editedLayerFiles);
                return ModelEditorTreeChange.None;
            }, out Exception? undoFailure);
            string? undoError = undoFailure != null ? GetErrorText(undoFailure) : null;
            string? reloadError = null;
            if(undoError == null) {
                ClearMessages();
                RunGuarded(() => {
                    host.Reload();
                    return ModelEditorTreeChange.None;
                }, out Exception? reloadFailure);
                reloadError = reloadFailure != null ? GetErrorText(reloadFailure) : null;
            }
            outcome.Result = null;
            Error = outcome.Error = undoError != null ? ModelEditorTexts.FormatMergeNotUndone(undoError)
                : reloadError != null ? ModelEditorTexts.FormatMergeUndoneNotReadAgain(reason, reloadError)
                : ModelEditorTexts.FormatMergeUndone(reason);
            outcome.ReloadsPage = true;
        }
        ModelEditorTreeChange? GoToInvalidNode() {
            ModelNode? focused = Selected?.Node;
            string? valueError = Session.FindValueNotInXml(out string? valuePath, out string? valueLanguage);
            ModelNode? node;
            bool notInModel = false;
            if(valueError != null) {
                node = valuePath != null ? Nodes.FindByPath(Session.Model, valuePath) : null;
            }
            else {
                node = focused != null && !Session.Validate(focused).IsValid ? focused : Session.FindInvalidNode(out notInModel);
                if(node == null) {
                    return null;
                }
            }
            ModelEditorTreeItem? item = node == null ? null : node == focused ? Selected : treeRows.FindItem(Roots, node);
            ModelEditorTreeChange result = ModelEditorTreeChange.None;
            if(item != null && item != Selected) {
                result = FocusItem(item);
            }
            else {
                Refresh();
            }
            if(valueError != null) {
                Error = ModelEditorTexts.FormatValueNotInXmlNotSaved(valuePath ?? string.Empty, valueLanguage ?? CurrentAspect, valueError);
            }
            else if(notInModel) {
                Error = ModelEditorTexts.FormatNodeNotInModelNotSaved(Nodes.GetPath(node!));
            }
            else {
                Error = item != null ? ModelEditorTexts.InvalidNodeNotSaved : ModelEditorTexts.FormatInvalidNodeNotSaved(Nodes.GetPath(node!), GetValidationErrors(Session.Validate(node!)));
            }
            return result;
        }
        static string GetValidationErrors(ModelEditorValidationResult validation) {
            List<string> errors = new List<string>();
            foreach(ModelEditorValidationMessage message in validation.Messages) {
                string error = string.IsNullOrEmpty(message.PropertyName) ? message.Message : message.PropertyName + ": " + message.Message;
                if(!errors.Contains(error)) {
                    errors.Add(error);
                }
            }
            return string.Join(" ", errors);
        }
        bool unusableNodesTold;
        ModelEditorTreeChange Save(bool overwrite, out ModelEditorSaveResult? saveResult) {
            string conflict = ModelEditorTexts.GetSaveConflict(host.Target);
            string saved = ModelEditorTexts.GetSaved(host.Target);
            SaveConflict = false;
            ModelEditorSaveResult? hostResult = null;
            ModelEditorTreeChange change = RunGuarded(() => {
                ModelEditorTreeChange? invalid = GoToInvalidNode();
                if(invalid != null) {
                    return invalid.Value;
                }
                ModelEditorSaveResult result = host.Save(overwrite);
                hostResult = result;
                editedViews.Refresh();
                Refresh();
                if(result == ModelEditorSaveResult.Conflict) {
                    SaveConflict = true;
                    Error = conflict;
                }
                else if(result == ModelEditorSaveResult.Refused) {
                    Error = ModelEditorTexts.SaveRefused;
                }
                else if(result == ModelEditorSaveResult.Saved) {
                    string message = host.LastSaveNotice != null ? saved + " " + host.LastSaveNotice : saved;
                    if(GetOptional(Session.GetLanguagesTheStoreKept) is { Count: > 0 } kept) {
                        unusableNodesTold = true;
                        message += " " + ModelEditorTexts.FormatResetNotStored(string.Join(", ", kept));
                    }
                    else if(!unusableNodesTold && Session.HasUnusableNodes) {
                        unusableNodesTold = true;
                        message += " " + ModelEditorTexts.UnusableNodesSaved;
                    }
                    Message = message;
                }
                return ModelEditorTreeChange.None;
            });
            saveResult = hostResult;
            return change;
        }
        public ModelEditorTreeChange Reload() {
            SaveConflict = false;
            return RunGuarded(() => {
                ModelNode? node = GetSelectedNodeOrCollection();
                string? path = node != null ? Nodes.GetPath(node) : null;
                if(!host.Reload()) {
                    return ModelEditorTreeChange.None;
                }
                Aspects = new List<string>(Session.AspectNames);
                editedViews.Refresh();
                return Rebuild(path != null ? Nodes.FindNearestByPath(Session.Model, path) : null);
            });
        }
    }
}
