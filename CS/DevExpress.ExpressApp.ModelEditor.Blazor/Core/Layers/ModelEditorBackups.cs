using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text.RegularExpressions;
using System.Threading;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static partial class ModelEditorBackups {
        public const string FolderName = "ModelEditorBackups";
        const string CopyFolderFormat = "yyyyMMdd-HHmmss-fff";
        [GeneratedRegex(@"^\d{8}-\d{6}-\d{3}$")]
        private static partial Regex CopyFolderName { get; }
        static readonly HashSet<string> keptCopies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly Lock keptCopiesLock = new Lock();
        internal static void Keep(string folder) {
            lock(keptCopiesLock) {
                keptCopies.Add(Path.GetFullPath(folder));
            }
        }
        internal static void Release(string folder) {
            lock(keptCopiesLock) {
                keptCopies.Remove(Path.GetFullPath(folder));
            }
        }
        static bool IsKept(string folder) {
            lock(keptCopiesLock) {
                return keptCopies.Contains(Path.GetFullPath(folder));
            }
        }
        public static string? BackUp(ModelStoreBase? store, int count) {
            string? folder = BackUp(store, count, out Exception? folderNotMade);
            if(folderNotMade != null) {
                ExceptionDispatchInfo.Throw(folderNotMade);
            }
            return folder;
        }
        internal static string? BackUp(ModelStoreBase? store, int count, out Exception? folderNotMade) {
            folderNotMade = null;
            if(count <= 0 || store is not FileModelStore fileStore || store is ProjectModelStore) {
                return null;
            }
            List<string> files = GetFiles(fileStore).FindAll(File.Exists);
            if(files.Count == 0) {
                return null;
            }
            string mainFile = Path.GetFullPath(store.Name);
            string root = Path.Combine(Path.GetDirectoryName(mainFile)!, FolderName, Path.GetFileName(mainFile));
            DateTime time = DateTime.UtcNow;
            string folder = Path.Combine(root, time.ToString(CopyFolderFormat, CultureInfo.InvariantCulture));
            while(Directory.Exists(folder)) {
                time = time.AddMilliseconds(1);
                folder = Path.Combine(root, time.ToString(CopyFolderFormat, CultureInfo.InvariantCulture));
            }
            try {
                Directory.CreateDirectory(folder);
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                folderNotMade = e;
                return null;
            }
            try {
                foreach(string file in files) {
                    File.Copy(file, Path.Combine(folder, Path.GetFileName(file)), true);
                }
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                TryDelete(folder);
                throw;
            }
            List<string> folders = new List<string>(Directory.GetDirectories(root));
            folders.RemoveAll(path => !CopyFolderName.IsMatch(Path.GetFileName(path)) || IsKept(path));
            folders.Sort(StringComparer.Ordinal);
            for(int i = 0; i < folders.Count - count; i++) {
                try {
                    Directory.Delete(folders[i], true);
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                    ModelEditorErrors.LogWithoutMessages(e, "The Model Editor could not delete an old copy of the application's model files (" + folders[i] + ", " + e.GetType().FullName + "): it stays.");
                }
            }
            return folder;
        }
        static void TryDelete(string folder) {
            try {
                Directory.Delete(folder, true);
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                ModelEditorErrors.LogWithoutMessages(e, "The Model Editor could not delete the copy it could not complete (" + folder + ", " + e.GetType().FullName + ").");
            }
        }
        static List<string> GetFiles(FileModelStore store) {
            List<string> result = ModelEditorBridge.GetDifferenceFiles(store);
            string? folder = Path.GetDirectoryName(Path.GetFullPath(store.Name));
            if(folder != null && Directory.Exists(folder)) {
                result.AddRange(Directory.GetFiles(folder, ModelDifferenceStore.UnusableDiffDefaultName + "*.xml"));
            }
            return result;
        }
        internal static List<string>? Restore(ModelStoreBase? store, string folder) {
            if(store is not FileModelStore fileStore || !Directory.Exists(folder)) {
                return null;
            }
            List<string> notPutBack = new List<string>();
            HashSet<string> walked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string file in GetFiles(fileStore)) {
                walked.Add(Path.GetFileName(file));
                string copy = Path.Combine(folder, Path.GetFileName(file));
                try {
                    if(File.Exists(copy)) {
                        if(!File.Exists(file) || !HaveSameBytes(file, copy)) {
                            File.Copy(copy, file, true);
                        }
                    }
                    else if(File.Exists(file)) {
                        File.Delete(file);
                    }
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                    ModelEditorErrors.LogWithoutMessages(e, "The Model Editor could not put back " + file + " from " + copy + " (" + e.GetType().FullName + ").");
                    notPutBack.Add(Path.GetFileName(file));
                }
            }
            string layerFolder = Path.GetDirectoryName(Path.GetFullPath(fileStore.Name))!;
            foreach(string copy in Directory.GetFiles(folder)) {
                string name = Path.GetFileName(copy);
                if(!walked.Add(name)) {
                    continue;
                }
                string file = Path.Combine(layerFolder, name);
                try {
                    File.Copy(copy, file, true);
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                    ModelEditorErrors.LogWithoutMessages(e, "The Model Editor could not put back " + file + ", which the failed save removed, from " + copy + " (" + e.GetType().FullName + ").");
                    notPutBack.Add(name);
                }
            }
            return notPutBack;
        }
        static bool HaveSameBytes(string file, string copy) {
            return new FileInfo(file).Length == new FileInfo(copy).Length && File.ReadAllBytes(file).AsSpan().SequenceEqual(File.ReadAllBytes(copy));
        }
    }
}
