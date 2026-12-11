using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    sealed class ModelEditorNoRender : IHandleEvent {
        static readonly ModelEditorNoRender instance = new ModelEditorNoRender();
        public Task HandleEventAsync(EventCallbackWorkItem item, object? arg) {
            return item.InvokeAsync(arg);
        }
        internal static EventCallback Callback(Func<Task> callback) {
            return EventCallback.Factory.Create(instance, () => callback());
        }
        internal static EventCallback<T> Callback<T>(Func<T, Task> callback) {
            return EventCallback.Factory.Create<T>(instance, (T value) => callback(value));
        }
        internal static EventCallback<T> Callback<T>(Action callback) {
            return EventCallback.Factory.Create<T>(instance, () => callback());
        }
    }
}
