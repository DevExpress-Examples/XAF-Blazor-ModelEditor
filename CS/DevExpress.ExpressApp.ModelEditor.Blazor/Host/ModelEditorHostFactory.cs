using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.ModelEditor.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorHostFactory : IModelEditorHostFactory, IDisposable {
        readonly IServiceProvider serviceProvider;
        readonly IXafApplicationProvider applicationProvider;
        readonly IOptions<ModelEditorOptions> options;
        ModelEditorHost? applicationHost;

        public ModelEditorHostFactory(IServiceProvider serviceProvider, IXafApplicationProvider applicationProvider, IOptions<ModelEditorOptions> options) {
            this.serviceProvider = serviceProvider;
            this.applicationProvider = applicationProvider;
            this.options = options;
        }
        public ModelEditorHost GetOrCreateHost() {
            BlazorApplication application = applicationProvider.GetApplication();
            ModelEditorApplicationContext? context = ModelEditorApplicationContext.Of(application);
            if(context != null && !context.CanEditModel) {
                ModelEditingTarget? found = context.FoundTarget;
                throw new UserFriendlyException(found != null && context.UnreadableDifferences == null && ModelEditorPermissions.CanEdit(application, found, false) ? ModelEditorTexts.ReopenPage : context.GetRefusal());
            }
            ModelEditorPermissions.EnsureCanEdit(application, false);
            if(applicationHost != null) {
                if(context != null && context.Source?.Model == applicationHost.Session.Model) {
                    return applicationHost;
                }
                applicationHost.Release();
                applicationHost = null;
            }
            if(context == null) {
                throw new InvalidOperationException("The Model Editor edits the model of the Model Editor page's application: the page opens in a circuit of its own.");
            }
            ModelEditorModelSource source = context.Source ?? throw new InvalidOperationException("The Model Editor's application has not loaded the user's differences.");
            UserModelDifferenceVersions.Holder versions = ModelEditorApplicationState.Get(application)?.Versions ?? throw new InvalidOperationException("The services keep no counts of the saves of the user's model differences (UserModelDifferenceVersions).");
            IModelEditorNodeValidator? registeredValidator = serviceProvider.GetService<IModelEditorNodeValidator>();
            FastModelEditorHelper helper = new FastModelEditorHelper();
            ModelEditorValidator? ownedValidator = registeredValidator == null ? new ModelEditorValidator(serviceProvider, helper) : null;
            try {
                ModelEditorSession session = new ModelEditorSession(source.Model, source.Store, new ModelEditorSessionOptions {
                    ReadOnly = !source.CanEdit,
                    Validator = registeredValidator ?? ownedValidator,
                    Helper = helper,
                    LoadsAtLogon = source.Target.Kind is ModelEditingTargetKind.OwnDifferences or ModelEditingTargetKind.UserDifferences or ModelEditingTargetKind.SharedLayer,
                    RefusesCostlyCriteria = !ModelEditorDesignTime.IsOn(application)
                }) {
                    CurrentAspect = DevExpress.ExpressApp.Utils.CaptionHelper.DefaultLanguage
                };
                applicationHost = new ModelEditorHost(session, source.Target, ownedValidator, versions, context.AllSavesAtLoad,
                    context.DifferencesAtLoad, source.ReadStoredDifferences,
                    options.Value.CompareStoredDifferencesOnSave || source.Store is ProjectModelStore,
                    new ApplicationPolicy(application, source, options.Value)) {
                    OffersWinFormsImageSets = source.Target.Kind == ModelEditingTargetKind.ModuleLayer && !ModelEditorModulePlatform.IsBlazorModule(source.Target.ModuleType, application.Modules),
                    MergeTargets = ModelEditorMerge.GetTargets(application, source)
                };
                return applicationHost;
            }
            catch {
                ownedValidator?.Dispose();
                throw;
            }
        }
        sealed class ApplicationPolicy : IModelEditorHostPolicy, IDisposable {
            readonly BlazorApplication application;
            readonly ModelEditorModelSource source;
            readonly ModelEditorOptions options;
            string? firstCopy;
            string? lastCopy;
            bool savedWithoutCopy;
            public ApplicationPolicy(BlazorApplication application, ModelEditorModelSource source, ModelEditorOptions options) {
                this.application = application;
                this.source = source;
                this.options = options;
            }
            public void EnsureCanEdit() {
                ModelEditorPermissions.EnsureCanEdit(application, source.Target, true);
            }
            public void EnsureCanMergeInto(ModelEditorMergeTarget target) {
                ModelEditorPermissions.EnsureCanMergeInto(application, target);
            }
            public void BeforeSave() {
                lastCopy = null;
                savedWithoutCopy = false;
                bool applicationLayer = source.Target.Kind == ModelEditingTargetKind.ApplicationLayer;
                if(!applicationLayer && (source.Target.Kind != ModelEditingTargetKind.SharedLayer || source.Store is not FileModelStore)) {
                    return;
                }
                string? folder = ModelEditorBackups.BackUp(source.Store, options.ApplicationModelBackups, out Exception? folderNotMade);
                if(folderNotMade != null) {
                    ModelEditorErrors.LogWithoutMessages(folderNotMade, "The Model Editor could not copy the files of the '" + source.LayerId + "' layer before its save: the folder for the copies cannot be made ("
                        + folderNotMade.GetType().FullName + "). The save goes on without a copy, and a save that fails cannot be put back.");
                    savedWithoutCopy = true;
                }
                if(firstCopy == null && folder != null) {
                    firstCopy = folder;
                    ModelEditorBackups.Keep(folder);
                }
                lastCopy = folder;
                Tracing.Tracer.LogText(applicationLayer
                    ? "The Model Editor of the user '{0}' writes the '{1}' layer of the application's own model ({2}); the files before the save are in {3}."
                    : "The Model Editor of the user '{0}' writes the files of the '{1}' layer for every user ({2}); the files before the save are in {3}.",
                    application.Security?.UserName, source.LayerId, source.Store?.Name, folder ?? "no copy");
            }
            public string? RestoreAfterFailedSave(Exception exception) {
                string? copy = lastCopy;
                lastCopy = null;
                if(copy == null) {
                    return null;
                }
                ModelEditorErrors.LogWithoutMessages(exception, "The Model Editor's save of the '" + source.LayerId + "' layer failed (" + exception.GetType().FullName
                    + ") after it copied the layer's files to " + copy + "; it puts the copies back.");
                List<string>? notPutBack = ModelEditorBackups.Restore(source.Store, copy);
                if(notPutBack != null && notPutBack.Count == 0) {
                    return ModelEditorTexts.FormatFilesRestoredAfterFailedSave(source.LayerId);
                }
                string files = notPutBack != null ? string.Join(", ", notPutBack) : ModelEditorTexts.TheLayersFiles;
                return application.ServiceProvider?.GetService<IHostEnvironment>()?.IsDevelopment() == true
                    ? ModelEditorTexts.FormatFilesNotRestoredAfterFailedSave(source.LayerId, copy, files)
                    : ModelEditorTexts.FormatFilesNotRestoredAfterFailedSaveWithoutFolder(source.LayerId, files);
            }
            public string? GetSaveNotice() {
                if(source.Store is not ProjectModelStore store) {
                    return savedWithoutCopy ? ModelEditorTexts.FormatSavedWithoutCopy(source.LayerId) : null;
                }
                List<string> notices = new List<string>();
                foreach(string file in store.LastAddedToProject) {
                    notices.Add(ModelEditorTexts.FormatAddedToProject(file));
                }
                foreach(string file in store.LastNotInProject) {
                    notices.Add(ModelEditorTexts.FormatNotInProject(file));
                }
                if(store.LastCopyError != null) {
                    notices.Add(ModelEditorTexts.FormatCopyNotWritten(store.LastCopyError));
                }
                return notices.Count > 0 ? string.Join(" ", notices) : null;
            }
            public IDisposable? AllowCommits() {
                return ModelEditorWindows.Of(application)?.AllowCommits();
            }
            public void Dispose() {
                if(firstCopy != null) {
                    ModelEditorBackups.Release(firstCopy);
                    firstCopy = null;
                }
            }
        }
        public void Dispose() {
            applicationHost?.Release();
            applicationHost = null;
        }
    }
}
