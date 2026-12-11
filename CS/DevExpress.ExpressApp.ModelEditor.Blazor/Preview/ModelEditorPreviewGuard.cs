using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.ComponentModel;
using System.Threading;
using DevExpress.ExpressApp.Blazor;
using DevExpress.Xpo;
using DevExpress.Xpo.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPreviewGuard : IDisposable {
        readonly BlazorApplication application;
        readonly ConditionalWeakTable<IObjectSpace, object> objectSpaces = new ConditionalWeakTable<IObjectSpace, object>();
        readonly ConditionalWeakTable<Session, IObjectSpace> sessions = new ConditionalWeakTable<Session, IObjectSpace>();
        static readonly object guarded = new object();
        IModelEditorPreviewTarget? target;
        internal IModelEditorPreviewTarget? Target { get { return target; } }
        public Window? Window { get; set; }

        public ModelEditorPreviewGuard(ModelEditorApplicationContext context, IModelEditorPreviewTarget? target = null) {
            this.target = target;
            application = context.Application;
            synchronizationContext = SynchronizationContext.Current;
            application.ViewShowing += Application_ViewShowing;
            application.ObjectSpaceCreated += Application_ObjectSpaceCreated;
            ModelEditorWindows.Of(application)!.AddGuard(this);
            customizerGuards = application.ServiceProvider?.GetService<ModelEditorPreviewGuards>();
            customizerGuards?.Add(this);
        }
        readonly ModelEditorPreviewGuards? customizerGuards;
        readonly SynchronizationContext? synchronizationContext;
        public void Guard(IObjectSpace? objectSpace) {
            if(objectSpace is null or INestedObjectSpace) {
                return;
            }
            lock(objectSpaces) {
                if(disposed || !objectSpaces.TryAdd(objectSpace, guarded)) {
                    return;
                }
                objectSpace.Committing += ObjectSpace_Committing;
                objectSpace.CustomCommitChanges += ObjectSpace_CustomCommitChanges;
                objectSpace.Disposed += ObjectSpace_Disposed;
            }
        }
        bool disposed;
        internal bool Take(View view) {
            if(view.ObjectSpace == null || target == null || !target.ShowInPlace(view)) {
                return false;
            }
            Guard(view.ObjectSpace);
            return true;
        }
        public bool IsGuarded(IObjectSpace? objectSpace) {
            while(objectSpace != null) {
                lock(objectSpaces) {
                    if(objectSpaces.TryGetValue(objectSpace, out _)) {
                        return true;
                    }
                }
                objectSpace = (objectSpace as INestedObjectSpace)?.ParentObjectSpace;
            }
            return false;
        }
        void Application_ViewShowing(object? sender, ViewShowingEventArgs e) {
            if(IsGuarded(e.SourceFrame?.View?.ObjectSpace) || (e.SourceFrame != null && e.SourceFrame == application.MainWindow)) {
                Guard(e.View?.ObjectSpace);
            }
        }
        void Application_ObjectSpaceCreated(object? sender, ObjectSpaceCreatedEventArgs e) {
            Guard(e.ObjectSpace);
        }
        void ObjectSpace_Committing(object? sender, CancelEventArgs e) {
            GuardSession(sender as IObjectSpace);
            if(ModelEditorWindows.Of(application)!.AllowsCommits) {
                return;
            }
            e.Cancel = true;
            if(synchronizationContext == null || SynchronizationContext.Current == synchronizationContext) {
                ShowPreviewSavesNothing();
            }
            else {
                synchronizationContext.Post(_ => {
                    try {
                        ShowPreviewSavesNothing();
                    }
                    catch(Exception exception) {
                        Tracing.Tracer.LogError(exception);
                    }
                }, null);
            }
        }
        void ObjectSpace_CustomCommitChanges(object? sender, HandledEventArgs e) {
            if(!ModelEditorWindows.Of(application)!.AllowsCommits) {
                throw new UserFriendlyException(ModelEditorTexts.PreviewSavesNothing);
            }
        }
        void GuardSession(IObjectSpace? objectSpace) {
            if(objectSpace is not ISessionProvider { Session: Session session }) {
                return;
            }
            lock(objectSpaces) {
                if(disposed || !objectSpaces.TryGetValue(objectSpace, out _) || !sessions.TryAdd(session, objectSpace)) {
                    return;
                }
                session.BeforeCommitTransaction += Session_BeforeCommitTransaction;
            }
        }
        void Session_BeforeCommitTransaction(object? sender, SessionManipulationEventArgs e) {
            bool guardedSession;
            lock(objectSpaces) {
                guardedSession = sender is Session session && sessions.TryGetValue(session, out _);
            }
            if(guardedSession && !ModelEditorWindows.Of(application)!.AllowsCommits) {
                throw new UserFriendlyException(ModelEditorTexts.PreviewSavesNothing);
            }
        }
        void ReleaseSessions(IObjectSpace? objectSpace) {
            List<Session> released = new List<Session>();
            foreach(KeyValuePair<Session, IObjectSpace> item in sessions) {
                if(objectSpace == null || item.Value == objectSpace) {
                    released.Add(item.Key);
                }
            }
            foreach(Session session in released) {
                sessions.Remove(session);
                session.BeforeCommitTransaction -= Session_BeforeCommitTransaction;
            }
        }
        void ShowPreviewSavesNothing() {
            application.ShowViewStrategy?.ShowMessage(ModelEditorTexts.PreviewSavesNothing, InformationType.Warning);
        }
        void ObjectSpace_Disposed(object? sender, EventArgs e) {
            Release((IObjectSpace)sender!);
        }
        internal void Release(IObjectSpace objectSpace) {
            lock(objectSpaces) {
                if(objectSpaces.Remove(objectSpace)) {
                    Unsubscribe(objectSpace);
                }
                ReleaseSessions(objectSpace);
            }
        }
        void Unsubscribe(IObjectSpace objectSpace) {
            objectSpace.Committing -= ObjectSpace_Committing;
            objectSpace.CustomCommitChanges -= ObjectSpace_CustomCommitChanges;
            objectSpace.Disposed -= ObjectSpace_Disposed;
        }
        public void Dispose() {
            target = null;
            Window = null;
            application.ViewShowing -= Application_ViewShowing;
            application.ObjectSpaceCreated -= Application_ObjectSpaceCreated;
            ModelEditorWindows.Of(application)!.RemoveGuard(this);
            customizerGuards?.Remove(this);
            List<IObjectSpace> released = new List<IObjectSpace>();
            lock(objectSpaces) {
                disposed = true;
                foreach(KeyValuePair<IObjectSpace, object> item in objectSpaces) {
                    released.Add(item.Key);
                }
                objectSpaces.Clear();
                ReleaseSessions(null);
            }
            foreach(IObjectSpace objectSpace in released) {
                Unsubscribe(objectSpace);
            }
        }
    }
}
