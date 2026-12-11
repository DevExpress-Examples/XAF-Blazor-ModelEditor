using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorColorEditorBase : ModelEditorPropertyEditorBase {
        private protected bool PaletteVisible { get; private set; }
        private protected void TogglePalette() {
            PaletteVisible = !PaletteVisible;
        }
        private protected string? HexColor {
            get { return Row.Value is Color color && !color.IsEmpty ? DevExpress.Blazor.Internal.Utils.GetHexColor(color) : null; }
        }
        protected Task OnPaletteValueChanged(string value) {
            PaletteVisible = false;
            Color current = Row.Value is Color color ? color : Color.Empty;
            if(string.IsNullOrEmpty(value)) {
                return current.IsEmpty ? Task.CompletedTask : Context.SetValue(Row.IsNullable ? null : Color.Empty);
            }
            Color picked;
            try {
                picked = ColorTranslator.FromHtml(value);
            }
            catch(Exception e) when(e is ArgumentException or FormatException) {
                return Context.SetText(value);
            }
            return !current.IsEmpty && current.ToArgb() == picked.ToArgb() ? Task.CompletedTask : Context.SetValue(picked);
        }
    }
}
