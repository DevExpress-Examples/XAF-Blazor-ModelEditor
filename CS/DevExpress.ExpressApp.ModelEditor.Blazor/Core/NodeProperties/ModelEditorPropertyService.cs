using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.ModelEditor.Internal;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed partial class ModelEditorPropertyService {
        static readonly ConcurrentDictionary<(Type, string), bool> hiddenProperties = new ConcurrentDictionary<(Type, string), bool>();
        static readonly ConcurrentDictionary<(Type, string), bool?> virtualTreeProperties = new ConcurrentDictionary<(Type, string), bool?>();
        readonly FastModelEditorHelper helper;
        readonly IModelEditorLookupProvider[] lookupProviders;

        public ModelEditorPropertyService(FastModelEditorHelper helper) {
            ArgumentNullException.ThrowIfNull(helper);
            this.helper = helper;
            lookupProviders = new IModelEditorLookupProvider[] {
                new DataSourceLookupProvider(),
                new NodeReferenceLookupProvider(),
                new PreferredLanguageLookupProvider(),
                new ConverterLookupProvider(),
                new EnumLookupProvider()
            };
        }

        public IList<ModelEditorPropertyInfo> GetProperties(ModelNode node, bool shownInVirtualTree = false) {
            List<ModelEditorPropertyInfo> result = new List<ModelEditorPropertyInfo>();
            if(node == null) {
                return result;
            }
            List<string> names = new List<string>();
            names.Add(node.KeyValueName);
            foreach(ModelValueInfo valueInfo in node.NodeInfo.ValuesInfo) {
                if(!names.Contains(valueInfo.Name)) {
                    names.Add(valueInfo.Name);
                }
            }
            foreach(string name in names) {
                if(IsPropertyVisible(node, name, shownInVirtualTree)) {
                    result.Add(GetProperty(node, name));
                }
            }
            return result;
        }
        public ModelEditorPropertyInfo GetProperty(ModelNode node, string name) {
            ArgumentNullException.ThrowIfNull(node);
            ArgumentException.ThrowIfNullOrEmpty(name);
            EditorAttribute editorAttribute = helper.GetPropertyAttribute<EditorAttribute>(node, name);
            CategoryAttribute categoryAttribute = helper.GetPropertyAttribute<CategoryAttribute>(node, name) ?? CategoryAttribute.Default;
            object? value = GetValue(node, name);
            bool hasLookup = HasLookup(node, name);
            bool listedById = IsListedById(node.NodeInfo.GetValueInfo(name)?.PropertyType);
            return new ModelEditorPropertyInfo(name) {
                PropertyType = GetPropertyType(node, name),
                Value = value,
                Text = hasLookup && value != null ? FormatItem(node, name, value, listedById) : FormatValue(node, name, value, listedById),
                Description = GetDescription(node, name),
                IsReadOnly = IsReadOnly(node, name),
                IsRequired = IsRequired(node, name),
                IsKey = IsKey(node, name),
                HasValueInEditedLayer = HasValueInEditedLayer(node, name),
                ReferencedNode = name == ModelValueNames.Id ? null : value as ModelNode,
                HasLookup = hasLookup,
                CanEditAsText = CanEditAsText(node, name),
                EditorTypeName = editorAttribute?.EditorTypeName,
                Category = categoryAttribute.Category,
                IsLocalizable = node.NodeInfo.GetValueInfo(name)?.IsLocalizable == true
            };
        }
        public bool IsPropertyVisible(ModelNode node, string propertyName) {
            return IsPropertyVisible(node, propertyName, false);
        }
        internal static bool IsIndexVisible(ModelNode node) {
            return node != null && IsIndexShownUnder(node.Parent) && !IsHiddenByNodeType(node, ModelValueNames.Index);
        }
        static bool IsIndexShownUnder(ModelNode? parent) {
            return parent is not (null or ModelApplicationBase);
        }
        public bool IsPropertyVisible(ModelNode node, string propertyName, bool shownInVirtualTree) {
            if(node == null) {
                return false;
            }
            if(string.IsNullOrEmpty(propertyName)) {
                return true;
            }
            if(propertyName is ModelValueNames.IsNewNode or ModelValueNames.IsRemovedNode) {
                return false;
            }
            bool result;
            if(propertyName == ModelValueNames.Index) {
                result = IsIndexShownUnder(node.Parent);
            }
            else {
                int dot = propertyName.IndexOf('.');
                if(dot >= 0) {
                    ModelNode? nextNode = node.GetValue(propertyName[..dot]) as ModelNode;
                    result = nextNode == null || IsPropertyVisible(nextNode, propertyName[(dot + 1)..]);
                }
                else if(node.GetValueInfo(propertyName) != null) {
                    BrowsableAttribute browsableAttribute = helper.GetPropertyAttribute<BrowsableAttribute>(node, propertyName);
                    result = browsableAttribute != null ? browsableAttribute.Browsable : helper.IsPropertyModelBrowsableVisible(node, propertyName);
                }
                else {
                    result = node.KeyValueName == propertyName;
                }
            }
            if(result && IsHiddenByNodeType(node, propertyName)) {
                result = false;
            }
            if(shownInVirtualTree) {
                result = GetVisibilityInVirtualTree(node, propertyName) ?? result;
            }
            return result;
        }
        static bool? GetVisibilityInVirtualTree(ModelNode node, string propertyName) {
            return virtualTreeProperties.GetOrAdd((node.GetType(), propertyName), static (key, valueNode) => {
                if(valueNode.GetValueInfo(key.Item2) == null) {
                    return null;
                }
                ModelVirtualTreeDisplayPropertiesAttribute[] attributes = ModelEditorAttributes<ModelVirtualTreeDisplayPropertiesAttribute>.Of(key.Item1);
                if(attributes.Length == 0) {
                    return null;
                }
                foreach(ModelVirtualTreeDisplayPropertiesAttribute attribute in attributes) {
                    if(attribute.All || (attribute.DisplayProperties != null && Array.IndexOf(attribute.DisplayProperties, key.Item2) >= 0)) {
                        return true;
                    }
                }
                return false;
            }, node);
        }
        static bool IsHiddenByNodeType(ModelNode node, string propertyName) {
            return hiddenProperties.GetOrAdd((node.GetType(), propertyName), static (key, valueNode) => {
                if(valueNode.GetValueInfo(key.Item2) == null) {
                    return false;
                }
                foreach(ModelHidePropertiesAttribute attribute in ModelEditorAttributes<ModelHidePropertiesAttribute>.Of(key.Item1)) {
                    if(attribute.HideProperties != null && Array.IndexOf(attribute.HideProperties, key.Item2) >= 0) {
                        return true;
                    }
                }
                return false;
            }, node);
        }
        public bool IsReadOnly(ModelNode node, string propertyName) {
            if(node == null || string.IsNullOrEmpty(propertyName)) {
                return false;
            }
            bool result;
            if(node.NodeInfo.IsKeyPropertyName(propertyName)) {
                result = !node.IsNewValueModified || !ModelEditorBridge.IsInOneLayer(node);
            }
            else {
                result = IsReadOnlyAllowEdit(node, propertyName);
            }
            return result || helper.IsReadOnly(node, propertyName);
        }
        static bool IsReadOnlyAllowEdit(ModelNode node, string propertyName) {
            if(propertyName != "AllowEdit") {
                return false;
            }
            IMemberInfo? memberInfo = null;
            if(node is IModelMember member) {
                memberInfo = member.MemberInfo;
            }
            else if(node is IModelMemberViewItem viewItem && viewItem.ModelMember != null) {
                memberInfo = viewItem.ModelMember.MemberInfo;
            }
            return memberInfo != null && memberInfo.IsReadOnly && SimpleTypes.IsSimpleType(memberInfo.MemberType);
        }
        public bool IsRequired(ModelNode node, string propertyName) {
            if(node == null || string.IsNullOrEmpty(propertyName)) {
                return false;
            }
            return helper.IsRequired(node, propertyName);
        }
        public bool IsKey(ModelNode node, string propertyName) {
            return node != null && !string.IsNullOrEmpty(propertyName) && node.NodeInfo.IsKeyPropertyName(propertyName);
        }
        public bool HasValueInEditedLayer(ModelNode node, string propertyName) {
            return node != null && !string.IsNullOrEmpty(propertyName) && node.IsValueModified(propertyName);
        }
        public object? GetValue(ModelNode node, string propertyName) {
            ArgumentNullException.ThrowIfNull(node);
            ArgumentException.ThrowIfNullOrEmpty(propertyName);
            return propertyName == ModelValueNames.Id ? node.Id : node.GetValue(propertyName);
        }
        public Type? GetPropertyType(ModelNode node, string propertyName) {
            Type? result = ModelEditorHelper.GetPropertyType(node, propertyName);
            if(result == null && IsKey(node, propertyName)) {
                result = typeof(string);
            }
            return result;
        }
        public string GetDescription(ModelNode node, string propertyName) {
            return helper.GetPropertyDescription(node, propertyName);
        }
        public string GetNodeDescription(ModelNode node) {
            return helper.GetNodeDescription(node);
        }

        #region text
        string? FormatValue(ModelNode node, string propertyName, object? value, bool listedById) {
            if(value == null) {
                return string.Empty;
            }
            if(value is string text) {
                return text;
            }
            if(value is ModelNode valueNode) {
                return listedById ? valueNode.Id : helper.GetModelNodeDisplayValue(valueNode);
            }
            TypeConverter? declared = node.GetValueInfo(propertyName)?.TypeConverter;
            if(declared != null) {
                return declared.ConvertToInvariantString(value);
            }
            if(value is Type type) {
                return type.FullName;
            }
            if(value is Enum) {
                return value.ToString();
            }
            return TypeDescriptor.GetConverter(value.GetType()).ConvertToInvariantString(value);
        }
        public bool CanEditAsText(ModelNode node, string propertyName) {
            if(node == null || string.IsNullOrEmpty(propertyName)) {
                return false;
            }
            Type propertyType = GetPropertyType(node, propertyName) ?? typeof(string);
            Type type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
            return type == typeof(string) || node.GetValueInfo(propertyName)?.TypeConverter != null || TypeDescriptor.GetConverter(type).CanConvertFrom(typeof(string));
        }
        static TypeConverter GetTextConverter(ModelNode node, string propertyName, Type type) {
            return node.GetValueInfo(propertyName)?.TypeConverter ?? TypeDescriptor.GetConverter(type);
        }
        public bool TryParseValue(ModelNode node, string propertyName, string? text, out object? value, out string? error) {
            ArgumentNullException.ThrowIfNull(node);
            value = null;
            error = null;
            Type propertyType = GetPropertyType(node, propertyName) ?? typeof(string);
            Type type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
            if(type == typeof(string)) {
                value = text;
                return true;
            }
            if(string.IsNullOrEmpty(text) && (!type.IsValueType || type != propertyType)) {
                return true;
            }
            TypeConverter converter = GetTextConverter(node, propertyName, type);
            if(type == typeof(Type) && TakesListedTypesOnly(converter, node, propertyName)) {
                value = FindListedType(converter, node, text);
                error = value == null ? ModelEditorTexts.FormatTypeNotListed(text) : null;
                return value != null;
            }
            try {
                value = converter.ConvertFromInvariantString(text ?? string.Empty);
                return value != null || string.IsNullOrEmpty(text);
            }
            catch(Exception e) when(e is ArgumentException or FormatException or NotSupportedException or OverflowException) {
                return false;
            }
        }
        #endregion

        #region calculated values
        public ModelNode? GetCalculatedSource(ModelNode node, string propertyName, out string sourcePropertyName) {
            sourcePropertyName = string.Empty;
            if(node == null || string.IsNullOrEmpty(propertyName)) {
                return null;
            }
            ModelNode? result = null;
            string? sourceNodePropertyName = null;
            ModelValueCalculatorAttribute calculator = helper.GetPropertyAttribute<ModelValueCalculatorAttribute>(node, propertyName);
            LinkVisibilityCalculatorAttribute linkCalculator = helper.GetPropertyAttribute<LinkVisibilityCalculatorAttribute>(node, propertyName);
            if(calculator != null) {
                if(!string.IsNullOrEmpty(calculator.LinkValue)) {
                    sourcePropertyName = calculator.LinkValue;
                    result = node;
                }
                if(!string.IsNullOrEmpty(calculator.NodeName)) {
                    sourceNodePropertyName = calculator.NodeName;
                }
                if(!string.IsNullOrEmpty(calculator.PropertyName)) {
                    sourcePropertyName = calculator.PropertyName;
                }
            }
            else if(linkCalculator != null) {
                ITypeInfo nodeTypeInfo = FindTypeInfo(node);
                IMemberInfo suitable = nodeTypeInfo.FindMember(linkCalculator.SuitableCheckPropertyName);
                if(suitable != null && suitable.GetValue(node) is bool isSuitable && isSuitable) {
                    sourcePropertyName = linkCalculator.PropertyName;
                    result = nodeTypeInfo.FindMember(linkCalculator.NodeName)?.GetValue(node) as ModelNode;
                }
            }
            else {
                sourceNodePropertyName = node.NodeInfo.GetSourceNodePath(propertyName);
                if(!string.IsNullOrEmpty(sourceNodePropertyName)) {
                    sourcePropertyName = propertyName;
                }
            }
            if(result == null && !string.IsNullOrEmpty(sourcePropertyName)) {
                IMemberInfo? source = FindTypeInfo(node)?.FindMember(sourceNodePropertyName);
                if(source != null) {
                    result = source.GetValue(node) as ModelNode;
                }
            }
            if(result == null) {
                sourcePropertyName = string.Empty;
            }
            return result;
        }
        static ITypeInfo FindTypeInfo(ModelNode node) {
            return node.CreatorInstance.TypesInfo.FindTypeInfo(node.GetType());
        }
        #endregion

        #region member paths
        public Type? GetMemberPathClass(ModelNode node, string propertyName) {
            Type? type = GetMemberPathType(node, propertyName);
            ITypeInfo? typeInfo = type != null ? node.CreatorInstance.TypesInfo.FindTypeInfo(type) : null;
            return typeInfo != null && (typeInfo.IsDomainComponent || typeInfo.IsPersistent) ? type : null;
        }
        static Type? GetMemberPathType(ModelNode node, string propertyName) {
            if(node == null) {
                return null;
            }
            switch(propertyName) {
                case "PropertyName":
                    IModelObjectView? view = node is IModelMemberViewItem viewItem ? viewItem.ParentView as IModelObjectView
                        : node is IModelSortProperty && node.Parent is IModelSorting ? node.Parent.Parent as IModelObjectView
                        : null;
                    return view?.ModelClass?.TypeInfo?.Type;
                case "LookupProperty":
                    if(node is IModelMemberViewItem lookupItem && lookupItem.ParentView is IModelObjectView lookupView
                        && !string.IsNullOrEmpty(lookupItem.PropertyName)) {
                        IMemberInfo? lookupMember = lookupView.ModelClass?.TypeInfo?.FindMember(lookupItem.PropertyName);
                        return (lookupMember?.IsList == true ? lookupMember.ListElementTypeInfo : lookupMember?.MemberTypeInfo)?.Type;
                    }
                    return null;
                case "TargetPropertyName":
                    return node.NodeInfo.GetValueInfo("TargetType") != null ? node.GetValue<Type>("TargetType") : null;
                default:
                    return null;
            }
        }
        public IList<ModelEditorMember> GetMembers(ModelNode node, Type type) {
            List<ModelEditorMember> result = new List<ModelEditorMember>();
            ITypeInfo? typeInfo = node != null && type != null ? node.CreatorInstance.TypesInfo.FindTypeInfo(type) : null;
            if(typeInfo == null) {
                return result;
            }
            foreach(IMemberInfo member in typeInfo.Members) {
                if(member.IsPublic && member.IsVisible) {
                    result.Add(new ModelEditorMember(member.Name, member.MemberType, CanExpand(member)));
                }
            }
            result.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase));
            return result;
        }
        static bool CanExpand(IMemberInfo member) {
            ITypeInfo memberTypeInfo = member.MemberTypeInfo;
            return !member.IsList && memberTypeInfo != null && (memberTypeInfo.IsDomainComponent || memberTypeInfo.IsPersistent)
                && memberTypeInfo.Members.Any(m => m.IsPublic && m.IsVisible);
        }
        #endregion

        #region criteria
        public Type? GetCriteriaObjectType(ModelNode node, string propertyName) {
            if(node == null || string.IsNullOrEmpty(propertyName)) {
                return null;
            }
            CriteriaOptionsAttribute options = helper.GetPropertyAttribute<CriteriaOptionsAttribute>(node, propertyName);
            if(string.IsNullOrEmpty(options?.ObjectTypeMemberName)) {
                return null;
            }
            if(!ModelEditorWinFormsEditors.Is(helper.GetPropertyAttribute<EditorAttribute>(node, propertyName)?.EditorTypeName, ModelEditorWinFormsEditors.Criteria)) {
                return null;
            }
            ITypesInfo typesInfo = node.CreatorInstance.TypesInfo;
            foreach(string path in options.ObjectTypeMemberName.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
                object value = ModelNodePersistentPathHelper.FindValueByPath(node, path);
                ITypeInfo? typeInfo = value switch {
                    ITypeInfo info => info,
                    Type type => typesInfo.FindTypeInfo(type),
                    string typeName => typesInfo.FindTypeInfo(typeName),
                    IMemberInfo member => member.IsList ? member.ListElementTypeInfo : member.MemberTypeInfo,
                    _ => null
                };
                Type? result = typeInfo?.Type;
                if(result != null && (result.IsEnum || (!result.IsPrimitive && result != typeof(string) && !result.IsValueType))) {
                    return result;
                }
            }
            return null;
        }
        #endregion
    }
}
