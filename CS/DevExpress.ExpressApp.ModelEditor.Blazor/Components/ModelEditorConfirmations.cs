using System;
using System.Threading.Tasks;
using DevExpress.ExpressApp.Blazor.Services;
using DevExpress.ExpressApp.Blazor.Templates;
using Microsoft.Extensions.DependencyInjection;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorConfirmations {
        readonly IServiceProvider serviceProvider;
        readonly Func<string?> getTitle;
        IPopupComponentTemplatesSource? popups;
        int open;
        internal ModelEditorConfirmations(IServiceProvider serviceProvider, Func<string?> getTitle) {
            this.serviceProvider = serviceProvider;
            this.getTitle = getTitle;
        }
        IPopupComponentTemplatesSource? Popups {
            get { return popups ??= serviceProvider.GetService<IPopupComponentTemplatesSource>(); }
        }
        internal bool IsOpen { get { return open > 0; } }
        internal bool ShowsPopups { get { return Popups?.HasContent == true; } }
        internal async Task<bool> AskAsync(string message) {
            IPopupComponentTemplatesSource? source = Popups;
            if(source == null) {
                return true;
            }
            ConfirmationDialogTemplate dialog = new ConfirmationDialogTemplate {
                Message = message,
                Title = getTitle(),
                ConfirmCaption = ModelEditorTexts.DialogYes,
                CancelCaption = ModelEditorTexts.DialogNo
            };
            ((IServiceProviderClient)dialog).SetServiceProvider(serviceProvider);
            TaskCompletionSource<bool> answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            void Answer(bool confirmed) {
                dialog.YesClick = null;
                dialog.NoClick = null;
                dialog.CloseClick = null;
                source.Unregister(dialog);
                answer.TrySetResult(confirmed);
            }
            dialog.YesClick = () => Answer(true);
            dialog.NoClick = () => Answer(false);
            dialog.CloseClick = () => Answer(false);
            open++;
            try {
                source.Register(dialog);
                return await answer.Task;
            }
            finally {
                open--;
            }
        }
    }
}
