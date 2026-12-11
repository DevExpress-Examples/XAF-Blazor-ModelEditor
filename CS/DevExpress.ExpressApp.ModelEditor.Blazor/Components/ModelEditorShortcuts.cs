using System.ComponentModel;
using DevExpress.ExpressApp.Blazor.Utils;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorShortcuts {
        public static readonly string Save = ShortcutConverter.ConvertToTooltip("Control+S");
        public static readonly string Delete = ShortcutConverter.ConvertToTooltip("Delete");
        public static readonly string Copy = ShortcutConverter.ConvertToTooltip("Control+C");
        public static readonly string Paste = ShortcutConverter.ConvertToTooltip("Control+V");
        public static readonly string Back = ShortcutConverter.ConvertToTooltip("Alt+Left");
        public static readonly string Forward = ShortcutConverter.ConvertToTooltip("Alt+Right");
        public static readonly string MoveUp = ShortcutConverter.ConvertToTooltip("Alt+Up");
        public static readonly string MoveDown = ShortcutConverter.ConvertToTooltip("Alt+Down");
        public const string MenuAttribute = "data-xaf-me-shortcut";
        public static string AddTo(string tooltip, string shortcut) {
            return tooltip + " (" + shortcut + ")";
        }
    }
}
