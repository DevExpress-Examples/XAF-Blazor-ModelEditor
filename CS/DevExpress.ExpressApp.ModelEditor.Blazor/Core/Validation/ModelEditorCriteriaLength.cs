using System;
using System.Collections.Generic;
using System.Globalization;
using DevExpress.Data.Filtering;
using DevExpress.Data.Filtering.Helpers;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorCriteriaLength {
        internal const int MaxLengthBuiltPerEvaluatedObject = 100000;
        internal const int PropertyOrParameterLength = 1000;
        internal const int ValueAsTextLength = 64;
        internal const int MaxTextBuiltPerAggregatedObject = PropertyOrParameterLength;
        internal const long MaxPatternPlacements = MaxLengthBuiltPerEvaluatedObject;
        const int MaxShownLength = 100;
        const long Unbounded = long.MaxValue;
        internal static string? GetError(CriteriaOperator? criteria) {
            return GetRefusal(criteria is not null ? FindRefused(criteria) : null);
        }
        internal static string? GetRefusal(CriteriaOperator? refused) {
            return refused is not null ? ModelEditorTexts.FormatCriteriaTooComplex(Shorten(refused.ToString()), MaxLengthBuiltPerEvaluatedObject) : null;
        }
        static CriteriaOperator? FindRefused(CriteriaOperator criteria) {
            List<CriteriaOperator> parentsFirst = new List<CriteriaOperator>();
            Stack<CriteriaOperator> pending = new Stack<CriteriaOperator>();
            pending.Push(criteria);
            while(pending.Count > 0) {
                CriteriaOperator current = pending.Pop();
                parentsFirst.Add(current);
                foreach(CriteriaOperator? operand in GetOperands(current)) {
                    if(operand is not null) {
                        pending.Push(operand);
                    }
                }
            }
            Dictionary<CriteriaOperator, long> lengths = new Dictionary<CriteriaOperator, long>(ReferenceEqualityComparer.Instance);
            Dictionary<CriteriaOperator, long> textBuiltLengths = new Dictionary<CriteriaOperator, long>(ReferenceEqualityComparer.Instance);
            for(int index = parentsFirst.Count - 1; index >= 0; index--) {
                CriteriaOperator current = parentsFirst[index];
                long length = Estimate(current, lengths, PropertyOrParameterLength);
                if(length > MaxLengthBuiltPerEvaluatedObject || AggregatesTooLongATextBuilt(current, textBuiltLengths) || TriesTooManyPlacements(current, textBuiltLengths)) {
                    return current;
                }
                lengths[current] = length;
                textBuiltLengths[current] = Estimate(current, textBuiltLengths, 0);
            }
            return null;
        }
        internal static List<CriteriaOperator?> GetOperands(CriteriaOperator criteria) {
            List<CriteriaOperator?> result = new List<CriteriaOperator?>();
            switch(criteria) {
                case FunctionOperator function:
                    result.AddRange(function.Operands);
                    break;
                case GroupOperator group:
                    result.AddRange(group.Operands);
                    break;
                case BinaryOperator binary:
                    result.Add(binary.LeftOperand);
                    result.Add(binary.RightOperand);
                    break;
                case UnaryOperator unary:
                    result.Add(unary.Operand);
                    break;
                case InOperator inOperator:
                    result.Add(inOperator.LeftOperand);
                    result.AddRange(inOperator.Operands);
                    break;
                case BetweenOperator between:
                    result.Add(between.TestExpression);
                    result.Add(between.BeginExpression);
                    result.Add(between.EndExpression);
                    break;
                case AggregateOperand aggregate:
                    result.Add(aggregate.CollectionProperty);
                    result.Add(aggregate.Condition);
                    result.Add(aggregate.AggregatedExpression);
                    result.AddRange(aggregate.CustomAggregateOperands);
                    break;
                case JoinOperand join:
                    result.Add(join.Condition);
                    result.Add(join.AggregatedExpression);
                    result.AddRange(join.CustomAggregateOperands);
                    break;
            }
            return result;
        }
        static long Estimate(CriteriaOperator criteria, Dictionary<CriteriaOperator, long> lengths, long propertyLength) {
            switch(criteria) {
                case OperandParameter or OperandProperty:
                    return propertyLength;
                case OperandValue { Value: null }:
                    return 0;
                case OperandValue { Value: string text }:
                    return text.Length;
                case OperandValue value:
                    return Math.Max(ValueAsTextLength, Convert.ToString(value.Value, CultureInfo.InvariantCulture)?.Length ?? 0);
                case FunctionOperator function:
                    return EstimateFunction(function, lengths, propertyLength);
                case BinaryOperator { OperatorType: BinaryOperatorType.Plus } plus:
                    return LengthOf(plus.LeftOperand, lengths) + LengthOf(plus.RightOperand, lengths);
                case BinaryOperator { OperatorType: BinaryOperatorType.Equal or BinaryOperatorType.NotEqual or BinaryOperatorType.Greater or BinaryOperatorType.Less
                    or BinaryOperatorType.LessOrEqual or BinaryOperatorType.GreaterOrEqual or BinaryOperatorType.Minus or BinaryOperatorType.Multiply
                    or BinaryOperatorType.Divide or BinaryOperatorType.Modulo or BinaryOperatorType.BitwiseAnd or BinaryOperatorType.BitwiseOr or BinaryOperatorType.BitwiseXor }:
                case UnaryOperator { OperatorType: UnaryOperatorType.Not or UnaryOperatorType.IsNull or UnaryOperatorType.Minus or UnaryOperatorType.Plus or UnaryOperatorType.BitwiseNot }:
                case GroupOperator or InOperator or BetweenOperator:
                    return ValueAsTextLength;
                case AggregateOperand aggregate:
                    return EstimateAggregate(aggregate, lengths, propertyLength);
                case JoinOperand join:
                    return EstimateAggregate(join, lengths, propertyLength);
                default:
                    return ValueAsTextLength + SumOf(GetOperands(criteria), lengths);
            }
        }
        static long EstimateFunction(FunctionOperator function, Dictionary<CriteriaOperator, long> lengths, long propertyLength) {
            switch(function.OperatorType) {
                case FunctionOperatorType.Concat or FunctionOperatorType.Insert:
                    return SumOf(GetOperands(function), lengths);
                case FunctionOperatorType.Replace when function.Operands.Count == 3:
                    return LengthOf(function.Operands[0], lengths) * Math.Max(1, LengthOf(function.Operands[2], lengths));
                case FunctionOperatorType.PadLeft or FunctionOperatorType.PadRight when function.Operands.Count > 1:
                    return Math.Max(LengthOf(function.Operands[0], lengths), GetPaddedLength(function.Operands[1], propertyLength));
                case FunctionOperatorType.Trim or FunctionOperatorType.Substring or FunctionOperatorType.Upper or FunctionOperatorType.Lower or FunctionOperatorType.Reverse
                    or FunctionOperatorType.Remove or FunctionOperatorType.ToStr or FunctionOperatorType.Iif or FunctionOperatorType.IsNull or FunctionOperatorType.Min
                    or FunctionOperatorType.Max:
                    return LongestOf(GetOperands(function), lengths);
                case FunctionOperatorType.Custom when LikeCustomFunction.IsBinaryCompatibleLikeFunction(function):
                case FunctionOperatorType.IsNullOrEmpty or FunctionOperatorType.Len or FunctionOperatorType.Ascii or FunctionOperatorType.Char or FunctionOperatorType.CharIndex
                    or FunctionOperatorType.StartsWith or FunctionOperatorType.EndsWith or FunctionOperatorType.Contains:
                case FunctionOperatorType.Abs or FunctionOperatorType.Sqr or FunctionOperatorType.Cos or FunctionOperatorType.Sin or FunctionOperatorType.Atn or FunctionOperatorType.Exp
                    or FunctionOperatorType.Log or FunctionOperatorType.Rnd or FunctionOperatorType.Tan or FunctionOperatorType.Power or FunctionOperatorType.Sign
                    or FunctionOperatorType.Round or FunctionOperatorType.Ceiling or FunctionOperatorType.Floor or FunctionOperatorType.Acos or FunctionOperatorType.Asin
                    or FunctionOperatorType.Atn2 or FunctionOperatorType.BigMul or FunctionOperatorType.Cosh or FunctionOperatorType.Log10 or FunctionOperatorType.Sinh
                    or FunctionOperatorType.Tanh:
                case FunctionOperatorType.ToInt or FunctionOperatorType.ToLong or FunctionOperatorType.ToFloat or FunctionOperatorType.ToDouble or FunctionOperatorType.ToDecimal
                    or FunctionOperatorType.ToDateTime or FunctionOperatorType.ToDateTimeOffset or FunctionOperatorType.ConvertToTimeZone:
                case FunctionOperatorType.LocalDateTimeThisYear or FunctionOperatorType.LocalDateTimeThisMonth or FunctionOperatorType.LocalDateTimeLastWeek
                    or FunctionOperatorType.LocalDateTimeThisWeek or FunctionOperatorType.LocalDateTimeYesterday or FunctionOperatorType.LocalDateTimeToday
                    or FunctionOperatorType.LocalDateTimeNow or FunctionOperatorType.LocalDateTimeTomorrow or FunctionOperatorType.LocalDateTimeDayAfterTomorrow
                    or FunctionOperatorType.LocalDateTimeNextWeek or FunctionOperatorType.LocalDateTimeTwoWeeksAway or FunctionOperatorType.LocalDateTimeNextMonth
                    or FunctionOperatorType.LocalDateTimeNextYear or FunctionOperatorType.LocalDateTimeTwoMonthsAway or FunctionOperatorType.LocalDateTimeTwoYearsAway
                    or FunctionOperatorType.LocalDateTimeLastMonth or FunctionOperatorType.LocalDateTimeLastYear or FunctionOperatorType.LocalDateTimeYearBeforeToday:
                case FunctionOperatorType.LocalDateTimeOffsetThisYear or FunctionOperatorType.LocalDateTimeOffsetThisMonth or FunctionOperatorType.LocalDateTimeOffsetLastWeek
                    or FunctionOperatorType.LocalDateTimeOffsetThisWeek or FunctionOperatorType.LocalDateTimeOffsetYesterday or FunctionOperatorType.LocalDateTimeOffsetToday
                    or FunctionOperatorType.LocalDateTimeOffsetNow or FunctionOperatorType.LocalDateTimeOffsetTomorrow or FunctionOperatorType.LocalDateTimeOffsetDayAfterTomorrow
                    or FunctionOperatorType.LocalDateTimeOffsetNextWeek or FunctionOperatorType.LocalDateTimeOffsetTwoWeeksAway or FunctionOperatorType.LocalDateTimeOffsetNextMonth
                    or FunctionOperatorType.LocalDateTimeOffsetNextYear or FunctionOperatorType.LocalDateTimeOffsetTwoMonthsAway or FunctionOperatorType.LocalDateTimeOffsetTwoYearsAway
                    or FunctionOperatorType.LocalDateTimeOffsetLastMonth or FunctionOperatorType.LocalDateTimeOffsetLastYear or FunctionOperatorType.LocalDateTimeOffsetYearBeforeToday:
                case FunctionOperatorType.IsOutlookIntervalBeyondThisYear or FunctionOperatorType.IsOutlookIntervalLaterThisYear or FunctionOperatorType.IsOutlookIntervalLaterThisMonth
                    or FunctionOperatorType.IsOutlookIntervalNextWeek or FunctionOperatorType.IsOutlookIntervalLaterThisWeek or FunctionOperatorType.IsOutlookIntervalTomorrow
                    or FunctionOperatorType.IsOutlookIntervalToday or FunctionOperatorType.IsOutlookIntervalYesterday or FunctionOperatorType.IsOutlookIntervalEarlierThisWeek
                    or FunctionOperatorType.IsOutlookIntervalLastWeek or FunctionOperatorType.IsOutlookIntervalEarlierThisMonth or FunctionOperatorType.IsOutlookIntervalEarlierThisYear
                    or FunctionOperatorType.IsOutlookIntervalPriorThisYear:
                case FunctionOperatorType.IsThisWeek or FunctionOperatorType.IsThisMonth or FunctionOperatorType.IsThisYear or FunctionOperatorType.IsNextMonth
                    or FunctionOperatorType.IsNextYear or FunctionOperatorType.IsLastMonth or FunctionOperatorType.IsLastYear or FunctionOperatorType.IsYearToDate
                    or FunctionOperatorType.IsSameDay or FunctionOperatorType.InRange or FunctionOperatorType.InDateRange:
                case FunctionOperatorType.IsJanuary or FunctionOperatorType.IsFebruary or FunctionOperatorType.IsMarch or FunctionOperatorType.IsApril or FunctionOperatorType.IsMay
                    or FunctionOperatorType.IsJune or FunctionOperatorType.IsJuly or FunctionOperatorType.IsAugust or FunctionOperatorType.IsSeptember
                    or FunctionOperatorType.IsOctober or FunctionOperatorType.IsNovember or FunctionOperatorType.IsDecember:
                case FunctionOperatorType.DateDiffTick or FunctionOperatorType.DateDiffSecond or FunctionOperatorType.DateDiffMilliSecond or FunctionOperatorType.DateDiffMinute
                    or FunctionOperatorType.DateDiffHour or FunctionOperatorType.DateDiffDay or FunctionOperatorType.DateDiffMonth or FunctionOperatorType.DateDiffYear:
                case FunctionOperatorType.GetDate or FunctionOperatorType.GetMilliSecond or FunctionOperatorType.GetSecond or FunctionOperatorType.GetMinute
                    or FunctionOperatorType.GetHour or FunctionOperatorType.GetDay or FunctionOperatorType.GetMonth or FunctionOperatorType.GetYear or FunctionOperatorType.GetOffset
                    or FunctionOperatorType.GetDayOfWeek or FunctionOperatorType.GetDayOfYear or FunctionOperatorType.GetTimeOfDay or FunctionOperatorType.GetTime
                    or FunctionOperatorType.GetOffsetTimeSpan:
                case FunctionOperatorType.Now or FunctionOperatorType.UtcNow or FunctionOperatorType.Today or FunctionOperatorType.TruncateToMinute:
                case FunctionOperatorType.IsSameHour or FunctionOperatorType.IsSameTime or FunctionOperatorType.InTimeRange or FunctionOperatorType.OutOfTimeRange
                    or FunctionOperatorType.BeforeMidday or FunctionOperatorType.AfterMidday or FunctionOperatorType.IsNight or FunctionOperatorType.IsMorning
                    or FunctionOperatorType.IsAfternoon or FunctionOperatorType.IsEvening or FunctionOperatorType.IsLastHour or FunctionOperatorType.IsThisHour
                    or FunctionOperatorType.IsNextHour or FunctionOperatorType.IsWorkTime or FunctionOperatorType.IsFreeTime or FunctionOperatorType.IsLunchTime:
                case FunctionOperatorType.AddTimeSpan or FunctionOperatorType.AddTicks or FunctionOperatorType.AddMilliSeconds or FunctionOperatorType.AddSeconds
                    or FunctionOperatorType.AddMinutes or FunctionOperatorType.AddHours or FunctionOperatorType.AddDays or FunctionOperatorType.AddMonths
                    or FunctionOperatorType.AddYears or FunctionOperatorType.SwitchOffset:
                case FunctionOperatorType.DateTimeFromParts or FunctionOperatorType.DateOnlyFromParts or FunctionOperatorType.TimeOnlyFromParts
                    or FunctionOperatorType.DateTimeOffsetFromParts:
                    return ValueAsTextLength;
                case FunctionOperatorType.None or FunctionOperatorType.Custom or FunctionOperatorType.CustomNonDeterministic:
                default:
                    return ValueAsTextLength + SumOf(GetOperands(function), lengths);
            }
        }
        static long EstimateAggregate(ICustomAggregateOperand aggregate, Dictionary<CriteriaOperator, long> lengths, long propertyLength) {
            switch(aggregate.AggregateType) {
                case Aggregate.Exists or Aggregate.Count:
                    return ValueAsTextLength;
                case Aggregate.Min or Aggregate.Max or Aggregate.Single or Aggregate.Sum or Aggregate.Avg:
                    return Math.Max(ValueAsTextLength, aggregate.AggregatedExpression is not null ? LengthOf(aggregate.AggregatedExpression, lengths) : propertyLength);
                case Aggregate.Custom:
                default:
                    return ValueAsTextLength + SumOf(GetAggregatedExpressions(aggregate), lengths);
            }
        }
        static List<CriteriaOperator?> GetAggregatedExpressions(ICustomAggregateOperand aggregate) {
            List<CriteriaOperator?> result = new List<CriteriaOperator?>();
            result.Add(aggregate.AggregatedExpression);
            result.AddRange(aggregate.CustomAggregateOperands);
            return result;
        }
        static bool AggregatesTooLongATextBuilt(CriteriaOperator criteria, Dictionary<CriteriaOperator, long> textBuiltLengths) {
            if(criteria is not ICustomAggregateOperand aggregate || aggregate.AggregateType is Aggregate.Exists or Aggregate.Count or Aggregate.Min or Aggregate.Max or Aggregate.Single) {
                return false;
            }
            foreach(CriteriaOperator? expression in GetAggregatedExpressions(aggregate)) {
                if(LengthOf(expression, textBuiltLengths) > MaxTextBuiltPerAggregatedObject) {
                    return true;
                }
            }
            return false;
        }
        static bool TriesTooManyPlacements(CriteriaOperator criteria, Dictionary<CriteriaOperator, long> textBuiltLengths) {
            if(criteria is not FunctionOperator like || !LikeCustomFunction.IsBinaryCompatibleLikeFunction(like)) {
                return false;
            }
            CriteriaOperator? pattern = like.Operands[2];
            if(pattern is null or OperandParameter or OperandProperty) {
                return false;
            }
            if(pattern is not OperandValue constant) {
                return true;
            }
            long length = LengthOf(like.Operands[1], textBuiltLengths);
            long placements = 1;
            for(int runs = CountBacktrackingRuns(Convert.ToString(constant.Value, CultureInfo.InvariantCulture) ?? string.Empty); runs > 0 && placements <= MaxPatternPlacements; runs--) {
                placements *= length;
            }
            return placements > MaxPatternPlacements;
        }
        static int CountBacktrackingRuns(string pattern) {
            int result = 0;
            bool inRun = false;
            for(int index = 0; index < pattern.Length; index++) {
                char character = pattern[index];
                if(character == '%') {
                    inRun = true;
                }
                else if(character != '_') {
                    if(inRun) {
                        result++;
                        inRun = false;
                    }
                    if(character == '[') {
                        int end = pattern.IndexOf(']', index + 1);
                        index = end < 0 ? pattern.Length : end;
                    }
                }
            }
            return result;
        }
        static long GetPaddedLength(CriteriaOperator? length, long propertyLength) {
            if(length is OperandParameter or OperandProperty) {
                return propertyLength;
            }
            return length is OperandValue { Value: int or long or short or byte or sbyte or ushort or uint or ulong } value
                ? (long)Math.Min(Convert.ToDecimal(value.Value, CultureInfo.InvariantCulture), Unbounded)
                : Unbounded;
        }
        static long LengthOf(CriteriaOperator? operand, Dictionary<CriteriaOperator, long> lengths) {
            return operand is not null ? lengths[operand] : 0;
        }
        static long SumOf(List<CriteriaOperator?> operands, Dictionary<CriteriaOperator, long> lengths) {
            long result = 0;
            foreach(CriteriaOperator? operand in operands) {
                result += LengthOf(operand, lengths);
            }
            return result;
        }
        static long LongestOf(List<CriteriaOperator?> operands, Dictionary<CriteriaOperator, long> lengths) {
            long result = 0;
            foreach(CriteriaOperator? operand in operands) {
                result = Math.Max(result, LengthOf(operand, lengths));
            }
            return result;
        }
        static string Shorten(string criteria) {
            return criteria.Length > MaxShownLength ? criteria[..MaxShownLength] + "..." : criteria;
        }
    }
}
