namespace DevExpress.ExpressApp.ModelEditor.Blazor {
    public sealed class ModelEditorOptions {
        public bool EnableWithoutSecuritySystem { get; set; }
        public bool CompareStoredDifferencesOnSave { get; set; } = true;
        public int ApplicationModelBackups { get; set; } = 10;
        public bool? EnableApplicationModelEditing { get; set; }
        public bool EnableSharedModelEditing { get; set; } = true;
        public bool EnableUserModelEditing { get; set; } = true;
        public bool EnableDesignTime { get; set; }
    }
}
