using System;
using System.Collections.Generic;
using DevExpress.Data.Filtering;
using DevExpress.Data.Filtering.Helpers;
using DevExpress.ExpressApp.DC;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorCriteriaRunTimeRules {
        internal const int MaxTextLength = 4096;
        internal const int MaxParts = 256;
        internal const int MaxTextConstantsLength = 2048;
        internal const int MaxLikePercentRuns = 2;
        internal static CriteriaOperator? FindRefused(string text, CriteriaOperator criteria, ITypeInfo? objectType) {
            List<CriteriaOperator> parts = new List<CriteriaOperator>();
            Stack<CriteriaOperator> pending = new Stack<CriteriaOperator>();
            pending.Push(criteria);
            long textConstantsLength = 0;
            while(pending.Count > 0) {
                CriteriaOperator current = pending.Pop();
                parts.Add(current);
                if(current is OperandValue { Value: string constant } && current is not OperandParameter) {
                    textConstantsLength += constant.Length;
                }
                foreach(CriteriaOperator? operand in ModelEditorCriteriaLength.GetOperands(current)) {
                    if(operand is not null) {
                        pending.Push(operand);
                    }
                }
            }
            if(text.Length > MaxTextLength || parts.Count > MaxParts || textConstantsLength > MaxTextConstantsLength) {
                return criteria;
            }
            foreach(CriteriaOperator part in parts) {
                if(IsCostlyLike(part) || IsReplaceWithBuiltSearchOrReplacement(part)) {
                    return part;
                }
            }
            return FindSumOrAvgOfText(criteria, objectType as TypeInfo);
        }
        static bool IsConstant(CriteriaOperator? operand) {
            return operand is OperandValue && operand is not OperandParameter;
        }
        static bool IsCostlyLike(CriteriaOperator part) {
            if(part is not FunctionOperator { OperatorType: FunctionOperatorType.Custom or FunctionOperatorType.CustomNonDeterministic } function
                || function.Operands.Count == 0 || function.Operands[0] is not OperandValue { Value: string name }
                || CriteriaOperator.GetCustomFunction(name) is not LikeCustomFunction) {
                return false;
            }
            return function.Operands.Count != 3 || !IsConstant(function.Operands[2]) || function.Operands[2] is not OperandValue { Value: string pattern }
                || CountPercentRuns(pattern) > MaxLikePercentRuns;
        }
        static int CountPercentRuns(string pattern) {
            int result = 0;
            for(int index = 0; index < pattern.Length; index++) {
                if(pattern[index] == '%' && (index == 0 || pattern[index - 1] != '%')) {
                    result++;
                }
            }
            return result;
        }
        static bool IsReplaceWithBuiltSearchOrReplacement(CriteriaOperator part) {
            return part is FunctionOperator { OperatorType: FunctionOperatorType.Replace } replace
                && (replace.Operands.Count != 3 || !IsConstant(replace.Operands[1]) || !IsConstant(replace.Operands[2]));
        }
        static CriteriaOperator? FindSumOrAvgOfText(CriteriaOperator criteria, TypeInfo? objectType) {
            Stack<KeyValuePair<CriteriaOperator, TypeScope>> pending = new Stack<KeyValuePair<CriteriaOperator, TypeScope>>();
            pending.Push(new KeyValuePair<CriteriaOperator, TypeScope>(criteria, new TypeScope(objectType, null)));
            while(pending.Count > 0) {
                (CriteriaOperator current, TypeScope scope) = pending.Pop();
                List<CriteriaOperator?> operands;
                TypeScope operandsScope = scope;
                if(current is ICustomAggregateOperand aggregate) {
                    operandsScope = GetElementScope(current, scope);
                    if(aggregate.AggregateType is Aggregate.Sum or Aggregate.Avg && ResultIsText(aggregate.AggregatedExpression, operandsScope)) {
                        return current;
                    }
                    operands = new List<CriteriaOperator?> { aggregate.Condition, aggregate.AggregatedExpression };
                    operands.AddRange(aggregate.CustomAggregateOperands);
                }
                else {
                    operands = ModelEditorCriteriaLength.GetOperands(current);
                }
                foreach(CriteriaOperator? operand in operands) {
                    if(operand is not null) {
                        pending.Push(new KeyValuePair<CriteriaOperator, TypeScope>(operand, operandsScope));
                    }
                }
            }
            return null;
        }
        static bool ResultIsText(CriteriaOperator? expression, TypeScope scope) {
            switch(expression) {
                case OperandParameter:
                    return false;
                case OperandValue constant:
                    return constant.Value is string;
                case OperandProperty property:
                    return FindMember(scope, property.PropertyName)?.MemberType == typeof(string);
                case FunctionOperator { OperatorType: FunctionOperatorType.Concat or FunctionOperatorType.Insert or FunctionOperatorType.PadLeft or FunctionOperatorType.PadRight
                    or FunctionOperatorType.Replace or FunctionOperatorType.Substring or FunctionOperatorType.Upper or FunctionOperatorType.Lower or FunctionOperatorType.Trim
                    or FunctionOperatorType.Reverse or FunctionOperatorType.Remove or FunctionOperatorType.ToStr or FunctionOperatorType.Char }:
                    return true;
                case FunctionOperator { OperatorType: FunctionOperatorType.Iif } iif:
                    for(int index = 1; index < iif.Operands.Count; index += 2) {
                        if(ResultIsText(iif.Operands[index], scope)) {
                            return true;
                        }
                    }
                    return iif.Operands.Count > 0 && ResultIsText(iif.Operands[^1], scope);
                case FunctionOperator { OperatorType: FunctionOperatorType.IsNull or FunctionOperatorType.Min or FunctionOperatorType.Max } function when function.Operands.Count > 1:
                    foreach(CriteriaOperator operand in function.Operands) {
                        if(ResultIsText(operand, scope)) {
                            return true;
                        }
                    }
                    return false;
                case BinaryOperator { OperatorType: BinaryOperatorType.Plus } plus:
                    return ResultIsText(plus.LeftOperand, scope) || ResultIsText(plus.RightOperand, scope);
                case ICustomAggregateOperand { AggregateType: Aggregate.Min or Aggregate.Max or Aggregate.Single or Aggregate.Sum or Aggregate.Avg } aggregate:
                    return ResultIsText(aggregate.AggregatedExpression, GetElementScope(expression, scope));
                default:
                    return false;
            }
        }
        static TypeScope GetElementScope(CriteriaOperator aggregate, TypeScope scope) {
            TypeInfo? elementType = aggregate switch {
                AggregateOperand { IsTopLevel: true } => scope.Type,
                AggregateOperand { CollectionProperty: { } collection } => FindMember(scope, collection.PropertyName)?.ListElementTypeInfo as TypeInfo,
                JoinOperand join => FindJoinedType(join.JoinTypeName),
                _ => null
            };
            return new TypeScope(elementType, scope);
        }
        const string ParentReference = "^.";
        static XafMemberInfo? FindMember(TypeScope scope, string path) {
            TypeScope? owner = scope;
            while(path.StartsWith(ParentReference, StringComparison.Ordinal)) {
                owner = owner?.Outer;
                path = path[ParentReference.Length..];
            }
            TypeInfo? type = owner?.Type;
            XafMemberInfo? member = null;
            foreach(string name in path.Split('.')) {
                member = type?.FindMember(name);
                if(member == null) {
                    return null;
                }
                type = (member.IsList ? member.ListElementTypeInfo : member.MemberTypeInfo) as TypeInfo;
            }
            return member;
        }
        static TypeInfo? FindJoinedType(string typeName) {
            TypeInfo? result = XafTypesInfo.Instance.FindTypeInfo(typeName) as TypeInfo;
            if(result != null) {
                return result;
            }
            foreach(ITypeInfo persistent in XafTypesInfo.Instance.PersistentTypes) {
                if(persistent.Name == typeName) {
                    return persistent as TypeInfo;
                }
            }
            return null;
        }
        sealed class TypeScope {
            public TypeScope(TypeInfo? type, TypeScope? outer) {
                Type = type;
                Outer = outer;
            }
            public TypeInfo? Type { get; }
            public TypeScope? Outer { get; }
        }
    }
}
