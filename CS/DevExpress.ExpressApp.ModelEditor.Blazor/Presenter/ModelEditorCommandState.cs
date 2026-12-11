using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorCommandState {
        public static readonly ModelEditorCommandState None = new ModelEditorCommandState();
        public bool CanSave { get; init; }
        public bool CanReload { get; init; }
        public bool CanDelete { get; init; }
        public bool CanClone { get; init; }
        public bool CanCopy { get; init; }
        public bool CanPaste { get; init; }
        public bool CanResetDifferences { get; init; }
        public bool CanShowDifferences { get; init; }
        public bool CanMerge { get; init; }
        public bool CanGenerateContent { get; init; }
        public bool CanMoveUp { get; init; }
        public bool CanMoveDown { get; init; }
        public bool CanGoBack { get; init; }
        public bool CanGoForward { get; init; }
        public bool CanGoToNavigation { get; init; }
        public IReadOnlyDictionary<string, Type> CreatableTypes { get; init; } = ReadOnlyDictionary<string, Type>.Empty;
        internal bool IsSameAs(ModelEditorCommandState other) {
            return ReferenceEquals(this, other) || (CanSave == other.CanSave && CanReload == other.CanReload && CanDelete == other.CanDelete && CanClone == other.CanClone
                && CanCopy == other.CanCopy && CanPaste == other.CanPaste && CanResetDifferences == other.CanResetDifferences && CanShowDifferences == other.CanShowDifferences
                && CanMerge == other.CanMerge && CanGenerateContent == other.CanGenerateContent && CanMoveUp == other.CanMoveUp && CanMoveDown == other.CanMoveDown
                && CanGoBack == other.CanGoBack && CanGoForward == other.CanGoForward && CanGoToNavigation == other.CanGoToNavigation
                && HaveSameTypes(CreatableTypes, other.CreatableTypes));
        }
        static bool HaveSameTypes(IReadOnlyDictionary<string, Type> left, IReadOnlyDictionary<string, Type> right) {
            if(ReferenceEquals(left, right)) {
                return true;
            }
            if(left.Count != right.Count) {
                return false;
            }
            using(IEnumerator<KeyValuePair<string, Type>> rightPairs = right.GetEnumerator()) {
                foreach(KeyValuePair<string, Type> pair in left) {
                    if(!rightPairs.MoveNext() || pair.Key != rightPairs.Current.Key || pair.Value != rightPairs.Current.Value) {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
