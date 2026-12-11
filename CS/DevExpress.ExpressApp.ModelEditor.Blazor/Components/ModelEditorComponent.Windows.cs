using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public abstract partial class ModelEditorComponentBase {
        protected ModelEditorDifferencesWindow? DifferencesWindow { get; set; }
        private protected ModelEditorDifferencesText? DifferencesText { get; set; }
        protected Task ShowDifferencesAsync() {
            return RunAsync(presenter => {
                DifferencesWindow = presenter.Commands.CanShowDifferences ? new ModelEditorDifferencesWindow(presenter.GetDifferencesTexts(), presenter.CurrentAspect, ModelEditorDifferencesKind.Differences) : null;
            });
        }
        protected Task ShowUnusableNodesAsync() {
            return RunAsync(presenter => {
                IReadOnlyDictionary<string, string> texts = presenter.GetUnusableNodesTexts();
                if(texts.Count > 0) {
                    string aspect = ModelEditorDifferencesWindow.GetStartAspect(texts, presenter.CurrentAspect, presenter.Aspects);
                    DifferencesWindow = new ModelEditorDifferencesWindow(texts, aspect, ModelEditorDifferencesKind.UnusableNodes);
                }
            });
        }
        protected void ShowDifferencesIn(string aspect) {
            DifferencesWindow?.ShowIn(aspect);
        }
        protected bool MergeShown { get; set; }
        protected ModelEditorMergeTarget? MergeTarget { get; set; }
        protected void ShowMerge() {
            if(!Presenter!.Commands.CanMerge) {
                return;
            }
            Presenter.ClearMergeOutcome();
            MergeStayedWindow = null;
            MergeTarget ??= Presenter.MergeTargets.Count > 0 ? Presenter.MergeTargets[0] : null;
            MergeShown = true;
        }
        protected bool Merging { get; private set; }
        protected async Task MergeAsync() {
            ModelEditorMergeTarget? target = MergeTarget;
            if(target == null || Merging) {
                return;
            }
            Merging = true;
            try {
                await Task.Yield();
                await RunAsync(presenter => {
                    ModelEditorTreeChange change = presenter.Merge(target);
                    IReadOnlyDictionary<string, string> stayed = presenter.MergeOutcome.StayedTexts;
                    MergeStayedWindow = stayed.Count > 0
                        ? new ModelEditorDifferencesWindow(stayed, ModelEditorDifferencesWindow.GetStartAspect(stayed, presenter.CurrentAspect, presenter.Aspects), ModelEditorDifferencesKind.Stayed)
                        : null;
                    return change;
                });
            }
            finally {
                Merging = false;
            }
        }
        protected void CloseMerge() {
            if(Merging) {
                return;
            }
            MergeShown = false;
            MergeStayedWindow = null;
            if(Presenter?.MergeOutcome.ReloadsPage == true) {
                NavigationManager.NavigateTo(NavigationManager.Uri, forceLoad: true);
            }
        }
        protected ModelEditorDifferencesWindow? MergeStayedWindow { get; private set; }
        private protected ModelEditorDifferencesText? MergeStayedText { get; set; }
        protected void ShowMergeStayedIn(string aspect) {
            MergeStayedWindow?.ShowIn(aspect);
        }
        protected Task CopyDifferencesAsync() {
            return CopyAsync(DifferencesWindow, DifferencesText);
        }
        protected Task CopyMergeStayedAsync() {
            return CopyAsync(MergeStayedWindow, MergeStayedText);
        }
        async Task CopyAsync(ModelEditorDifferencesWindow? window, ModelEditorDifferencesText? text) {
            bool copied = await Scripts.CopyModelEditorTextAsync(text?.Element ?? default);
            if(window != null) {
                window.Copied = copied;
            }
        }
    }
}
