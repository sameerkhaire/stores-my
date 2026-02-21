using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using StoreUI.Pages.Interfaces;

namespace Store.WebAssembly.Services
{
    public class HostEnvironment : IHostEnvironment
    {
        private readonly IWebAssemblyHostEnvironment _hostingEnvironment;

        public HostEnvironment(IWebAssemblyHostEnvironment hostEnvironment)
        {
            _hostingEnvironment = hostEnvironment;
        }

        string IHostEnvironment.Environment => _hostingEnvironment.Environment;

        string IHostEnvironment.BaseAddress => _hostingEnvironment.BaseAddress;
    }
}
