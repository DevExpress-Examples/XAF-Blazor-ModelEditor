using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Utils;
using DevExpress.IconLibrary;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorImagePickerSettings {
        public bool IsIconsPage { get; set; } = true;
        public IconSet? IconSet { get; set; }
        public ImagePickerMode? OtherSet { get; set; }
        public string PictureSize { get; set; } = string.Empty;
        public string Collection { get; set; } = string.Empty;
        public int Size { get; set; }
        public bool RespectGlobalTheming { get; set; } = true;
        public HashSet<string> UncheckedIconCategories { get; } = new HashSet<string>();
        public HashSet<string> UncheckedOtherCategories { get; } = new HashSet<string>();
    }
}
