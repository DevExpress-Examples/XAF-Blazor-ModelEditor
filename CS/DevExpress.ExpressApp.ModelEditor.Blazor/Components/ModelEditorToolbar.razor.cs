using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using DevExpress.Blazor;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorToolbarBase : ModelEditorPartBase<ModelEditorToolbarState> {
        static readonly IReadOnlyDictionary<string, object> primaryItem = new Dictionary<string, object> {
            { nameof(DxToolbarItem.RenderStyle), ButtonRenderStyle.Primary },
            { nameof(DxToolbarItem.CssClass), "xaf-primary-toolbar-btn" }
        };

        [Parameter] public ModelEditorToolbarState State { get; set; } = ModelEditorToolbarState.None;
        [Parameter] public Func<ModelEditorCommand, Task> Execute { get; set; } = null!;
        [Parameter] public Func<Type, Task> Add { get; set; } = null!;

        private protected override ModelEditorToolbarState Shown { get { return State; } }
        private protected static IReadOnlyList<IReadOnlyList<ModelEditorCommandItem>> Groups { get { return ModelEditorCommands.Toolbar; } }
        private protected IReadOnlyDictionary<string, object>? GetOwnParameters(ModelEditorCommandItem item) {
            if(item.IsPrimary) {
                return primaryItem;
            }
            if(item.GroupName == null) {
                return null;
            }
            return new Dictionary<string, object> {
                { nameof(DxToolbarItem.Checked), item.IsChecked(State) },
                { nameof(DxToolbarItem.GroupName), item.GroupName }
            };
        }
    }
}
