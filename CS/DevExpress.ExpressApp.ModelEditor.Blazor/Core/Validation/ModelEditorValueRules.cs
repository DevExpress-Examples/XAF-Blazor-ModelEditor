using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using DevExpress.Data.Filtering;
using DevExpress.Data.Filtering.Exceptions;
using DevExpress.Data.Filtering.Helpers;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.SystemModule;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.Validation;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorValueRules {
        internal static string? GetError(ModelNode node, string propertyName, object? value, bool refusesCostlyCriteria) {
            if(value is EditMaskType maskType) {
                return GetEditMaskTypeError(node, propertyName, maskType);
            }
            if(value is not string text) {
                return null;
            }
            string? error = GetXmlCharacterError(text);
            if(error == null && !IsPattern(node, propertyName) && !IsEditMask(propertyName) && !IsMaskSettings(propertyName)) {
                error = GetFormatWidthError(text);
            }
            if(error == null && IsWrappedFormat(propertyName) && !text.Contains('{', StringComparison.Ordinal)) {
                error = GetWrappedFormatError(text);
            }
            if(error == null && IsEditMask(propertyName) && GetEditMaskType(node, propertyName) == EditMaskType.Default) {
                error = GetStandardFormatError(text);
            }
            if(error == null && IsEditMask(propertyName) && GetEditMaskType(node, propertyName) == EditMaskType.RegEx) {
                error = GetRegExMaskError(text);
            }
            if(error == null && IsWrappedFormat(propertyName)) {
                error = GetDisplayFormatError(node, text);
            }
            if(error == null && IsObjectCaptionFormat(node, propertyName)) {
                error = GetObjectCaptionFormatError(text);
            }
            if(error == null && IsMessageTemplate(node, propertyName)) {
                error = GetMessageTemplateError(text);
            }
            if(error == null && node is IModelApplication application) {
                error = GetAboutInfoError(application, propertyName, text);
            }
            if(error == null && node is IModelImageSource) {
                error = GetImageSourceError(node, propertyName, text);
            }
            if(error == null && IsPattern(node, propertyName)) {
                error = GetPatternError(text);
            }
            if(error == null && node is IModelMember { IsCustom: true } member && propertyName == node.KeyValueName) {
                error = GetMemberNameError(member.ModelClass, text);
            }
            if(error == null && IsCriteria(node, propertyName)) {
                error = GetCriteriaError(text, GetListViewCriteriaObjectType(node, propertyName), refusesCostlyCriteria, refusesCostlyCriteria ? FindObjectType(node) : null);
            }
            return error;
        }

        internal static string? GetXmlCharacterError(string text) {
            for(int index = 0; index < text.Length; index++) {
                char character = text[index];
                if(XmlConvert.IsXmlChar(character)) {
                    continue;
                }
                if(index + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[index + 1], character)) {
                    index++;
                    continue;
                }
                return ModelEditorTexts.FormatCharacterNotInXml(((int)character).ToString("X4", CultureInfo.InvariantCulture));
            }
            return null;
        }

        #region formats
        internal const int MaxFormatWidth = 100;
        static bool IsPattern(ModelNode node, string propertyName) {
            return node is IRuleRegularExpressionProperties && propertyName == nameof(IRuleRegularExpressionProperties.Pattern);
        }
        static bool IsMaskSettings(string propertyName) {
            return propertyName.EndsWith("MaskSettings", StringComparison.Ordinal);
        }
        static bool IsWrappedFormat(string propertyName) {
            return propertyName.EndsWith("DisplayFormat", StringComparison.Ordinal);
        }
        const string EditMaskSuffix = "EditMask";
        const string EditMaskTypeSuffix = "Type";
        static bool IsEditMask(string propertyName) {
            return propertyName.EndsWith(EditMaskSuffix, StringComparison.Ordinal);
        }
        static EditMaskType GetEditMaskType(ModelNode node, string maskPropertyName) {
            string typePropertyName = maskPropertyName + EditMaskTypeSuffix;
            return node.NodeInfo.GetValueInfo(typePropertyName) != null && node.GetValue(typePropertyName) is EditMaskType maskType ? maskType : EditMaskType.Default;
        }
        static string? GetEditMaskTypeError(ModelNode node, string propertyName, EditMaskType maskType) {
            if(maskType is not (EditMaskType.Default or EditMaskType.RegEx) || !propertyName.EndsWith(EditMaskSuffix + EditMaskTypeSuffix, StringComparison.Ordinal)) {
                return null;
            }
            string maskPropertyName = propertyName[..^EditMaskTypeSuffix.Length];
            if(node.NodeInfo.GetValueInfo(maskPropertyName) == null || node.GetValue(maskPropertyName) is not string mask) {
                return null;
            }
            return maskType == EditMaskType.Default ? GetStandardFormatError(mask) : GetRegExMaskError(mask);
        }
        static string? GetRegExMaskError(string mask) {
            return ModelEditorRegExMaskSyntax.IsValid(mask) ? null : ModelEditorTexts.RegExMaskDoesNotParse;
        }
        static string? GetDisplayFormatError(ModelNode node, string format) {
            if(format.Length == 0) {
                return null;
            }
            Type? memberType = GetMemberType(node);
            try {
                _ = string.Format(CultureInfo.CurrentCulture, format.Contains('{', StringComparison.Ordinal) ? format : "{0:" + format + "}", GetSampleValue(memberType));
                return null;
            }
            catch(FormatException) {
                return ModelEditorTexts.FormatDisplayFormatDoesNotFormat(format, memberType != null ? ModelEditorHelper.GetFriendlyTypeName(memberType) : typeof(object).Name);
            }
        }
        static Type? GetMemberType(ModelNode node) {
            IModelMember? member = node as IModelMember ?? (node as IModelMemberViewItem)?.ModelMember;
            return member?.MemberInfo?.MemberType;
        }
        static object? GetSampleValue(Type? memberType) {
            Type? type = memberType != null ? Nullable.GetUnderlyingType(memberType) ?? memberType : null;
            return type != null && type.IsValueType && !type.ContainsGenericParameters ? Activator.CreateInstance(type) : null;
        }
        const string MessageTemplatePrefix = "MessageTemplate";
        static bool IsObjectCaptionFormat(ModelNode node, string propertyName) {
            return propertyName == nameof(IModelClass.ObjectCaptionFormat) && node is IModelClass or IModelDetailView;
        }
        static bool IsMessageTemplate(ModelNode node, string propertyName) {
            return (node is IRuleBaseProperties || node.Parent is IModelValidationDefaultErrorMessageTemplates)
                && (propertyName == nameof(IRuleBaseProperties.CustomMessageTemplate) || propertyName.StartsWith(MessageTemplatePrefix, StringComparison.Ordinal));
        }
        static string? GetObjectCaptionFormatError(string format) {
            try {
                _ = string.Format(new ObjectFormatter(false, null), format, (object?)null);
                return null;
            }
            catch(Exception e) when(e is FormatException or ArgumentNullException) {
                return ModelEditorTexts.ObjectCaptionFormatDoesNotParse;
            }
        }
        static string? GetMessageTemplateError(string template) {
            try {
                _ = ObjectFormatter.Format(template, null, EmptyEntriesMode.RemoveDelimiterWhenEntryIsEmpty);
                return null;
            }
            catch(FormatException) {
                return ModelEditorTexts.MessageTemplateDoesNotParse;
            }
        }
        static string? GetFormatWidthError(string format) {
            string? item = FindTooWideItem(format);
            return item != null ? ModelEditorTexts.FormatFormatTooWide(item, MaxFormatWidth) : null;
        }
        static string? GetStandardFormatError(string format) {
            return IsTooPrecise(format) ? ModelEditorTexts.FormatFormatTooWide(format, MaxFormatWidth) : null;
        }
        static string? GetWrappedFormatError(string format) {
            return FindTooWideItem("{0:" + format + "}") != null ? ModelEditorTexts.FormatFormatTooWide(format, MaxFormatWidth) : null;
        }
        internal static bool IsTooWide(string format) {
            return FindTooWideItem(format) != null;
        }
        static bool IsTooPrecise(string formatString) {
            return formatString.Length > 1 && char.IsAsciiLetter(formatString[0])
                && int.TryParse(formatString.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int precision) && precision > MaxFormatWidth;
        }
        static string? FindTooWideItem(string format) {
            for(int index = 0; index < format.Length; index++) {
                if(format[index] == '{' && index + 1 < format.Length && format[index + 1] == '{') {
                    index++;
                    continue;
                }
                if(format[index] != '{') {
                    continue;
                }
                int end = format.IndexOf('}', index + 1);
                if(end < 0) {
                    return null;
                }
                string item = format.Substring(index + 1, end - index - 1);
                int colon = item.IndexOf(':');
                string head = colon >= 0 ? item[..colon] : item;
                int comma = head.IndexOf(',');
                if(comma >= 0 && int.TryParse(head[(comma + 1)..].Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int alignment)
                    && (alignment > MaxFormatWidth || alignment < -MaxFormatWidth)) {
                    return "{" + item + "}";
                }
                string itemFormat = colon >= 0 ? item[(colon + 1)..] : string.Empty;
                int memberColon = itemFormat.IndexOf(':');
                if(IsTooPrecise(itemFormat.Trim()) || (memberColon >= 0 && IsTooPrecise(itemFormat[(memberColon + 1)..].Trim()))) {
                    return "{" + item + "}";
                }
                index = end;
            }
            return null;
        }
        #endregion

        #region regular expressions
        static string? GetPatternError(string pattern) {
            try {
                _ = new Regex(pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
                return null;
            }
            catch(ArgumentException e) {
                return ModelEditorTexts.FormatPatternDoesNotCompile(e.Message);
            }
        }
        #endregion

        #region image sources
        static string? GetImageSourceError(ModelNode node, string propertyName, string text) {
            if(propertyName == nameof(IModelImageSource.Folder)) {
                return IsFolderOfTheApplication(text) ? null : ModelEditorTexts.FormatImageSourceFolderRefused(text);
            }
            if(propertyName == nameof(IModelAssemblyResourceImageSource.AssemblyName)) {
                return text.Length == 0 || IsLoadedAssembly(node, text) ? null : ModelEditorTexts.FormatImageSourceAssemblyRefused(text);
            }
            return null;
        }
        static bool IsFolderOfTheApplication(string folder) {
            if(folder.Length == 0) {
                return true;
            }
            if(Path.IsPathRooted(folder) || folder.StartsWith('\\') || folder.StartsWith('/') || folder.Contains(':', StringComparison.Ordinal)) {
                return false;
            }
            foreach(string segment in folder.Split('\\', '/')) {
                if(segment.Trim() == "..") {
                    return false;
                }
            }
            return true;
        }
        static bool IsLoadedAssembly(ModelNode node, string assemblyName) {
            if(assemblyName.IndexOfAny(PathCharacters) >= 0 || assemblyName.Trim() is "." or "..") {
                return false;
            }
            if(string.Equals(assemblyName, DevExpressImagesAssemblyName, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            IEnumerable<ModuleBase>? modules = (node.Application as IModelSources)?.Modules;
            if(modules != null) {
                foreach(ModuleBase module in modules) {
                    if(string.Equals(module.AssemblyName, assemblyName, StringComparison.OrdinalIgnoreCase)) {
                        return true;
                    }
                }
            }
            foreach(Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                if(!assembly.IsDynamic && string.Equals(assembly.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }
            return false;
        }
        static readonly char[] PathCharacters = { '\\', '/', ':' };
        static readonly string DevExpressImagesAssemblyName = "DevExpress.Images" + XafApplication.CurrentVersion;
        #endregion

        #region criteria
        static bool IsCriteria(ModelNode node, string propertyName) {
            if(IsValidationRulesExpression(node, propertyName) || ModelEditorHelper.GetPropertyAttribute<CriteriaOptionsAttribute>(node, propertyName) != null) {
                return true;
            }
            string? editorTypeName = ModelEditorHelper.GetPropertyAttribute<EditorAttribute>(node, propertyName)?.EditorTypeName;
            return ModelEditorWinFormsEditors.Is(editorTypeName, ModelEditorWinFormsEditors.Criteria) || ModelEditorWinFormsEditors.Is(editorTypeName, ModelEditorWinFormsEditors.Expression);
        }
        static bool IsValidationRulesExpression(ModelNode node, string propertyName) {
            return (node is IRuleRangeProperties && propertyName is nameof(IRuleRangeProperties.MinimumValueExpression) or nameof(IRuleRangeProperties.MaximumValueExpression))
                || (node is IRuleValueComparisonProperties && propertyName == nameof(IRuleValueComparisonProperties.RightOperandExpression));
        }
        const string CustomValueStart = "##";
        internal static string? GetCriteriaError(string text, Type? listViewObjectType, bool refusesCostlyCriteria, ITypeInfo? objectType) {
            CriteriaOperator? criteria;
            try {
                criteria = CriteriaOperator.Parse(text);
            }
            catch(CriteriaParserException e) {
                if(!text.Contains(CustomValueStart, StringComparison.Ordinal)) {
                    return ModelEditorTexts.FormatCriteriaDoesNotParse(e.Line + 1, e.Column + 1);
                }
                ModelEditorCriteriaLexer lexer = new ModelEditorCriteriaLexer(text);
                try {
                    CriteriaOperator[] parsed = CriteriaParser.Parse(lexer, out _);
                    if(parsed.Length > 1) {
                        return ModelEditorTexts.FormatCriteriaDoesNotParse(lexer.Line + 1, lexer.Col + 1);
                    }
                    criteria = parsed.Length == 1 ? parsed[0] : null;
                }
                catch(CriteriaParserException) {
                    return ModelEditorTexts.FormatCriteriaDoesNotParse(lexer.Line + 1, lexer.Col + 1);
                }
            }
            string? error = ModelEditorCriteriaLength.GetError(criteria);
            if(error == null && criteria is not null && refusesCostlyCriteria) {
                error = ModelEditorCriteriaLength.GetRefusal(ModelEditorCriteriaRunTimeRules.FindRefused(text, criteria, objectType));
            }
            if(error == null && criteria is not null && listViewObjectType != null) {
                ParameterList editable = new CriteriaWrapper(listViewObjectType, criteria).EditableParameters;
                if(editable.Count > 0) {
                    error = ModelEditorTexts.FormatCriteriaAsksForParameters(string.Join(", ", editable.Keys));
                }
            }
            return error;
        }
        static Type? GetListViewCriteriaObjectType(ModelNode node, string propertyName) {
            IModelListView? listView = node switch {
                IModelListView view when propertyName is nameof(IModelListView.Criteria) or nameof(IModelListView.Filter) => view,
                IModelListViewFilterItem when propertyName == nameof(IModelListViewFilterItem.Criteria) => FindListView(node),
                _ => null
            };
            return listView?.ModelClass?.TypeInfo?.Type;
        }
        static ITypeInfo? FindObjectType(ModelNode node) {
            for(ModelNode? current = node; current != null; current = current.Parent) {
                if(current is IModelObjectView { ModelClass: { } viewClass }) {
                    return viewClass.TypeInfo;
                }
                if(current is IModelClass modelClass) {
                    return modelClass.TypeInfo;
                }
            }
            return null;
        }
        static IModelListView? FindListView(ModelNode node) {
            for(ModelNode? parent = node.Parent; parent != null; parent = parent.Parent) {
                if(parent is IModelListView listView) {
                    return listView;
                }
            }
            return null;
        }
        #endregion

        #region custom members
        internal static string? GetMemberNameError(IModelClass? modelClass, string name) {
            string? owner = FindMemberOwner(modelClass, name);
            return owner != null ? ModelEditorTexts.FormatMemberOfTheClass(name, owner) : null;
        }
        internal static string? FindMemberOwner(IModelClass? modelClass, string name) {
            if(modelClass?.TypeInfo is not DevExpress.ExpressApp.DC.TypeInfo typeInfo || string.IsNullOrEmpty(name)) {
                return null;
            }
            int dot = name.IndexOf('.');
            XafMemberInfo? member = typeInfo.FindMember(dot >= 0 ? name[..dot] : name);
            return member != null && !member.IsCustom ? member.Owner.FullName : null;
        }
        #endregion

        #region texts that format themselves
        static string? GetAboutInfoError(IModelApplication application, string propertyName, string text) {
            string? named = null;
            if(propertyName == nameof(IModelApplication.Copyright)) {
                named = FindFormattedMember(text, nameof(IModelApplication.Copyright), nameof(IModelApplication.AboutInfoString));
            }
            else if(propertyName == nameof(IModelApplication.AboutInfoString)) {
                named = FindFormattedMember(text, nameof(IModelApplication.AboutInfoString));
                if(named == null && FindFormattedMember(text, nameof(IModelApplication.Copyright)) != null
                    && FindFormattedMember(application.Copyright, nameof(IModelApplication.Copyright), nameof(IModelApplication.AboutInfoString)) != null) {
                    named = nameof(IModelApplication.Copyright);
                }
            }
            else if(propertyName == nameof(IModelApplication.Title)) {
                named = FindFormattedMember(text, nameof(IModelApplication.Title));
            }
            return named != null ? ModelEditorTexts.FormatAboutInfoFormatsItself(propertyName, named) : null;
        }
        static string? FindFormattedMember(string? format, params string[] members) {
            foreach(string member in GetFormattedMembers(format)) {
                foreach(string name in members) {
                    if(string.Equals(member, name, StringComparison.OrdinalIgnoreCase)) {
                        return name;
                    }
                }
            }
            return null;
        }
        static IEnumerable<string> GetFormattedMembers(string? format) {
            if(string.IsNullOrEmpty(format)) {
                yield break;
            }
            for(int index = 0; index < format.Length; index++) {
                if(format[index] == '{' && index + 1 < format.Length && format[index + 1] == '{') {
                    index++;
                    continue;
                }
                if(format[index] != '{') {
                    continue;
                }
                int end = format.IndexOf('}', index + 1);
                if(end < 0) {
                    yield break;
                }
                string item = format.Substring(index + 1, end - index - 1);
                int colon = item.IndexOf(':');
                if(colon >= 0) {
                    string path = item[(colon + 1)..];
                    int formatStart = path.IndexOf(':');
                    if(formatStart >= 0) {
                        path = path[..formatStart];
                    }
                    int dot = path.IndexOf('.');
                    yield return (dot >= 0 ? path[..dot] : path).Trim();
                }
                index = end;
            }
        }
        #endregion
    }
}
