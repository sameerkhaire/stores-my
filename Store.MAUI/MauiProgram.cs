using BarcodeScanning;
using Camera.MAUI;
using Common.Utility.Models.Configs;
using Common.Utility.Utils.Busy;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Configuration;
using Mopups.Hosting;
using MudBlazor;
using MudBlazor.Services;
using Store.MAUI.Extensions;
using Store.MAUI.Services;
using Store.MAUI.Services.Sharing;
using StoreUI.Pages.App;
using StoreUI.Pages.Extensions;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation.State;
using StoreUI.Pages.Pages.Authentication;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;
using StoreUI.Pages.Resources;
using StoreUI.Pages.Services;
using StoreUI.Pages.Services.Drawer;
using StoreUI.Pages.Services.Event;
using StoreUI.Pages.Services.Sharing;
using StoreUI.Shared.Utils;
using AuthenticationService = StoreUI.Pages.Services.AuthenticationService;

namespace Store.MAUI;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        var services = builder.Services;
        var configuration = builder.Configuration;
        builder
            .UseMauiApp<App>()
            .UseMauiCameraView()
            .UseBarcodeScanning()
            .ConfigureMopups()
            .UseMauiCommunityToolkit()
            .UseStoreLogging()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        var storeTheme = new StoreTheme();

        services.AddMauiBlazorWebView();

        services.AddSingleton(storeTheme);
        services.AddScoped<IBarcodeHelper,BarcodeHelper>();
        services.AddScoped<RoleEditCreateState>();
        services.AddMudServices(config =>
        {
            config.SnackbarConfiguration.ShowCloseIcon = false;
            config.SnackbarConfiguration.VisibleStateDuration = 2000;
            config.SnackbarConfiguration.ShowTransitionDuration = 600;
            config.SnackbarConfiguration.HideTransitionDuration = 250;
            config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter;
        });

        services.AddSingleton<IAppState, AppState>();
        services.AddSingleton<IPrintService, PrintService>();
        services.AddSingleton<HomePageCallbackService>();
        services.AddSingleton<SharedHeaderStateService>();
        services.AddSingleton<IHostEnvironment, HostEnvironment>();
        services.AddSingleton<IClipboardService, ClipboardService>();
        services.AddSingleton<IAppStorageService, MauiStorageService>();
        services.AddSingleton<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<ISwitchLayoutService, SwitchLayoutService>();
        services.AddSingleton<IStoreInitializationService, StoreInitializationService>();
        services.AddSingleton<IAppState, AppState>();
        services.AddSingleton<IPrintService, PrintService>();
        services.AddSingleton<IFileSaver, FileSaverAndroid>();
        services.AddTransient<XlsxFileCloner>();
        services.AddSingleton<ICameraService, CameraService>();
        services.AddSingleton<IUrlService, MauiUrlService>();

        services.AddSingleton<IAppPersistentStorageService, MauiPersistentStorageService>();
        services.AddScoped<IResetPasswordState, ResetPasswordState>();
        
        // Add appsettings.json configuration settings in DI container
        services
            .Configure<ApiSettings>(options => configuration.GetSection("ApiSettings").Bind(options))
            .Configure<PaymentPluginSettings>(options => configuration.GetSection("PaymentPluginSettings").Bind(options));
        services.AddSingleton<IWidgetState, WidgetState>();
        services.AddSingleton<ButtonLayoutSyncService>();
        services.AddSingleton<IItemsRepository, TerminalItemsRepository>();
        services.AddSingleton<IButtonLayoutsRepository, ButtonLayoutsRepository>();
        services.AddSingleton<IBackgroundSyncQueue, BackgroundSyncQueue>();
        services.AddTransient<BusyState>();
        services.AddSingleton<NavigationState>();
        services.AddSingleton<PendingBarcodeStore>();
#if ANDROID
        services.AddSingleton<IDownloadService>(sp => new Platforms.Android.Services.DownloadService());
        services.AddSingleton<ICardReaderService>(sp => new Platforms.Android.Services.CardReaderService());
        services.AddSingleton<IUsbPrinterService>(sp => new Platforms.Android.Services.UsbPrinterService());
        services.AddSingleton<IBlePrinterService>(sp => new Platforms.Android.Services.BlePrinterService());
#elif IOS
        services.AddSingleton<IDownloadService>(sp => new Platforms.iOS.Services.DownloadService());
        services.AddSingleton<ICardReaderService>(sp => new Platforms.iOS.Services.CardReaderService());
        services.AddSingleton<IUsbPrinterService>(sp => new Platforms.iOS.Services.UsbPrinterService());
        services.AddSingleton<IBlePrinterService>(sp => new Platforms.iOS.Services.BlePrinterService());
#endif
        services.AddSessionLifecycle();

        services.AddSingleton<IEventExpiryMonitor, DrawerEventExpiryMonitor>();
        services.AddSingleton<IDrawerService, DrawerService>();
        services.AddSingleton<IShareService, MauiShareService>();
        services.AddTimerService();
        services.AddSingleton<IPlatformService>(sp => new MauiPlatformService());
        services.AddSingleton<IVersionService>(sp => new VersionService(sp.GetRequiredService<IPlatformService>()));

        // Inactivity service
        builder.Services.AddScopedInactivityService(configure: o =>
        {
            o.AutoStart = false;
            o.Events =
            [
                "pointerdown", "pointermove", "pointerup",
                    "touchstart", "touchmove", "touchend",
                    "scroll", "keydown", "click", "mousemove",
                    "wheel", "visibilitychange"
            ];
        });
        
        builder.Services.AddScoped<IPaginationService, PaginationService>();

        builder.Services.AddSingleton<ITwoFactorService, TwoFactorService>();

        // If the `DownloadHandler` class is defined in a different namespace or project, ensure the correct namespace is imported.
        // If the class is missing entirely, you need to define it or add the required reference to the project.
#if DEBUG
        services.AddBlazorWebViewDeveloperTools();
#endif

#if !DEBUG
        NLog.LogManager.SuspendLogging();
#endif
        return builder.Build();
    }
}
