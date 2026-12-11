using System;
using DevExpress.ExpressApp.ApplicationBuilder;
using DevExpress.ExpressApp.ModelEditor.Blazor;
using DevExpress.ExpressApp.ModelEditor.Blazor.Internal;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace DevExpress.ExpressApp.Blazor.ApplicationBuilder {
    public static class ModelEditorApplicationBuilderExtensions {
        public static IModuleBuilder<IBlazorApplicationBuilder> AddModelEditor(this IModuleBuilder<IBlazorApplicationBuilder> builder,
                Action<ModelEditorOptions>? configureOptions = null) {
            ModelEditorServices.Add(builder.Context.ServerConfiguration.Services);
            if(configureOptions != null) {
                builder.Context.ServerConfiguration.Services.Configure(configureOptions);
            }
            builder.Context.ServerConfiguration.ConfigureApplicationBuilder(app => app.UseMiddleware<ModelEditorMiddleware>());
            builder.Add<ModelEditorBlazorModule>();
            return builder;
        }
    }
}
