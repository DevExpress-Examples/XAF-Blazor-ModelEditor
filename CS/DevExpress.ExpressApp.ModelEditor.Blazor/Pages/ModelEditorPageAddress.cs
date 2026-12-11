using System;
using System.ComponentModel;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorPageAddress {
        internal const string StylesheetPath = "_content/DevExpress.ExpressApp.ModelEditor.Blazor/model-editor.css";
        internal const string PagePath = "ModelEditor";
        internal const string StartPagePath = "ModelEditorStart";
        internal const string NodeQueryParameter = "node";
        internal const string ReturnQueryParameter = "return";
        internal const string ReloadQueryParameter = "reloaded";
        public static string GetPageAddress(string? nodePath, string? returnAddress = null, ModelEditorPageTarget? target = null) {
            string? query = null;
            AddQueryParameter(ref query, NodeQueryParameter, nodePath);
            AddQueryParameter(ref query, ReturnQueryParameter, returnAddress);
            string? targetQuery = target?.ToQuery();
            if(targetQuery != null) {
                query = (query == null ? string.Empty : query + "&") + targetQuery;
            }
            return query == null ? PagePath : PagePath + "?" + query;
        }
        internal static string GetReloadAddress(string? nodePath, string? returnAddress, ModelEditorPageTarget target) {
            string address = GetPageAddress(nodePath, returnAddress, target);
            return address + (address.Contains('?') ? "&" : "?") + ReloadQueryParameter + "=1";
        }
        internal static bool IsReloadAddress(string? address) {
            return GetQueryParameter(address, ReloadQueryParameter) != null;
        }
        static void AddQueryParameter(ref string? query, string name, string? value) {
            if(!string.IsNullOrEmpty(value)) {
                query = (query == null ? string.Empty : query + "&") + name + "=" + Uri.EscapeDataString(value);
            }
        }
        internal static string? GetCircuitAddress(IServiceProvider serviceProvider) {
            return GetUri(serviceProvider?.GetService<NavigationManager>());
        }
        static string? GetUri(NavigationManager? navigation) {
            if(navigation == null) {
                return null;
            }
            try {
                return navigation.Uri;
            }
            catch(InvalidOperationException) {
                return null;
            }
        }
        internal static string? GetQueryParameter(string? address, string name) {
            int start = address == null ? -1 : address.IndexOf('?');
            if(start < 0) {
                return null;
            }
            int end = address!.IndexOf('#', start);
            string query = end < 0 ? address[start..] : address[start..end];
            return QueryHelpers.ParseQuery(query).TryGetValue(name, out StringValues values) ? values[0] ?? string.Empty : null;
        }
        public static string GetReturnAddress(NavigationManager navigation, string? returnAddress) {
            if(string.IsNullOrEmpty(returnAddress)) {
                return navigation.BaseUri;
            }
            string address;
            try {
                address = navigation.ToAbsoluteUri(returnAddress).AbsoluteUri;
            }
            catch(UriFormatException) {
                return navigation.BaseUri;
            }
            if(!address.StartsWith(navigation.BaseUri, StringComparison.Ordinal) || IsModelEditorPath(address, navigation.BaseUri.Length)
                || (address.Length > navigation.BaseUri.Length && address[navigation.BaseUri.Length] == '/')) {
                return navigation.BaseUri;
            }
            return address;
        }

        internal static string? GetCircuitPage(IServiceProvider serviceProvider) {
            NavigationManager? navigation = serviceProvider?.GetService<NavigationManager>();
            string? address = GetUri(navigation);
            if(address == null) {
                return null;
            }
            string path = navigation!.ToBaseRelativePath(address);
            int end = path.IndexOfAny(QueryOrFragment);
            return end < 0 ? path : path[..end];
        }
        internal static bool IsModelEditorCircuit(IServiceProvider serviceProvider) {
            return IsModelEditorPath(GetCircuitPage(serviceProvider));
        }
        public static bool IsModelEditorPath(string? relativePath) {
            return relativePath != null && IsModelEditorPath(relativePath, 0);
        }
        public static bool IsEditorPageRequestPath(string? requestPath) {
            return IsRequestPath(requestPath, PagePath) || IsRequestPath(requestPath, StartPagePath);
        }
        static bool IsRequestPath(string? requestPath, string pagePath) {
            return requestPath != null && requestPath.Length > 0 && requestPath[0] == '/' && IsPagePath(requestPath, 1, pagePath);
        }
        static readonly char[] QueryOrFragment = { '?', '#' };
        static bool IsModelEditorPath(string path, int start) {
            return IsPagePath(path, start, PagePath);
        }
        static bool IsPagePath(string path, int start, string pagePath) {
            int end = path.IndexOfAny(QueryOrFragment, start);
            if(end < 0) {
                end = path.Length;
            }
            while(end > start && path[end - 1] == '/') {
                end--;
            }
            return end - start == pagePath.Length && string.Compare(path, start, pagePath, 0, pagePath.Length, StringComparison.OrdinalIgnoreCase) == 0;
        }
    }
}
