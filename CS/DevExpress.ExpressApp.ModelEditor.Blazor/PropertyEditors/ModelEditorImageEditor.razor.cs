using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using DevExpress.ExpressApp.Utils;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorImageEditorBase : ModelEditorPropertyEditorBase {
        [Inject] private protected DevExpress.ExpressApp.Blazor.Services.IImageUrlService ImageUrlService { get; set; } = null!;
        [Inject] IServiceProvider ServiceProvider { get; set; } = null!;
        private protected bool PickerVisible { get; private set; }
        private protected void OpenPicker() {
            PickerVisible = true;
        }
        private protected void ClosePicker() {
            PickerVisible = false;
        }
        private protected Task OnPicked(string imageName) {
            PickerVisible = false;
            return imageName == Row.Text ? Task.CompletedTask : Context.SetText(imageName);
        }
        ImagePickerMode Mode {
            get { return ModelEditorImageSets.ToPickerMode(ModelEditorImageSets.GetCurrent(ServiceProvider)); }
        }
        private protected string GetImageUrl(string? imageName) {
            string? name = Context.FindImageName(imageName, Mode);
            if(name != null) {
                return ImageUrlService.GetImageUrl(name);
            }
            return Context.OffersWinFormsImageSets ? Context.FindImage(imageName, ImagePickerMode.PngImages)?.PictureUrl ?? string.Empty : string.Empty;
        }
    }
}
