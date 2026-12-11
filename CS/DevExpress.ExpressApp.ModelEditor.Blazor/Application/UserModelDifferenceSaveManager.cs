using System;
using System.Threading;
using System.Threading.Tasks;
using DevExpress.ExpressApp.AmbientContext;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.MultiTenancy;
using DevExpress.Persistent.Base;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class UserModelDifferenceSaveManager {
        readonly BlazorApplication application;
        UserModelDifferenceVersions.Holder? versions;
        bool versionsRead;
        long? editorSavesBeforeLoad;
        long? allSavesBeforeLoad;
        long loadedEditorSaves;
        bool editorSaveLogged;
        int editorSaveShown;
        bool canTellEditorSaves;

        internal UserModelDifferenceSaveManager(BlazorApplication application) {
            this.application = application;
        }
        internal UserModelDifferenceVersions.Holder? Versions { get { return versions; } }
        internal void OnReading(ModelEditorApplicationContext? context) {
            Hold(context);
            versionsRead = true;
            if(context != null) {
                allSavesBeforeLoad = versions?.AllSaves;
            }
            else {
                editorSavesBeforeLoad = versions?.EditorSaves;
            }
        }
        internal void OnLoaded(ModelEditorApplicationContext? context) {
            if(!versionsRead) {
                Hold(context);
            }
            versionsRead = false;
            loadedEditorSaves = editorSavesBeforeLoad ?? versions?.EditorSaves ?? 0;
            long allSavesAtLoad = allSavesBeforeLoad ?? versions?.AllSaves ?? 0;
            editorSavesBeforeLoad = null;
            allSavesBeforeLoad = null;
            context?.OnUserDifferencesLoaded(versions, allSavesAtLoad);
        }
        internal string GetVersionsKey() {
            ModelEditingTarget? target = ModelEditorBridge.IsEditingModel(application) ? ModelEditorBridge.GetModelEditingTarget(application) : null;
            switch(target?.Kind) {
                case ModelEditingTargetKind.SharedLayer:
                    Guid? tenantId = application.ServiceProvider?.GetService<ITenantProvider>()?.TenantId;
                    return "@" + (tenantId?.ToString("N") ?? string.Empty) + "/" + target.LayerId;
                case ModelEditingTargetKind.ApplicationLayer:
                case ModelEditingTargetKind.ModuleLayer:
                    return "@" + target.LayerId;
                default:
                    return ModelEditorBlazorBridge.GetModelDifferenceUserKey(application);
            }
        }
        void Hold(ModelEditorApplicationContext? context) {
            UserModelDifferenceVersions? service = application.ServiceProvider?.GetService<UserModelDifferenceVersions>();
            canTellEditorSaves = application.ServiceProvider?.GetService<IXafSynchronizationContextDispatcher>() != null;
            UserModelDifferenceVersions.Holder? previous = versions;
            editorSaveShown = 0;
            versions = service?.Hold(GetVersionsKey(), context != null ? null : OnModelEditorSaved);
            previous?.Dispose();
        }
        internal void Release() {
            versions?.Dispose();
            if(!application.IsDisposed) {
                versions = null;
            }
        }
        internal bool TrySave(Action save) {
            if(versions == null) {
                save();
                return true;
            }
            if(versions.TrySaveByApplication(loadedEditorSaves, save)) {
                return true;
            }
            if(!editorSaveLogged) {
                editorSaveLogged = true;
                Tracing.Tracer.LogWarning("The model differences of the user were saved by the Model Editor after this application loaded them; this application's changes to them are not saved.");
            }
            return false;
        }
        void OnModelEditorSaved() {
            if(application.IsDisposed || !canTellEditorSaves) {
                return;
            }
            if(Interlocked.Exchange(ref editorSaveShown, 1) == 0) {
                _ = ShowModelEditorSavedAsync();
            }
        }
        async Task ShowModelEditorSavedAsync() {
            try {
                await application.InvokeAsync(() => {
                    try {
                        if(application.IsDisposed) {
                            return;
                        }
                        application.ServiceProvider.GetRequiredService<IValueManagerStorageContext>().RunWithStorage(ShowModelEditorSaved);
                    }
                    catch(ObjectDisposedException) {
                    }
                    catch(Exception e) {
                        Tracing.Tracer.LogError(e);
                    }
                });
            }
            catch(ObjectDisposedException) {
            }
            catch(OperationCanceledException) {
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
            }
        }
        void ShowModelEditorSaved() {
            if(application.IsDisposed || application.ShowViewStrategy == null) {
                return;
            }
            MessageOptions options = new MessageOptions() {
                Message = ModelEditorTexts.ModelSavedInEditor,
                Type = InformationType.Warning,
                Duration = int.MaxValue,
                OkDelegate = ReloadPage
            };
            options.Web.OkButtonText = ModelEditorTexts.ReloadPage;
            application.ShowViewStrategy.ShowMessage(options);
        }
        void ReloadPage() {
            NavigationManager navigationManager = application.ServiceProvider.GetRequiredService<NavigationManager>();
            navigationManager.NavigateTo(navigationManager.Uri, forceLoad: true);
        }
    }
}
