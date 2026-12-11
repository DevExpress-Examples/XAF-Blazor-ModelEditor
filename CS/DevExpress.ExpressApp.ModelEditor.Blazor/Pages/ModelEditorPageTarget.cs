using System;
using System.ComponentModel;
using DevExpress.ExpressApp.ModelEditor.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorPageTarget {
        internal const string LayerQueryParameter = "layer";
        internal const string UserQueryParameter = "user";
        internal const string ModuleQueryParameter = "module";

        ModelEditorPageTarget(ModelEditingTargetKind kind, string? layerId = null, string? userKey = null, string? moduleName = null) {
            Kind = kind;
            LayerId = layerId;
            UserKey = userKey;
            ModuleName = moduleName;
        }
        public static ModelEditorPageTarget OwnDifferences { get; } = new ModelEditorPageTarget(ModelEditingTargetKind.OwnDifferences);
        public static ModelEditorPageTarget ForLayer(string? layerId) {
            if(string.IsNullOrEmpty(layerId) || layerId == ModelEditingTarget.OwnDifferences.LayerId) {
                return OwnDifferences;
            }
            return new ModelEditorPageTarget(ModelEditingTarget.IsApplicationLayerId(layerId) ? ModelEditingTargetKind.ApplicationLayer : ModelEditingTargetKind.SharedLayer, layerId: layerId);
        }
        public static ModelEditorPageTarget ForUser(string? userKey) {
            return string.IsNullOrEmpty(userKey) ? OwnDifferences : new ModelEditorPageTarget(ModelEditingTargetKind.UserDifferences, userKey: userKey);
        }
        public static ModelEditorPageTarget ForModule(string? moduleName) {
            return string.IsNullOrEmpty(moduleName) ? OwnDifferences : new ModelEditorPageTarget(ModelEditingTargetKind.ModuleLayer, moduleName: moduleName);
        }
        public static ModelEditorPageTarget FromQuery(string? layerId, string? userKey, string? moduleName) {
            if(!string.IsNullOrEmpty(moduleName)) {
                return ForModule(moduleName);
            }
            return !string.IsNullOrEmpty(userKey) ? ForUser(userKey) : ForLayer(layerId);
        }
        public static ModelEditorPageTarget FromAddress(string? address) {
            return FromQuery(ModelEditorPageAddress.GetQueryParameter(address, LayerQueryParameter), ModelEditorPageAddress.GetQueryParameter(address, UserQueryParameter),
                ModelEditorPageAddress.GetQueryParameter(address, ModuleQueryParameter));
        }
        public ModelEditingTargetKind Kind { get; }
        public string? LayerId { get; }
        public string? UserKey { get; }
        public string? ModuleName { get; }
        public string? ToQuery() {
            switch(Kind) {
                case ModelEditingTargetKind.ModuleLayer:
                    return ModuleQueryParameter + "=" + Uri.EscapeDataString(ModuleName!);
                case ModelEditingTargetKind.UserDifferences:
                    return UserQueryParameter + "=" + Uri.EscapeDataString(UserKey!);
                case ModelEditingTargetKind.OwnDifferences:
                    return null;
                default:
                    return LayerQueryParameter + "=" + Uri.EscapeDataString(LayerId!);
            }
        }
        public bool SameAs(ModelEditorPageTarget? other) {
            return other != null && other.Kind == Kind && other.LayerId == LayerId && other.UserKey == UserKey
                && string.Equals(other.ModuleName, ModuleName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
