using System;
using System.Collections.Generic;
using System.ComponentModel;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Services.Localization.Internal;
using DevExpress.Persistent.Validation;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorValidator : IModelEditorNodeValidator, IDisposable {
        readonly FastModelEditorHelper helper;
        readonly NonPersistentObjectSpace objectSpace;
        readonly Dictionary<Type, IRule[]> declaredRules = new Dictionary<Type, IRule[]>();

        public ModelEditorValidator(FastModelEditorHelper? helper) : this(null, helper) { }
        public ModelEditorValidator(IServiceProvider? serviceProvider, FastModelEditorHelper? helper) {
            this.helper = helper ?? new FastModelEditorHelper();
            objectSpace = new NonPersistentObjectSpace(serviceProvider, XafTypesInfo.Instance);
        }

        IRule[] GetDeclaredRules(ModelNode node) {
            Type nodeType = node.GetType();
            if(!declaredRules.TryGetValue(nodeType, out IRule[]? result)) {
                RuleSet ruleSet = new RuleSet(CaptionHelperProvider.Default);
                ITypeInfo nodeTypeInfo = node.CreatorInstance.TypesInfo.FindTypeInfo(nodeType);
                ruleSet.RegisterRules(nodeTypeInfo);
                foreach(ITypeInfo item in nodeTypeInfo.ImplementedInterfaces) {
                    ruleSet.RegisterRules(item);
                }
                List<IRule> rules = new List<IRule>(ruleSet.RegisteredRules);
                foreach(RuleBaseAttribute attribute in ModelEditorRules.CreateFor(nodeType)) {
                    IRule rule = ((IRuleBaseAttribute)attribute).CreateRule(ruleSet);
                    if(!rules.Exists(item => item.Id == rule.Id)) {
                        rules.Add(rule);
                    }
                }
                result = rules.ToArray();
                declaredRules.Add(nodeType, result);
            }
            return result;
        }
        RuleSet CreateRuleSet(ModelNode node) {
            RuleSet result = new RuleSet(CaptionHelperProvider.Default) { EnableDelayedRuleRegistration = false };
            result.RegisteredRules.AddRange(GetDeclaredRules(node));
            ITypeInfo nodeTypeInfo = node.CreatorInstance.TypesInfo.FindTypeInfo(node.GetType());
            foreach(ITypeInfo item in nodeTypeInfo.ImplementedInterfaces) {
                KeyPropertyAttribute keyProperty = item.FindAttribute<KeyPropertyAttribute>();
                string keyPropertyName = keyProperty != null ? keyProperty.KeyPropertyName : string.Empty;
                foreach(IMemberInfo memberInfo in item.OwnMembers) {
                    if(helper.IsRequired(node, memberInfo.Name) || memberInfo.Name == keyPropertyName) {
                        result.RegisteredRules.Add(new RuleRequiredField(memberInfo.Name, memberInfo, DefaultContexts.Save));
                    }
                }
            }
            for(int index = result.RegisteredRules.Count - 1; index >= 0; index--) {
                IRule rule = result.RegisteredRules[index];
                foreach(string property in rule.UsedProperties) {
                    if(!helper.IsPropertyModelBrowsableVisible(node, property)) {
                        result.RegisteredRules.RemoveAt(index);
                        break;
                    }
                }
            }
            return result;
        }
        internal RuleSetValidationResult? ValidateNode(ModelNode? node) {
            if(node != null && (node.HasModification || node.IsNewNode)) {
                return CreateRuleSet(node).ValidateTarget(objectSpace, node, DefaultContexts.Save);
            }
            return null;
        }
        public ModelEditorValidationResult Validate(ModelNode node) {
            RuleSetValidationResult? result = ValidateNode(node);
            if(result == null) {
                return ModelEditorValidationResult.NotValidated;
            }
            if(result.State != ValidationState.Invalid) {
                return ModelEditorValidationResult.Valid;
            }
            List<ModelEditorValidationMessage> messages = new List<ModelEditorValidationMessage>();
            foreach(RuleSetValidationResultItem item in result.Results) {
                if(item.State != ValidationState.Invalid) {
                    continue;
                }
                if(item is RuleSetValidationResultItemAggregate && item.Rule.Properties is IRuleCollectionPropertyProperties collectionRule) {
                    messages.Add(new ModelEditorValidationMessage(collectionRule.TargetCollectionPropertyName, item.ErrorMessage));
                }
                else if(item.Rule.UsedProperties.Count == 0) {
                    messages.Add(new ModelEditorValidationMessage(string.Empty, item.ErrorMessage));
                }
                else {
                    foreach(string propertyName in item.Rule.UsedProperties) {
                        messages.Add(new ModelEditorValidationMessage(propertyName, item.ErrorMessage));
                    }
                }
            }
            return ModelEditorValidationResult.Invalid(messages);
        }
        public void Dispose() {
            objectSpace.Dispose();
        }
    }
}
