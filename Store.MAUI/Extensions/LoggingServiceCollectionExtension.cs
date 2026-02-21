using StoreUI.Pages.Logging;
using Microsoft.Extensions.Logging;
using Store.MAUI.Services.Logging.LogTarget;

namespace Store.MAUI.Extensions;

/// <summary>
/// Extension methods to configure and register the application's logging stack for MAUI apps.
/// </summary>
public static partial class LoggingServiceCollectionExtension
{
    /// <summary>
    /// Configures the MAUI <see cref="MauiAppBuilder"/> to use the application's logging configuration and providers.
    /// Registers the <see cref="LoggingConfiguration"/>, <see cref="ILogService"/>, <see cref="ILoggerProvider"/>,
    /// and <see cref="ILogExportService"/> into the service collection.
    /// </summary>
    /// <param name="builder">The <see cref="MauiAppBuilder"/> to configure.</param>
    /// <returns>The original <see cref="MauiAppBuilder"/> for chaining.</returns>
    public static MauiAppBuilder UseStoreLogging(this MauiAppBuilder builder)
    {

        // Minimum log level
        builder.Logging.SetMinimumLevel(LogLevel.Trace);

        // Build configuration instance
        var config = new LoggingConfiguration();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Add File target
        config.AddTarget(
            LogLevel.Trace,
            LogLevel.Critical,
            new FileLogTarget(),
            categoryPattern: "StoreUI.*");

        builder.Services.AddSingleton(config);
        builder.Services.AddSingleton<ILogService, LogService>(sp =>
        {
            var cfg = sp.GetRequiredService<LoggingConfiguration>();
            return new LogService(cfg);
        });

        builder.Services.AddSingleton<ILoggerProvider>(sp => (LogService)sp.GetRequiredService<ILogService>());

        return builder;
    }
}
