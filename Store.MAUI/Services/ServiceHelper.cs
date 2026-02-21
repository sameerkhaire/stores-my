using System;
using Microsoft.Extensions.DependencyInjection;

namespace Store.MAUI.Services
{
    /// <summary>
    /// Helper class to access DI services from non-DI contexts
    /// </summary>
    public static class ServiceHelper
    {
        public static IServiceProvider Services { get; private set; }

        public static void Initialize(IServiceProvider serviceProvider)
        {
            Services = serviceProvider;
        }

        /// <summary>
        /// Get service of type T from the DI container
        /// </summary>
        public static T GetService<T>() where T : class
        {
            if (Services == null)
            {
                throw new InvalidOperationException("ServiceHelper is not initialized. Call Initialize method first.");
            }

            return Services.GetService<T>();
        }
    }
}