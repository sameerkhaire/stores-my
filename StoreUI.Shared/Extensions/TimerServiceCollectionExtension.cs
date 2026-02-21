using Microsoft.Extensions.DependencyInjection;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Services;

namespace StoreUI.Pages.Extensions;

public static class TimerServiceCollectionExtension
{
    /// <summary>
    /// Adds the shared timer service (single underlying System.Threading.Timer).
    /// </summary>
    /// <param name="services">DI container.</param>
    /// <param name="coalesceWindow">
    /// Optional window used to fire callbacks slightly early to batch very close due times (default 5ms).
    /// Pass null to use default inside PriorityTimerService or TimeSpan.Zero to disable.
    /// </param>
    public static IServiceCollection AddTimerService(
        this IServiceCollection services,
        TimeSpan? coalesceWindow = null)
    {
        services.AddSingleton<ITimerService>(_ => new TimerService(coalesceWindow));
        return services;
    }
}