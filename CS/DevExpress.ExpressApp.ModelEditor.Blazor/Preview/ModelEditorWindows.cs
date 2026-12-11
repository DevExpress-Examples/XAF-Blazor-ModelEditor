using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Blazor;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorWindows {
        readonly ModelEditorApplicationContext owner;
        readonly BlazorApplication application;
        int ownWindowScopes;
        int commitsAllowed;
        static readonly object previewFrame = new object();
        static readonly object ownFrame = new object();
        readonly ConditionalWeakTable<Frame, object> frames = new ConditionalWeakTable<Frame, object>();

        internal ModelEditorWindows(ModelEditorApplicationContext owner) {
            this.owner = owner;
            application = owner.Application;
        }
        public static ModelEditorWindows? Of(BlazorApplication application) {
            return ModelEditorApplicationState.Get(application)?.Windows;
        }
        bool CanEditModel { get { return owner.CanEditModel; } }
        internal ModelEditorApplicationContext Owner { get { return owner; } }

        internal void OnFrameCreated(Frame frame) {
            if(!CanEditModel) {
                return;
            }
            if(ownWindowScopes == 0) {
                frames.AddOrUpdate(frame, previewFrame);
                ModelEditorPreviewActions.Disable(frame, false);
                frame.ViewChanged += Frame_ViewChanged;
                if(frame.GetController<ModelEditorPreviewListController>() == null) {
                    frame.RegisterController(new ModelEditorPreviewListController());
                }
            }
            else {
                frames.AddOrUpdate(frame, ownFrame);
                ModelEditorPreviewActions.Disable(frame, true);
                frame.ViewChanged += OwnFrame_ViewChanged;
            }
        }
        internal void DisableInPreviewOrOwnFrame(ActionBase action) {
            Frame? frame = action.Controller?.Frame;
            if(CanEditModel && frame != null && frames.TryGetValue(frame, out object? kind)) {
                ModelEditorPreviewActions.Disable(action, kind == ownFrame);
            }
        }
        void Frame_ViewChanged(object? sender, ViewChangedEventArgs e) {
            Frame frame = (Frame)sender!;
            ModelEditorPreviewActions.Disable(frame, false);
            if(frame.View != null) {
                foreach(ModelEditorPreviewGuard guard in guards) {
                    guard.Target?.OnViewShown(frame.View);
                }
            }
        }
        void OwnFrame_ViewChanged(object? sender, ViewChangedEventArgs e) {
            Frame frame = (Frame)sender!;
            ModelEditorPreviewActions.Disable(frame, true);
            if(frame.View?.ObjectSpace is NonPersistentObjectSpace objectSpace) {
                foreach(ModelEditorPreviewGuard guard in guards) {
                    guard.Release(objectSpace);
                }
            }
        }
        internal IDisposable EnableDialogButtonsOnly() {
            ownWindowScopes++;
            return new Scope(() => ownWindowScopes--);
        }
        public int OwnWindowScopeCount { get { return ownWindowScopes; } }
        sealed class Scope : IDisposable {
            Action? release;
            public Scope(Action release) {
                this.release = release;
            }
            public void Dispose() {
                Interlocked.Exchange(ref release, null)?.Invoke();
            }
        }

        readonly List<ModelEditorPreviewGuard> guards = new List<ModelEditorPreviewGuard>();
        public IReadOnlyList<ModelEditorPreviewGuard> Guards { get { return guards; } }
        internal void AddGuard(ModelEditorPreviewGuard guard) {
            guards.Add(guard);
        }
        internal void RemoveGuard(ModelEditorPreviewGuard guard) {
            guards.Remove(guard);
        }
        public IDisposable AllowCommits() {
            Interlocked.Increment(ref commitsAllowed);
            return new Scope(() => Interlocked.Decrement(ref commitsAllowed));
        }
        internal bool AllowsCommits { get { return Volatile.Read(ref commitsAllowed) > 0; } }
        public bool TryShowView(ShowViewParameters parameters, ShowViewSource showViewSource, bool overPopup) {
            View view = parameters.CreatedView;
            if(!CanEditModel || ownWindowScopes > 0 || view == null) {
                return false;
            }
            Frame source = showViewSource.SourceFrame;
            bool fromMainWindow = source != null && source == application.MainWindow;
            IObjectSpace? sourceSpace = source?.View?.ObjectSpace;
            ModelEditorPreviewGuard? guard = FindGuard(fromMainWindow, source != null ? sourceSpace : view.ObjectSpace);
            if(guard == null || overPopup) {
                if(fromMainWindow || guard != null) {
                    parameters.TargetWindow = TargetWindow.NewModalWindow;
                }
                return false;
            }
            IObjectSpace objectSpace = view.ObjectSpace;
            bool ownData = objectSpace != null && objectSpace != sourceSpace && objectSpace != guard.Window?.View?.ObjectSpace
                && objectSpace is not INestedObjectSpace && parameters.Controllers.Count == 0;
            if((ownData && guard.Take(view)) || guard.Target?.GoToNode(view) == true) {
                return true;
            }
            parameters.TargetWindow = TargetWindow.NewModalWindow;
            return false;
        }
        internal void GoToView(ListView source, string viewId) {
            FindGuard(false, source?.ObjectSpace)?.Target?.GoToView(viewId);
        }
        public void GoToPath(Frame? source, string path) {
            FindGuard(false, source?.View?.ObjectSpace)?.Target?.GoToPath(path);
        }
        public void OnPreviewGridChanged(ListView view) {
            FindGuard(false, view?.ObjectSpace)?.Target?.OnGridChanged(view!);
        }
        ModelEditorPreviewGuard? FindGuard(bool fromMainWindow, IObjectSpace? objectSpace) {
            foreach(ModelEditorPreviewGuard guard in guards) {
                if(fromMainWindow || (objectSpace != null && guard.IsGuarded(objectSpace))) {
                    return guard;
                }
            }
            return null;
        }
        internal void ShowUrlInPlace(string url) {
            if(string.IsNullOrEmpty(url)) {
                return;
            }
            int slash = url.IndexOf('/');
            string viewId = Uri.UnescapeDataString(slash < 0 ? url : url[..slash]);
            string? objectKey = slash < 0 ? null : Uri.UnescapeDataString(url.AsSpan(slash + 1));
            View view = application.ProcessShortcut(new ViewShortcut(viewId, objectKey));
            if(view == null) {
                return;
            }
            try {
                ModelEditorPreviewViews.EnsureCanShow(application, view);
            }
            catch {
                view.Dispose();
                throw;
            }
            foreach(ModelEditorPreviewGuard guard in guards) {
                if(guard.Take(view)) {
                    return;
                }
            }
            view.Dispose();
        }
    }
}
