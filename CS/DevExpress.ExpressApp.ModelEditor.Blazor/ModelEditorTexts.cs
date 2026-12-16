using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.ExpressApp.Utils;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorTexts {
        const string Group = "VisualComponents/ModelEditor";
        static readonly ConditionalWeakTable<ModelApplicationBase, object> otherUsersModels = new ConditionalWeakTable<ModelApplicationBase, object>();
        static readonly object otherUsersModel = new object();
        internal static void TakeNoTextOfTheLastLayer(ModelApplicationBase model) {
            otherUsersModels.AddOrUpdate(model, otherUsersModel);
        }
        static string Get(string name, string defaultText) {
            return GetApplicationText(Group, name, defaultText);
        }
        internal static string GetApplicationText(string groupPath, string name, string defaultText) {
            string text = CaptionHelper.GetLocalizedText(groupPath, name, defaultText);
            return text != defaultText && IsOfTheLastLayer(groupPath, name) ? defaultText : text;
        }
        static bool IsOfTheLastLayer(string groupPath, string name) {
            if(CaptionHelper.ApplicationModel is not ModelApplicationBase model || !otherUsersModels.TryGetValue(model, out _)) {
                return false;
            }
            ModelNode? node = model.GetNode("Localization");
            foreach(string group in groupPath.Split('/')) {
                node = node?.GetNode(group);
            }
            node = node?.GetNode(name);
            return node != null && ModelEditorHelper.GetNodeInLayer(node, model.LastLayer) != null;
        }
        internal static string? GetApplicationTitle(XafApplication? application) {
            if(application?.Model is not ModelApplicationBase model || otherUsersModels.TryGetValue(model, out _)) {
                return null;
            }
            try {
                return application.Title;
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
                return null;
            }
        }
        static string Format(string name, string defaultText, params object?[] args) {
            string text = Get(name, defaultText);
            if(text != defaultText && ModelEditorValueRules.IsTooWide(text)) {
                Tracing.Tracer.LogWarning("The Model Editor's text {0} of the model pads or repeats a value to more than {1} characters: the editor shows its own text.", name, ModelEditorValueRules.MaxFormatWidth);
            }
            else if(text != defaultText) {
                try {
                    return string.Format(text, args);
                }
                catch(FormatException e) {
                    Tracing.Tracer.LogWarning("The Model Editor's text {0} of the model does not format ({1}): the editor shows its own text.", name, e.Message);
                }
            }
            return string.Format(defaultText, args);
        }
        static string GetDialogButton(string name) {
            return GetApplicationText("DialogButtons", name, name).Replace("&", "");
        }
        public static string DialogOk { get { return GetDialogButton("OK"); } }
        public static string DialogCancel { get { return GetDialogButton("Cancel"); } }
        public static string DialogYes { get { return GetDialogButton("Yes"); } }
        public static string DialogNo { get { return GetDialogButton("No"); } }
        public static string EditCriteria { get { return GetApplicationText("Captions", "EditCriteria", "Edit Criteria"); } }
        public static string ErrorOccurred { get { return GetApplicationText("Messages/ErrorPage", "ErrorOccurred", "An error occurred while processing your request."); } }
        public static string ViewAccessDenied { get { return GetApplicationText("Messages", "ProcessViewShortcutAccessDenied", "Access to this resource is prohibited. Please contact your admin for more information."); } }
        public static string GoToNavigation { get { return Get("GoToNavigation", "Go to Navigation"); } }
        public static string GoToNavigationHint { get { return Get("GoToNavigationHint", "Go to the navigation's items (NavigationItems\\Items) and preview the application's navigation, turning Preview on (only the node in a module's model, which has no preview)"); } }
        public static string Back { get { return Get("Back", "Back"); } }
        public static string BackHint { get { return Get("BackHint", "Go back to the node focused before"); } }
        public static string Forward { get { return Get("Forward", "Forward"); } }
        public static string ForwardHint { get { return Get("ForwardHint", "Go forward"); } }
        public static string Close { get { return Get("Close", "Close"); } }
        public static string CloseHint { get { return Get("CloseHint", "Close the Model Editor and go back to the application"); } }
        public static string Save { get { return Get("Save", "Save"); } }
        public static string Reload { get { return Get("Reload", "Reload"); } }
        public static string Overwrite { get { return Get("Overwrite", "Overwrite"); } }
        public static string Add { get { return Get("Add", "Add"); } }
        public static string Delete { get { return Get("Delete", "Delete"); } }
        public static string Clone { get { return Get("Clone", "Clone"); } }
        public static string Copy { get { return Get("Copy", "Copy"); } }
        public static string Paste { get { return Get("Paste", "Paste"); } }
        public static string CannotDrop { get { return Get("CannotDrop", "The nodes cannot be dropped here."); } }
        public static string CopiedNodesNotFound { get { return Get("CopiedNodesNotFound", "The copied nodes are no longer in the model."); } }
        public static string ImageCategory { get { return Get("ImageCategory", "Category"); } }
        public static string Images { get { return Get("Images", "Images"); } }
        public static string ColorPalette { get { return Get("ColorPalette", "Color palette"); } }
        public static string MemberTree { get { return Get("MemberTree", "Members"); } }
        public static string ImageSet { get { return Get("ImageSet", "Set"); } }
        public static string FluentImages { get { return Get("FluentImages", "Fluent"); } }
        public static string BlazorImages { get { return Get("BlazorImages", "Blazor"); } }
        public static string DevExpressIcons { get { return Get("DevExpressIcons", "DevExpress Icons"); } }
        public static string OtherIcons { get { return Get("OtherIcons", "Other Icons"); } }
        public static string BlazorClassicIcons { get { return Get("BlazorClassicIcons", "Blazor Classic"); } }
        public static string DesktopClassicIcons { get { return Get("DesktopClassicIcons", "Desktop Classic"); } }
        public static string WinFormsSvgImages { get { return Get("WinFormsSvgImages", "WinForms SVG"); } }
        public static string CommonPngImages { get { return Get("CommonPngImages", "Common PNG"); } }
        public static string ImageCollection { get { return Get("ImageCollection", "Collection"); } }
        public static string AllCollections { get { return Get("AllCollections", "All Collections"); } }
        public static string ImageSizes { get { return Get("ImageSizes", "Sizes"); } }
        public static string SizeNotSpecified { get { return Get("SizeNotSpecified", "Not specified"); } }
        public static string RespectGlobalTheming { get { return Get("RespectGlobalTheming", "Respect the global theming property"); } }
        public static string RespectGlobalThemingHint { get { return Get("RespectGlobalThemingHint", "Checked: the icon follows the icon set the application draws with (icon/edit). Unchecked: the icon is always drawn from the icon set selected here (icon/edit;Fluent)."); } }
        public static string AllCategories { get { return Get("AllCategories", "All Categories"); } }
        public static string ImageTags { get { return Get("ImageTags", "Tags"); } }
        public static string ImageClassicNames { get { return Get("ImageClassicNames", "Classic names"); } }
        public static string ImageBlazorIcon { get { return Get("ImageBlazorIcon", "Blazor icon"); } }
        public static string ImageFluentIcon { get { return Get("ImageFluentIcon", "Fluent icon"); } }
        public static string ImageFluentAndBlazorIcon { get { return Get("ImageFluentAndBlazorIcon", "Fluent and Blazor icon"); } }
        public static string SearchImages { get { return Get("SearchImages", "Search images"); } }
        public static string NoImagesFound { get { return Get("NoImagesFound", "No images found."); } }
        public static string SearchNodes { get { return Get("SearchNodes", "Search nodes"); } }
        public static string NoNodesFound { get { return Get("NoNodesFound", "No nodes found"); } }
        public static string ModelSchema { get { return Get("ModelSchema", "Model Schema"); } }
        public static string ModelSchemaHint { get { return Get("ModelSchemaHint", "The node types to search in"); } }
        public static string CloseSearch { get { return Get("CloseSearch", "Close the search (Esc)"); } }
        public static string SearchingNodes { get { return Get("SearchingNodes", "Searching..."); } }
        public static string SearchOutdated { get { return Get("SearchOutdated", "The model changed after the search. Search again (Enter)"); } }
        public static string ResetDifferences { get { return Get("ResetDifferences", "Reset Differences"); } }
        public static string ShowDifferences { get { return Get("ShowDifferences", "Show Differences"); } }
        public static string ShowDifferencesHint { get { return Get("ShowDifferencesHint", "The differences of the selected nodes as XML, in the current language or another one"); } }
        public static string CopyAll { get { return Get("CopyAll", "Copy All"); } }
        public static string DifferencesCopied { get { return Get("DifferencesCopied", "Copied to the clipboard."); } }
        public static string DifferencesNotCopied { get { return Format("DifferencesNotCopied", "The browser did not copy the text: select it and press {0}.", ModelEditorShortcuts.Copy); } }
        public static string DifferencesLanguage { get { return Get("DifferencesLanguage", "Language"); } }
        public static string DifferencesInLanguages { get { return Get("DifferencesInLanguages", "They have differences in:"); } }
        public static string ShowUnusableNodes { get { return Get("ShowUnusableNodes", "Show Unusable Data"); } }
        public static string ShowUnusableNodesHint { get { return Get("ShowUnusableNodesHint", "The edited layer's differences that the model can no longer use (of a removed class or member, of a module the application no longer has) as XML"); } }
        public static string UnusableNodesInLanguages { get { return Get("UnusableNodesInLanguages", "It has unusable nodes in:"); } }
        public static string NoUnusableNodes { get { return Get("NoUnusableNodes", "The edited layer has no unusable nodes."); } }
        public static string UnusableNodesSaved { get { return Get("UnusableNodesSaved", "The edited layer has nodes the model can no longer use: Show Unusable Data lists them. Only a file store keeps them on save (UnusableNodes.xml); copy them from the window to keep them otherwise."); } }
        public static string GenerateContent { get { return Get("GenerateContent", "Generate Content"); } }
        public static string MoveUp { get { return Get("MoveUp", "Up"); } }
        public static string MoveDown { get { return Get("MoveDown", "Down"); } }
        public static string Grouping { get { return Get("Grouping", "Grouping"); } }
        public static string CollapseAll { get { return Get("CollapseAll", "Collapse All"); } }
        public static string CollapseAllHint { get { return Get("CollapseAllHint", "Collapse every node of the tree but the root, so that the root's nodes are in view"); } }
        public static string Go { get { return Get("Go", "Go"); } }
        public static string PathNullText { get { return Get("PathNullText", "Views\\..."); } }
        public static string SelectNode { get { return Get("SelectNode", "Select a node"); } }
        public static string ClearValue { get { return Get("ClearValue", "Clear the value"); } }
        public static string GoToNode { get { return Get("GoToNode", "Go to the node"); } }
        public static string Categorized { get { return Get("Categorized", "Categorized"); } }
        public static string ModelTree { get { return Get("ModelTree", "Model Tree"); } }
        public static string TreeWidth { get { return Get("TreeWidth", "The model tree's width"); } }
        public static string TreeWidthHint { get { return Get("TreeWidthHint", "Drag to change the model tree's width (or press the Left and Right keys); a double click restores it"); } }
        public static string Navigation { get { return Get("Navigation", "Navigation"); } }
        public static string Alphabetical { get { return Get("Alphabetical", "Alphabetical"); } }
        public static string LocalizableProperty { get { return Get("LocalizableProperty", "Localizable: each language has its own value"); } }
        public static string KeyProperty { get { return Get("KeyProperty", "The key of the node"); } }
        public static string RequiredProperty { get { return Get("RequiredProperty", "Required"); } }
        public static string None { get { return Get("None", "(none)"); } }
        public static string Modified { get { return Get("Modified", "modified"); } }
        public static string ReadOnly { get { return Get("ReadOnly", "read-only"); } }
        public static string OffWithoutSecuritySystem { get { return Get("OffWithoutSecuritySystem", "The Model Editor is off in an application without a security system: such an application does not tell its users apart, so the settings it keeps for them and the layers for every user would be anyone's to edit. The application turns it on with ModelEditorOptions.EnableWithoutSecuritySystem (AddModelEditor)."); } }
        public static string NoPermission { get { return Get("NoPermission", "You do not have permission to edit the application model."); } }
        public static string Saved { get { return Get("Saved", "Saved. The other open windows of this user are asked to reload; their own model changes are no longer saved."); } }
        public static string SavedForUser { get { return Get("SavedForUser", "Saved. The user's open windows are asked to reload; their own model changes are no longer saved."); } }
        public static string ModelSavedInEditor { get { return Get("ModelSavedInEditor", "The application model was changed in the Model Editor. Reload the page to see the changes; the layout and view settings changed on this page are not saved."); } }
        public static string ReloadPage { get { return Get("ReloadPage", "Reload"); } }
        public static string ReopenPage { get { return Get("ReopenPage", "This page was opened before you were allowed to edit the application model. Reload the page."); } }
        public static string UserLayer { get { return Get("UserLayer", "End-User Settings"); } }
        public static string FormatUserLayer(string? userName) {
            return string.IsNullOrEmpty(userName) ? UserLayer : Format("UserLayerOfUser", "End-User Settings ({0})", userName);
        }
        public static string UserLayerHint { get { return Get("UserLayerHint", "End-user model differences from the database (the last layer)."); } }
        public static string LayerHint { get { return Get("LayerHint", "The layer of the application model to edit"); } }
        public static string FormatSharedLayerNotice(string layer) {
            return Format("LayerNotice", "You are editing the '{0}' layer of the application model, which is shared by all users. They get the saved changes when they log on next time.", layer);
        }
        public static string SharedLayerHint { get { return Get("SharedLayerHint", "Shared model differences from the database (an interim layer before end-user settings). Applies immediately after login."); } }
        public static string ApplicationLayer { get { return Get("ApplicationLayer", "Base Administrative Settings"); } }
        public static string ApplicationLayerHint { get { return Get("ApplicationLayerHint", "Shared model differences from the database or Model.XAFML (the first layer). Requires application restart."); } }
        public static string OtherApplicationLayerHint { get { return Get("OtherApplicationLayerHint", "Shared model differences. Requires application restart."); } }
        public static string FormatLayerAfterRestart(string layer) {
            return Format("LayerAfterRestart", "{0} (after restart)", layer);
        }
        public static string FormatApplicationLayerNotice(string layer) {
            return Format("ApplicationLayerNotice", "You are editing the '{0}' layer of the application's own model. The running application read it when it started: the saved changes take effect after the server restarts.", layer);
        }
        public static string FormatApplicationLayerConfirmation(string layer) {
            return Format("ApplicationLayerConfirmation", "The changes to the '{0}' layer of the application's own model take effect after the server restarts. Open the Model Editor on it?", layer);
        }
        public static string SavedAfterRestart { get { return Get("SavedAfterRestart", "Saved. The changes take effect after the server restarts."); } }
        public static string SaveConflictForEveryUser { get { return Get("SaveConflictForEveryUser", "The layer was saved elsewhere after the editor read it. Overwrite it with the editor's changes, or reload to see the other changes (the changes made here are dropped)."); } }
        public static string SavedForEveryUser { get { return Get("SavedForEveryUser", "Saved. Every user gets the changes when they log on next time."); } }
        public static string FormatLayerRefused(string? layer) {
            return Format("LayerRefused", "You cannot edit the '{0}' layer of the application model. An administrator edits a layer the application loads for every user and a layer of the application's own; an administrator of a tenant edits only the layers for every user.", layer);
        }
        public static string DesignTimeStartTitle { get { return Get("DesignTimeStartTitle", "Model Editor (Design-Time Mode)"); } }
        public static string DesignTimeRunApplication { get { return Get("DesignTimeRunApplication", "Launch App"); } }
        public static string FormatDesignTimeEditApplicationModel(string project) {
            return Format("DesignTimeEditApplicationModel", "Edit the {0} Settings (Model.XAFML)", project);
        }
        public static string FormatDesignTimeEditUserSettings(string? userName) {
            return Format("DesignTimeEditUserSettings", "Edit {0}", FormatUserLayer(userName));
        }
        public static string DesignTimeOff { get { return Get("DesignTimeOff", "The Model Editor's design time is off. It is on for an application that runs from its project in the Development environment with ModelEditorOptions.EnableDesignTime set in its code."); } }
        public static string FormatDesignTimeEditModuleModel(string module) {
            return Format("DesignTimeEditModuleModel", "Edit the {0} Settings (Model.DesignedDiffs.XAFML)", module);
        }
        public static string FormatModuleLayerNotice(string? module, string file) {
            return Format("ModuleLayerNotice", "You are editing the model of the {0} module: {1} in its project. The model holds the module and the modules it requires, so the application shows no previews of it. The application gets the saved changes after the module is built again and the server restarts.", module, file);
        }
        public static string FormatModuleRefused(string? module) {
            return Format("ModuleRefused", "You cannot edit the model of the '{0}' module. An administrator edits the model of a module of the application's solution, at design time.", module);
        }
        public static string NotSetUp { get { return Get("NotSetUp", "The Model Editor is not set up in this application: its module and services are added with AddModelEditor."); } }
        public static string FormatModuleNotFound(string? module) {
            return Format("ModuleNotFound", "The '{0}' module is not a project of the application's solution: the design time finds a module's project through the references of the application's project, by the project's assembly name (AssemblyName, or the project file's name).", module);
        }
        public static string FormatLayerFileReadOnly(string? layer, string file) {
            return Format("LayerFileReadOnly", "The '{0}' layer cannot be edited: {1} is read-only.", layer, file);
        }
        public static string FormatLayerEditingOff(string? target, string option) {
            return Format("LayerEditingOff", "You cannot edit the '{0}' layer of the application model: the application turned the editing of such layers off in the Model Editor's options (ModelEditorOptions.{1}).", target, option);
        }
        public static string FormatAddedToProject(string file) {
            return Format("AddedToProject", "{0} is added to the project, as the default language's file is listed there.", file);
        }
        public static string FormatNotInProject(string file) {
            return Format("NotInProject", "{0} is not in the project: list it as the default language's file is listed, or the build does not take it.", file);
        }
        public static string FormatCopyNotWritten(string? error) {
            return Format("CopyNotWritten", "The copy in the application's folder is not written ({0}): the application gets the changes after the next build.", error);
        }
        public static string SavedAfterRebuild { get { return Get("SavedAfterRebuild", "Saved. The changes take effect after the module is built again and the server restarts."); } }
        public static string MergeDifferences { get { return Get("MergeDifferences", "Merge Differences"); } }
        public static string MergeDifferencesHint { get { return Get("MergeDifferencesHint", "Move the differences of the selected nodes to the model of a module of the solution (its Model.DesignedDiffs.xafml), so that every application of the module gets them"); } }
        public static string MergeExplanation { get { return Get("MergeExplanation", "The differences that the module's model knows move to the module's Model.DesignedDiffs.xafml in its project, and both files are saved. The differences of the platform's own nodes and properties stay in the application's model."); } }
        public static string MergeTarget { get { return Get("MergeTarget", "Module"); } }
        public static string Merge { get { return Get("Merge", "Merge"); } }
        public static string CloseMerge { get { return Get("CloseMerge", "Close"); } }
        public static string FormatMerging(string? module) {
            return Format("Merging", "Merging the differences into the {0} module...", module);
        }
        public static string FormatMergeDone(int count, string? module) {
            return Format("MergeDone", "Nodes merged into the {1} module: {0}. The module's file is saved; the application gets the changes after the module is built again and the server restarts.", count, module);
        }
        public static string MergeStayed { get { return Get("MergeStayed", "These differences stay in the application's model:"); } }
        public static string StaysInLanguages { get { return Get("StaysInLanguages", "Differences stay in:"); } }
        public static string FormatMergeFileChanged(string? file) {
            return Format("MergeFileChanged", "{0} changed after the editor read it (another editor or Visual Studio saved it): nothing is merged. Reload the page to read it again.", file);
        }
        public static string FormatMergeFileReadOnly(string? file) {
            return Format("MergeFileReadOnly", "Nothing is merged: {0} cannot be written.", file);
        }
        public static string SaveRefused { get { return Get("SaveRefused", "The changes are not saved: the store wrote nothing. The user's roles may not allow writing the model differences (ModelDifference and ModelDifferenceAspect), the stored ones are of a newer version, or they could not be loaded when the editor read them (the application's log says why; Reload reads them again and drops the changes made here)."); } }
        public static string MergeSaveFirst { get { return Get("MergeSaveFirst", "Save the changes first: Merge Differences saves the application's model together with the module's."); } }
        public static string FormatMergeUndone(string? reason) {
            return Format("MergeUndone", "The merge is undone - the files are as they were: {0} Close the window to read the files again.", reason);
        }
        public static string AppliedAtTheFirstSetupOnly { get { return Get("AppliedAtTheFirstSetupOnly", "This layer cannot change this value: an ASP.NET Core application takes it from its own model and the modules' only, when its first session is set up, and never from a layer a logon loads (the user's settings, another user's, a layer for every user)."); } }
        public static string TypeNamedByTheApplicationsLayersOnly { get { return Get("TypeNamedByTheApplicationsLayersOnly", "This layer cannot change this value: it names a type of the application that the server makes when the view is shown, which only the application's own model and the modules' choose, never a layer a logon loads (the user's settings, another user's, a layer for every user)."); } }
        public static string FormatLayerOfSeveralStores(string? layer) {
            return Format("LayerOfSeveralStores", "The '{0}' layer cannot be edited: more than one store of the application loads model differences under that id, and the editor could read the layer from one store and write it to another. Give each store an id of its own (the application's log names the layer).", layer);
        }
        public static string FormatMergeUndoneNotReadAgain(string? reason, string? error) {
            return Format("MergeUndoneNotReadAgain", "The merge is undone - the files are as they were: {0} The editor did not read them again: {1} Close the window to read the files again.", reason, error);
        }
        public static string FormatMergeNotUndone(string? error) {
            return Format("MergeNotUndone", "The merge could not be undone: {0} The module's file and the edited layer's files may both hold the moved differences - check them. Close the window to read the files again.", error);
        }
        public static string FormatProjectLayerNotice(string file) {
            return Format("ProjectLayerNotice", "You are editing {0}, the application's own model in its project. The running application read it when it started: the saved changes take effect after the server restarts (the editor also copies the file to the application's folder).", file);
        }
        public static string FormatUserModelNotice(string? user) {
            return Format("UserModelNotice", "You are editing the settings of the user '{0}' (the user's own layer of the application model). When you save, the user's open windows are asked to reload, and the layout and view settings they changed and have not saved yet (by default a window saves them when it closes) are lost.", user);
        }
        public static string FormatUserModelEditingOff(string? user, string option) {
            return Format("UserModelEditingOff", "You cannot edit the settings of the user '{0}': the application turned the editing of other users' settings off in the Model Editor's options (ModelEditorOptions.{1}).", user, option);
        }
        public static string FormatUserModelRefused(string? user) {
            return Format("UserModelRefused", "You cannot edit the settings of the user '{0}'. An administrator can, in an application that keeps each user's model differences in the database.", user);
        }
        public static string SaveConflict { get { return Get("SaveConflict", "The model differences of this user were saved elsewhere after the editor read them. Overwrite them with the editor's changes, or reload to see them (the changes made here are dropped)."); } }
        public static string EmptyKey { get { return Get("EmptyKey", "The key of a node cannot be empty."); } }
        public static string KeyWithPathSeparatorAtAnEnd { get { return Get("KeyWithPathSeparatorAtAnEnd", "The key of a node cannot start or end with \\: a path to the node could not find it."); } }
        public static string FormatPasteDeeperThanTheBound(int maxDepth) {
            return Format("PasteDeeperThanTheBound", "The copied nodes are not pasted here: the copy would be more than {0} levels below the root.", maxDepth);
        }
        public static string FormatLayerNotFound(string? layer) {
            return Format("LayerNotFound", "There is no '{0}' layer the editor can open. The layer box lists them; a layer's id is case-sensitive.", layer);
        }
        public static string FormatUserNotFound(string? user) {
            return Format("UserNotFound", "There is no user '{0}' whose model differences the editor can open.", user);
        }
        public static string Preview { get { return Get("Preview", "Preview"); } }
        public static string PreviewSavesNothing { get { return Get("PreviewSavesNothing", "The preview does not save data."); } }
        public static string RefreshPreview { get { return Get("RefreshPreview", "Refresh Preview"); } }
        public static string DetailView { get { return Get("DetailView", "Detail View"); } }
        public static string DetailViewHint { get { return Get("DetailViewHint", "Go to the detail view of the list's records in the Model Editor"); } }
        public static string ListView { get { return Get("ListView", "List View"); } }
        public static string ListViewHint { get { return Get("ListViewHint", "Go to this list view in the Model Editor"); } }
        public static string CustomizeLayout { get { return Get("CustomizeLayout", "Customize Layout"); } }
        public static string InvalidNodeNotSaved { get { return Get("InvalidNodeNotSaved", "The selected node has validation errors; correct them before saving."); } }
        public static string UnspecifiedGroup { get { return Get("UnspecifiedGroup", "Unspecified"); } }
        public static string FormatConfirmDelete(string? nodeText) {
            return Format("ConfirmDeleteNode", "Do you want to delete the {0} node?", nodeText);
        }
        public static string ConfirmReload { get { return Get("ConfirmReload", "All unsaved changes will be lost. Do you want to proceed?"); } }
        public static string FormatDifferencesHeader(string? aspect) {
            return Format("DifferencesHeader", "Differences: {0}", aspect);
        }
        public static string FormatNoDifferences(string? aspect) {
            return Format("NoDifferences", "The selected nodes have no differences in {0}.", aspect);
        }
        public static string FormatUnusableNodesHeader(string? aspect) {
            return Format("UnusableNodesHeader", "Unusable Data: {0}", aspect);
        }
        public static string FormatNoUnusableNodes(string? aspect) {
            return Format("NoUnusableNodesIn", "The edited layer has no unusable nodes in {0}.", aspect);
        }
        public static string FormatNothingStays(string? aspect) {
            return Format("NothingStays", "No differences stay in {0}.", aspect);
        }
        public static string FormatDifferencesCut(int count) {
            return Format("DifferencesCut", "... {0} more characters are not shown.", count);
        }
        public static string FormatGroup(string name) {
            return Format("Group", "Group: {0}", name);
        }
        public static string FormatConfirmResetDifferences(string? nodeText) {
            return Format("ConfirmResetDifferences", "You are about to reset all the model customizations made for the {0} node. Do you want to proceed?", nodeText);
        }
        public static string FormatConfirmResetDifferencesOfNodes(int count) {
            return Format("ConfirmResetDifferencesOfNodes", "You are about to reset all the model customizations made for the {0} selected nodes. Do you want to proceed?", count);
        }
        public static string FormatConfirmDeleteBandColumn(string column) {
            return Format("ConfirmDeleteBandColumn", "The column \"{0}\" is deleted from the columns of the view, not only from the band layout. Do you want to delete it?", column);
        }
        public static string FormatConfirmDeleteNodesWithBandColumns(int count) {
            return Format("ConfirmDeleteNodesWithBandColumns", "Do you want to delete the {0} selected nodes? The columns among them are deleted from the columns of the view, not only from the band layout.", count);
        }
        public static string FormatConfirmDeleteNodes(int count) {
            return Format("ConfirmDeleteNodes", "Do you want to delete the {0} selected nodes?", count);
        }
        public static string FormatSelectedNodes(int count) {
            return Format("SelectedNodes", "{0} nodes selected", count);
        }
        public static string FormatFoundNodes(int count) {
            return Format("FoundNodes", "{0} found", count);
        }
        public static string FormatValidationMessages(int count) {
            return Format("ValidationMessages", "Validation messages: {0}", count);
        }
        public static string FormatCannotConvert(string? text) {
            return Format("CannotConvert", "'{0}' is not a valid value.", text);
        }
        public static string FormatFilesRestoredAfterFailedSave(string? layer) {
            return Format("FilesRestoredAfterFailedSave", "The changes are not saved: writing the files of the '{0}' layer failed. The editor put back the copies it made before the save, so the files are as they were; the changes are kept here.", layer);
        }
        public static string FormatFilesNotRestoredAfterFailedSave(string? layer, string folder, string files) {
            return Format("FilesNotRestoredAfterFailedSave", "The changes are not saved: writing the files of the '{0}' layer failed, and {2} could not be put back. The files as they were before the save are in {1}; the changes are kept here.", layer, folder, files);
        }
        public static string FormatFilesNotRestoredAfterFailedSaveWithoutFolder(string? layer, string files) {
            return Format("FilesNotRestoredAfterFailedSaveWithoutFolder", "The changes are not saved: writing the files of the '{0}' layer failed, and {1} could not be put back. The application's log names the folder that holds the files as they were before the save; the changes are kept here.", layer, files);
        }
        public static string FormatSavedWithoutCopy(string? layer) {
            return Format("SavedWithoutCopy", "The files of the '{0}' layer are saved without a copy: the editor could not make the folder for the copies next to them, so a save of them that fails cannot be put back. The application's log says why.", layer);
        }
        public static string TheLayersFiles { get { return Get("TheLayersFiles", "the layer's files"); } }
        public static string TheUsersStoredDifferences { get { return Get("TheUsersStoredDifferences", "the user's stored model differences"); } }
        public static string FormatTargetDoesNotLoad(string what) {
            return Format("TargetDoesNotLoad", "The editor does not open this model: {0} cannot be read (the application's log says why). Correct it or put back a copy, then open the editor again.", what);
        }
        public static string FormatTypeNotListed(string? text) {
            return Format("TypeNotListed", "'{0}' is not one of the types this property lists.", text);
        }
        public static string FormatInvalidNodeNotSaved(string path, string errors) {
            return Format("InvalidNodeAtNotSaved", "The {0} node, which the tree does not show, has validation errors; correct them before saving: {1}", path, errors);
        }
        public static string FormatNodeNotInModelNotSaved(string path) {
            return Format("NodeNotInModelNotSaved", "The {0} node of the edited layer is not found in the model by its id, so Save cannot validate it; nothing is saved.", path);
        }
        public static string FormatValueNotInXmlNotSaved(string path, string language, string error) {
            return Format("ValueNotInXmlNotSaved", "A value of the {0} node cannot be written to the model's file; correct it in {1} before saving: {2}", path, language, error);
        }
        public static string FormatResetNotStored(string languages) {
            return Format("ResetNotStored", "The store kept what was reset in {0}: the edited layer holds data the model can no longer use (Show Unusable Data lists it), and a database store keeps a language's stored differences while nothing else is left in them, so the reset values come back when the model is loaded again.", languages);
        }
        public static string FormatCharacterNotInXml(string code) {
            return Format("CharacterNotInXml", "The value holds the character U+{0}, which a file of the model cannot hold (XML 1.0): the layer would not load. Tabs, line breaks and printable characters are allowed.", code);
        }
        public static string FormatImageNotFound(string imageName) {
            return Format("ImageNotFound", "'{0}' is not an image of the application: an image property takes a name of its image catalog (the Images window lists them) or an icon of the DevExpress icon library (icon/<name>).", imageName);
        }
        public static string FormatFormatTooWide(string formatItem, int maxWidth) {
            return Format("FormatTooWide", "{0} pads or repeats a value to more than {1} characters: the server formats the model's formats and texts for every cell, caption and message, so a format item's width and precision are at most {1}.", formatItem, maxWidth);
        }
        public static string FormatCriteriaTooComplex(string part, int maxLength) {
            return Format("PaddingUnbounded", "The criteria is too complex for the editor to take: {0}. The application evaluates a criteria in memory for every object, with no limit of time or size, so the editor takes only what stays cheap: the text the criteria's parts build must stay within {1} characters for every object (a property or a parameter counts as a long text, a number or a date as the longest text it makes; Concat, Insert and + add their operands, Replace multiplies, PadLeft and PadRight give their length; Sum and Avg join a text for every object; a Like pattern may try only a few places); outside the design time also at most 4096 characters, 256 parts and 2048 characters of text constants, a Like whose pattern is a text with at most two runs of %, a Replace whose search and replacement are constants, and no Sum or Avg of a text.", part, maxLength);
        }
        public static string FormatMemberOfTheClass(string name, string className) {
            return Format("MemberOfTheClass", "The {1} class already has a member named {0}, declared or inherited: the model cannot override it, and the application would not start.", name, className);
        }
        public static string FormatCriteriaDoesNotParse(int line, int character) {
            return Format("CriteriaDoesNotParse", "The criteria does not parse (line {0}, character {1}): the application could not use it.", line, character);
        }
        public static string FormatCriteriaAsksForParameters(string parameters) {
            return Format("CriteriaAsksForParameters", "The criteria has parameters a user would be asked for ({0}), and nothing asks for them here: a list view's criteria and its filters take only read-only parameters, such as '@CurrentUserID', or the view does not open; its filter is applied with such a parameter as an empty value (a chart's view does not open). Write the values instead.", parameters);
        }
        public static string RegExMaskDoesNotParse { get { return Get("RegExMaskDoesNotParse", "The mask is not a regular expression the masked editors read: the property's editor would fail to open."); } }
        public static string FormatDisplayFormatDoesNotFormat(string format, string typeName) {
            return Format("DisplayFormatDoesNotFormat", "'{0}' does not format a value of the {1} type: every cell and editor that shows the property would fail.", format, typeName);
        }
        public static string ObjectCaptionFormatDoesNotParse { get { return Get("ObjectCaptionFormatDoesNotParse", "The caption format does not parse: each item names a member of the object after 0: and a } closes it, as in {0:FullName} or {0:Department.Title}, and a brace of the text itself is doubled ({{ or }}). The caption of every object the class or the view shows would fail."); } }
        public static string MessageTemplateDoesNotParse { get { return Get("MessageTemplateDoesNotParse", "The message template does not parse: each { opens an item that a } closes, as in {TargetObject} or {TargetPropertyName}, and a brace of the text itself is doubled ({{ or }}). The rule's message would fail at every validation that breaks the rule."); } }
        public static string FormatPatternDoesNotCompile(string error) {
            return Format("PatternDoesNotCompile", "The pattern is not a regular expression ({0}): the rule would fail at every validation of its objects.", error);
        }
        public static string FormatImageSourceFolderRefused(string folder) {
            return Format("ImageSourceFolderRefused", "'{0}' is not a folder of the application: an image source's folder is relative to the application's folder, without a drive, a network path or a '..' segment.", folder);
        }
        public static string FormatImageSourceAssemblyRefused(string assemblyName) {
            return Format("ImageSourceAssemblyRefused", "'{0}' is not an assembly the application has loaded: an image source's assembly is one of the application's modules or another assembly it already loaded (a library of images), named without a path.", assemblyName);
        }
        public static string FormatAboutInfoFormatsItself(string propertyName, string namedProperty) {
            return Format("AboutInfoFormatsItself", "The {0} value cannot name {1} in a format item: the application formats {0} over itself to show it (the about text, the window's title), and the text would be formatted again and again until the server's process ends.", propertyName, namedProperty);
        }
        public static string GetSaved(ModelEditingTarget target) {
            switch(target.Kind) {
                case ModelEditingTargetKind.ModuleLayer:
                    return SavedAfterRebuild;
                case ModelEditingTargetKind.ApplicationLayer:
                    return SavedAfterRestart;
                case ModelEditingTargetKind.SharedLayer:
                    return SavedForEveryUser;
                case ModelEditingTargetKind.UserDifferences:
                    return SavedForUser;
                default:
                    return Saved;
            }
        }
        public static string GetSaveConflict(ModelEditingTarget target) {
            return target.IsForEveryUser ? SaveConflictForEveryUser : SaveConflict;
        }
        public static string FormatNotFound(string path) {
            return Format("NotFound", "Not found: {0}", path);
        }
    }
}
