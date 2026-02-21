using StoreUI.Pages.Interfaces;

namespace Store.MAUI.Services
{
    public class HostEnvironment : IHostEnvironment
    {
        public HostEnvironment() { }

        string IHostEnvironment.Environment => Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? string.Empty;

        string IHostEnvironment.BaseAddress => string.Empty;
    }
}
