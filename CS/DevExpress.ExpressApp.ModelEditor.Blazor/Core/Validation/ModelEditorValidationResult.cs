using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ModelEditorValidationResult {
        public static readonly ModelEditorValidationResult NotValidated = new ModelEditorValidationResult(true, false, Array.Empty<ModelEditorValidationMessage>());
        public static readonly ModelEditorValidationResult Valid = new ModelEditorValidationResult(true, true, Array.Empty<ModelEditorValidationMessage>());

        ModelEditorValidationResult(bool isValid, bool wasValidated, IReadOnlyList<ModelEditorValidationMessage> messages) {
            IsValid = isValid;
            WasValidated = wasValidated;
            Messages = messages ?? Array.Empty<ModelEditorValidationMessage>();
        }
        public static ModelEditorValidationResult Invalid(IReadOnlyList<ModelEditorValidationMessage> messages) {
            return new ModelEditorValidationResult(false, true, messages);
        }
        public bool IsValid { get; }
        public bool WasValidated { get; }
        public IReadOnlyList<ModelEditorValidationMessage> Messages { get; }
        public IReadOnlyList<string> GetMessages(string propertyName) {
            List<string> result = new List<string>();
            foreach(ModelEditorValidationMessage message in Messages) {
                if(message.PropertyName == propertyName) {
                    result.Add(message.Message);
                }
            }
            return result;
        }
    }
}
