using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorScripts : IModelEditorScripts, IAsyncDisposable, IDisposable {
        internal const string ModulePath = "./_content/DevExpress.ExpressApp.ModelEditor.Blazor/model-editor.js";
        internal static readonly string VersionedModulePath = ModulePath + "?v=" + typeof(ModelEditorScripts).Assembly.ManifestModule.ModuleVersionId.ToString("N");
        readonly IJSRuntime jsRuntime;
        Task<IJSObjectReference>? module;
        bool importFailureLogged;

        public ModelEditorScripts(IJSRuntime jsRuntime) {
            this.jsRuntime = jsRuntime;
        }
        async Task<IJSObjectReference> GetModuleAsync() {
            Task<IJSObjectReference> import = module ??= jsRuntime.InvokeAsync<IJSObjectReference>("import", VersionedModulePath).AsTask();
            try {
                return await import;
            }
            catch(Exception e) {
                if(module == import) {
                    module = null;
                }
                if(!importFailureLogged && e is not (JSDisconnectedException or OperationCanceledException)) {
                    importFailureLogged = true;
                    Tracing.Tracer.LogError(new InvalidOperationException("The Model Editor's scripts (" + ModulePath + ") could not be loaded.", e));
                }
                throw;
            }
        }
        public async Task InvokeVoidAsync(string identifier, params object[] args) {
            IJSObjectReference scripts = await GetModuleAsync();
            await scripts.InvokeVoidAsync(identifier, args);
        }
        public async Task<T> InvokeAsync<T>(string identifier, params object[] args) {
            IJSObjectReference scripts = await GetModuleAsync();
            return await scripts.InvokeAsync<T>(identifier, args);
        }
        public async ValueTask DisposeAsync() {
            Task<IJSObjectReference>? import = module;
            module = null;
            if(import == null) {
                return;
            }
            IJSObjectReference scripts;
            try {
                scripts = await import;
            }
            catch(Exception) {
                return;
            }
            try {
                await scripts.DisposeAsync();
            }
            catch(Exception e) when(ModelEditorScriptsExtensions.IsSafeException(e)) {
            }
        }
        public void Dispose() {
            module = null;
        }
    }
}
