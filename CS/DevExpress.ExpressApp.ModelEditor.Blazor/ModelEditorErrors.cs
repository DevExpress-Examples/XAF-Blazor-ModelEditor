using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Security;
using DevExpress.ExpressApp.Actions;
using DevExpress.ExpressApp.Model;
using DevExpress.ExpressApp.Utils;
using Tracing = DevExpress.Persistent.Base.Tracing;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public static class ModelEditorErrors {
        [return: NotNullIfNotNull(nameof(exception))]
        public static string? GetText(Exception? exception, bool showDetails) {
            Exception? actual = Unwrap(exception);
            if(actual == null) {
                return null;
            }
            if(showDetails || actual is (ModelException and not ModelDeserializationException) or IUserFriendlyException or SecurityException) {
                return actual.Message;
            }
            return ModelEditorTexts.ErrorOccurred;
        }
        static Exception? Unwrap(Exception? exception) {
            Exception? actual = exception;
            while((actual is TargetInvocationException or ActionExecutionException or AggregateException { InnerExceptions.Count: 1 }) && actual.InnerException != null) {
                actual = actual.InnerException;
            }
            return actual;
        }
        internal static string? GetUserFriendlyText(Exception exception) {
            return Unwrap(exception) is IUserFriendlyException userFriendly ? ((Exception)userFriendly).Message : null;
        }
        internal static void LogWithoutMessages(Exception exception, string tracingMessage) {
            if(!Tracing.LogSensitiveData) {
                exception.Data[Tracing.TracingExceptionMessage] = tracingMessage;
                HideInnerMessages(exception);
            }
            Tracing.Tracer.LogError(exception);
        }
        static void HideInnerMessages(Exception exception) {
            if(exception is AggregateException aggregate) {
                foreach(Exception inner in aggregate.InnerExceptions) {
                    HideMessages(inner);
                }
            }
            else if(exception.InnerException != null) {
                HideMessages(exception.InnerException);
            }
        }
        static void HideMessages(Exception exception) {
            exception.Data[Tracing.TracingExceptionMessage] = exception.GetType().FullName;
            HideInnerMessages(exception);
        }
    }
}
