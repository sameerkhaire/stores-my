using System.Runtime.InteropServices;

namespace AndroidBindingMoby
{
    public static class NativeLibraryWrapper
    {
        [DllImport("native-lib")]
        public static extern void performNativeCall(Action<string> callback);

        public static void PerformNativeCall(Action<string> callback)
        {
            Console.WriteLine("PerformedNativeCallWrapper==========>");
            performNativeCall(callback);
        }
    }

}
