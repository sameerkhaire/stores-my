using Blazored.LocalStorage;
using Blazored.SessionStorage;
using Common.Utility.Models.Configs;
using Common.Utility.Utils.Busy;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using Store.MAUI.Services;
using Store.WebAssembly;
using Store.WebAssembly.Services;
using StoreUI.Pages.App;
using StoreUI.Pages.Extensions;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;
using StoreUI.Pages.Pages.Authentication;
using StoreUI.Pages.Services;
using StoreUI.Pages.Services.Drawer;
using StoreUI.Pages.Services.Event;
using StoreUI.Pages.Services.Inactivity.MultiTabs;
using StoreUI.Pages.Services.Sharing;
using StoreUI.Shared.Utils;
using TextCopy;
using AuthenticationService = StoreUI.Pages.Services.AuthenticationService;
using StoreUI.Pages.Navigation.State;
using MudBlazor;
using StoreUI.Pages.Resources;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
var services = builder.Services;
var configuration = builder.Configuration;

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Define a custom theme
var storeTheme = new StoreTheme();
//Custom default error messages
services.AddLogging(logging =>
{
    logging.AddFilter("Microsoft.AspNetCore.Components.WebView", LogLevel.Trace);
    //logging.SetMinimumLevel(LogLevel.Trace);
});
services.AddSingleton(storeTheme);
services.AddScoped<IBarcodeHelper, BarcodeHelper>();
services.AddMudServices(config =>
{
    config.SnackbarConfiguration.ShowCloseIcon = false;
    config.SnackbarConfiguration.VisibleStateDuration = 2000;
    config.SnackbarConfiguration.ShowTransitionDuration = 600;
    config.SnackbarConfiguration.HideTransitionDuration = 250;
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter;
});
services.AddSingleton<IHostEnvironment, HostEnvironment>();

services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Add appsettings.json configuration settings in DI container
services
    .Configure<ApiSettings>(options => configuration.GetSection("ApiSettings").Bind(options))
    .Configure<PaymentPluginSettings>(options => configuration.GetSection("PaymentPluginSettings").Bind(options));

services.InjectClipboard();
services.AddBlazoredSessionStorageAsSingleton();
services.AddBlazoredLocalStorageAsSingleton();
services.AddSingleton<IAppState, AppState>();
services.AddSingleton<IWidgetState, WidgetState>();
services.AddSingleton<HomePageCallbackService>();
services.AddSingleton<SharedHeaderStateService>();
services.AddSingleton<IAppStorageService, WebStorageService>();
services.AddSingleton<IAuthenticationService, AuthenticationService>();
services.AddSingleton<IStoreInitializationService, StoreInitializationService>();
services.AddSingleton<IAppPersistentStorageService, WebPersistentStorageService>();
services.AddSingleton<IAppState, AppState>();
services.AddSingleton<IWidgetState, WidgetState>();
services.AddSingleton<ISwitchLayoutService, SwitchLayoutService>();
services.AddSingleton<IFileSaver, FileSaverAndroid>();
services.AddSingleton<IUrlService, BlazorUrlService>();
services.AddTransient<XlsxFileCloner>();
services.InjectClipboard();
services.AddSingleton<IClipboardService, Store.WebAssembly.Services.ClipboardService>();
services.AddSingleton<IPrintService, PrintService>();
services.AddScoped<IResetPasswordState, ResetPasswordState>();
services.AddScoped<ICameraService, CameraServiceWeb>();
builder.Services.AddSingleton<ButtonLayoutSyncService>();
builder.Services.AddSingleton<IItemsRepository, TerminalItemsRepository>();
builder.Services.AddSingleton<IButtonLayoutsRepository, ButtonLayoutsRepository>();
builder.Services.AddSingleton<IBackgroundSyncQueue, BackgroundSyncQueue>();
builder.Services.AddTransient<BusyState>();
builder.Services.AddSessionLifecycle();
services.AddSingleton<IUsbPrinterService>(sp => new UsbPrinterService());
services.AddSingleton<IBlePrinterService>(sp => new BlePrinterService());
services.AddSingleton<ICardReaderService>(sp => new CardReaderService());
builder.Services.AddTimerService();
builder.Services.AddSingleton<IEventExpiryMonitor, DrawerEventExpiryMonitor>();
builder.Services.AddSingleton<IDrawerService, DrawerService>();
builder.Services.AddSingleton<PendingBarcodeStore>();
services.AddSingleton<IDownloadService>(sp => new DownloadService());
services.AddSingleton<IShareService, WebShareService>();
services.AddScoped<RoleEditCreateState>();
services.AddSingleton<NavigationState>();
services.AddSingleton<IPlatformService>(sp => new WebPlatformService());
services.AddSingleton<IVersionService>(sp => new VersionService(sp.GetRequiredService<IPlatformService>()));

// Inactivity service
builder.Services.AddSingleton<IMultiTabInActivitySync, MultiTabInactivitySync>();
builder.Services.AddInactivityService(configure: options =>
{
    options.AutoStart = false;
    options.Events =
    [
        "mousemove", "mousedown", "keydown", "scroll", "touchstart", "wheel",
        "visibilitychange", "focus"
    ];
});

// Logging
builder.Services.AddWebLogging();

// Pagination service
builder.Services.AddScoped<IPaginationService, PaginationService>();

builder.Services.AddSingleton<ITwoFactorService, TwoFactorService>();

var host = builder.Build();

// Make DI container reachable for static JS entrypoints
AppServices.Services = host.Services;

await host.RunAsync();
