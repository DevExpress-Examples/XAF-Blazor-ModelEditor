using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.Model;
using DevExpress.Persistent.Validation;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorRules {
        static readonly (Type Target, string Id, Func<string, RuleBaseAttribute> Create)[] rules = {
            (typeof(IModelActionContainerViewItem), "IsActionContainerViewItemContainsActionContainer", id => new RuleCriteriaAttribute(id, DefaultContexts.Save, "ActionContainer is not null") {
                UsedProperties = "ActionContainer",
                SkipNullOrEmptyValues = false
            }),
            (typeof(IModelListView), "SupportsDataAccessMode", id => new RuleCriteriaAttribute(id, DefaultContexts.Save, "SupportsDataAccessMode([EditorType], [DataAccessMode])") {
                UsedProperties = "DataAccessMode, EditorType",
                CustomMessageTemplate = "The selected combination of the EditorType and DataAccessMode values is not supported. Please change one of these values to proceed."
            }),
            (typeof(IModelMemberViewItem), "IsViewValidForPropertyEditor", id => new RuleCriteriaAttribute(id, DefaultContexts.Save, "IsViewValidForPropertyEditor(This)") {
                UsedProperties = "PropertyEditorType, View",
                CustomMessageTemplate = "The selected combination of the PropertyEditorType and View values is not supported. Please change one of these values to proceed."
            }),
            (typeof(IRuleRangeProperties), "IsMinValueAndMaxValueSet", id => new RuleCriteriaAttribute(id, DefaultContexts.Save, "(Not IsNullOrEmpty([MinimumValue]) or Not IsNullOrEmpty([MinimumValueExpression])) and (Not IsNullOrEmpty([MaximumValue]) or Not IsNullOrEmpty([MaximumValueExpression]))") {
                SkipNullOrEmptyValues = false,
                UsedProperties = "MinimumValue, MaximumValue",
                CustomMessageTemplate = "Please specify either the MinimumValue or MinimumValueExpression option in combination with either the MaximumValue or MaximumValueExpression option."
            }),
        };
        internal static IEnumerable<RuleBaseAttribute> CreateFor(Type nodeType) {
            foreach((Type Target, string Id, Func<string, RuleBaseAttribute> Create) rule in rules) {
                if(rule.Target.IsAssignableFrom(nodeType)) {
                    RuleBaseAttribute attribute = rule.Create(rule.Id);
                    ((IRuleBaseAttribute)attribute).DeclaringClass = rule.Target;
                    yield return attribute;
                }
            }
        }
    }
}
