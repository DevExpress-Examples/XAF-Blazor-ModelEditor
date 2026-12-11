using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using DevExpress.Data.Utils.Images;
using DevExpress.ExpressApp.Utils;
using DevExpress.IconLibrary;
using DevExpress.Images;
using DevExpress.Utils.Design;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorIconCatalog {
        sealed record IconInfo(string IconId, string Category, string? Tags);

        static readonly Lazy<List<IconInfo>> infos = new Lazy<List<IconInfo>>(ReadInfos);
        static readonly ConcurrentDictionary<IconSet, Lazy<IReadOnlyList<ModelEditorIcon>>> icons = new ConcurrentDictionary<IconSet, Lazy<IReadOnlyList<ModelEditorIcon>>>();

        public static IReadOnlyList<ModelEditorIcon> GetIcons(IconSet iconSet) {
            return icons.GetOrAdd(iconSet, set => new Lazy<IReadOnlyList<ModelEditorIcon>>(() => ReadIcons(set))).Value;
        }
        static List<IconInfo> ReadInfos() {
            SortedDictionary<string, IconInfo> result = new SortedDictionary<string, IconInfo>(StringComparer.OrdinalIgnoreCase);
            foreach(IDXImageInfo info in ImagesAssemblyImageList.Images) {
                if(IsIcon(info) && !result.ContainsKey(info.ImageId)) {
                    string? tags = info.Tags != null && info.Tags.Length > 0 ? string.Join(", ", info.Tags) : null;
                    result.Add(info.ImageId, new IconInfo(info.ImageId, string.IsNullOrEmpty(info.Group) ? "Other" : info.Group, tags));
                }
            }
            return result.Values.ToList();
        }
        static bool IsIcon(IDXImageInfo info) {
            return info.ImageType is ImageType.Fluent or ImageType.DesktopClassic or ImageType.Blazor
                && !string.IsNullOrEmpty(info.ImageId);
        }
        static List<ModelEditorIcon> ReadIcons(IconSet iconSet) {
            Dictionary<string, string> aliases = ReadAliases(iconSet);
            List<ModelEditorIcon> result = new List<ModelEditorIcon>();
            foreach(IconInfo info in infos.Value) {
                string name = Icon.Prefix + info.IconId;
                string neutralName = name + ";" + IconPalette.Neutral;
                DxIconSetSizes colored = GetSizes(name, iconSet);
                DxIconSetSizes neutral = GetSizes(neutralName, iconSet);
                bool isColored = colored.Palette == IconPalette.Colored && colored.Sizes.Count > 0;
                bool isNeutral = neutral.Palette == IconPalette.Neutral && neutral.Sizes.Count > 0;
                if(isColored) {
                    result.Add(CreateIcon(name, IconPalette.Colored, info, colored, aliases));
                }
                if(isNeutral) {
                    result.Add(CreateIcon(isColored ? neutralName : name, IconPalette.Neutral, info, neutral, aliases));
                }
            }
            result.Sort(Compare);
            return result;
        }
        static DxIconSetSizes GetSizes(string name, IconSet iconSet) {
            return DevExpressImagesAssemblyImageSource.GetDxIconSetSizes(name).First(sizes => sizes.IconSet == iconSet);
        }
        static ModelEditorIcon CreateIcon(string name, IconPalette palette, IconInfo info, DxIconSetSizes sizes, Dictionary<string, string> aliases) {
            aliases.TryGetValue(name, out string? classicNames);
            return new ModelEditorIcon(name, info.IconId, palette, info.Category, info.Tags, classicNames, sizes.Sizes.ToList());
        }
        static Dictionary<string, string> ReadAliases(IconSet iconSet) {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            if(ImageLoader.UseLegacyIconMapping) {
                return result;
            }
            Dictionary<string, List<string>> names = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach(XAFImageInfo info in XAFImageList.SvgImages) {
                string itemName = DevExpressImagesAssemblyImageSource.GetDxIconItemName(info.Name, iconSet);
                if(string.IsNullOrEmpty(itemName)) {
                    continue;
                }
                if(!names.TryGetValue(itemName, out List<string>? itemNames)) {
                    itemNames = new List<string>();
                    names.Add(itemName, itemNames);
                }
                if(!itemNames.Contains(info.Name, StringComparer.OrdinalIgnoreCase)) {
                    itemNames.Add(info.Name);
                }
            }
            foreach(KeyValuePair<string, List<string>> pair in names) {
                result.Add(pair.Key, string.Join(", ", pair.Value));
            }
            return result;
        }
        static int Compare(ModelEditorIcon x, ModelEditorIcon y) {
            int result = string.Compare(x.Category, y.Category, StringComparison.CurrentCultureIgnoreCase);
            if(result == 0) {
                result = string.Compare(x.IconId, y.IconId, StringComparison.OrdinalIgnoreCase);
            }
            return result != 0 ? result : string.CompareOrdinal(x.Name, y.Name);
        }
    }
}
