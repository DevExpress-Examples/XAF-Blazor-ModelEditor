using System;
using System.Collections.Generic;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.Internal;
using DevExpress.ExpressApp.Blazor.SystemModule;
using DevExpress.ExpressApp.ModelEditor.Blazor.Internal;
using DevExpress.ExpressApp.ModelEditor.Blazor.SystemModule;
using Microsoft.Extensions.DependencyInjection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor {
    public sealed class ModelEditorBlazorModule : ModuleBase {
        public ModelEditorBlazorModule() {
            RequiredModuleTypes.Add(typeof(SystemBlazorModule));
        }
        protected override IEnumerable<Type> GetRegularTypes() {
            return Type.EmptyTypes;
        }
        protected override IEnumerable<Type> GetDeclaredExportedTypes() {
            return Type.EmptyTypes;
        }
        protected override IEnumerable<Type> GetDeclaredControllerTypes() {
            return new Type[] {
                typeof(BlazorEditModelController),
                typeof(BlazorEditUserModelController),
                typeof(BlazorViewInModelController)
            };
        }
        public override void Setup(XafApplication application) {
            base.Setup(application);
            if(application is BlazorApplication blazorApplication) {
                if(blazorApplication.ServiceProvider != null
                    && blazorApplication.ServiceProvider.GetService<IUserModelDifferencesCoordinator>() is not ModelEditorApplicationState.Coordinator) {
                    throw new InvalidOperationException("The Model Editor's module is added without its services: add it with AddModelEditor (builder.Modules.AddModelEditor()).");
                }
                ModelEditorApplicationState.Attach(blazorApplication);
            }
        }
    }
}
