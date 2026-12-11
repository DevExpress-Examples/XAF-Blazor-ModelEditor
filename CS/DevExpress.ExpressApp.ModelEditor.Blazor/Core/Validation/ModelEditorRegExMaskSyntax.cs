using System;
using System.Globalization;
using DevExpress.Data.Mask.Internal;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorRegExMaskSyntax : ParseAdapterRegExBase<object, object> {
        static readonly object Part = new object();
        bool hasReversedRepetition;

        internal static bool IsValid(string mask) {
            ModelEditorRegExMaskSyntax syntax = new ModelEditorRegExMaskSyntax();
            try {
                syntax.RawParse(mask, CultureInfo.CurrentCulture);
            }
            catch(Exception e) when(e is ArgumentException or FormatException) {
                return false;
            }
            return !syntax.hasReversedRepetition;
        }
        public override object MkAnd(object v1, object v2) {
            return Part;
        }
        public override object MkAnySymbolTransition() {
            return Part;
        }
        public override object MkBracketTransition(bool notMatch, Tuple<char, char>[] bracketTransitionRanges) {
            return Part;
        }
        public override object MkDecimalDigitTransition(bool notMatch) {
            return Part;
        }
        public override object MkEmpty() {
            return Part;
        }
        public override object MkOneSymbolTransition(char v) {
            return Part;
        }
        public override object MkOr(object v1, object v2) {
            return Part;
        }
        public override object MkPower(object v, int min, int? max) {
            if(max < min) {
                hasReversedRepetition = true;
            }
            return Part;
        }
        public override object MkUnicodeCategoryTransition(bool isExclude, UnicodeCategory[] categories, string categoryNameAsInRegEx) {
            return Part;
        }
        public override object MkWhiteSpaceTransition(bool notMatch) {
            return Part;
        }
        public override object MkWordTransition(bool notMatch) {
            return Part;
        }
        protected override object ExtractResult(object wrkResult) {
            return wrkResult;
        }
    }
}
