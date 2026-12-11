using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static partial class ModelEditorProjectFiles {
        public static ModelEditorProjects? FindProjects(string contentRoot, string? entryAssemblyName) {
            if(string.IsNullOrEmpty(contentRoot) || !Directory.Exists(contentRoot)) {
                return null;
            }
            string[] projectFiles = GetProjectFiles(contentRoot);
            Dictionary<string, XmlDocument?> loaded = new Dictionary<string, XmlDocument?>(StringComparer.OrdinalIgnoreCase);
            string? applicationProject = null;
            foreach(string projectFile in projectFiles) {
                if(string.Equals(GetAssemblyName(projectFile, LoadProject(projectFile, loaded)), entryAssemblyName, StringComparison.OrdinalIgnoreCase)
                    && (applicationProject == null || string.Equals(Path.GetFileNameWithoutExtension(projectFile), entryAssemblyName, StringComparison.OrdinalIgnoreCase))) {
                    applicationProject = projectFile;
                }
            }
            if(applicationProject == null && projectFiles.Length == 1) {
                applicationProject = projectFiles[0];
            }
            if(applicationProject == null) {
                return null;
            }
            Dictionary<string, string> moduleFolders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            CollectModules(applicationProject, moduleFolders, new HashSet<string>(StringComparer.OrdinalIgnoreCase), loaded);
            return new ModelEditorProjects(Path.GetDirectoryName(applicationProject)!, moduleFolders);
        }
        static void CollectModules(string projectFile, Dictionary<string, string> moduleFolders, HashSet<string> visited, Dictionary<string, XmlDocument?> loaded) {
            if(!visited.Add(Path.GetFullPath(projectFile))) {
                return;
            }
            XmlDocument? project = LoadProject(projectFile, loaded);
            if(project == null) {
                return;
            }
            string projectFolder = Path.GetDirectoryName(projectFile)!;
            foreach(XmlElement reference in project.GetElementsByTagName("ProjectReference")) {
                string include = reference.GetAttribute("Include");
                if(string.IsNullOrEmpty(include)) {
                    continue;
                }
                string? referencedProject = include.Contains("$(", StringComparison.Ordinal) ? null
                    : Path.GetFullPath(Path.Combine(projectFolder, include.Replace('\\', Path.DirectorySeparatorChar)));
                if(referencedProject == null || !File.Exists(referencedProject)) {
                    Tracing.Tracer.LogWarning("The Model Editor's design time does not find the project '{0}' that '{1}' references.", include, projectFile);
                    continue;
                }
                string referencedFolder = Path.GetDirectoryName(referencedProject)!;
                if(File.Exists(Path.Combine(referencedFolder, ResourcesModelStore.ModelDesignedDefaultDiffsName))) {
                    moduleFolders.TryAdd(GetAssemblyName(referencedProject, LoadProject(referencedProject, loaded)), referencedFolder);
                }
                CollectModules(referencedProject, moduleFolders, visited, loaded);
            }
        }
        static string GetAssemblyName(string projectFile, XmlDocument? project) {
            string fileName = Path.GetFileNameWithoutExtension(projectFile);
            if(project == null) {
                return fileName;
            }
            Dictionary<string, string> properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["MSBuildProjectName"] = fileName };
            foreach(XmlElement group in project.GetElementsByTagName("PropertyGroup")) {
                if(group.HasAttribute("Condition")) {
                    continue;
                }
                foreach(XmlNode property in group.ChildNodes) {
                    if(property is XmlElement element && !element.HasAttribute("Condition")) {
                        string value = property.InnerText.Trim();
                        if(value.Length > 0 && !value.Contains("$(", StringComparison.Ordinal)) {
                            properties[property.LocalName] = value;
                        }
                    }
                }
            }
            foreach(XmlElement assemblyName in project.GetElementsByTagName("AssemblyName")) {
                if(assemblyName.HasAttribute("Condition") || (assemblyName.ParentNode is XmlElement group && group.HasAttribute("Condition"))) {
                    Tracing.Tracer.LogWarning("The Model Editor's design time skips the AssemblyName '{0}' of '{1}': it is set under a condition.", assemblyName.InnerText.Trim(), projectFile);
                    continue;
                }
                string name = PropertyReference.Replace(assemblyName.InnerText.Trim(),
                    match => properties.TryGetValue(match.Groups["name"].Value, out string? value) ? value : match.Value);
                if(name.Length == 0) {
                    continue;
                }
                if(!name.Contains("$(", StringComparison.Ordinal)) {
                    return name;
                }
                Tracing.Tracer.LogWarning("The Model Editor's design time takes '{0}' as the assembly name of '{1}': its AssemblyName '{2}' uses properties the project does not set.", fileName, projectFile, name);
            }
            return fileName;
        }
        [GeneratedRegex(@"\$\((?<name>[A-Za-z_][\w.-]*)\)")]
        private static partial Regex PropertyReference { get; }
        static XmlDocument? LoadProject(string projectFile, Dictionary<string, XmlDocument?> loaded) {
            string path = Path.GetFullPath(projectFile);
            if(!loaded.TryGetValue(path, out XmlDocument? project)) {
                project = LoadProject(path);
                loaded.Add(path, project);
            }
            return project;
        }
        static XmlDocument? LoadProject(string projectFile) {
            try {
                return DevExpress.Utils.SafeXml.CreateDocument(File.ReadAllText(projectFile));
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or XmlException) {
                return null;
            }
        }
        public static string? FindProjectFile(string projectFolder) {
            if(!Directory.Exists(projectFolder)) {
                return null;
            }
            string[] projects = GetProjectFiles(projectFolder);
            return projects.Length == 1 ? projects[0] : null;
        }
        static string[] GetProjectFiles(string folder) {
            string[] result = Directory.GetFiles(folder, "*.csproj").Concat(Directory.GetFiles(folder, "*.vbproj")).ToArray();
            Array.Sort(result, StringComparer.OrdinalIgnoreCase);
            return result;
        }
        [GeneratedRegex(@"(?<indent>[ \t]*)<(?<kind>Content|EmbeddedResource|None)\b[^>]*?\b(?<attribute>Include|Update)=""(?<path>[^""]*)""[^>]*?(?:/>|>.*?</\k<kind>\s*>)",
            RegexOptions.Singleline | RegexOptions.CultureInvariant)]
        private static partial Regex ProjectItem { get; }
        [GeneratedRegex(@"\bInclude=""(?<path>[^""]*)""", RegexOptions.CultureInvariant)]
        private static partial Regex IncludeAttribute { get; }
        [GeneratedRegex(@"CopyToOutputDirectory(?:=""|>)\s*(?<value>[A-Za-z]+)", RegexOptions.CultureInvariant)]
        private static partial Regex CopyToOutput { get; }
        [GeneratedRegex(@"<!--.*?(?:-->|\z)", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
        private static partial Regex Comment { get; }
        public static bool AddToProject(string projectFolder, string defaultFile, string newFile) {
            return AddToProject(projectFolder, defaultFile, newFile, out _);
        }
        internal static bool AddToProject(string projectFolder, string defaultFile, string newFile, out bool added) {
            added = false;
            string? projectFile = FindProjectFile(projectFolder);
            if(projectFile == null) {
                return false;
            }
            byte[] bytes = File.ReadAllBytes(projectFile);
            bool bom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
            string text = Encoding.UTF8.GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
            string newName = Path.GetFileName(newFile);
            string defaultName = Path.GetFileName(defaultFile);
            string withoutComments = Comment.Replace(text, comment => new string(' ', comment.Length));
            foreach(Match include in IncludeAttribute.Matches(withoutComments)) {
                if(Lists(projectFolder, include.Groups["path"].Value, newFile)) {
                    return true;
                }
            }
            foreach(Match item in ProjectItem.Matches(withoutComments)) {
                string path = item.Groups["path"].Value;
                if(!string.Equals(Path.GetFileName(path), defaultName, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                string newLine = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
                string indent = item.Groups["indent"].Value;
                string kind = item.Groups["kind"].Value;
                StringBuilder element = new StringBuilder();
                element.Append(newLine).Append(indent).Append('<').Append(kind).Append(' ').Append(item.Groups["attribute"].Value).Append("=\"").Append(path, 0, path.Length - defaultName.Length).Append(newName).Append("\">");
                element.Append(newLine).Append(indent).Append("  <DependentUpon>").Append(defaultName).Append("</DependentUpon>");
                Match copy = CopyToOutput.Match(item.Value);
                if(copy.Success) {
                    element.Append(newLine).Append(indent).Append("  <CopyToOutputDirectory>").Append(copy.Groups["value"].Value).Append("</CopyToOutputDirectory>");
                }
                element.Append(newLine).Append(indent).Append("</").Append(kind).Append('>');
                text = text.Insert(item.Index + item.Length, element.ToString());
                byte[] written = Encoding.UTF8.GetBytes(text);
                string temporary = projectFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try {
                    using(FileStream stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write)) {
                        if(bom) {
                            stream.Write(Encoding.UTF8.Preamble);
                        }
                        stream.Write(written, 0, written.Length);
                    }
                    File.Replace(temporary, projectFile, null);
                }
                finally {
                    if(File.Exists(temporary)) {
                        File.Delete(temporary);
                    }
                }
                added = true;
                return true;
            }
            return false;
        }
        static readonly char[] Wildcards = { '*', '?' };
        static bool Lists(string projectFolder, string include, string file) {
            string relativePath = Path.GetRelativePath(projectFolder, file).Replace('/', '\\');
            foreach(string item in include.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
                if(item.Contains("$(", StringComparison.Ordinal) || item.Contains("@(", StringComparison.Ordinal)) {
                    continue;
                }
                string pattern = item.Replace('/', '\\');
                if(pattern.IndexOfAny(Wildcards) < 0) {
                    if(string.Equals(Path.GetFullPath(Path.Combine(projectFolder, pattern)), Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase)) {
                        return true;
                    }
                }
                else if(!Path.IsPathRooted(pattern) && Regex.IsMatch(relativePath, GetPathPattern(pattern.StartsWith(".\\", StringComparison.Ordinal) ? pattern[2..] : pattern), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) {
                    return true;
                }
            }
            return false;
        }
        static string GetPathPattern(string wildcard) {
            StringBuilder result = new StringBuilder("^");
            for(int index = 0; index < wildcard.Length; index++) {
                char character = wildcard[index];
                if(character == '*' && index + 1 < wildcard.Length && wildcard[index + 1] == '*') {
                    bool directories = index + 2 < wildcard.Length && wildcard[index + 2] == '\\';
                    result.Append(directories ? @"(?:.*\\)?" : ".*");
                    index += directories ? 2 : 1;
                }
                else if(character == '*') {
                    result.Append(@"[^\\]*");
                }
                else if(character == '?') {
                    result.Append(@"[^\\]");
                }
                else {
                    result.Append(Regex.Escape(new string(character, 1)));
                }
            }
            return result.Append('$').ToString();
        }
    }
}
