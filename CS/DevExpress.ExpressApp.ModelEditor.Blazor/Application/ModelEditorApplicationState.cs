using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorApplicationState {
        static readonly ConditionalWeakTable<BlazorApplication, ModelEditorApplicationState> states = new ConditionalWeakTable<BlazorApplication, ModelEditorApplicationState>();
        static readonly Lock attachLock = new Lock();
        readonly BlazorApplication application;
        readonly ModelEditorPreviewActions.ControlTakeover takeover;
        ModelEditorApplicationContext? context;
        ModelEditorWindows? windows;
        readonly UserModelDifferenceSaveManager saveManager;

        ModelEditorApplicationState(BlazorApplication application) {
            this.application = application;
            takeover = new ModelEditorPreviewActions.ControlTakeover(this);
            saveManager = new UserModelDifferenceSaveManager(application);
        }
        void Subscribe() {
            application.SetupComplete += Application_SetupComplete;
            application.FrameCreated += Application_FrameCreated;
            application.Disposed += Application_Disposed;
            ModelEditorBridge.AddUserDifferencesLoading(application, ModelEditorLayers.OnUserDifferencesLoading);
        }
        public static ModelEditorApplicationState? Get(BlazorApplication? application) {
            return application != null && states.TryGetValue(application, out ModelEditorApplicationState? state) ? state : null;
        }
        public static ModelEditorApplicationState Attach(BlazorApplication application) {
            if(states.TryGetValue(application, out ModelEditorApplicationState? state)) {
                return state;
            }
            lock(attachLock) {
                if(!states.TryGetValue(application, out state)) {
                    state = new ModelEditorApplicationState(application);
                    states.Add(application, state);
                    state.Subscribe();
                }
            }
            return state;
        }

        #region the editor's page
        internal ModelEditorApplicationContext? Context { get { return context; } }
        internal bool IsSetUpAtPage { get; private set; }
        void Application_SetupComplete(object? sender, EventArgs e) {
            IsSetUpAtPage = application.ServiceProvider != null && ModelEditorPageAddress.IsModelEditorCircuit(application.ServiceProvider);
            ModelEditorApplicationContext? pageContext = ModelEditorApplicationContext.CreateForEditorCircuit(application);
            if(pageContext != null) {
                UseContext(pageContext);
            }
        }
        public void UseContext(ModelEditorApplicationContext? context) {
            this.context = context;
            ModelEditorBridge.SetEditingModel(application, context != null && context.CanEditModel);
            ModelEditorBridge.SetActionControlTakeover(application, context != null ? takeover : null);
        }
        internal ModelEditorWindows? Windows {
            get {
                if(context == null) {
                    return null;
                }
                if(windows?.Owner != context) {
                    windows = new ModelEditorWindows(context);
                }
                return windows;
            }
        }
        void Application_FrameCreated(object? sender, FrameCreatedEventArgs e) {
            Windows?.OnFrameCreated(e.Frame);
        }
        #endregion

        #region the saves of the user's differences
        public UserModelDifferenceVersions.Holder? Versions { get { return saveManager.Versions; } }
        void OnLoadingUserDifferences() {
            if(context != null) {
                context.AskCanEditModel();
                UseContext(context);
                if(context.RefuseUnreadableTarget()) {
                    UseContext(context);
                }
            }
        }
        public string GetVersionsKey() {
            return saveManager.GetVersionsKey();
        }
        void Application_Disposed(object? sender, EventArgs e) {
            saveManager.Release();
        }
        #endregion

        public sealed class Coordinator : IUserModelDifferencesCoordinator {
            public bool SavesThroughEditorOnly(BlazorApplication application) {
                return Get(application)?.Context != null;
            }
            public void OnLoadingUserDifferences(BlazorApplication application) {
                Attach(application).OnLoadingUserDifferences();
            }
            public void OnReadingUserDifferences(BlazorApplication application) {
                ModelEditorApplicationState state = Attach(application);
                state.saveManager.OnReading(state.context);
            }
            public void OnUserDifferencesLoaded(BlazorApplication application) {
                ModelEditorApplicationState state = Attach(application);
                state.saveManager.OnLoaded(state.context);
            }
            public bool TrySaveUserDifferences(BlazorApplication application, Action save) {
                return Attach(application).saveManager.TrySave(save);
            }
            public void OnUserDifferencesReleased(BlazorApplication application) {
                Get(application)?.saveManager.Release();
            }
        }
        public sealed class ShowViewInterceptor : IShowViewInterceptor {
            public bool TryShowView(BlazorApplication application, ShowViewParameters parameters, ShowViewSource showViewSource, bool overPopup) {
                return Get(application)?.Windows?.TryShowView(parameters, showViewSource, overPopup) == true;
            }
            public bool TryNavigateToUrl(BlazorApplication application, string url) {
                ModelEditorApplicationState? state = Get(application);
                if(state?.Context?.CanEditModel != true) {
                    return false;
                }
                state.Windows!.ShowUrlInPlace(url);
                return true;
            }
        }
    }
}
