using Microsoft.Extensions.DependencyInjection;
using StoreUI.Pages.Services.Inactivity;

namespace StoreUI.Pages.Extensions;

/// <summary>
/// Extension methods for registering inactivity-related services into an <see cref="IServiceCollection"/>.
/// Provides convenience methods for registering the services as singletons or scoped instances.
/// </summary>
public static class InactivityServiceCollectionExtensions
{
    /// <summary>
    /// Adds inactivity services with singleton lifetime to the service collection.
    /// </summary>
    /// <param name="services">The service collection to which services will be added.</param>
    /// <param name="configure">An optional action to configure <see cref="InactivityOptions"/>. If null, default options are used.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddInactivityService(this IServiceCollection services,
        Action<InactivityOptions>? configure = null)
    {
        if (configure is not null)
            services.Configure(configure);
        else
            services.Configure<InactivityOptions>(_ => { });

        services.AddSingleton<IActivityEventSource, JsActivityEventSource>();
        services.AddSingleton<IInactivityService, InactivityService>();
        services.AddSingleton<IInactivityConfigurator, InactivityService>();
        return services;
    }

    /// <summary>
    /// Adds inactivity services with scoped lifetime to the service collection.
    /// </summary>
    /// <param name="services">The service collection to which services will be added.</param>
    /// <param name="configure">An optional action to configure <see cref="InactivityOptions"/>. If null, default options are used.</param>
    /// <returns>The original <see cref="IServiceCollection"/> for chaining.</returns>
    public static IServiceCollection AddScopedInactivityService(this IServiceCollection services,
        Action<InactivityOptions>? configure = null)
    {
        if (configure is not null)
            services.Configure(configure);
        else
            services.Configure<InactivityOptions>(_ => { });

        services.AddScoped<IActivityEventSource, JsActivityEventSource>();
        services.AddScoped<IInactivityService, InactivityService>();
        services.AddScoped<IInactivityConfigurator, InactivityService>();
        return services;
    }
}