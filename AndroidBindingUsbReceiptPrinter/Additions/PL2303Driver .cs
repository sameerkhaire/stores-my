using Android.Runtime;
using Java.Interop;

namespace Com.RT.Printerlibrary.Driver.Usb.RW {

    public partial class PL2303Driver : USBSerialDriver
    {

        // Nested Java enum: pl2303_type
        [global::Android.Runtime.Register("com/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type", DoNotGenerateAcw = true)]
        public sealed partial class Pl2303_type : global::Java.Lang.Enum
        {

            [Register("type_0")]
            public static Pl2303_type? Type0
            {
                get
                {
                    const string __id = "type_0.Lcom/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type;";
                    var __v = _members.StaticFields.GetObjectValue(__id);
                    return GetObject<Pl2303_type>(__v.Handle, JniHandleOwnership.TransferLocalRef);
                }
            }

            [Register("type_1")]
            public static PL2303Driver.Pl2303_type? Type1
            {
                get
                {
                    const string __id = "type_1.Lcom/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type;";
                    var __v = _members.StaticFields.GetObjectValue(__id);
                    return GetObject<Pl2303_type>(__v.Handle, JniHandleOwnership.TransferLocalRef);
                }
            }

            [Register("HX")]
            public static PL2303Driver.Pl2303_type? Hx
            {
                get
                {
                    const string __id = "HX.Lcom/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type;";
                    var __v = _members.StaticFields.GetObjectValue(__id);
                    return GetObject<Pl2303_type>(__v.Handle, JniHandleOwnership.TransferLocalRef);
                }
            }

            static readonly JniPeerMembers _members = new XAPeerMembers("com/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type", typeof(Pl2303_type));

            internal static IntPtr class_ref
            {
                get { return _members.JniPeerType.PeerReference.Handle; }
            }

            protected override IntPtr ThresholdClass
            {
                get { return _members.JniPeerType.PeerReference.Handle; }
            }

            protected override System.Type ThresholdType
            {
                get { return _members.ManagedPeerType; }
            }

            internal Pl2303_type(IntPtr javaReference, JniHandleOwnership transfer) : base(javaReference, transfer) { }

            // ====== Java static method: valueOf(String) ======
            [Register("valueOf", "(Ljava/lang/String;)Lcom/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type;", "")]
            public static unsafe Pl2303_type? ValueOf(string? name)
            {
                const string __id = "valueOf.(Ljava/lang/String;)Lcom/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type;";
                IntPtr native_name = JNIEnv.NewString(name);
                try
                {
                    JniArgumentValue* __args = stackalloc JniArgumentValue[1];
                    __args[0] = new JniArgumentValue(native_name);
                    var __rm = _members.StaticMethods.InvokeObjectMethod(__id, __args);
                    return GetObject<Pl2303_type>(__rm.Handle, JniHandleOwnership.TransferLocalRef);
                }
                finally
                {
                    JNIEnv.DeleteLocalRef(native_name);
                }
            }

            // ====== Java static method: values() ======
            [Register("values", "()[Lcom/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type;", "")]
            public static unsafe Pl2303_type[]? Values()
            {
                const string __id = "values.()[Lcom/rt/printerlibrary/driver/usb/rw/PL2303Driver$pl2303_type;";
                var __rm = _members.StaticMethods.InvokeObjectMethod(__id, null);
                return (Pl2303_type[]?)JNIEnv.GetArray(__rm.Handle, JniHandleOwnership.TransferLocalRef, typeof(Pl2303_type));
            }
        }
    }
}
