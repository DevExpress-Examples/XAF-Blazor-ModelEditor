using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using DevExpress.Data.Utils.Security;
using DevExpress.ExpressApp.ModelEditor.Internal;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorDesignTime {
        const string LocalConnectionClaimType = "DevExpress.ExpressApp.ModelEditor.Blazor.LocalConnection";
        readonly Lazy<ModelEditorProjects?> projects;
        readonly string localConnectionKey = Convert.ToHexString(StrongRandom.GetBytes(32));
        int originOfAnotherHostLogged;
        int withoutRefererLogged;

        public ModelEditorDesignTime(IHostEnvironment? environment, IOptions<ModelEditorOptions> options) {
            projects = new Lazy<ModelEditorProjects?>(() => {
                if(!options.Value.EnableDesignTime || environment == null || !environment.IsDevelopment()) {
                    return null;
                }
                try {
                    return ModelEditorProjectFiles.FindProjects(environment.ContentRootPath, Assembly.GetEntryAssembly()?.GetName().Name);
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                    Tracing.Tracer.LogError(e);
                    return null;
                }
            });
        }
        public ModelEditorProjects? Projects { get { return projects.Value; } }
        internal void MarkConnection(HttpContext request) {
            if(Projects == null) {
                return;
            }
            bool local = ModelEditorLocalRequests.IsLocal(request, out string? originOfAnotherHost, out bool withoutReferer);
            if(originOfAnotherHost != null && Interlocked.Exchange(ref originOfAnotherHostLogged, 1) == 0) {
                Tracing.Tracer.LogWarning("The Model Editor's design time is off for a request of this machine whose Origin or Referer, {0}, is not its Host, {1}: a proxy in front of the application must keep the browser's Host header, and one that ends TLS must forward the scheme (X-Forwarded-Proto, with UseForwardedHeaders). This is logged once.",
                    originOfAnotherHost, ModelEditorLocalRequests.GetHostAndPort(request));
            }
            if(withoutReferer && Interlocked.Exchange(ref withoutRefererLogged, 1) == 0) {
                Tracing.Tracer.LogWarning("The Model Editor's design time is off for a long-polling connection of this machine: its page sends no Referer (Referrer-Policy: no-referrer), so the poll carries neither Origin nor Referer, and nothing tells it from a request another machine's client wrote. Let the page send its Referer, or use WebSockets, whose requests carry Origin. This is logged once.");
            }
            if(!local && request.User.FindFirst(LocalConnectionClaimType) == null) {
                return;
            }
            List<ClaimsIdentity> identities = new List<ClaimsIdentity>();
            foreach(ClaimsIdentity identity in request.User.Identities) {
                ClaimsIdentity copy = identity.Clone();
                if(copy is IDisposable disposable) {
                    request.Response.RegisterForDispose(disposable);
                }
                foreach(Claim claim in copy.FindAll(LocalConnectionClaimType).ToArray()) {
                    copy.TryRemoveClaim(claim);
                }
                identities.Add(copy);
            }
            if(local) {
                identities.Add(new ClaimsIdentity(new[] { new Claim(LocalConnectionClaimType, localConnectionKey) }));
            }
            request.User = CreatePrincipal(request.User, identities);
        }
        static ClaimsPrincipal CreatePrincipal(ClaimsPrincipal user, List<ClaimsIdentity> identities) {
            if(OperatingSystem.IsWindows() && user is WindowsPrincipal && identities.Count > 0 && identities[0] is WindowsIdentity windowsIdentity) {
                WindowsPrincipal result = new WindowsPrincipal(windowsIdentity);
                result.AddIdentities(identities.Skip(1));
                return result;
            }
            return new ClaimsPrincipal(identities);
        }
        internal ModelEditorProjects? GetProjects(AuthenticationStateProvider? authenticationStateProvider) {
            if(Projects == null || authenticationStateProvider == null) {
                return null;
            }
            Task<AuthenticationState> state;
            try {
                state = authenticationStateProvider.GetAuthenticationStateAsync();
            }
            catch(InvalidOperationException) {
                return null;
            }
            return state.IsCompletedSuccessfully && state.Result.User.HasClaim(LocalConnectionClaimType, localConnectionKey) ? Projects : null;
        }
        internal static bool IsOn(XafApplication application) {
            return ModelEditorBridge.GetModelEditorProjects(application) != null || GetProjects(application.ServiceProvider) != null;
        }
        internal static ModelEditorProjects? GetProjects(IServiceProvider? serviceProvider) {
            ModelEditorDesignTime? designTime = serviceProvider?.GetService<ModelEditorDesignTime>();
            if(serviceProvider == null || designTime == null) {
                return null;
            }
            return designTime.GetProjects(serviceProvider.GetService<AuthenticationStateProvider>());
        }

    }
}
