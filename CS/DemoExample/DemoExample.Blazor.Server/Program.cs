using DemoExample.Blazor.Server;
using DemoExample.Blazor.Server.Components;
using DemoExample.Blazor.Server.Services;
using DevExpress.ExpressApp;
using DevExpress.ExpressApp.ApplicationBuilder;
using DevExpress.ExpressApp.Blazor;
using DevExpress.ExpressApp.Blazor.ApplicationBuilder;
using DevExpress.ExpressApp.Blazor.DesignTime;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Design;
using DevExpress.ExpressApp.Security;
using DevExpress.ExpressApp.Utils;
using DevExpress.Persistent.Base;
using DevExpress.Persistent.BaseImpl.EF.PermissionPolicy;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

if (ContainsArgument(args, "help") || ContainsArgument(args, "h"))
{
    Console.WriteLine("Updates the database when its version does not match the application's version.");
    Console.WriteLine();
    Console.WriteLine($"    {Assembly.GetExecutingAssembly().GetName().Name}.exe --updateDatabase [--forceUpdate --silent]");
    Console.WriteLine();
    Console.WriteLine("--forceUpdate - Marks that the database must be updated whether its version matches the application's version or not.");
    Console.WriteLine("--silent - Marks that database update proceeds automatically and does not require any interaction with the user.");
    Console.WriteLine();
    Console.WriteLine($"Exit codes: 0 - {DBUpdaterStatus.UpdateCompleted}");
    Console.WriteLine($"            1 - {DBUpdaterStatus.UpdateError}");
    Console.WriteLine($"            2 - {DBUpdaterStatus.UpdateNotNeeded}");
    return 0;
}
DevExpress.ExpressApp.Blazor.Editors.LookupPropertyEditor.DefaultUseViewMode = true;
DevExpress.ExpressApp.FrameworkSettings.DefaultSettingsCompatibilityMode = DevExpress.ExpressApp.FrameworkSettingsCompatibilityMode.Latest;
DevExpress.ExpressApp.Security.SecurityStrategy.AutoAssociationReferencePropertyMode = DevExpress.ExpressApp.Security.ReferenceWithoutAssociationPermissionsMode.AllMembers;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(typeof(Microsoft.AspNetCore.SignalR.HubConnectionHandler<>), typeof(ProxyHubConnectionHandler<>));

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CircuitHandler, CircuitHandlerProxy>();
builder.Services.AddXaf(builder.Configuration, xafBuilder =>
{
    xafBuilder.UseApplication<DemoExampleBlazorApplication>();
    xafBuilder.Modules
        .AddConditionalAppearance()
        .AddValidation(options =>
        {
            options.AllowValidationDetailsAccess = false;
        })
        .Add<DemoExample.Module.DemoExampleModule>()
        .Add<DemoExampleBlazorModule>()
        .AddModelEditor(options =>
        {
#if DEBUG
            // The design time edits the files of the solution (Model.xafml, Model.DesignedDiffs.xafml): keep it out of a release build.
            // It is on only when the application also runs from its project folder in the Development environment
            // (the launch profiles do both): open /ModelEditorStart.
            options.EnableDesignTime = true;
#endif
        });
    xafBuilder.ObjectSpaceProviders
        .AddSecuredEFCore(options =>
        {
            options.PreFetchReferenceProperties();
        })
        .WithDbContext<DemoExample.Module.BusinessObjects.DemoExampleEFCoreDbContext>((serviceProvider, options) =>
        {
            // Uncomment this code to use an in-memory database. This database is recreated each time the server starts. With the in-memory database, you don't need to make a migration when the data model is changed.
            // Do not use this code in production environment to avoid data loss.
            // We recommend that you refer to the following help topic before you use an in-memory database: https://docs.microsoft.com/en-us/ef/core/testing/in-memory
            //options.UseInMemoryDatabase();
            string connectionString = null;
            if (builder.Configuration.GetConnectionString("ConnectionString") != null)
            {
                connectionString = builder.Configuration.GetConnectionString("ConnectionString");
            }
#if EASYTEST
            if(builder.Configuration.GetConnectionString("EasyTestConnectionString") != null) {
                connectionString = builder.Configuration.GetConnectionString("EasyTestConnectionString");
            }
#endif
            ArgumentNullException.ThrowIfNull(connectionString);
            options.UseConnectionString(connectionString);
        })
        .AddNonPersistent();
    xafBuilder.Security
        .UseIntegratedMode(options =>
        {
            options.Lockout.Enabled = true;

            options.RoleType = typeof(PermissionPolicyRole);
            // ApplicationUser descends from PermissionPolicyUser and supports the OAuth authentication. For more information, refer to the following topic: https://docs.devexpress.com/eXpressAppFramework/402197
            // If your application uses PermissionPolicyUser or a custom user type, set the UserType property as follows:
            options.UserType = typeof(DemoExample.Module.BusinessObjects.ApplicationUser);
            // ApplicationUserLoginInfo is only necessary for applications that use the ApplicationUser user type.
            // If you use PermissionPolicyUser or a custom user type, comment out the following line:
            options.UserLoginInfoType = typeof(DemoExample.Module.BusinessObjects.ApplicationUserLoginInfo);
            options.Events.OnSecurityStrategyCreated += securityStrategy =>
            {
                // Use the 'PermissionsReloadMode.NoCache' option to load the most recent permissions from the database once
                // for every DbContext instance when secured data is accessed through this instance for the first time.
                // Use the 'PermissionsReloadMode.CacheOnFirstAccess' option to reduce the number of database queries.
                // In this case, permission requests are loaded and cached when secured data is accessed for the first time
                // and used until the current user logs out.
                // See the following article for more details: https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Security.SecurityStrategy.PermissionsReloadMode.
                ((SecurityStrategy)securityStrategy).PermissionsReloadMode = PermissionsReloadMode.NoCache;
            };
        })
        .AddPasswordAuthentication(options =>
        {
            options.IsSupportChangePassword = true;
        });
});
var authentication = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
});
authentication.AddCookie(options =>
{
    options.LoginPath = "/LoginPage";
});

WebApplication app = builder.Build();
if (ContainsArgument(args, "updateDatabase"))
{
    using (var serviceScope = app.Services.CreateScope())
    {
        return serviceScope.ServiceProvider.GetRequiredService<DevExpress.ExpressApp.Utils.IDBUpdater>().Update(ContainsArgument(args, "forceUpdate"), ContainsArgument(args, "silent"));
    }
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. To change this for production scenarios, see: https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), appBuilder => appBuilder.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));
app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.UseXaf();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(BlazorApplication).Assembly, typeof(DevExpress.ExpressApp.ModelEditor.Blazor.ModelEditorBlazorModule).Assembly);
app.MapXafEndpoints();
app.MapControllers();
app.Run();
return 0;

bool ContainsArgument(string[] args, string argument)
{
    return args.Any(arg => arg.TrimStart('/').TrimStart('-').ToLower() == argument.ToLower());
}
