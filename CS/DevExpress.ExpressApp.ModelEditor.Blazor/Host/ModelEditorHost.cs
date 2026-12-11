using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorHost {
        readonly IDisposable? ownedValidator;
        readonly UserModelDifferenceVersions.Holder versions;
        readonly Func<string> readStoredDifferences;
        readonly bool comparesStoreOnEverySave;
        readonly IModelEditorHostPolicy? policy;
        long lastReadAllSaves;
        string? lastReadDifferences;

        public ModelEditorHost(ModelEditorSession session, ModelEditingTarget? target, IDisposable? ownedValidator, UserModelDifferenceVersions.Holder versions,
            long lastReadAllSaves, string? lastReadDifferences, Func<string> readStoredDifferences, bool comparesStoreOnEverySave,
            IModelEditorHostPolicy? policy = null) {
            this.ownedValidator = ownedValidator;
            this.policy = policy;
            this.versions = versions;
            this.lastReadAllSaves = lastReadAllSaves;
            this.lastReadDifferences = lastReadDifferences;
            this.readStoredDifferences = readStoredDifferences;
            this.comparesStoreOnEverySave = comparesStoreOnEverySave;
            Session = session;
            Target = target ?? ModelEditingTarget.OwnDifferences;
        }
        public ModelEditorSession Session { get; }
        public ModelEditingTarget Target { get; }
        public IReadOnlyList<ModelEditorMergeTarget> MergeTargets { get; init; } = Array.Empty<ModelEditorMergeTarget>();
        public bool OffersWinFormsImageSets { get; init; }
        public string? LastSaveNotice { get; private set; }
        public ModelEditorMergeResult Merge(ModelEditorMergeTarget target, IReadOnlyList<ModelNode> nodes) {
            policy?.EnsureCanEdit();
            policy?.EnsureCanMergeInto(target);
            using IDisposable? commitsAllowed = policy?.AllowCommits();
            return ModelEditorMerge.Merge(Session, target, nodes);
        }
        public ModelEditorSaveResult Save(bool overwrite = false) {
            policy?.EnsureCanEdit();
            using IDisposable? commitsAllowed = policy?.AllowCommits();
            LastSaveNotice = null;
            bool saved = false;
            bool savedElsewhere = false;
            string? written = lastReadDifferences;
            string? failure = null;
            if(!versions.TrySaveByModelEditor(lastReadAllSaves, comparesStoreOnEverySave, () => {
                savedElsewhere = readStoredDifferences() != lastReadDifferences;
                return overwrite || !savedElsewhere;
            }, () => {
                policy?.BeforeSave();
                try {
                    saved = Session.Save();
                }
                catch(Exception e) {
                    failure = policy?.RestoreAfterFailedSave(e);
                    if(failure == null) {
                        if(Session.Store is FileModelStore) {
                            lastReadDifferences = ReadWrittenDifferences() ?? lastReadDifferences;
                        }
                        throw;
                    }
                    string? storeText = ModelEditorErrors.GetUserFriendlyText(e);
                    if(storeText != null) {
                        failure = storeText + " " + failure;
                    }
                    written = ReadWrittenDifferences();
                    return false;
                }
                if(saved) {
                    written = ReadWrittenDifferences();
                    LastSaveNotice = policy?.GetSaveNotice();
                }
                return saved;
            }, out long allSaves)) {
                Tracing.Tracer.LogText("The Model Editor did not save the user's model differences: they were saved elsewhere after the editor read them.");
                return ModelEditorSaveResult.Conflict;
            }
            if(failure != null) {
                lastReadAllSaves = allSaves;
                lastReadDifferences = written;
                throw new UserFriendlyException(failure);
            }
            if(Session.LastSaveRefused) {
                Tracing.Tracer.LogWarning("The Model Editor did not save the model differences: the edited layer holds a value a file of the model cannot hold, or the store wrote nothing.");
                return ModelEditorSaveResult.Refused;
            }
            lastReadAllSaves = allSaves;
            lastReadDifferences = written;
            if(saved) {
                Tracing.Tracer.LogText(savedElsewhere && overwrite
                    ? "The Model Editor saved the user's model differences over what the store held (Overwrite)."
                    : "The Model Editor saved the user's model differences.");
            }
            return saved ? ModelEditorSaveResult.Saved : ModelEditorSaveResult.NothingToSave;
        }
        string? ReadWrittenDifferences() {
            try {
                return readStoredDifferences();
            }
            catch(Exception e) {
                ModelEditorErrors.LogWithoutMessages(e, "The Model Editor could not read the stored differences of the '" + Target.LayerId + "' target back after its save ("
                    + e.GetType().FullName + "): the next save asks before it writes.");
                return null;
            }
        }
        public bool HasNewerSave { get { return versions.AllSaves != lastReadAllSaves; } }
        public bool CanReload { get { return !Session.ReadOnly && (Session.IsModified || HasNewerSave); } }
        public bool Reload() {
            if(!CanReload) {
                return false;
            }
            policy?.EnsureCanEdit();
            using IDisposable? commitsAllowed = policy?.AllowCommits();
            long allSaves = versions.AllSaves;
            string differences = readStoredDifferences();
            bool result = Session.Reload();
            if(result) {
                lastReadAllSaves = allSaves;
                lastReadDifferences = differences;
            }
            return result;
        }
        internal void Release() {
            ownedValidator?.Dispose();
            (policy as IDisposable)?.Dispose();
        }
    }
}
