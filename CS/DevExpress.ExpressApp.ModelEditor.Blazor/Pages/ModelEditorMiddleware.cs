using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorMiddleware {
        readonly RequestDelegate next;
        public ModelEditorMiddleware(RequestDelegate next) {
            this.next = next;
        }
        public Task InvokeAsync(HttpContext context) {
            context.RequestServices?.GetService<ModelEditorDesignTime>()?.MarkConnection(context);
            if(ModelEditorPageAddress.IsEditorPageRequestPath(context.Request.Path.Value)) {
                IHeaderDictionary headers = context.Response.Headers;
                AddFramePolicy(headers);
                if(!headers.ContainsKey("X-Frame-Options")) {
                    headers["X-Frame-Options"] = "SAMEORIGIN";
                }
                context.Response.OnStarting(AddFramePolicyOnStarting, context.Response);
            }
            return next(context);
        }
        const string FramePolicy = "frame-ancestors 'self'";
        static Task AddFramePolicyOnStarting(object response) {
            AddFramePolicy(((HttpResponse)response).Headers);
            return Task.CompletedTask;
        }
        static void AddFramePolicy(IHeaderDictionary headers) {
            foreach(string? policy in headers.ContentSecurityPolicy) {
                if(string.Equals(policy?.Trim(), FramePolicy, System.StringComparison.OrdinalIgnoreCase)) {
                    return;
                }
            }
            headers.Append("Content-Security-Policy", FramePolicy);
        }
    }
}
