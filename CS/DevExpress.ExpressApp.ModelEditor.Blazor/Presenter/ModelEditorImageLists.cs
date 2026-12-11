using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Utils;
using DevExpress.IconLibrary;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorImageLists {
        static readonly ImagePickerMode[] ImageNameModes = { ImagePickerMode.FluentImages, ImagePickerMode.BlazorImages, ImagePickerMode.SvgImages, ImagePickerMode.PngImages };
        readonly Action<Exception> reportError;
        readonly Dictionary<ImagePickerMode, IReadOnlyList<ModelEditorImage>> images = new Dictionary<ImagePickerMode, IReadOnlyList<ModelEditorImage>>();
        readonly Dictionary<ImagePickerMode, Dictionary<string, ModelEditorImage>> byName = new Dictionary<ImagePickerMode, Dictionary<string, ModelEditorImage>>();
        List<Dictionary<string, string>>? namesOfAnySet;
        internal ModelEditorImageLists(Action<Exception> reportError) {
            this.reportError = reportError;
        }
        internal IReadOnlyList<ModelEditorImage> Load(ImagePickerMode mode) {
            return Get(mode, reportError);
        }
        internal string? FindNameOfAnySet(string name) {
            string? iconName = FindIconName(name);
            if(iconName != null) {
                return iconName;
            }
            namesOfAnySet ??= ModelEditorImageCatalog.GetImageNames(ImageLoader.Instance.ImageSources, ImageNameModes);
            return ModelEditorImageCatalog.FindImageName(namesOfAnySet, name);
        }
        static string? FindIconName(string name) {
            return DevExpressImagesAssemblyImageSource.TryParseIconName(name, out string iconName, out IconSet iconSet, out IconPalette palette)
                ? new Icon(Icon.Prefix + iconName, iconSet, palette: palette).ToString()
                : null;
        }
        internal string? FindName(string? name, ImagePickerMode mode) {
            if(string.IsNullOrEmpty(name)) {
                return null;
            }
            string? iconName = FindIconName(name);
            if(iconName != null) {
                return iconName;
            }
            return GetByName(mode, Tracing.Tracer.LogError).TryGetValue(name, out ModelEditorImage? image) ? image.Name : null;
        }
        internal ModelEditorImage? FindImage(string? name, ImagePickerMode mode) {
            return !string.IsNullOrEmpty(name) && GetByName(mode, null).TryGetValue(name, out ModelEditorImage? image) ? image : null;
        }
        Dictionary<string, ModelEditorImage> GetByName(ImagePickerMode mode, Action<Exception>? failed) {
            if(!byName.TryGetValue(mode, out Dictionary<string, ModelEditorImage>? result)) {
                result = new Dictionary<string, ModelEditorImage>(StringComparer.OrdinalIgnoreCase);
                foreach(ModelEditorImage image in Get(mode, failed)) {
                    result.TryAdd(image.Name, image);
                }
                byName.Add(mode, result);
            }
            return result;
        }
        IReadOnlyList<ModelEditorImage> Get(ImagePickerMode mode, Action<Exception>? failed) {
            if(images.TryGetValue(mode, out IReadOnlyList<ModelEditorImage>? result)) {
                return result;
            }
            try {
                result = ModelEditorImageCatalog.GetImages(mode);
            }
            catch(Exception e) {
                failed?.Invoke(e);
                return Array.Empty<ModelEditorImage>();
            }
            images.Add(mode, result);
            byName.Remove(mode);
            return result;
        }
    }
}
