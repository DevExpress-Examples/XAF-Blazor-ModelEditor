using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorNavigationHistory {
        public const int Depth = 100;
        readonly List<string> paths = new List<string>();
        int current = -1;

        public bool CanGoBack(bool fromCurrent) {
            return fromCurrent ? current >= 0 : current > 0;
        }
        public bool CanGoForward { get { return current + 1 < paths.Count; } }
        public void Record(string path) {
            if(path == null || (current >= 0 && paths[current] == path)) {
                return;
            }
            paths.RemoveRange(current + 1, paths.Count - current - 1);
            paths.Add(path);
            if(paths.Count > Depth) {
                paths.RemoveAt(0);
            }
            current = paths.Count - 1;
        }
        internal void Clear() {
            paths.Clear();
            current = -1;
        }
        public void ReplaceCurrent(string path) {
            if(path != null && current >= 0) {
                paths[current] = path;
            }
        }
        public bool GoBack(Func<string, bool> go, bool fromCurrent) {
            return Move(-1, go, fromCurrent);
        }
        public bool GoForward(Func<string, bool> go) {
            return Move(1, go, false);
        }
        bool Move(int step, Func<string, bool> go, bool fromCurrent) {
            int index = fromCurrent ? current : current + step;
            while(index >= 0 && index < paths.Count) {
                if((index == current || current < 0 || paths[index] != paths[current]) && go(paths[index])) {
                    current = index;
                    DropNeighboursLikeCurrent();
                    return true;
                }
                paths.RemoveAt(index);
                if(step < 0) {
                    current--;
                    index--;
                }
            }
            return false;
        }
        void DropNeighboursLikeCurrent() {
            while(current + 1 < paths.Count && paths[current + 1] == paths[current]) {
                paths.RemoveAt(current + 1);
            }
            while(current > 0 && paths[current - 1] == paths[current]) {
                paths.RemoveAt(current - 1);
                current--;
            }
        }
        public IReadOnlyList<string> Paths { get { return paths; } }
        public int Current { get { return current; } }
    }
}
