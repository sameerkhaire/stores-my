using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using StoreUI.Pages.Layouts;

namespace StoreUI.Shared.Components.Common
{
    public class CustomRouteView : RouteView
    {
        [Inject]
        private NavigationManager NavigationMgrObj { get; set; }
        public CustomRouteView()
        {
        }
        protected override void Render(RenderTreeBuilder builder)
        {
            if (NavigationMgrObj.ToBaseRelativePath(NavigationMgrObj.Uri).StartsWith("Plugin/", StringComparison.OrdinalIgnoreCase))
            {
                DefaultLayout = typeof(PluginLayout);
            }
            base.Render(builder);
        }
    }
}
