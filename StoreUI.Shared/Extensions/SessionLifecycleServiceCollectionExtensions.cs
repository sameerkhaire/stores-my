using Microsoft.Extensions.DependencyInjection;
using StoreUI.Pages.Interfaces.Session;
using StoreUI.Pages.Services.Session;
using StoreUI.Pages.Services.Session.Initializers;

namespace StoreUI.Pages.Extensions;

public static class SessionLifecycleServiceCollectionExtensions
{
    public static IServiceCollection AddSessionLifecycle(this IServiceCollection services)
    {
        
        //Initializers
        AddSessionInitializer<HeaderSessionInitializer>(services);
        AddSessionInitializer<InactivitySessionInitializer>(services);
        AddSessionInitializer<SwitchLayoutSessionInitializer>(services);
        //Add more initializers here

        
        //Lifecycle Service
        services.AddSingleton<ISessionLifecycleService, SessionLifecycleService>();

        return services;
    }


    private static IServiceCollection AddSessionInitializer<TInitializer>(this IServiceCollection services)
        where TInitializer : class, ISessionInitializer
    {
        services.AddSingleton<ISessionInitializer, TInitializer>();
        return services;
    }

}
