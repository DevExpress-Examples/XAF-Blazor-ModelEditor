using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ModelEditorFlagsEditorBase : ModelEditorPropertyEditorBase {
        protected IEnumerable<Enum> Flags {
            get {
                foreach(Enum flag in Enum.GetValues(Row.UnderlyingType)) {
                    ulong bits = ToBits(flag);
                    if(bits != 0 && (bits & (bits - 1)) == 0) {
                        yield return flag;
                    }
                }
            }
        }
        ulong CurrentBits { get { return Row.Value == null ? 0 : ToBits(Row.Value); } }
        protected bool IsSet(Enum flag) {
            return (CurrentBits & ToBits(flag)) != 0;
        }
        static ulong ToBits(object value) {
            switch(Convert.GetTypeCode(value)) {
                case TypeCode.SByte:
                    return unchecked((byte)Convert.ToSByte(value, CultureInfo.InvariantCulture));
                case TypeCode.Int16:
                    return unchecked((ushort)Convert.ToInt16(value, CultureInfo.InvariantCulture));
                case TypeCode.Int32:
                    return unchecked((uint)Convert.ToInt32(value, CultureInfo.InvariantCulture));
                case TypeCode.Int64:
                    return unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture));
                default:
                    return Convert.ToUInt64(value, CultureInfo.InvariantCulture);
            }
        }
        protected Task OnFlagChanged(Enum flag, bool set) {
            ulong flagBits = ToBits(flag);
            ulong bits = set ? CurrentBits | flagBits : CurrentBits & ~flagBits;
            return Context.SetValue(Enum.ToObject(Row.UnderlyingType, bits));
        }
    }
}
