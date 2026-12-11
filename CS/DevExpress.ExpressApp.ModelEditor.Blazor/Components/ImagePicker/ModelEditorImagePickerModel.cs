using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using DevExpress.ExpressApp.Utils;
using DevExpress.IconLibrary;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorImagePickerModel {
        readonly ModelEditorImagePickerSettings settings;
        readonly Func<ImagePickerMode, IReadOnlyList<ModelEditorImage>> loadImages;
        readonly Func<IconSet, IReadOnlyList<ModelEditorIcon>> loadIcons;
        List<ModelEditorImagePickerItem>? allItems;
        List<ModelEditorImagePickerItem>? items;
        List<string>? categories;
        List<int>? sizes;
        List<string>? pictureSizes;
        List<string>? collections;
        IReadOnlyList<ModelEditorImagePickerItem>? selectedItemSource;
        string? selectedItemPicked;
        ModelEditorImagePickerItem? selectedItem;
        readonly PageState icons;
        readonly PageState other;
        int keptSize;
        string keptPictureSize;
        string keptCollection;
        ShownIconValue? shown;
        CarriedItem? carried;
        sealed class PageState {
            internal PageState(HashSet<string> uncheckedCategories) {
                UncheckedCategories = uncheckedCategories;
            }
            internal string? Picked { get; set; }
            internal string? Kept { get; set; }
            internal string Search { get; set; } = string.Empty;
            internal HashSet<string> UncheckedCategories { get; }
            internal void Pick(string name) {
                Picked = name;
                Kept = null;
            }
            internal void Keep(string name) {
                Picked = null;
                Kept = name;
            }
        }
        sealed record ShownIconValue(string Value, IconSet IconSet, bool RespectGlobalTheming);
        sealed record CarriedItem(string Name, IconSet IconSet, string? Selection);

        public ModelEditorImagePickerModel(ModelEditorImagePickerSettings settings, BlazorImageType currentType, bool offersBothTypes, bool offersWinFormsSets,
                Func<ImagePickerMode, IReadOnlyList<ModelEditorImage>> loadImages, Func<IconSet, IReadOnlyList<ModelEditorIcon>> loadIcons, string? value) {
            this.settings = settings;
            this.loadImages = loadImages;
            this.loadIcons = loadIcons;
            icons = new PageState(settings.UncheckedIconCategories);
            other = new PageState(settings.UncheckedOtherCategories);
            IconSet currentSet = ModelEditorImageSets.ToIconSet(currentType);
            ImagePickerMode currentMode = ModelEditorImageSets.ToPickerMode(currentType);
            ImagePickerMode[] blazorSets = offersBothTypes ? new[] { ImagePickerMode.FluentImages, ImagePickerMode.BlazorImages } : new[] { currentMode };
            IconSets = offersWinFormsSets ? new[] { IconSet.Fluent, IconSet.DesktopClassic, IconSet.BlazorClassic }
                : offersBothTypes ? new[] { IconSet.Fluent, IconSet.BlazorClassic } : new[] { currentSet };
            OtherSets = offersWinFormsSets ? new[] { ImagePickerMode.SvgImages, ImagePickerMode.PngImages }.Concat(blazorSets).ToArray() : blazorSets;
            IconSet = settings.IconSet.HasValue && IconSets.Contains(settings.IconSet.Value) ? settings.IconSet.Value : currentSet;
            OtherSet = settings.OtherSet.HasValue && OtherSets.Contains(settings.OtherSet.Value) ? settings.OtherSet.Value : currentMode;
            IsIconsPage = settings.IsIconsPage;
            keptSize = settings.Size;
            keptPictureSize = settings.PictureSize;
            keptCollection = settings.Collection;
            RespectGlobalTheming = settings.RespectGlobalTheming;
            ShowValue(value);
        }
        public IReadOnlyList<IconSet> IconSets { get; }
        public IReadOnlyList<ImagePickerMode> OtherSets { get; }
        public bool IsIconsPage { get; private set; }
        public IconSet IconSet { get; private set; }
        public ImagePickerMode OtherSet { get; private set; }
        public bool ShowsPictures { get { return !IsIconsPage && IsPictureSet(OtherSet); } }
        public bool HasPictureFilters { get { return !IsIconsPage && OtherSet == ImagePickerMode.PngImages; } }
        public bool RespectGlobalTheming { get; private set; }
        PageState Page { get { return IsIconsPage ? icons : other; } }
        public string Search { get { return Page.Search; } }
        HashSet<string> UncheckedCategories { get { return Page.UncheckedCategories; } }
        string? Picked { get { return Page.Picked; } }
        string? Kept { get { return Page.Kept; } }
        StringComparison NameComparison { get { return IsIconsPage ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase; } }

        public IReadOnlyList<int> Sizes {
            get {
                return sizes ??= loadIcons(IconSet).SelectMany(icon => icon.Sizes).Distinct().Order().ToList();
            }
        }
        public int Size { get { return Sizes.Contains(keptSize) ? keptSize : 0; } }
        public IReadOnlyList<string> PictureSizes {
            get {
                return pictureSizes ??= AllItems.Where(item => item.Image?.PictureSize != null).Select(item => item.Image!)
                    .OrderBy(image => image.PictureWidth).ThenBy(image => image.PictureHeight).Select(image => image.PictureSize!).Distinct().ToList();
            }
        }
        public string PictureSize { get { return PictureSizes.Contains(keptPictureSize) ? keptPictureSize : string.Empty; } }
        public IReadOnlyList<string> Collections {
            get {
                return collections ??= AllItems.Select(item => item.Image?.Collection).Where(collection => !string.IsNullOrEmpty(collection))
                    .Distinct().OrderBy(collection => collection, StringComparer.Ordinal).ToList()!;
            }
        }
        public string Collection { get { return Collections.Contains(keptCollection) ? keptCollection : string.Empty; } }
        static bool IsPictureSet(ImagePickerMode set) {
            return set is ImagePickerMode.SvgImages or ImagePickerMode.PngImages;
        }
        IReadOnlyList<ModelEditorImagePickerItem> AllItems {
            get { return allItems ??= IsIconsPage ? ReadIconItems() : ReadOtherItems(); }
        }
        List<ModelEditorImagePickerItem> ReadIconItems() {
            return loadIcons(IconSet).Select(icon => new ModelEditorImagePickerItem(icon.Name, icon.Category, GetNotes(icon), icon, null)).ToList();
        }
        List<ModelEditorImagePickerItem> ReadOtherItems() {
            return loadImages(OtherSet).Where(image => !image.IsFallback)
                .Select(image => new ModelEditorImagePickerItem(image.Name, image.Category, GetNotes(image.Name), null, image)).ToList();
        }
        static List<ModelEditorImagePickerNote> GetNotes(ModelEditorIcon icon) {
            List<ModelEditorImagePickerNote> notes = new List<ModelEditorImagePickerNote>();
            AddNote(notes, ModelEditorTexts.ImageTags, icon.Tags);
            AddNote(notes, ModelEditorTexts.ImageClassicNames, icon.Aliases);
            return notes;
        }
        IReadOnlyList<ModelEditorImagePickerNote> GetNotes(string imageName) {
            if(OtherSet is ImagePickerMode.PngImages or ImagePickerMode.BlazorImages) {
                return Array.Empty<ModelEditorImagePickerNote>();
            }
            List<ModelEditorImagePickerNote> notes = new List<ModelEditorImagePickerNote>();
            DevExpressImagesAssemblyImageSource.GetLegacyNameIcons(imageName, out string? winFormsIconId, out string blazorIconId);
            if(OtherSet != ImagePickerMode.SvgImages) {
                winFormsIconId = null;
            }
            if(!string.IsNullOrEmpty(winFormsIconId) && winFormsIconId == blazorIconId) {
                AddNote(notes, ModelEditorTexts.ImageFluentAndBlazorIcon, winFormsIconId);
                return notes;
            }
            AddNote(notes, ModelEditorTexts.ImageFluentIcon, winFormsIconId);
            AddNote(notes, ModelEditorTexts.ImageBlazorIcon, blazorIconId);
            return notes;
        }
        static void AddNote(List<ModelEditorImagePickerNote> notes, string caption, string? text) {
            if(!string.IsNullOrEmpty(text)) {
                notes.Add(new ModelEditorImagePickerNote(caption, text));
            }
        }
        public IReadOnlyList<ModelEditorImagePickerItem> Items {
            get { return items ??= AllItems.Where(IsShown).ToList(); }
        }
        public IReadOnlyList<string> Categories {
            get { return categories ??= AllItems.Select(item => item.Category).Distinct(StringComparer.Ordinal).ToList(); }
        }
        public bool IsCategoryChecked(string category) {
            return !UncheckedCategories.Contains(category);
        }
        public bool? AllCategoriesChecked {
            get {
                int count = Categories.Count(category => !IsCategoryChecked(category));
                return count == 0 ? true : count == Categories.Count ? false : null;
            }
        }
        bool IsShown(ModelEditorImagePickerItem item) {
            return IsCategoryChecked(item.Category) && FitsSearch(item) && (item.Icon == null || IsIconShown(item.Icon)) && (!HasPictureFilters || IsPictureShown(item.Image!));
        }
        bool IsPictureShown(ModelEditorImage image) {
            return (PictureSize.Length == 0 || image.PictureSize == PictureSize) && (Collection.Length == 0 || image.Collection == Collection);
        }
        bool FitsSearch(ModelEditorImagePickerItem item) {
            if(Search.Length == 0) {
                return true;
            }
            return Contains(GetSearchedName(item)) || Contains(item.Category) || Contains(item.Icon?.Tags) || Contains(item.Icon?.Aliases);
        }
        string GetSearchedName(ModelEditorImagePickerItem item) {
            string name = item.Image?.Text ?? item.Name;
            if(name.StartsWith(Icon.Prefix, StringComparison.OrdinalIgnoreCase) && !Search.StartsWith(Icon.Prefix, StringComparison.OrdinalIgnoreCase)) {
                name = name[Icon.Prefix.Length..];
            }
            return name;
        }
        public ModelEditorImagePickerItem? SearchMatch {
            get { return Search.Length == 0 ? null : Items.FirstOrDefault(item => string.Equals(GetSearchedName(item), Search, StringComparison.OrdinalIgnoreCase)); }
        }
        bool Contains(string? text) {
            return !string.IsNullOrEmpty(text) && text.Contains(Search, StringComparison.OrdinalIgnoreCase);
        }
        bool IsIconShown(ModelEditorIcon icon) {
            int size = Size;
            return size == 0 || icon.Sizes.Contains(size);
        }
        void Reset() {
            allItems = null;
            items = null;
            categories = null;
            sizes = null;
            pictureSizes = null;
            collections = null;
        }
        void ResetItems() {
            items = null;
        }
        public ModelEditorImagePickerItem? FindShown(string? name) {
            return string.IsNullOrEmpty(name) ? null : Items.FirstOrDefault(item => string.Equals(item.Name, name, NameComparison));
        }
        public ModelEditorImagePickerItem? SelectedItem {
            get {
                string? picked = Picked;
                if(string.IsNullOrEmpty(picked)) {
                    return null;
                }
                IReadOnlyList<ModelEditorImagePickerItem> shown = Items;
                if(!ReferenceEquals(shown, selectedItemSource) || !string.Equals(picked, selectedItemPicked, StringComparison.Ordinal)) {
                    selectedItem = FindShown(picked);
                    selectedItemSource = shown;
                    selectedItemPicked = picked;
                }
                return selectedItem;
            }
        }
        bool IsItemPicked { get { return SelectedItem != null; } }
        public string? SelectedName {
            get { return Picked != null ? SelectedItem?.Name : Kept; }
        }
        public bool IsSelected(ModelEditorImagePickerItem item) {
            return string.Equals(item.Name, SelectedName, NameComparison);
        }
        public string? ModelValue {
            get {
                string? imageName = SelectedName;
                if(!IsIconsPage || !IsItemPicked) {
                    return imageName;
                }
                IconSet iconSet = IconSet;
                if(RespectGlobalTheming && carried != null && imageName == carried.Selection) {
                    imageName = carried.Name;
                    iconSet = carried.IconSet;
                }
                return IsValueItem(imageName, iconSet) ? shown.Value : DevExpressImagesAssemblyImageSource.GetIconModelValue(imageName, iconSet, !RespectGlobalTheming);
            }
        }
        public void Select(ModelEditorImagePickerItem item) {
            Page.Pick(item.Name);
        }
        void ShowValue(string? value) {
            if(string.IsNullOrEmpty(value)) {
                return;
            }
            if(DevExpressImagesAssemblyImageSource.TryParseIconName(value, out _, out IconSet valueSet, out _)) {
                RespectGlobalTheming = valueSet == IconSet.Default;
                if(IconSets.Contains(valueSet)) {
                    IconSet = valueSet;
                }
                ShowOnIconsPage(value);
                return;
            }
            if(ShowOnOtherPage(value)) {
                return;
            }
            string itemName = DevExpressImagesAssemblyImageSource.GetDxIconItemName(value, IconSet);
            if(!string.IsNullOrEmpty(itemName) && loadIcons(IconSet).Any(icon => icon.Name == itemName)) {
                ShowOnIconsPage(value);
                return;
            }
            Reset();
            Page.Keep(value);
            if(IsIconsPage) {
                RememberShownValue(value);
            }
        }
        bool ShowOnOtherPage(string value) {
            foreach(ImagePickerMode set in OtherSets.OrderBy(set => set != OtherSet)) {
                ModelEditorImage? image = loadImages(set).FirstOrDefault(other => !other.IsFallback && string.Equals(other.Name, value, StringComparison.OrdinalIgnoreCase));
                if(image != null) {
                    OtherSet = set;
                    IsIconsPage = false;
                    Reset();
                    if(HasPictureFilters && !IsPictureShown(image)) {
                        keptPictureSize = string.Empty;
                        keptCollection = string.Empty;
                    }
                    if(IsCategoryChecked(image.Category)) {
                        other.Picked = image.Name;
                    }
                    else {
                        other.Keep(image.Name);
                    }
                    return true;
                }
            }
            return false;
        }
        void ShowOnIconsPage(string value) {
            IsIconsPage = true;
            Reset();
            SelectIcon(value, true);
            RememberShownValue(value);
        }
        void SelectIcon(string? imageName, bool showsValue) {
            icons.Picked = null;
            icons.Kept = null;
            if(string.IsNullOrEmpty(imageName)) {
                return;
            }
            ModelEditorImagePickerItem? item = FindShown(imageName);
            if(item != null) {
                icons.Picked = item.Name;
                return;
            }
            icons.Kept = imageName;
            string itemName = DevExpressImagesAssemblyImageSource.GetDxIconItemName(imageName, IconSet);
            item = FindShown(itemName);
            if(item == null && showsValue && ShowFilteredOutIcon(itemName)) {
                SelectIcon(imageName, false);
                return;
            }
            if(item != null) {
                icons.Pick(item.Name);
            }
        }
        bool ShowFilteredOutIcon(string itemName) {
            if(string.IsNullOrEmpty(itemName) || !loadIcons(IconSet).Any(icon => icon.Name == itemName && !IsIconShown(icon))) {
                return false;
            }
            keptSize = 0;
            ResetItems();
            return true;
        }
        void RememberShownValue(string value) {
            shown = new ShownIconValue(value, IconSet, RespectGlobalTheming);
            carried = null;
        }
        [MemberNotNullWhen(true, nameof(shown))]
        bool IsValueItem(string? itemName, IconSet iconSet) {
            return !string.IsNullOrEmpty(itemName) && shown != null && !string.IsNullOrEmpty(shown.Value)
                && RespectGlobalTheming == shown.RespectGlobalTheming && (shown.RespectGlobalTheming || iconSet == shown.IconSet)
                && itemName == GetShownValueItemName(shown.Value, iconSet);
        }
        string? GetShownValueItemName(string value, IconSet iconSet) {
            if(iconSet == IconSet) {
                ModelEditorImagePickerItem? item = FindShown(value);
                if(item != null) {
                    return item.Name;
                }
            }
            return DevExpressImagesAssemblyImageSource.GetDxIconItemName(value, iconSet) ?? value;
        }
        public void SetIsIconsPage(bool isIconsPage) {
            if(isIconsPage == IsIconsPage) {
                return;
            }
            string? previousValue = ModelValue;
            IsIconsPage = isIconsPage;
            settings.IsIconsPage = isIconsPage;
            Reset();
            if(string.IsNullOrEmpty(previousValue) || IsItemPicked) {
                return;
            }
            if(isIconsPage) {
                SelectIcon(previousValue, true);
                RememberShownValue(previousValue);
            }
            else {
                ModelEditorImagePickerItem? item = FindShown(previousValue);
                if(item != null) {
                    other.Pick(item.Name);
                }
                else {
                    other.Keep(previousValue);
                }
            }
        }
        public void SetIconSet(IconSet iconSet) {
            settings.IconSet = iconSet;
            if(iconSet == IconSet) {
                return;
            }
            string? itemName = icons.Picked != null ? SelectedItem?.Name : null;
            IconSet itemIconSet = IconSet;
            bool isItemSelected = itemName != null;
            if(carried != null && (!isItemSelected || itemName == carried.Selection)) {
                itemName = carried.Name;
                itemIconSet = carried.IconSet;
            }
            bool isShownValue = itemName == null || IsValueItem(itemName, itemIconSet);
            IconSet = iconSet;
            Reset();
            if(isShownValue) {
                SelectIcon(shown?.Value, false);
            }
            else {
                icons.Kept = null;
                icons.Picked = FindShown(DevExpressImagesAssemblyImageSource.GetDxIconItemName(itemName, iconSet))?.Name;
            }
            carried = itemName != null ? new CarriedItem(itemName, itemIconSet, icons.Picked) : null;
        }
        public void SetOtherSet(ImagePickerMode set) {
            settings.OtherSet = set;
            if(set != OtherSet) {
                OtherSet = set;
                Reset();
            }
        }
        public void SetSize(int size) {
            settings.Size = size;
            keptSize = size;
            ResetItems();
        }
        public void SetPictureSize(string size) {
            settings.PictureSize = size;
            keptPictureSize = size;
            ResetItems();
        }
        public void SetCollection(string collection) {
            settings.Collection = collection;
            keptCollection = collection;
            ResetItems();
        }
        public void SetRespectGlobalTheming(bool respect) {
            settings.RespectGlobalTheming = respect;
            RespectGlobalTheming = respect;
        }
        public void SetCategory(string category, bool isChecked) {
            if(isChecked) {
                UncheckedCategories.Remove(category);
            }
            else {
                UncheckedCategories.Add(category);
            }
            ResetItems();
        }
        public void SetAllCategories(bool isChecked) {
            foreach(string category in Categories) {
                SetCategory(category, isChecked);
            }
        }
        public void SetSearch(string? text) {
            string search = text?.Trim() ?? string.Empty;
            if(search == Search) {
                return;
            }
            Page.Search = search;
            ResetItems();
        }
    }
}
