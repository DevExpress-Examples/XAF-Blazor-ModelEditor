using System;
using System.Collections.Generic;
using System.Linq;
using DevExpress.ExpressApp.Utils;
using DevExpress.IconLibrary;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorImagePickerPictures {
        static readonly int[] PreviewSizes = { 16, 24, 32, 48 };
        const int TileImageSize = 32;
        readonly ModelEditorImagePickerModel model;
        readonly Func<string, string> getImageUrl;

        internal ModelEditorImagePickerPictures(ModelEditorImagePickerModel model, Func<string, string> getImageUrl) {
            this.model = model;
            this.getImageUrl = getImageUrl;
        }
        internal string? GetTileUrl(ModelEditorImagePickerItem item) {
            if(item.Icon != null) {
                return GetIconUrl(item.Icon, model.IconSet, item.Icon.Palette, TileImageSize);
            }
            return model.ShowsPictures ? item.Image!.PictureUrl : getImageUrl(item.Name);
        }
        internal string TileImageCssClass {
            get { return model.ShowsPictures ? "xaf-me-gallery-tile-image xaf-me-gallery-tile-picture" : "xaf-me-gallery-tile-image"; }
        }
        static string? GetIconUrl(ModelEditorIcon icon, IconSet iconSet, IconPalette palette, int size) {
            return ModelEditorIconUrls.GetUrl(icon.IconId, iconSet, palette, icon.Sizes.Contains(size) ? size : 0);
        }
        internal IReadOnlyList<ModelEditorImagePickerPreview> GetPreviews(ModelEditorImagePickerItem item) {
            if(item.Icon != null) {
                return DevExpressImagesAssemblyImageSource.GetDxIconSetSizes(item.Name)
                    .Where(sizes => model.IconSets.Contains(sizes.IconSet))
                    .Select(sizes => new ModelEditorImagePickerPreview(ModelEditorImageSets.GetCaption(sizes.IconSet),
                        sizes.Sizes.Select(size => new ModelEditorImagePickerSizedImage(size, ModelEditorIconUrls.GetUrl(item.Icon.IconId, sizes.IconSet, sizes.Palette, size))).Where(image => image.Url != null).ToList()))
                    .ToList();
            }
            if(model.ShowsPictures) {
                return new[] { new ModelEditorImagePickerPreview(null, new[] { new ModelEditorImagePickerSizedImage(item.Image!.PictureWidth, item.Image.PictureUrl) }) };
            }
            string url = getImageUrl(item.Name);
            return string.IsNullOrEmpty(url) ? Array.Empty<ModelEditorImagePickerPreview>()
                : new[] { new ModelEditorImagePickerPreview(null, PreviewSizes.Select(size => new ModelEditorImagePickerSizedImage(size, url)).ToList()) };
        }
    }
}
