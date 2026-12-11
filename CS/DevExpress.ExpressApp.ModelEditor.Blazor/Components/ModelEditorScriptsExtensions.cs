using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    internal static class ModelEditorScriptsExtensions {
        const int QuietMilliseconds = 80;
        const int QuietTimeoutMilliseconds = 1000;
        const int ScrollTimeoutMilliseconds = 3000;

        internal static bool IsSafeException(Exception e) {
            return e is JSDisconnectedException or OperationCanceledException or JSException or ObjectDisposedException;
        }
        static async Task InvokeVoidSafeAsync(this IModelEditorScripts scripts, string identifier, params object[] args) {
            try {
                await scripts.InvokeVoidAsync(identifier, args);
            }
            catch(Exception e) when(IsSafeException(e)) {
            }
        }
        static async Task<T?> InvokeSafeAsync<T>(this IModelEditorScripts scripts, string identifier, params object[] args) {
            try {
                return await scripts.InvokeAsync<T>(identifier, args);
            }
            catch(Exception e) when(IsSafeException(e)) {
                return default;
            }
        }
        public static Task WaitForQuietElementAsync(this IModelEditorScripts scripts, ElementReference element) {
            return scripts.InvokeVoidSafeAsync("waitForQuietElement", element, QuietMilliseconds, QuietTimeoutMilliseconds);
        }
        public static Task CopyScrollPositionAsync(this IModelEditorScripts scripts, ElementReference from, ElementReference to) {
            return scripts.InvokeVoidSafeAsync("copyScrollPosition", from, to);
        }
        public static Task HandOverFocusAsync(this IModelEditorScripts scripts, ElementReference from, ElementReference to) {
            return scripts.InvokeVoidSafeAsync("handOverFocus", from, to);
        }
        public static Task<int> GetGridColumnCountAsync(this IModelEditorScripts scripts, ElementReference element, string selector) {
            return scripts.InvokeSafeAsync<int>("getGridColumnCount", element, selector);
        }
        public static Task ObserveGridColumnsAsync<T>(this IModelEditorScripts scripts, ElementReference element, string selector, DotNetObjectReference<T> observer) where T : class {
            return scripts.InvokeVoidSafeAsync("observeGridColumns", element, selector, observer);
        }
        public static Task UnobserveGridColumnsAsync(this IModelEditorScripts scripts, ElementReference element) {
            return scripts.InvokeVoidSafeAsync("unobserveGridColumns", element);
        }
        public static Task ObserveGalleryHoverAsync<T>(this IModelEditorScripts scripts, ElementReference element, string selector, DotNetObjectReference<T> observer) where T : class {
            return scripts.InvokeVoidSafeAsync("observeGalleryHover", element, selector, observer);
        }
        public static Task HideGalleryHoverAsync(this IModelEditorScripts scripts, ElementReference element) {
            return scripts.InvokeVoidSafeAsync("hideGalleryHover", element);
        }
        public static Task UnobserveGalleryHoverAsync(this IModelEditorScripts scripts, ElementReference element) {
            return scripts.InvokeVoidSafeAsync("unobserveGalleryHover", element);
        }
        public static Task ScrollVirtualListToAsync(this IModelEditorScripts scripts, ElementReference element, int itemIndex, int itemCount, string selector, string imageName) {
            return scripts.InvokeVoidSafeAsync("scrollVirtualListTo", element, itemIndex, itemCount, selector, imageName, ScrollTimeoutMilliseconds);
        }
        public static Task ScrollIntoViewByIdAsync(this IModelEditorScripts scripts, string id) {
            return scripts.InvokeVoidSafeAsync("scrollIntoViewById", id);
        }
        public static Task KeepModelEditorNodeAsync(this IModelEditorScripts scripts, string path) {
            return scripts.InvokeVoidSafeAsync("keepModelEditorNode", path);
        }
        public static Task<bool> CopyModelEditorTextAsync(this IModelEditorScripts scripts, ElementReference element) {
            return scripts.InvokeSafeAsync<bool>("copyModelEditorText", element);
        }
        public static Task<string?> LoadModelEditorNodeAsync(this IModelEditorScripts scripts) {
            return scripts.InvokeSafeAsync<string>("loadModelEditorNode");
        }
        public static Task InitModelEditorSplitterAsync(this IModelEditorScripts scripts, ElementReference handle) {
            return scripts.InvokeVoidSafeAsync("initModelEditorSplitter", handle);
        }
        public static Task RegisterModelEditorShortcutsAsync<T>(this IModelEditorScripts scripts, ElementReference element, DotNetObjectReference<T> keyboard) where T : class {
            return scripts.InvokeVoidSafeAsync("registerModelEditorShortcuts", element, keyboard);
        }
        public static Task UnregisterModelEditorShortcutsAsync(this IModelEditorScripts scripts, ElementReference element) {
            return scripts.InvokeVoidSafeAsync("unregisterModelEditorShortcuts", element);
        }
    }
}
