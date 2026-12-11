using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Blazor.Services;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorPartBase : ComponentBase {
        [Inject] IImageUrlService ImageUrlService { get; set; } = null!;

        private protected string GetImageUrl(string imageName) {
            return ImageUrlService.GetImageUrl(imageName);
        }
    }
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorPartBase<TShown> : ModelEditorPartBase {
        TShown? rendered;
        bool renderRequested;

        private protected abstract TShown Shown { get; }
        protected override bool ShouldRender() {
            return renderRequested || !EqualityComparer<TShown>.Default.Equals(rendered, Shown);
        }
        private protected void Rendering() {
            rendered = Shown;
            renderRequested = false;
        }
        private protected void RequestRender() {
            renderRequested = true;
        }
    }
}
