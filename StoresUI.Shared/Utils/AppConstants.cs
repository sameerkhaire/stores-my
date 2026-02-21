namespace StoresUI.Shared.Utils
{
    public class AppConstants
    {
        public const long FileSize1_5MBLimitInBytes = 1536000;
        public const long FileSize2MBLimitInBytes = 2000000;
        public const long MaxFileSizeForUploadOperation = 20 * 1024 * 1024; // 20 MB in bytes
        public const long MaxFileSizeForUploadOperationInMB = 20;
        public static string dashboardData = "";
        public static string buttonLayoutData = "";
        public static List<string> screenlayoutData = new List<string>();
        public static double ScreenHeight = 0;
        public static double ScreenWidth = 0;

        public static string ImageUploadFailedMessage = "Something went wrong while selecting the image, please try again";
        public static string ImageProcessingFailedMessage = "Something went wrong while processing the image, please try again";
        public static string BarcodeNotFount = "There was problem reading barcode from image, please try again or select different image";

        public static string ScanningGenericError = "Something went wrong in scanning barcode, please try again";
        public static string BarcodeFormatUnsupported = "Scanned barcode format is not valid, please scan valid barcode i.e UPC-A";

        public static string BarcodeGenerationException = "Something went wrong while generating the barcode. Please try again";



       
        public static int ScreenSize { get; set; }

        public static int LargeButtonSize => GetLargeButtonSize(ScreenSize);
        public static int MediumButtonSize => GetMediumButtonSize(ScreenSize);
        public static int SmallButtonSize => GetSmallButtonSize(ScreenSize);

        private static int GetLargeButtonSize(int currentscreenlayout)
        {
            return currentscreenlayout switch
            {
                (int)ScreenLayoutDeviceTypeEnum.Web => 200,
                (int)ScreenLayoutDeviceTypeEnum.Tablet => 200,
                (int)ScreenLayoutDeviceTypeEnum.Mobile => 200,
            };
        }
        private static int GetMediumButtonSize(int currentscreenlayout)
        {
            return currentscreenlayout switch
            {
                (int)ScreenLayoutDeviceTypeEnum.Web => 152,
                (int)ScreenLayoutDeviceTypeEnum.Tablet => 152,
                (int)ScreenLayoutDeviceTypeEnum.Mobile => 152,
            };
        }
        private static int GetSmallButtonSize(int currentscreenlayout)
        {
            return currentscreenlayout switch
            {
                (int)ScreenLayoutDeviceTypeEnum.Web => 120,
                (int)ScreenLayoutDeviceTypeEnum.Tablet => 120,
                (int)ScreenLayoutDeviceTypeEnum.Mobile => 120,
            };
        }

        public static class SecureStorageKeys
        {
            public const string AuthTokenKey = "authToken";
            public const string DefaultPrinter = "defaultPrinter";
        }

        public static class SessionStorageKeys
        {
            public const string DashboardLayoutId = "dashboardLayoutId";
            public const string DashboardLayoutConfigsKey = "DashboardLayoutConfigsKey";
        }

        public static class EventKeys
        {
            public const string SelectedDashboardLayoutChanged = "SelectedDashboardLayoutChanged";
            public const string DashboardLayoutConfigChanged = "DashboardLayoutConfigChanged";
            public const string SessionTimeout = "SessionTimeout";
            public const string InactivityWarning = "InactivityWarning";
            public const string InactivityTimeout = "InactivityTimeout";
        }

        public static class StateKeys
        {
            public const string CurrentDrawer = "CurrentDrawer";
            public const string DrawerOpen = "DrawerOpen";
            public const string HeaderEventUpdate = "HeaderEventUpdate";
            public const string InactivityWarning = "InactivityWarning";
        }

        public static class TerminalConfigKeys
        {
            public const string DeviceConfig = "DeviceConfig";
        }
    }
}
