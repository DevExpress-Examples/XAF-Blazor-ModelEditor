using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Utils;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public sealed partial class ModelEditorPresenter {
        void Refresh() {
            List<ModelEditorPropertyRow> rows = new List<ModelEditorPropertyRow>();
            string status = string.Empty;
            string? nodeDescription = null;
            int validationMessageCount = 0;
            ModelNode? node = Selected?.Node;
            string key = RowsKey;
            string none = ModelEditorTexts.None;
            selectedNodeIsInvalid = false;
            ModelEditorCommandState commands = ReadCommands(() => {
                if(node == null) {
                    return;
                }
                ModelEditorValidationResult validation = Session.Validate(node);
                selectedNodeIsInvalid = validation.WasValidated && !validation.IsValid;
                foreach(ModelEditorPropertyInfo info in Properties.GetProperties(node, IsWithinVirtualTree(Selected))) {
                    rows.Add(CreateRow(key, node, info, validation, none));
                }
                rows.Sort(CompareRows);
                validationMessageCount = selectedNodeIsInvalid ? validation.Messages.Count : 0;
                status = Nodes.GetPath(node);
                nodeDescription = GetOptional(() => Properties.GetNodeDescription(node));
            });
            if(node == null && Selected != null && Selected.IsGroup) {
                status = ModelEditorTexts.FormatGroup(string.Join(" / ", Selected.Group.Path.Select(ModelEditorTreeRows.GetGroupText)));
            }
            rowsNode = node;
            Rows = rows;
            SetCommands(commands);
            Status = status;
            NodeDescription = nodeDescription;
            ValidationMessageCount = validationMessageCount;
        }
        bool IsWithinVirtualTree(ModelEditorTreeItem? item) {
            for(ModelEditorTreeItem? current = item; current != null; current = current.Parent) {
                if(!current.IsGroup && Nodes.IsVirtualTreeNode(current.Node)) {
                    return true;
                }
            }
            return false;
        }
        void RefreshCommands() {
            SetCommands(ReadCommands());
        }
        ModelEditorCommandState ReadCommands(Action? readRows = null) {
            bool canSave = Session.CanSave;
            bool canReload = host.CanReload;
            try {
                readRows?.Invoke();
                return GetCommands(canSave, canReload);
            }
            catch(Exception e) {
                ReportError(e);
                return new ModelEditorCommandState { CanSave = canSave, CanReload = canReload };
            }
        }
        void SetCommands(ModelEditorCommandState commands) {
            if(!commands.IsSameAs(Commands)) {
                Commands = commands;
            }
        }
        bool selectedNodeIsInvalid;
        ModelEditorCommandState GetCommands(bool canSave, bool canReload) {
            ModelNode? node = Selected?.Node;
            bool valid = !selectedNodeIsInvalid;
            IReadOnlyList<ModelEditorTreeItem> targetItems = TargetItems;
            ModelNode[] targets = GetNodes(targetItems);
            bool canMoveUp = false;
            bool canMoveDown = false;
            if(targets.Length > 0 && AreUnderTheirModelParent(targetItems)) {
                Session.GetMoves(targets, out canMoveUp, out canMoveDown);
            }
            ModelNode? pasteTarget = GetSelectedNodeOrCollection();
            bool hasDifferences = targets.Length > 0 && Session.CanShowDifferences(targets);
            return new ModelEditorCommandState {
                CanSave = canSave && valid,
                CanReload = canReload,
                CanDelete = targets.Length > 0 && Session.CanDeleteNodes(targets),
                CanClone = valid && targets.Length > 0 && Session.CanCloneNodes(targets),
                CanCopy = targets.Length > 0 && Session.CanCopyNodes(targets),
                CanPaste = !clipboard.IsEmpty && pasteTarget != null && !IsCopiedOrBelowOne(pasteTarget) && Session.CanPasteNodes(pasteTarget, clipboard.TypeSamples),
                CanResetDifferences = hasDifferences && !Session.ReadOnly,
                CanShowDifferences = hasDifferences,
                CanMerge = hasDifferences && valid && !Session.ReadOnly && host.MergeTargets.Count > 0,
                CanGenerateContent = node != null && Session.CanGenerateContent(node),
                CanMoveUp = canMoveUp,
                CanMoveDown = canMoveDown,
                CanGoBack = history.CanGoBack(IsOffHistory),
                CanGoForward = history.CanGoForward,
                CanGoToNavigation = ShowsNavigationItems,
                CreatableTypes = node != null && valid ? Session.GetCreatableTypes(node) : ReadOnlyDictionary<string, Type>.Empty
            };
        }
        bool IsCopiedOrBelowOne(ModelNode target) {
            for(ModelNode? node = target; node != null; node = node.Parent) {
                if(clipboard.Paths.Contains(Nodes.GetPath(node))) {
                    return true;
                }
            }
            return false;
        }
        static ModelNode[] GetNodes(IReadOnlyList<ModelEditorTreeItem> items) {
            ModelNode[] result = new ModelNode[items.Count];
            for(int index = 0; index < items.Count; index++) {
                ModelEditorTreeItem item = items[index];
                if(item.IsGroup) {
                    return Array.Empty<ModelNode>();
                }
                result[index] = item.Node;
            }
            return result;
        }
        bool AreUnderTheirModelParent(IReadOnlyList<ModelEditorTreeItem> items) {
            ModelEditorTreeItem? parentItem = items[0].Parent;
            if(parentItem == null || parentItem.IsGroup) {
                return false;
            }
            foreach(ModelEditorTreeItem item in items) {
                if(item.Parent != parentItem || item.IsGroup || item.Node.Parent == null || parentItem.Key != Nodes.GetPath(item.Node.Parent)) {
                    return false;
                }
            }
            return true;
        }
        static int CompareRows(ModelEditorPropertyRow x, ModelEditorPropertyRow y) {
            int result = string.Compare(x.Category, y.Category, StringComparison.CurrentCultureIgnoreCase);
            return result != 0 ? result : string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase);
        }
        static T? GetOptional<T>(Func<T> get) where T : class? {
            try {
                return get();
            }
            catch(Exception e) {
                Tracing.Tracer.LogError(e);
                return null;
            }
        }
        ModelEditorPropertyRow CreateRow(string key, ModelNode node, ModelEditorPropertyInfo info, ModelEditorValidationResult validation, string none) {
            string? calculatedSourceProperty = null;
            ModelNode? calculatedSource = GetOptional(() => Properties.GetCalculatedSource(node, info.Name, out calculatedSourceProperty));
            ModelEditorLookupItem? currentItem = null;
            string? text;
            if(info.HasLookup) {
                currentItem = info.Value == null ? new ModelEditorLookupItem(null, none) : new ModelEditorLookupItem(info.Value, info.Text);
                text = currentItem.Text;
            }
            else {
                text = info.Text;
            }
            string? applicationsLayersOnly = !Session.IsOfTheApplicationsLayersOnly(node, info.Name) ? null
                : ModelEditorSession.NamesATypeTheViewMakes(node, info.Name) ? ModelEditorTexts.TypeNamedByTheApplicationsLayersOnly : ModelEditorTexts.AppliedAtTheFirstSetupOnly;
            bool isReadOnly = !Session.CanSetValue(node, info);
            return new ModelEditorPropertyRow(key, info.Name) {
                Description = applicationsLayersOnly == null ? info.Description
                    : string.IsNullOrEmpty(info.Description) ? applicationsLayersOnly : info.Description + " " + applicationsLayersOnly,
                PropertyType = info.PropertyType,
                Value = info.Value is ModelNode ? null : info.Value,
                Text = text,
                IsReadOnly = isReadOnly,
                IsRequired = info.IsRequired,
                IsKey = info.IsKey,
                HasValueInEditedLayer = info.HasValueInEditedLayer,
                CanClear = Session.CanClearValue(node, info),
                HasLookup = info.HasLookup,
                IsFlagsEnum = info.IsFlagsEnum,
                CanEditAsText = info.CanEditAsText,
                IsMultiline = info.IsMultiline,
                CurrentItem = currentItem,
                Errors = validation.GetMessages(info.Name),
                ValueNodePath = info.ReferencedNode != null ? Nodes.GetPath(info.ReferencedNode) : null,
                CalculatedSourcePath = calculatedSource != null ? Nodes.GetPath(calculatedSource) : null,
                CalculatedSourceProperty = calculatedSource != null ? calculatedSourceProperty : null,
                Category = info.Category,
                IsLocalizable = info.IsLocalizable,
                CriteriaObjectType = isReadOnly ? null : GetOptional(() => Properties.GetCriteriaObjectType(node, info.Name)),
                MemberPathClass = isReadOnly ? null : GetOptional(() => Properties.GetMemberPathClass(node, info.Name)),
                IsImageName = info.IsImageName
            };
        }
        bool IsCurrent(ModelEditorPropertyRow row) {
            if(row.RowsKey != RowsKey) {
                return false;
            }
            foreach(ModelEditorPropertyRow current in Rows) {
                if(current.Name == row.Name) {
                    return true;
                }
            }
            return false;
        }
        public IReadOnlyList<ModelEditorLookupItem> LoadItems(ModelEditorPropertyRow row) {
            List<ModelEditorLookupItem> result = new List<ModelEditorLookupItem>();
            ModelNode? node = rowsNode;
            if(node != null && IsCurrent(row)) {
                string none = ModelEditorTexts.None;
                try {
                    ModelEditorLookup? lookup = Properties.GetLookup(node, row.Name);
                    if(lookup != null) {
                        if(lookup.HasNoneEntry) {
                            result.Add(new ModelEditorLookupItem(null, none));
                        }
                        foreach(object item in lookup.Items) {
                            result.Add(new ModelEditorLookupItem(item, lookup.GetItemText(item)));
                        }
                    }
                }
                catch(Exception e) {
                    ReportError(e);
                    result.Clear();
                }
            }
            if(result.Count == 0 && row.CurrentItem != null) {
                result.Add(row.CurrentItem);
            }
            return result;
        }
        public ModelEditorTreeChange SetText(ModelEditorPropertyRow row, string? text) {
            string emptyKey = ModelEditorTexts.EmptyKey;
            string cannotConvert = ModelEditorTexts.FormatCannotConvert(text);
            return RunGuarded(() => {
                ModelNode? node = rowsNode;
                if(node == null || !IsCurrent(row)) {
                    return ModelEditorTreeChange.None;
                }
                if(row.IsKey && string.IsNullOrEmpty(text)) {
                    return Refuse(emptyKey);
                }
                if(!Properties.TryParseValue(node, row.Name, text, out object? value, out string? parseError)) {
                    return Refuse(parseError ?? cannotConvert);
                }
                return SetNodeValue(node, row, value);
            });
        }
        public ModelEditorTreeChange SetItem(ModelEditorPropertyRow row, ModelEditorLookupItem item) {
            return SetValue(row, item?.Value);
        }
        public ModelEditorTreeChange SetValue(ModelEditorPropertyRow row, object? value) {
            return RunGuarded(() => {
                ModelNode? node = rowsNode;
                return node != null && IsCurrent(row) ? SetNodeValue(node, row, value) : ModelEditorTreeChange.None;
            });
        }
        ModelEditorTreeChange SetNodeValue(ModelNode node, ModelEditorPropertyRow row, object? value) {
            if(row.IsImageName && value is string imageName && imageName.Length > 0) {
                value = images.FindNameOfAnySet(imageName);
                if(value == null) {
                    Refresh();
                    Error = ModelEditorTexts.FormatImageNotFound(imageName);
                    return ModelEditorTreeChange.None;
                }
            }
            string? refused = null;
            ModelEditorTreeChange result = Change(node, () => Session.TrySetValue(node, row.Name, value, out refused), row.Name);
            if(refused != null) {
                Error = refused;
            }
            return result;
        }
        public IReadOnlyList<ModelEditorImage> LoadImages(ImagePickerMode mode) {
            return images.Load(mode);
        }
        public string? FindImageName(string? name, ImagePickerMode mode) {
            return images.FindName(name, mode);
        }
        public ModelEditorImage? FindImage(string? name, ImagePickerMode mode) {
            return images.FindImage(name, mode);
        }
        public IList<ModelEditorMember> LoadMembers(Type type) {
            try {
                return Properties.GetMembers(Session.Model, type);
            }
            catch(Exception e) {
                ReportError(e);
                return Array.Empty<ModelEditorMember>();
            }
        }
        public ModelEditorTreeChange GoToCalculatedSource(ModelEditorPropertyRow row) {
            return GoToCalculatedSource(row, out _);
        }
        internal ModelEditorTreeChange GoToCalculatedSource(ModelEditorPropertyRow row, out bool highlighted) {
            highlighted = false;
            if(row?.CalculatedSourcePath == null) {
                return ModelEditorTreeChange.None;
            }
            if(TryGoToPath(row.CalculatedSourcePath, out ModelEditorTreeChange change)) {
                HighlightedProperty = row.CalculatedSourceProperty;
                highlighted = HighlightedProperty != null;
            }
            return change;
        }
        public string? HighlightedProperty { get; private set; }
        public ModelEditorTreeChange GoToValue(ModelEditorPropertyRow row) {
            return row?.ValueNodePath != null ? GoToPath(row.ValueNodePath) : ModelEditorTreeChange.None;
        }
        public ModelEditorTreeChange ClearValue(ModelEditorPropertyRow row) {
            return ChangeRow(row, node => Session.ClearValue(node, row.Name));
        }
        ModelEditorTreeChange ChangeRow(ModelEditorPropertyRow row, Func<ModelNode, bool> change) {
            return RunGuarded(() => {
                ModelNode? node = rowsNode;
                return node != null && IsCurrent(row) ? Change(node, () => change(node), row.Name) : ModelEditorTreeChange.None;
            });
        }
        const string CaptionPropertyName = "Caption";
        ModelEditorTreeChange Change(ModelNode node, Func<bool> change, string propertyName) {
            if(Selected == null) {
                return ModelEditorTreeChange.None;
            }
            bool inGroup = Selected.Parent != null && Selected.Parent.IsGroup;
            string? groupPathBefore = inGroup ? string.Join("\\", Nodes.GetGroupPath(node)) : null;
            if(!change()) {
                return Refuse();
            }
            if(propertyName == ModelValueNames.Index
                || Nodes.GetPath(node) != Selected.Key
                || Nodes.HasChildren(node) != Selected.HasChildren
                || (inGroup && string.Join("\\", Nodes.GetGroupPath(node)) != groupPathBefore)) {
                return Rebuild(node);
            }
            bool marksChanged = treeRows.RefreshMarks(Selected);
            if(propertyName == CaptionPropertyName || Nodes.GetDisplayValue(node) != Selected.Text) {
                ModelEditorTextRefresh texts = treeRows.RefreshTexts(Roots);
                if(texts == ModelEditorTextRefresh.Reordered) {
                    return Rebuild(node);
                }
                searchState.RefreshTexts(node);
                Refresh();
                return ToTreeChange(texts, marksChanged);
            }
            Refresh();
            return ToTreeChange(ModelEditorTextRefresh.None, marksChanged);
        }
    }
}
