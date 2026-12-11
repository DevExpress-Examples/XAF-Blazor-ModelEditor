using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using DevExpress.Blazor;
using DevExpress.Images;
using DevExpress.Images.Blazor;
using DevExpress.Utils.Svg;
using Icon = DevExpress.Images.Blazor.Icon;
using IconKey = DevExpress.Images.Blazor.Internal.IconKey;
using IconPalette = DevExpress.IconLibrary.IconPalette;
using IconSet = DevExpress.IconLibrary.IconSet;
using IconUri = DevExpress.Images.Blazor.Internal.IconUri;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorIconUrls {
        const int DefaultPictureSize = 32;
        static readonly ConcurrentDictionary<string, Icon?> icons = new ConcurrentDictionary<string, Icon?>(StringComparer.Ordinal);
        static readonly ConcurrentDictionary<(string IconId, IconSet IconSet, IconPalette Palette, int Size), string?> pictures = new ConcurrentDictionary<(string, IconSet, IconPalette, int), string?>();

        public static string? GetUrl(string iconId, IconSet iconSet, IconPalette palette, int size) {
            string? url = GetSpriteUrl(iconId, iconSet, palette, size);
            return url != null && IsDrawn(url) ? url : pictures.GetOrAdd((iconId, iconSet, palette, size == 0 ? DefaultPictureSize : size), CreatePictureUrl);
        }
        static string? GetSpriteUrl(string iconId, IconSet iconSet, IconPalette palette, int size) {
            Icon? found = icons.GetOrAdd(iconId, Find);
            if(found == null) {
                return null;
            }
            Icon icon = iconSet switch {
                IconSet.BlazorClassic => found.Value.SetBlazorClassic,
                IconSet.DesktopClassic => found.Value.SetDesktopClassic,
                _ => found.Value.SetFluent
            };
            icon = palette == IconPalette.Neutral ? icon.PaletteNeutral : icon.PaletteColored;
            return WithSize(icon, size).ToString();
        }
        static bool IsDrawn(string url) {
            return IconUri.TryCreateIconKey(url, out IconKey key)
                && IconUri.TryBuildIconUrl(key, key.Set == DevExpress.Images.Blazor.Internal.IconSet.Fluent, SizeMode.Medium, out _);
        }
        static string? CreatePictureUrl((string IconId, IconSet IconSet, IconPalette Palette, int Size) picture) {
            SvgImage image = ImageResourceCache.Default.GetSvgImageById(picture.IconId, picture.IconSet, new System.Drawing.Size(picture.Size, picture.Size), picture.Palette, shouldUseMapping: false);
            if(image == null) {
                return null;
            }
            using(MemoryStream stream = new MemoryStream()) {
                image.Save(stream);
                return "data:image/svg+xml;base64," + Convert.ToBase64String(stream.ToArray());
            }
        }
        static Icon WithSize(Icon icon, int size) {
            return size switch {
                12 => icon.Size12,
                16 => icon.Size16,
                20 => icon.Size20,
                24 => icon.Size24,
                32 => icon.Size32,
                48 => icon.Size48,
                _ => icon
            };
        }
        static Icon? Find(string iconId) {
            return typeof(Icons).GetProperty(iconId.Replace("_", string.Empty), BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase)?.GetValue(null) as Icon?;
        }
    }
}
