using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorModulePlatform {
        const string PlatformFilterPrefix = "Xaf.Platform.";
        const string BlazorPlatformFilter = PlatformFilterPrefix + "Blazor";

        public static bool IsBlazorModule(Type moduleType, ModuleList modules) {
            HashSet<string> platforms = new HashSet<string>(StringComparer.Ordinal);
            CollectPlatforms(moduleType, modules, platforms, new HashSet<Type>());
            return platforms.Count == 1 && platforms.Contains(BlazorPlatformFilter);
        }
        static void CollectPlatforms(Type moduleType, ModuleList modules, HashSet<string> platforms, HashSet<Type> visited) {
            if(!visited.Add(moduleType)) {
                return;
            }
            foreach(ToolboxItemFilterAttribute attribute in moduleType.GetCustomAttributes<ToolboxItemFilterAttribute>()) {
                if(attribute.FilterString.StartsWith(PlatformFilterPrefix, StringComparison.Ordinal)) {
                    platforms.Add(attribute.FilterString);
                }
            }
            ModuleBase module = modules.FindModule(moduleType);
            if(module != null) {
                foreach(Type requiredType in module.RequiredModuleTypes) {
                    CollectPlatforms(requiredType, modules, platforms, visited);
                }
            }
        }
    }
}
