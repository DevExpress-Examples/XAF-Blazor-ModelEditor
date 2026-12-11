using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ProjectModelStore : FileModelStore {
        static readonly ModelXmlWriter writer = new ModelXmlWriter();
        readonly string projectFolder;
        readonly string? copyFolder;

        public ProjectModelStore(string projectFolder, string fileNameTemplate, string? copyFolder) : base(projectFolder, fileNameTemplate) {
            this.projectFolder = projectFolder;
            this.copyFolder = copyFolder;
        }
        public string FileName { get { return Name; } }
        Dictionary<string, string>? filesRead;
        public override void Load(ModelApplicationBase model) {
            Dictionary<string, string> files = ReadFiles();
            base.Load(model);
            filesRead = files;
        }
        public bool ChangedSinceRead() {
            if(filesRead == null) {
                return false;
            }
            Dictionary<string, string> files = ReadFiles();
            if(files.Count != filesRead.Count) {
                return true;
            }
            foreach(KeyValuePair<string, string> file in files) {
                if(!filesRead.TryGetValue(file.Key, out string? text) || text != file.Value) {
                    return true;
                }
            }
            return false;
        }
        public sealed class FilesSnapshot {
            readonly ProjectModelStore store;
            readonly Dictionary<string, byte[]> files;
            internal FilesSnapshot(ProjectModelStore store, Dictionary<string, byte[]> files) {
                this.store = store;
                this.files = files;
            }
            public IReadOnlyCollection<string> Files { get { return files.Keys; } }
            public void Restore() {
                store.RestoreFiles(files);
            }
        }
        public FilesSnapshot TakeFilesSnapshot() {
            Dictionary<string, byte[]> result = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            foreach(string file in GetFilesToRestore()) {
                if(File.Exists(file)) {
                    result[file] = File.ReadAllBytes(file);
                }
            }
            return new FilesSnapshot(this, result);
        }
        void RestoreFiles(Dictionary<string, byte[]> files) {
            foreach(string file in GetFilesToRestore()) {
                if(!files.ContainsKey(file) && File.Exists(file)) {
                    File.Delete(file);
                }
            }
            foreach(KeyValuePair<string, byte[]> file in files) {
                if(!File.Exists(file.Key) || !File.ReadAllBytes(file.Key).AsSpan().SequenceEqual(file.Value)) {
                    File.WriteAllBytes(file.Key, file.Value);
                }
            }
            filesRead = ReadFiles();
        }
        public string? FindReadOnlyFile() {
            return ModelEditorStores.FindReadOnlyFile(GetFilesAndCopies());
        }
        List<string> GetFilesToRestore() {
            List<string> result = GetFilesAndCopies();
            string? projectFile = ModelEditorProjectFiles.FindProjectFile(projectFolder);
            if(projectFile != null) {
                result.Add(projectFile);
            }
            return result;
        }
        List<string> GetFilesAndCopies() {
            List<string> result = ModelEditorBridge.GetDifferenceFiles(this);
            for(int i = result.Count - 1; i >= 0; i--) {
                string? copy = GetCopy(result[i]);
                if(copy != null) {
                    result.Add(copy);
                }
            }
            return result;
        }
        string? GetCopy(string file) {
            if(string.IsNullOrEmpty(copyFolder)) {
                return null;
            }
            string copy = Path.Combine(copyFolder, Path.GetFileName(file));
            return IsSameFile(file, copy) ? null : copy;
        }
        static bool IsSameFile(string left, string right) {
            return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
        }
        Dictionary<string, string> ReadFiles() {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach(string file in ModelEditorBridge.GetDifferenceFiles(this)) {
                if(File.Exists(file)) {
                    result[file] = File.ReadAllText(file);
                }
            }
            return result;
        }
        public IReadOnlyList<string> LastAddedToProject { get; private set; } = Array.Empty<string>();
        public IReadOnlyList<string> LastNotInProject { get; private set; } = Array.Empty<string>();
        public string? LastCopyError { get; private set; }
        public override void SaveDifference(ModelApplicationBase model) {
            List<string> newEmptyFiles = new List<string>();
            List<string> newFiles = new List<string>();
            List<string> createdFiles = new List<string>();
            if(model != null) {
                for(int aspectIndex = 0; aspectIndex < model.AspectCount; aspectIndex++) {
                    string file = Path.Combine(projectFolder, GetFileNameForAspect(model.GetAspect(aspectIndex)));
                    if(!IsNewFile(file)) {
                        continue;
                    }
                    bool created = !File.Exists(file);
                    if(string.IsNullOrEmpty(writer.WriteToString(model, aspectIndex))) {
                        if(created) {
                            newEmptyFiles.Add(file);
                        }
                    }
                    else if(!IsSameFile(file, FileName)) {
                        newFiles.Add(file);
                        if(created) {
                            createdFiles.Add(file);
                        }
                    }
                }
            }
            LastAddedToProject = Array.Empty<string>();
            LastNotInProject = Array.Empty<string>();
            LastCopyError = null;
            try {
                base.SaveDifference(model);
            }
            catch {
                DeleteFilesOfAFailedSave(newEmptyFiles);
                DeleteFilesOfAFailedSave(createdFiles);
                filesRead = ReadFiles();
                throw;
            }
            foreach(string file in newEmptyFiles) {
                if(File.Exists(file)) {
                    File.Delete(file);
                }
                LastSavedFiles.Remove(file);
            }
            filesRead = ReadFiles();
            AddToProject(newFiles.FindAll(File.Exists));
            if(string.IsNullOrEmpty(copyFolder)) {
                return;
            }
            try {
                foreach(string file in LastSavedFiles) {
                    string? copy = GetCopy(file);
                    if(copy != null) {
                        File.Copy(file, copy, true);
                    }
                }
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                Tracing.Tracer.LogError(e);
                LastCopyError = e.Message;
            }
        }
        bool IsNewFile(string file) {
            return filesRead != null ? !filesRead.ContainsKey(file) : !File.Exists(file);
        }
        static void DeleteFilesOfAFailedSave(List<string> files) {
            foreach(string file in files) {
                try {
                    if(File.Exists(file)) {
                        File.Delete(file);
                    }
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                    Tracing.Tracer.LogError(e);
                }
            }
        }
        void AddToProject(List<string> newFiles) {
            if(newFiles.Count == 0) {
                return;
            }
            List<string> added = new List<string>();
            List<string> notAdded = new List<string>();
            foreach(string file in newFiles) {
                bool listed;
                bool addedNow = false;
                try {
                    listed = ModelEditorProjectFiles.AddToProject(projectFolder, FileName, file, out addedNow);
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                    Tracing.Tracer.LogError(e);
                    listed = false;
                }
                if(addedNow) {
                    added.Add(file);
                }
                else if(!listed) {
                    notAdded.Add(file);
                }
            }
            LastAddedToProject = added;
            LastNotInProject = notAdded;
        }
    }
}
