using System;
using System.ComponentModel;
using System.IO;
using DevExpress.Drawing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorImage {
        readonly DXImage? picture;
        string? pictureUrl;

        public ModelEditorImage(string name, string category, bool isFallback) : this(name, category, isFallback, null, null) {
        }
        public ModelEditorImage(string name, string category, bool isFallback, string? collection, DXImage? picture) {
            Name = name;
            Category = category;
            IsFallback = isFallback;
            Collection = collection;
            this.picture = picture;
        }
        public string Name { get; }
        internal string Text { get { return ModelEditorImageCatalog.IsOfCollectionFolder(Collection) ? Name[(Name.IndexOf('\\') + 1)..] : Name; } }
        public string Category { get; }
        public bool IsFallback { get; }
        public string? Collection { get; }
        public int PictureWidth { get { return picture?.Width ?? 0; } }
        public int PictureHeight { get { return picture?.Height ?? 0; } }
        public string? PictureSize { get { return picture == null ? null : PictureWidth + "x" + PictureHeight; } }
        public string PictureUrl { get { return pictureUrl ??= CreatePictureUrl(); } }
        string CreatePictureUrl() {
            if(picture == null) {
                return string.Empty;
            }
            using(MemoryStream stream = new MemoryStream()) {
                lock(picture) {
                    picture.Save(stream, DXImageFormat.Png);
                }
                return "data:image/png;base64," + Convert.ToBase64String(stream.ToArray());
            }
        }
    }
}
