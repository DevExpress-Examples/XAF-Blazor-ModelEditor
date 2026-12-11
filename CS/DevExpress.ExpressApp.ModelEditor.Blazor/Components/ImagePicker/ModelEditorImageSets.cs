using System;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Utils;
using DevExpress.IconLibrary;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    internal static class ModelEditorImageSets {
        internal static BlazorImageType GetCurrent(IServiceProvider serviceProvider) {
            return ModelEditorBlazorBridge.GetCurrentImageType(serviceProvider);
        }
        internal static ImagePickerMode ToPickerMode(BlazorImageType set) {
            return set == BlazorImageType.Fluent ? ImagePickerMode.FluentImages : ImagePickerMode.BlazorImages;
        }
        internal static BlazorImageType ToImageType(ImagePickerMode set) {
            return set == ImagePickerMode.FluentImages ? BlazorImageType.Fluent : BlazorImageType.Blazor;
        }
        internal static IconSet ToIconSet(BlazorImageType set) {
            return set == BlazorImageType.Fluent ? IconSet.Fluent : IconSet.BlazorClassic;
        }
        internal static string GetCaption(IconSet iconSet) {
            return iconSet switch {
                IconSet.Fluent => ModelEditorTexts.FluentImages,
                IconSet.DesktopClassic => ModelEditorTexts.DesktopClassicIcons,
                _ => ModelEditorTexts.BlazorClassicIcons
            };
        }
        internal static string GetCaption(ImagePickerMode set) {
            return set switch {
                ImagePickerMode.SvgImages => ModelEditorTexts.WinFormsSvgImages,
                ImagePickerMode.PngImages => ModelEditorTexts.CommonPngImages,
                ImagePickerMode.FluentImages => ModelEditorTexts.FluentImages,
                _ => ModelEditorTexts.BlazorImages
            };
        }
    }
}
