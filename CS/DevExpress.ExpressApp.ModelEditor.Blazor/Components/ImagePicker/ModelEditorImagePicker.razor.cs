using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using DevExpress.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Utils;
using DevExpress.IconLibrary;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorImagePickerBase : ComponentBase, IDisposable {
        const string TilesSelector = ".xaf-me-gallery-tiles";
        const string TileSelector = ".xaf-me-gallery-tile";
        const string SelectedTileSelector = ".xaf-me-gallery-tile-selected";
        int tilesPerRow = 6;
        bool isShown;
        bool scrollPending;
        bool searchScrollPending;
        List<ModelEditorImagePickerRow>? rows;
        List<ModelEditorImagePickerOption<Enum>>? setOptions;
        List<ModelEditorImagePickerOption<int>>? sizeOptions;
        List<ModelEditorImagePickerOption<string>>? pictureSizeOptions;
        List<ModelEditorImagePickerOption<string>>? collectionOptions;

        protected ModelEditorImagePickerBase() {
            CellTemplate = cell => builder => RenderTiles(builder, (ModelEditorImagePickerRow)cell.DataItem);
            CustomizeGridElement = args => {
                if(args.ElementType == GridElementType.HeaderRow) {
                    args.CssClass = "xaf-me-gallery-grid-header";
                }
            };
        }
        [Parameter] public ModelEditorPropertyEditorContext Context { get; set; } = null!;
        [Parameter] public string? Value { get; set; }
        [Parameter] public EventCallback<string> Picked { get; set; }
        [Parameter] public EventCallback Closed { get; set; }
        [Inject] IImageUrlService ImageUrlService { get; set; } = null!;
        [Inject] IServiceProvider ServiceProvider { get; set; } = null!;
        [Inject] IModelEditorScripts Scripts { get; set; } = null!;
        [Inject] ModelEditorImagePickerSettings Settings { get; set; } = null!;
        private protected DxTextBox? SearchBox { get; set; }
        private protected ElementReference ListElement { get; set; }
        private protected RenderFragment<GridDataColumnCellDisplayTemplateContext> CellTemplate { get; }
        private protected Action<GridCustomizeElementEventArgs> CustomizeGridElement { get; }
        private protected ModelEditorImagePickerModel Model { get; private set; } = null!;
        internal ModelEditorImagePickerPictures Pictures { get; private set; } = null!;
        internal event Action<string?, string?>? SelectionChanged;
        internal event Action<ModelEditorImagePickerItem?, int>? HoverChanged;

        protected override void OnInitialized() {
            Model = new ModelEditorImagePickerModel(Settings, ModelEditorImageSets.GetCurrent(ServiceProvider), ModelEditorBlazorBridge.GivesImagesOfEitherType(ImageUrlService),
                Context.OffersWinFormsImageSets, Context.LoadImages, ModelEditorIconCatalog.GetIcons, Value);
            Pictures = new ModelEditorImagePickerPictures(Model, GetImageUrl);
            scrollPending = true;
        }
        private protected IReadOnlyList<ModelEditorImagePickerOption<Enum>> SetOptions {
            get {
                return setOptions ??= Model.IsIconsPage
                    ? Model.IconSets.Select(set => new ModelEditorImagePickerOption<Enum>(set, ModelEditorImageSets.GetCaption(set))).ToList()
                    : Model.OtherSets.Select(set => new ModelEditorImagePickerOption<Enum>(set, ModelEditorImageSets.GetCaption(set))).ToList();
            }
        }
        private protected ModelEditorImagePickerOption<Enum> SelectedSet {
            get { return Find(SetOptions, Model.IsIconsPage ? (Enum)Model.IconSet : Model.OtherSet); }
        }
        private protected IReadOnlyList<ModelEditorImagePickerOption<int>> SizeOptions {
            get {
                return sizeOptions ??= new[] { new ModelEditorImagePickerOption<int>(0, ModelEditorTexts.SizeNotSpecified) }
                    .Concat(Model.Sizes.Select(size => new ModelEditorImagePickerOption<int>(size, GetSizeCaption(size)))).ToList();
            }
        }
        private protected ModelEditorImagePickerOption<int> SelectedSize {
            get { return Find(SizeOptions, Model.Size); }
        }
        private protected IReadOnlyList<ModelEditorImagePickerOption<string>> PictureSizeOptions {
            get { return pictureSizeOptions ??= GetFilterOptions(Model.PictureSizes, ModelEditorTexts.SizeNotSpecified); }
        }
        private protected ModelEditorImagePickerOption<string> SelectedPictureSize {
            get { return Find(PictureSizeOptions, Model.PictureSize); }
        }
        private protected IReadOnlyList<ModelEditorImagePickerOption<string>> CollectionOptions {
            get { return collectionOptions ??= GetFilterOptions(Model.Collections, ModelEditorTexts.AllCollections); }
        }
        private protected ModelEditorImagePickerOption<string> SelectedCollection {
            get { return Find(CollectionOptions, Model.Collection); }
        }
        static ModelEditorImagePickerOption<T> Find<T>(IReadOnlyList<ModelEditorImagePickerOption<T>> options, T value) where T : notnull {
            return options.First(option => EqualityComparer<T>.Default.Equals(option.Value, value));
        }
        static List<ModelEditorImagePickerOption<string>> GetFilterOptions(IEnumerable<string> values, string emptyText) {
            return new[] { new ModelEditorImagePickerOption<string>(string.Empty, emptyText) }.Concat(values.Select(value => new ModelEditorImagePickerOption<string>(value, value))).ToList();
        }
        private protected IReadOnlyList<ModelEditorImagePickerRow> Rows {
            get {
                if(rows != null) {
                    return rows;
                }
                List<ModelEditorImagePickerRow> result = new List<ModelEditorImagePickerRow>();
                foreach(IGrouping<string, ModelEditorImagePickerItem> group in Model.Items.GroupBy(item => item.Category)) {
                    ModelEditorImagePickerItem[] items = group.ToArray();
                    for(int start = 0; start < items.Length; start += tilesPerRow) {
                        result.Add(new ModelEditorImagePickerRow(group.Key, items.Length, start == 0, items[start..Math.Min(start + tilesPerRow, items.Length)]));
                    }
                }
                rows = result;
                return rows;
            }
        }
        void Refresh() {
            rows = null;
            setOptions = null;
            sizeOptions = null;
            pictureSizeOptions = null;
            collectionOptions = null;
            _ = Scripts.HideGalleryHoverAsync(ListElement);
        }
        void RenderTiles(RenderTreeBuilder builder, ModelEditorImagePickerRow row) {
            builder.OpenComponent<ModelEditorImagePickerTiles>(0);
            builder.AddAttribute(1, nameof(ModelEditorImagePickerTilesBase.Row), row);
            builder.AddAttribute(2, nameof(ModelEditorImagePickerTilesBase.Picker), this);
            builder.CloseComponent();
        }
        internal bool IsSelected(ModelEditorImagePickerItem item) {
            return Model.IsSelected(item);
        }
        internal string? ModelValue { get { return Model.ModelValue; } }
        private protected void SetPage(bool isIconsPage) {
            Model.SetIsIconsPage(isIconsPage);
            scrollPending = true;
            Refresh();
        }
        private protected void SetSet(ModelEditorImagePickerOption<Enum>? option) {
            if(option == null) {
                setOptions = null;
                return;
            }
            if(option.Value is IconSet iconSet) {
                Model.SetIconSet(iconSet);
            }
            else if(option.Value is ImagePickerMode set) {
                Model.SetOtherSet(set);
            }
            scrollPending = true;
            Refresh();
        }
        private protected void SetSize(ModelEditorImagePickerOption<int>? option) {
            if(option == null) {
                sizeOptions = null;
                return;
            }
            Model.SetSize(option.Value);
            Refresh();
        }
        private protected void SetPictureSize(ModelEditorImagePickerOption<string> option) {
            Model.SetPictureSize(option.Value);
            Refresh();
        }
        private protected void SetCollection(ModelEditorImagePickerOption<string> option) {
            Model.SetCollection(option.Value);
            Refresh();
        }
        private protected void SetRespect(bool respect) {
            Model.SetRespectGlobalTheming(respect);
        }
        private protected void SetCategory(string category, bool isChecked) {
            ChangeCategories(() => Model.SetCategory(category, isChecked));
        }
        private protected void SetAllCategories(bool? isChecked) {
            ChangeCategories(() => Model.SetAllCategories(isChecked != false));
        }
        void ChangeCategories(Action change) {
            bool wasSelectedShown = IsSelectedShown;
            change();
            scrollPending |= !wasSelectedShown && IsSelectedShown;
            Refresh();
        }
        bool IsSelectedShown { get { return Model.FindShown(Model.SelectedName) != null; } }
        private protected void SetSearch(string text) {
            Model.SetSearch(text);
            searchScrollPending = true;
            Refresh();
        }
        internal static string GetSizeCaption(int size) {
            string text = size.ToString(CultureInfo.InvariantCulture);
            return text + "x" + text;
        }
        string GetImageUrl(string imageName) {
            string? name = Context.FindImageName(imageName, Model.OtherSet);
            return name == null ? string.Empty : ModelEditorBlazorBridge.GetImageUrl(ImageUrlService, name, ModelEditorImageSets.ToImageType(Model.OtherSet));
        }
        internal void Select(ModelEditorImagePickerItem item) {
            string? previous = Model.SelectedName;
            Model.Select(item);
            SelectionChanged?.Invoke(previous, Model.SelectedName);
        }
        internal Task Pick(ModelEditorImagePickerItem item) {
            Model.Select(item);
            return PickSelected();
        }
        internal Task OnTileKeyDown(KeyboardEventArgs args, ModelEditorImagePickerItem item) {
            return args.Key == "Enter" ? Pick(item) : Task.CompletedTask;
        }
        internal Task PickSelected() {
            string? value = Model.ModelValue;
            return string.IsNullOrEmpty(value) ? Closed.InvokeAsync() : Picked.InvokeAsync(value);
        }
        private protected Task OnVisibleChanged(bool visible) {
            return visible ? Task.CompletedTask : Closed.InvokeAsync();
        }
        internal Task Close() {
            return Closed.InvokeAsync();
        }
        private protected async Task OnShown() {
            if(SearchBox != null) {
                await SearchBox.FocusAsync();
            }
            int columns = await Scripts.GetGridColumnCountAsync(ListElement, TilesSelector);
            if(TakeColumns(columns)) {
                await Scripts.WaitForQuietElementAsync(ListElement);
            }
            isShown = true;
            await ScrollToPending();
            if(listObserver == null) {
                listObserver = DotNetObjectReference.Create(new ListObserver(this));
                await Scripts.ObserveGridColumnsAsync(ListElement, TilesSelector, listObserver);
                await Scripts.ObserveGalleryHoverAsync(ListElement, TileSelector, listObserver);
            }
        }
        protected override async Task OnAfterRenderAsync(bool firstRender) {
            if(isShown) {
                await ScrollToPending();
            }
        }
        async Task ScrollToPending() {
            ModelEditorImagePickerItem? searchMatch = searchScrollPending ? Model.SearchMatch : null;
            searchScrollPending = false;
            if(searchMatch != null) {
                scrollPending = false;
                await ScrollTo(item => item == searchMatch, TileSelector);
            }
            else if(scrollPending) {
                await ScrollToSelected();
            }
        }
        async Task ScrollToSelected() {
            scrollPending = false;
            if(Model.SelectedName != null) {
                await ScrollTo(IsSelected, SelectedTileSelector);
            }
        }
        async Task ScrollTo(Func<ModelEditorImagePickerItem, bool> isTarget, string selector) {
            IReadOnlyList<ModelEditorImagePickerRow> shownRows = Rows;
            for(int index = 0; index < shownRows.Count; index++) {
                ModelEditorImagePickerItem? target = shownRows[index].Items.FirstOrDefault(isTarget);
                if(target != null) {
                    await Scripts.ScrollVirtualListToAsync(ListElement, index, shownRows.Count, selector, target.Name);
                    return;
                }
            }
        }
        DotNetObjectReference<ListObserver>? listObserver;
        void OnColumnsChanged(int columns) {
            TakeColumns(columns);
        }
        bool TakeColumns(int columns) {
            if(columns <= 0 || columns == tilesPerRow) {
                return false;
            }
            tilesPerRow = columns;
            rows = null;
            StateHasChanged();
            return true;
        }
        void OnHoverChanged(string? imageName, int token) {
            HoverChanged?.Invoke(Model.FindShown(imageName), token);
        }
        internal sealed class ListObserver {
            readonly ModelEditorImagePickerBase picker;
            public ListObserver(ModelEditorImagePickerBase picker) {
                this.picker = picker;
            }
            [JSInvokable]
            public Task ColumnsChanged(int columns) {
                return picker.InvokeAsync(() => picker.OnColumnsChanged(columns));
            }
            [JSInvokable]
            public Task HoverChanged(string? imageName, int token) {
                return picker.InvokeAsync(() => picker.OnHoverChanged(imageName, token));
            }
        }
        public void Dispose() {
            if(listObserver != null) {
                _ = Scripts.UnobserveGridColumnsAsync(ListElement);
                _ = Scripts.UnobserveGalleryHoverAsync(ListElement);
                listObserver.Dispose();
                listObserver = null;
            }
        }
    }
}
