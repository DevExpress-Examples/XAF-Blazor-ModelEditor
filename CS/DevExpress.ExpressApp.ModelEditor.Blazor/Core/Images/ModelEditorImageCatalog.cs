using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using DevExpress.ExpressApp.Utils;
using DevExpress.Images;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorImageCatalog {
        internal const string ColoredCollection = "Colored";
        static readonly Lock pictureImagesLock = new Lock();
        static readonly ConcurrentDictionary<ImagePickerMode, Dictionary<string, string>> devExpressImageNames = new ConcurrentDictionary<ImagePickerMode, Dictionary<string, string>>();
        public static IReadOnlyList<ModelEditorImage> GetImages(ImagePickerMode mode) {
            return GetImages(ImageLoader.Instance.ImageSources, mode);
        }
        public static IReadOnlyList<ModelEditorImage> GetImages(IEnumerable<ImageSource>? sources, ImagePickerMode mode) {
            List<ModelEditorImage> result = new List<ModelEditorImage>();
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(ImageSource source in sources ?? Array.Empty<ImageSource>()) {
                if(source == null) {
                    continue;
                }
                List<ModelEditorImage> images;
                try {
                    images = GetSourceImages(source, mode);
                }
                catch(Exception e) {
                    Tracing.Tracer.LogError(e);
                    continue;
                }
                foreach(ModelEditorImage image in images) {
                    if(!string.IsNullOrEmpty(image.Name) && names.Add(image.Name)) {
                        result.Add(image);
                    }
                }
            }
            result.Sort((x, y) => {
                int byCategory = string.Compare(x.Category, y.Category, StringComparison.CurrentCultureIgnoreCase);
                if(byCategory != 0) {
                    return byCategory;
                }
                int byText = string.Compare(x.Text, y.Text, StringComparison.CurrentCultureIgnoreCase);
                return byText != 0 ? byText : string.Compare(x.Collection, y.Collection, StringComparison.CurrentCultureIgnoreCase);
            });
            return result;
        }
        static List<ModelEditorImage> GetSourceImages(ImageSource source, ImagePickerMode mode) {
            List<ModelEditorImage> images = new List<ModelEditorImage>();
            XAFImageInfo[][]? lists = source is DevExpressImagesAssemblyImageSource ? GetDevExpressImages(mode) : null;
            if(lists != null) {
                for(int index = 0; index < lists.Length; index++) {
                    foreach(XAFImageInfo info in lists[index]) {
                        images.Add(new ModelEditorImage(info.Name, info.Group ?? string.Empty, index > 0));
                    }
                }
            }
            else {
                AddSourceImages(images, source, mode);
                if(mode is ImagePickerMode.FluentImages or ImagePickerMode.BlazorImages) {
                    AddSourceImages(images, source, ImagePickerMode.PngImages);
                }
            }
            return images;
        }
        public static List<Dictionary<string, string>> GetImageNames(ImageSource[]? sources, ImagePickerMode[] modes) {
            List<Dictionary<string, string>> result = new List<Dictionary<string, string>>();
            Dictionary<string, string>? ownNames = null;
            foreach(ImagePickerMode mode in modes) {
                foreach(ImageSource source in sources ?? Array.Empty<ImageSource>()) {
                    if(source == null) {
                        continue;
                    }
                    try {
                        if(source is DevExpressImagesAssemblyImageSource && IsOfImageList(mode)) {
                            result.Add(GetDevExpressImageNames(mode));
                            ownNames = null;
                            continue;
                        }
                        foreach(ModelEditorImage image in GetSourceImages(source, mode)) {
                            if(string.IsNullOrEmpty(image.Name)) {
                                continue;
                            }
                            if(ownNames == null) {
                                ownNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                                result.Add(ownNames);
                            }
                            ownNames.TryAdd(image.Name, image.Name);
                        }
                    }
                    catch(Exception e) {
                        Tracing.Tracer.LogError(e);
                    }
                }
            }
            return result;
        }
        public static string? FindImageName(List<Dictionary<string, string>> names, string name) {
            foreach(Dictionary<string, string> setNames in names) {
                if(setNames.TryGetValue(name, out string? imageName)) {
                    return imageName;
                }
            }
            return null;
        }
        static bool IsOfImageList(ImagePickerMode mode) {
            return mode is ImagePickerMode.SvgImages or ImagePickerMode.PngImages or ImagePickerMode.FluentImages or ImagePickerMode.BlazorImages;
        }
        public static Dictionary<string, string> GetDevExpressImageNames(ImagePickerMode mode) {
            return devExpressImageNames.GetOrAdd(mode, static key => {
                Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach(string name in GetImageListNames(key)) {
                    if(!string.IsNullOrEmpty(name)) {
                        names.TryAdd(name, name);
                    }
                }
                return names;
            });
        }
        static IEnumerable<string> GetImageListNames(ImagePickerMode mode) {
            if(mode == ImagePickerMode.SvgImages) {
                return XAFImageList.SvgImages.Select(info => info.Name);
            }
            if(mode == ImagePickerMode.PngImages) {
                return XAFImageList.PngImages.Select(GetPngModelName);
            }
            return (GetDevExpressImages(mode) ?? Array.Empty<XAFImageInfo[]>()).SelectMany(list => list).Select(info => info.Name);
        }
        static string GetPngModelName(XAFImageInfo info) {
            string collection = info.Collection != null && DevExpressImagesAssemblyImageSource.CollectionNamesMap.TryGetValue(info.Collection, out string? name) ? name : info.Collection ?? string.Empty;
            return IsOfCollectionFolder(collection) ? GetCollectionFolder(collection) + "\\" + info.Name : info.Name;
        }
        static XAFImageInfo[][]? GetDevExpressImages(ImagePickerMode mode) {
            return mode == ImagePickerMode.FluentImages ? new[] { XAFImageList.FluentImages, XAFImageList.BlazorImages, XAFImageList.SvgImages }
                : mode == ImagePickerMode.BlazorImages ? new[] { XAFImageList.BlazorImages, XAFImageList.SvgImages }
                : null;
        }
        static void AddSourceImages(List<ModelEditorImage> images, ImageSource source, ImagePickerMode mode) {
            Dictionary<string, List<ImageWrapper>>? categories = ReadSourceImages(source, mode);
            if(categories == null) {
                return;
            }
            foreach(KeyValuePair<string, List<ImageWrapper>> category in categories) {
                foreach(ImageWrapper image in category.Value) {
                    images.Add(new ModelEditorImage(GetModelName(image, mode), image.Category ?? category.Key ?? string.Empty, false, image.Collection, image.Image));
                }
            }
        }
        static Dictionary<string, List<ImageWrapper>>? ReadSourceImages(ImageSource source, ImagePickerMode mode) {
            if(source is not DevExpressImagesAssemblyImageSource || (mode != ImagePickerMode.SvgImages && mode != ImagePickerMode.PngImages)) {
                return source.GetImages(mode);
            }
            lock(pictureImagesLock) {
                return source.GetImages(mode);
            }
        }
        static string GetModelName(ImageWrapper image, ImagePickerMode mode) {
            return mode != ImagePickerMode.PngImages || !IsOfCollectionFolder(image.Collection) ? image.ImageName : GetCollectionFolder(image.Collection) + "\\" + image.ImageName;
        }
        internal static bool IsOfCollectionFolder(string? collection) {
            return !string.IsNullOrEmpty(collection) && collection != ColoredCollection;
        }
        static string GetCollectionFolder(string collection) {
            return DevExpressImagesAssemblyImageSource.CollectionNamesMap.FirstOrDefault(pair => pair.Value == collection).Key ?? collection;
        }
    }
}
