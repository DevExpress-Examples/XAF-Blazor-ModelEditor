using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.Data.Filtering.Helpers;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.DomainLogics;
using DevExpress.ExpressApp.Utils;
using DevExpress.Persistent.Base;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    public sealed partial class ModelEditorPropertyService {
        internal const string PreferredLanguagePropertyName = "PreferredLanguage";

        public bool HasLookup(ModelNode node, string propertyName) {
            return FindLookupProvider(node, propertyName, out _) != null;
        }
        public ModelEditorLookup? GetLookup(ModelNode node, string propertyName) {
            IModelEditorLookupProvider? provider = FindLookupProvider(node, propertyName, out ModelValueInfo? valueInfo);
            return provider?.GetLookup(this, node, propertyName, valueInfo);
        }
        IModelEditorLookupProvider? FindLookupProvider(ModelNode node, string propertyName, out ModelValueInfo? valueInfo) {
            valueInfo = null;
            if(node == null || string.IsNullOrEmpty(propertyName)) {
                return null;
            }
            valueInfo = node.NodeInfo.GetValueInfo(propertyName);
            foreach(IModelEditorLookupProvider provider in lookupProviders) {
                if(provider.Applies(node, propertyName, valueInfo)) {
                    return provider;
                }
            }
            return null;
        }
        static bool IsListedById(Type? propertyType) {
            return propertyType != null && typeof(IModelClass).IsAssignableFrom(propertyType);
        }
        string? FormatItem(ModelNode node, string propertyName, object item, bool listedById) {
            return item is Enum ? item.ToString() : FormatValue(node, propertyName, item, listedById);
        }
        ModelEditorLookup CreateLookup(ModelNode node, string propertyName, IReadOnlyList<object> items, bool hasNoneEntry, bool listedById) {
            return new ModelEditorLookup(items, hasNoneEntry, item => FormatItem(node, propertyName, item, listedById));
        }
        static List<string> GetPreferredLanguageNames(IModelApplication application) {
            List<string> result = ModelEditorHelper.GetAspectNames((ModelApplicationBase)application);
            result.Insert(1, CaptionHelper.UserLanguage);
            return result;
        }

        interface IModelEditorLookupProvider {
            bool Applies(ModelNode node, string propertyName, ModelValueInfo? valueInfo);
            ModelEditorLookup? GetLookup(ModelEditorPropertyService owner, ModelNode node, string propertyName, ModelValueInfo? valueInfo);
        }
        sealed class DataSourceLookupProvider : IModelEditorLookupProvider {
            public bool Applies(ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                return valueInfo != null && !string.IsNullOrEmpty(valueInfo.PersistentPath);
            }
            public ModelEditorLookup? GetLookup(ModelEditorPropertyService owner, ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                IEnumerable? source = GetDataSource(node, valueInfo!.PersistentPath, out Type? elementType);
                if(source == null) {
                    return null;
                }
                List<object> items = owner.OrderCandidates(owner.FilterCandidates(source, node, propertyName, elementType), node, source is ModelNode);
                return owner.CreateLookup(node, propertyName, items, !owner.IsRequired(node, propertyName), IsListedById(valueInfo.PropertyType));
            }
        }
        sealed class NodeReferenceLookupProvider : IModelEditorLookupProvider {
            public bool Applies(ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                return valueInfo != null && string.IsNullOrEmpty(valueInfo.PersistentPath) && typeof(IModelNode).IsAssignableFrom(valueInfo.PropertyType)
                    && node.GetValue(propertyName) != null;
            }
            public ModelEditorLookup? GetLookup(ModelEditorPropertyService owner, ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                return owner.CreateLookup(node, propertyName, new List<object> { node.GetValue(propertyName) }, false, IsListedById(valueInfo!.PropertyType));
            }
        }
        sealed class PreferredLanguageLookupProvider : IModelEditorLookupProvider {
            public bool Applies(ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                return propertyName == PreferredLanguagePropertyName;
            }
            public ModelEditorLookup? GetLookup(ModelEditorPropertyService owner, ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                return owner.CreateLookup(node, propertyName, GetPreferredLanguageNames(node.Application), false, false);
            }
        }
        static bool IsCustomMemberType(ModelNode node, string propertyName) {
            return node is IModelMember { IsCustom: true } && propertyName == nameof(IModelMember.Type);
        }
        static bool TakesListedTypesOnly(TypeConverter converter, ModelNode node, string propertyName) {
            return IsCustomMemberType(node, propertyName) && converter.GetStandardValuesSupported(new NodeTypeDescriptorContext(node));
        }
        static Type? FindListedType(TypeConverter converter, ModelNode node, string? text) {
            NodeTypeDescriptorContext context = new NodeTypeDescriptorContext(node);
            TypeConverter.StandardValuesCollection? values = converter.GetStandardValues(context);
            if(values == null || string.IsNullOrEmpty(text)) {
                return null;
            }
            foreach(object value in values) {
                if(value is Type type && string.Equals(converter.ConvertToInvariantString(context, type), text, StringComparison.Ordinal)) {
                    return type;
                }
            }
            return null;
        }
        sealed class ConverterLookupProvider : IModelEditorLookupProvider {
            static readonly ConcurrentDictionary<Type, bool> failedConverters = new ConcurrentDictionary<Type, bool>();
            public bool Applies(ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                TypeConverter? converter = valueInfo?.TypeConverter;
                if(converter == null) {
                    return false;
                }
                try {
                    NodeTypeDescriptorContext context = new NodeTypeDescriptorContext(node);
                    return converter.GetStandardValuesSupported(context)
                        && (converter.GetStandardValuesExclusive(context) || IsCustomMemberType(node, propertyName));
                }
                catch(Exception e) {
                    if(failedConverters.TryAdd(converter.GetType(), true)) {
                        Tracing.Tracer.LogError(e);
                    }
                    return false;
                }
            }
            public ModelEditorLookup? GetLookup(ModelEditorPropertyService owner, ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                List<object> items = new List<object>();
                TypeConverter.StandardValuesCollection? values = valueInfo!.TypeConverter.GetStandardValues(new NodeTypeDescriptorContext(node));
                if(values != null) {
                    foreach(object value in values) {
                        items.Add(value);
                    }
                }
                bool nullable = !valueInfo.PropertyType.IsValueType || Nullable.GetUnderlyingType(valueInfo.PropertyType) != null;
                return owner.CreateLookup(node, propertyName, items, nullable && !owner.IsRequired(node, propertyName), false);
            }
        }
        sealed class NodeTypeDescriptorContext : ITypeDescriptorContext {
            public NodeTypeDescriptorContext(ModelNode node) {
                Instance = node;
            }
            public object Instance { get; }
            public IContainer? Container { get { return null; } }
            public PropertyDescriptor? PropertyDescriptor { get { return null; } }
            public object? GetService(Type serviceType) {
                return null;
            }
            public bool OnComponentChanging() {
                return false;
            }
            public void OnComponentChanged() {
            }
        }
        sealed class EnumLookupProvider : IModelEditorLookupProvider {
            public bool Applies(ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                Type? type = GetEnumType(valueInfo);
                return type != null && !type.IsDefined(typeof(FlagsAttribute), false);
            }
            public ModelEditorLookup? GetLookup(ModelEditorPropertyService owner, ModelNode node, string propertyName, ModelValueInfo? valueInfo) {
                Type type = GetEnumType(valueInfo)!;
                List<object> items = new List<object>();
                foreach(object value in Enum.GetValues(type)) {
                    items.Add(value);
                }
                return owner.CreateLookup(node, propertyName, items, Nullable.GetUnderlyingType(valueInfo!.PropertyType) != null, false);
            }
            static Type? GetEnumType(ModelValueInfo? valueInfo) {
                if(valueInfo == null || valueInfo.PropertyType == null) {
                    return null;
                }
                Type type = Nullable.GetUnderlyingType(valueInfo.PropertyType) ?? valueInfo.PropertyType;
                return type.IsEnum ? type : null;
            }
        }
        static IEnumerable? GetDataSource(ModelNode node, string persistentPath, out Type? elementType) {
            elementType = null;
            if(persistentPath == "this") {
                return node as IEnumerable;
            }
            int dot = persistentPath.LastIndexOf('.');
            ModelNode? dataSourceNode = node;
            string dataSourcePropertyName = persistentPath;
            if(dot >= 0) {
                dataSourceNode = ModelNodePersistentPathHelper.FindValueByPath(node, persistentPath[..dot]) as ModelNode;
                dataSourcePropertyName = persistentPath[(dot + 1)..];
            }
            if(dataSourceNode == null) {
                return null;
            }
            IMemberInfo memberInfo = FindTypeInfo(dataSourceNode).FindMember(dataSourcePropertyName);
            if(memberInfo == null || !memberInfo.IsList) {
                return null;
            }
            elementType = memberInfo.ListElementType;
            return memberInfo.GetValue(dataSourceNode) as IEnumerable;
        }
        List<object> OrderCandidates(List<object> items, ModelNode node, bool sortByDisplayValue) {
            if(items.Count == 0) {
                return items;
            }
            if(sortByDisplayValue) {
                string[] texts = new string[items.Count];
                int[] order = new int[items.Count];
                for(int i = 0; i < items.Count; i++) {
                    texts[i] = helper.GetModelNodeDisplayValue((ModelNode)items[i]);
                    order[i] = i;
                }
                Array.Sort(order, (left, right) => {
                    int result = Comparer<string>.Default.Compare(texts[left], texts[right]);
                    return result != 0 ? result : left.CompareTo(right);
                });
                List<object> ordered = new List<object>(items.Count);
                foreach(int i in order) {
                    ordered.Add(items[i]);
                }
                items = ordered;
            }
            if(node is IModelClass or IModelListView && items[0] is IModelObjectView) {
                IModelClass currentClass = node is IModelClass modelClass ? modelClass : ((IModelListView)node).ModelClass;
                if(currentClass != null) {
                    List<IModelView> views = new List<IModelView>();
                    foreach(object item in items) {
                        views.Add((IModelView)item);
                    }
                    items = new List<object>(ViewNamesCalculator.SortByInheritanceHierarchy(views, currentClass));
                }
            }
            return items;
        }
        List<object> FilterCandidates(IEnumerable source, ModelNode node, string propertyName, Type? elementType) {
            ExpressionEvaluator? evaluator = null;
            DataSourceCriteriaAttribute criteriaAttribute = helper.GetPropertyAttribute<DataSourceCriteriaAttribute>(node, propertyName);
            if(criteriaAttribute != null && elementType != null) {
                CriteriaWrapper criteriaWrapper = new CriteriaWrapper(criteriaAttribute.DataSourceCriteria, node);
                criteriaWrapper.UpdateParametersValues(node);
                evaluator = new ExpressionEvaluator(new EvaluatorContextDescriptorDefault(elementType), criteriaWrapper.CriteriaOperator, false, null);
            }
            IMemberInfo propertyMemberInfo = FindTypeInfo(node).FindMember(propertyName);
            List<object> items = new List<object>();
            foreach(object candidate in source) {
                if(propertyMemberInfo == null || propertyMemberInfo.MemberType.IsInstanceOfType(candidate)) {
                    if(evaluator == null || evaluator.Fit(candidate)) {
                        items.Add(candidate);
                    }
                }
            }
            return items;
        }
    }
}
