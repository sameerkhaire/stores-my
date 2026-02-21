using Android.App;
using Android.Runtime;
using Java.Lang;
using Java.IO;
using Java.Lang;
using File = Java.IO.File;
using Android.Util;
using NewBindingAndroid;

namespace Store.MAUI
{
    [Application]
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        public override void OnCreate()
        {
            base.OnCreate();
            var ctx = this.ApplicationContext!;
            var baseDir = ctx.GetExternalFilesDir(null)!;
            var logDir = new File(baseDir, "fis/tripossdk/log");
            if (!logDir.Exists()) logDir.Mkdirs();

            // Define log file path
            File logFile = new File(baseDir, "triPOSSDK.log");
            // Create the file if it doesn’t exist
            if (!logFile.Exists())
            {
                if (logFile.CreateNewFile())
                {
                    Log.Debug("Log4jHelper", "Created new log file: " + logFile.Path);
                }
                else
                {
                    Log.Debug("Log4jHelper", "Failed to create log file: " + logFile.Path);
                }
            }

            // 1) Tell vendor XML what ${filename} is
            JavaSystem.SetProperty("filename", logDir.AbsolutePath);
            JavaSystem.SetProperty("log4j2.debug", "true");
            JavaSystem.SetProperty("log4j2.enableXInclude", "false");
            JavaSystem.SetProperty("log4j2.statusLevel", "WARN");
            JavaSystem.SetProperty("log4j2.disable.jmx", "true");
            DotNetBinding.Instance?.ConfigureLog(ctx);
            DotNetBinding.Instance?.InitLog();
        }
    }
}
