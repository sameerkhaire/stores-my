using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StoreUI.Pages.Logging;

namespace StoreUI.Pages.Extensions;

/// <summary>
/// Service collection extension methods for registering logging services in web/Blazor hosts.
/// </summary>
public static partial class LoggingServiceCollectionExtensions
{

    /// <summary>
    /// Registers the web logging infrastructure into the provided <see cref="IServiceCollection"/>.
    /// This includes the <see cref="LoggingConfiguration"/>, <see cref="ILogService"/>, <see cref="ILoggerProvider"/>.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add logging services to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddWebLogging(this IServiceCollection services)
    {
        // Build configuration instance
        var config = new LoggingConfiguration();

        // Add target when required.

        services.AddSingleton(config);
        services.AddSingleton<ILogService, LogService>(sp =>
        {
            var cfg = sp.GetRequiredService<LoggingConfiguration>();
            return new LogService(cfg);
        });

        services.AddSingleton<ILoggerProvider>(sp => (LogService)sp.GetRequiredService<ILogService>());

        return services;
    }
}
