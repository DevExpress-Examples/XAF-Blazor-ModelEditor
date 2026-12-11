using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.IconLibrary;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorIcon {
        internal ModelEditorIcon(string name, string iconId, IconPalette palette, string category, string? tags, string? aliases, IReadOnlyList<int> sizes) {
            Name = name;
            IconId = iconId;
            Palette = palette;
            Category = category;
            Tags = tags;
            Aliases = aliases;
            Sizes = sizes;
        }
        public string Name { get; }
        public string IconId { get; }
        public IconPalette Palette { get; }
        public string Category { get; }
        public string? Tags { get; }
        public string? Aliases { get; }
        public IReadOnlyList<int> Sizes { get; }
    }
}
