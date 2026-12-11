using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorProjects : IModelEditorProjectStores {
        readonly Dictionary<string, string> moduleFolders;

        public ModelEditorProjects(string applicationFolder, IDictionary<string, string>? moduleFolders) {
            ArgumentException.ThrowIfNullOrEmpty(applicationFolder);
            ApplicationFolder = applicationFolder;
            this.moduleFolders = moduleFolders != null ? new Dictionary<string, string>(moduleFolders, StringComparer.OrdinalIgnoreCase) : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        public string ApplicationFolder { get; }
        public IReadOnlyDictionary<string, string> ModuleFolders { get { return moduleFolders; } }
        public string? GetModuleFolder(ModuleBase module) {
            ArgumentNullException.ThrowIfNull(module);
            string resourceName = module.ModelDifferenceResourceName;
            if(!string.IsNullOrEmpty(resourceName) && resourceName != ModelDifferenceStore.ModelDiffDefaultName) {
                return null;
            }
            return moduleFolders.TryGetValue(module.GetType().Assembly.GetName().Name!, out string? folder) ? folder : null;
        }
        public static ModelEditorProjects? Of(XafApplication application) {
            return (application != null ? ModelEditorBridge.GetModelEditorProjects(application) : null) as ModelEditorProjects;
        }
        public ProjectModelStore? CreateModuleStore(ModuleBase module) {
            string? folder = GetModuleFolder(module);
            return folder != null ? new ProjectModelStore(folder, ModelDifferenceStore.ModelDiffDefaultName, null) : null;
        }
        ModelStoreBase? IModelEditorProjectStores.CreateModuleStore(ModuleBase module) {
            return CreateModuleStore(module);
        }
        public ModelDifferenceStore CreateApplicationStore(FileModelStore applicationStore) {
            string? applicationStoreFolder = Path.GetDirectoryName(applicationStore.Name);
            string fileNameTemplate = Path.GetFileNameWithoutExtension(applicationStore.Name);
            ProjectModelStore projectStore = new ProjectModelStore(ApplicationFolder, fileNameTemplate, applicationStoreFolder);
            return File.Exists(projectStore.FileName) ? projectStore : applicationStore;
        }
    }
}
