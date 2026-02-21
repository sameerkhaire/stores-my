using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using MudBlazor;

namespace StoreApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            var customTheme = new MudTheme
            {
                PaletteLight = new PaletteLight
                {
                    Primary = "#313d38",
                    Secondary = "#3CBEAE",
                    Tertiary = "#FFFFFF",
                    White = "#FFFFFF",
                    Background = "#f9f9f9",
                    AppbarBackground = "#313d38",
                    TextPrimary = "#000000",
                    TextSecondary = "#ffffff",
                }
            };

            builder.Services.AddSingleton<MudTheme>(customTheme);
            builder.Services.AddMudServices();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
    		builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
