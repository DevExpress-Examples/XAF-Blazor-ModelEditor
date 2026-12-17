using DevExpress.ExpressApp;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.DC;
using DevExpress.ExpressApp.Editors;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Model.Core;
using DevExpress.ExpressApp.Model.DomainLogics;
using DevExpress.ExpressApp.Model.NodeGenerators;
using DevExpress.ExpressApp.Updating;
using DevExpress.Persistent.BaseImpl.EF;
using System.ComponentModel;

namespace DemoExample.Blazor.Server
{
    [ToolboxItemFilter("Xaf.Platform.Blazor")]
    // For more typical usage scenarios, be sure to check out https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.ModuleBase.
    public sealed class DemoExampleBlazorModule : ModuleBase
    {
        //void Application_CreateCustomModelDifferenceStore(object sender, CreateCustomModelDifferenceStoreEventArgs e) {
        //    e.Store = new ModelDifferenceDbStore((XafApplication)sender, typeof(ModelDifference), true, "Blazor");
        //    e.Handled = true;
        //}
        void Application_CreateCustomUserModelDifferenceStore(object sender, CreateCustomModelDifferenceStoreEventArgs e)
        {
            XafApplication application = (XafApplication)sender;
            // The "Extra Administrative Settings" Model Editor layer stores settings shared by all users.
            // These settings are loaded at logon, on top of the current user's model.
            e.AddExtraDiffStore(ExtraAdministrativeSettingsStore.LayerId, new ExtraAdministrativeSettingsStore(application));
            e.Store = new ModelDifferenceDbStore(application, typeof(ModelDifference), false, "Blazor");
            e.Handled = true;
        }
        // Stores shared model settings in a separate database record associated with a user ID
        // that is not assigned to any actual user.
        sealed class ExtraAdministrativeSettingsStore : ModelDifferenceDbStore
        {
            public const string LayerId = "Extra Administrative Settings";
            public ExtraAdministrativeSettingsStore(XafApplication application)
                : base(application, typeof(ModelDifference), false, "Blazor") { }
            protected override string GetCurrentUserId() => LayerId;
        }
        public DemoExampleBlazorModule()
        {
        }
        public override IEnumerable<ModuleUpdater> GetModuleUpdaters(IObjectSpace objectSpace, Version versionFromDB)
        {
            return ModuleUpdater.EmptyModuleUpdaters;
        }
        public override void Setup(XafApplication application)
        {
            base.Setup(application);
            // Uncomment this code to store the shared model differences (administrator settings in Model.XAFML) in the database.
            // For more information, refer to the following topic: https://docs.devexpress.com/eXpressAppFramework/113698/
            //application.CreateCustomModelDifferenceStore += Application_CreateCustomModelDifferenceStore;
            application.CreateCustomUserModelDifferenceStore += Application_CreateCustomUserModelDifferenceStore;
        }
    }
}
