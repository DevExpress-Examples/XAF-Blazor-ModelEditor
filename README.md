<!-- default badges list -->
![](https://img.shields.io/endpoint?url=https://codecentral.devexpress.com/api/v1/VersionRange/1492616958/26.2.3%2B)
[![](https://img.shields.io/badge/Open_in_DevExpress_Support_Center-FF7200?style=flat-square&logo=DevExpress&logoColor=white)](https://supportcenter.devexpress.com/ticket/details/T1339403)
[![](https://img.shields.io/badge/📖_How_to_use_DevExpress_Examples-e9f6fc?style=flat-square)](https://docs.devexpress.com/GeneralInformation/403183)
[![](https://img.shields.io/badge/💬_Leave_Feedback-feecdd?style=flat-square)](#does-this-example-address-your-development-requirementsobjectives)
<!-- default badges end -->

# XAF Blazor Model Editor (CTP)

This example implements a Blazor Model Editor that allows users to modify the application model in a browser while the application runs, much like the WinForms Model Editor. The editor includes a visual, browser-based interface for navigating and editing the model without Visual Studio.

Run the **DemoExample** solution to try the Model Editor (use `Admin` or `User` with an empty password), or use the **DevExpress.ExpressApp.ModelEditor.Blazor** project to [add the editor to an application](#add-the-model-editor-to-an-application).

> **This is a CTP (Community Technology Preview)** for early testing and feedback only. XAF v26.2 does not include this capability. It is also not ready for production use. Everything (API/behavior, etc.) is a subject to change.
>
> Once this capability is officially released, XAF application end users will need additional Client Access Licenses (CALs) to customize the Application Model/UI structure at runtime. The XAF Model Editor (both runtime and design-time versions) is primarily intended for developers. We consider deep changes to application structure/logic to be development activities (with or without AI assistance). We expect to update our End User License Agreement (EULA) before our v27.1 release.

![The Model Editor](images/model-editor-overview.png)
![The Model Editor](images/model-editor-overview2.png)

The editor offers different capabilities depending on user role:

* **User** can open the editor from the **Tools** tab in the application and modify personal model settings. The user role must allow model editing through the `CanEditModel` permission.

  ![User Menu in the Model Editor](images/model-editor-user-menu.png)
* **Administrator** can open the editor from the **Tools** tab in the application and modify personal model settings, shared model settings ([if enabled](#allow-administrators-to-modify-shared-model-settings)), settings for other users, and the application model.

  ![Administrator Menu in the Model Editor](images/model-editor-admin-menu.png)
* **Developer** can use the editor to customize the application model at design time. Refer to the following sections for additional information: [Edit a model at design time](#edit-a-model-at-design-time).

  ![Developer Menu in the Model Editor](images/model-editor-developer-menu-short.png)


## Add the Model Editor to an application

### Reference the Model Editor project

1. Clone the repository and copy the `DevExpress.ExpressApp.ModelEditor.Blazor` folder near your solution project folders.
1. In Solution Explorer, right-click the **Solution** node and select **Add** > **Existing Project…** to add `DevExpress.ExpressApp.ModelEditor.Blazor.csproj` to your solution.
1. Under the `SolutionName.Blazor.Server` project, right-click the **Dependencies** node and select **Add Project Reference…**. Select `DevExpress.ExpressApp.ModelEditor.Blazor` to add it as a project reference.

### Add the Required Model Editor Services to the Application

Call `AddModelEditor` in the startup code for the Blazor application (`Program.cs` or `Startup.cs`). This method adds the Model Editor module and the required services:

```csharp
using DevExpress.ExpressApp.Blazor.ApplicationBuilder;
// ...
builder.Services.AddXaf(builder.Configuration, xafBuilder => {
    xafBuilder.UseApplication<MySolutionBlazorApplication>();
    xafBuilder.Modules
        // other modules of your application
        .AddModelEditor();
    // ...
});
```

### Add Model Editor Pages to the Application Routes

The Model Editor is available at the `/ModelEditor` route in an application. To make its pages accessible, add the Model Editor module assembly to the route configuration in two places alongside the existing XAF Blazor assembly.

**Routes.razor**:

```razor
<Router AppAssembly="@typeof(Program).Assembly"
        AdditionalAssemblies="[
            typeof(DevExpress.ExpressApp.Blazor.BlazorApplication).Assembly,
            typeof(DevExpress.ExpressApp.ModelEditor.Blazor.ModelEditorBlazorModule).Assembly
        ]"
    @* ... *@
</Router>
```

**Program.cs** or **Startup.cs**:

```csharp
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(DevExpress.ExpressApp.Blazor.BlazorApplication).Assembly,
        typeof(DevExpress.ExpressApp.ModelEditor.Blazor.ModelEditorBlazorModule).Assembly);
```

Run the application, log in, and open the **Tools** tab to see new actions.

![User Menu in the Model Editor](images/model-editor-added-menu.png)

The **Model Layer** drop down specifies the model layer to which the editor applies changes. 

* **End-User Settings ({UserName})** — Defines model differences specific to the current end user. This is the final layer in the model customization hierarchy and takes precedence over settings defined in the preceding layers.
* **Base Administrative Settings** — Defines shared model differences from the database or `Model.XAFML`. This is the first layer in the model customization hierarchy. Changes take effect after the application is restarted.

### Add Additional Model Layer

This section explains how to extend **Model Layer** items with the **Extra Administrative Settings** layer, which defines additional shared model differences from the database. This layer is applied after **Base Administrative Settings** and before **End-User Settings**. Changes take effect immediately upon login.

![User Menu in the Model Editor](images/model-editor-added-shared-menu.png)

```csharp
public sealed class SolutionNameBlazorModule : ModuleBase {
    public SolutionNameBlazorModule() { }

    public override void Setup(XafApplication application) {
        base.Setup(application);
        // ...
        application.CreateCustomUserModelDifferenceStore += Application_CreateCustomUserModelDifferenceStore;
    }

    private void Application_CreateCustomUserModelDifferenceStore(object sender, CreateCustomModelDifferenceStoreEventArgs e) {
        XafApplication application = (XafApplication)sender;
        // The "Extra Administrative Settings" Model Editor layer stores settings shared by all users.
        // These settings are loaded at logon, on top of the current user's model.
        e.AddExtraDiffStore(ExtraAdministrativeSettingsStore.LayerId, new ExtraAdministrativeSettingsStore(application));
        e.Store = new ModelDifferenceDbStore(application, typeof(ModelDifference), false, "Blazor");
        e.Handled = true;
    }

    // Stores shared model settings in a separate database record associated with a user ID
    // that is not assigned to any actual user.
    sealed class ExtraAdministrativeSettingsStore : ModelDifferenceDbStore {
        public const string LayerId = "Extra Administrative Settings";
        public ExtraAdministrativeSettingsStore(XafApplication application)
            : base(application, typeof(ModelDifference), false, "Blazor") { }
        protected override string GetCurrentUserId() => LayerId;
    }
    // ...
}
```

Grant read permissions to user roles so that users can read model differences:

```csharp
public class Updater : ModuleUpdater {
    // ...
    PermissionPolicyRole CreateDefaultRole() {
        PermissionPolicyRole defaultRole = ObjectSpace.FirstOrDefault<PermissionPolicyRole>(role => role.Name == "Default");
        if (defaultRole == null) {
            // The layer for all users (ExtraAdministrativeSettingsStore of the Blazor application)
            defaultRole.AddObjectPermissionFromLambda<ModelDifference>(SecurityOperations.Read, d => d.UserId == "Extra Administrative Settings", SecurityPermissionState.Allow);
            defaultRole.AddObjectPermissionFromLambda<ModelDifferenceAspect>(SecurityOperations.Read, a => a.Owner.UserId == "Extra Administrative Settings", SecurityPermissionState.Allow);
        }
        return defaultRole;
    }
}
```

## Edit a Model at Design Time

Run your application from its project in the Development environment and go to the `/ModelEditorStart` page.

You can then use the browser-based editor to modify the following files in your solution:

* The `Model.xafml` file in the application project and its language-specific files.
* The `Model.DesignedDiffs.xafml` file in each module project that the application project references.

![Developer Menu in the Model Editor](images/model-editor-developer-menu.png)

> **Warning**
> 
> Enable design-time editing only on your own development machine. Anyone who can reach the editor can modify your solution's model files. Never enable it in deployed applications, test environments, or demos, or expose the application's port through forwarding, shared machines, containers, or virtual machines. Keep `EnableDesignTime = true` inside `#if DEBUG` to prevent release builds from enabling it. Do not rely on authentication or a secret URL for protection.

### Enable the Design-Time Editor in the Application

Set `EnableDesignTime` to `true` in the Blazor application code (`Program.cs` or `Startup.cs`). Keep it inside the `#if DEBUG` section so that release builds cannot enable it.

```csharp
#if DEBUG
builder.Services.Configure<DevExpress.ExpressApp.ModelEditor.Blazor.ModelEditorOptions>(
    options => options.EnableDesignTime = true);
#endif
```

## Limitations and Considerations

* **Multi-tenant applications**. Users in a tenant cannot edit the application model, module models, or shared model layers stored outside the tenant database (for example, in files or in-memory storage).
* **Middle-tier security**. The editor remains untested with applications that use a middle-tier security server.
* **Language Management**. The editor does not support adding new languages or displaying translations in a translation grid.
* **Mobile browsers**. The editor targets desktop browsers and does not include a dedicated phone layout. On tablets, you can hide the model tree and application navigation to increase the available editing space.


<!-- feedback -->
## Does This Example Address Your Development Requirements/Objectives?

[<img src="https://www.devexpress.com/support/examples/i/yes-button.svg"/>](https://www.devexpress.com/support/examples/survey.xml?utm_source=github&utm_campaign=XAF-Blazor-ModelEditor&~~~was_helpful=yes) [<img src="https://www.devexpress.com/support/examples/i/no-button.svg"/>](https://www.devexpress.com/support/examples/survey.xml?utm_source=github&utm_campaign=XAF-Blazor-ModelEditor&~~~was_helpful=no)

(you will be redirected to DevExpress.com to submit your response)
<!-- feedback end -->
