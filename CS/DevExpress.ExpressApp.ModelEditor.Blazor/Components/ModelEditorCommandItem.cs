using System;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorCommandItem {
        internal ModelEditorCommandItem(ModelEditorCommand command, Func<string> text, string image) {
            Command = command;
            Text = text;
            Image = image;
        }
        internal ModelEditorCommand Command { get; }
        internal Func<string> Text { get; }
        internal string Image { get; }
        internal Func<string>? Hint { get; init; }
        internal string? Shortcut { get; init; }
        internal Func<ModelEditorToolbarState, bool>? Enabled { get; init; }
        internal Func<ModelEditorToolbarState, bool>? Checked { get; init; }
        internal string? GroupName { get; init; }
        internal Func<ModelEditorToolbarState, bool>? Shown { get; init; }
        internal int AdaptivePriority { get; init; }
        internal bool IsPrimary { get; init; }
        internal string Tooltip {
            get {
                string tooltip = (Hint ?? Text)();
                return Shortcut != null ? ModelEditorShortcuts.AddTo(tooltip, Shortcut) : tooltip;
            }
        }
        internal bool IsEnabled(ModelEditorToolbarState state) {
            return Enabled == null || Enabled(state);
        }
        internal bool IsChecked(ModelEditorToolbarState state) {
            return Checked != null && Checked(state);
        }
        internal bool IsShown(ModelEditorToolbarState state) {
            return Shown == null || Shown(state);
        }
    }
}
