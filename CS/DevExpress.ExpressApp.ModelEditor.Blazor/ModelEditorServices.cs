using System;
using System.ComponentModel;
using DevExpress.ExpressApp.Blazor.Internal;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorServices {
        public static void Add(IServiceCollection services) {
            services.AddOptions<ModelEditorOptions>().Configure<IServiceProvider>((options, serviceProvider) => {
                IConfiguration? configuration = serviceProvider.GetService<IConfiguration>();
                if(configuration != null) {
                    bool enableDesignTime = options.EnableDesignTime;
                    configuration.GetSection("DevExpress:ExpressApp:ModelEditor").Bind(options);
                    options.EnableDesignTime = enableDesignTime;
                }
            });
            services.TryAddSingleton<IUserModelDifferencesCoordinator, ModelEditorApplicationState.Coordinator>();
            services.TryAddSingleton<IShowViewInterceptor, ModelEditorApplicationState.ShowViewInterceptor>();
            services.TryAddSingleton<UserModelDifferenceVersions>();
            services.TryAddScoped<IModelEditorHostFactory, ModelEditorHostFactory>();
            services.TryAddScoped<IModelEditorScripts, ModelEditorScripts>();
            services.TryAddScoped<ModelEditorImagePickerSettings>();
            services.TryAddSingleton(serviceProvider => new ModelEditorDesignTime(serviceProvider.GetService<IHostEnvironment>(),
                serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModelEditorOptions>>()));
            services.TryAddScoped<ModelEditorPreviewGuards>();
            services.TryAddEnumerable(ServiceDescriptor.Scoped<DevExpress.ExpressApp.Core.IObjectSpaceCustomizer, ModelEditorObjectSpaceCustomizer>());
            services.TryAddEnumerable(ServiceDescriptor.Scoped<DevExpress.ExpressApp.Core.INonSecuredObjectSpaceCustomizer, ModelEditorObjectSpaceCustomizer>());
        }
    }
}
