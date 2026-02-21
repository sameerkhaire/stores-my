using MudBlazor;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
    

namespace Common.Components.Layout
{

    public partial class NavMenu
    {
        [Parameter] public List<MenuItem> MenuItems { get; set; } = new List<MenuItem>();

        [CascadingParameter] public INavigationHandler NavigationHandler { get; set; }

        private void OnMenuClick(string href)
        {
            NavigationHandler?.HandleMenuClick(href);
        }

        public class MenuItem
        {
            public string Name { get; set; }
            public string Href { get; set; }
            public string Icon { get; set; }
        }
    }

    public interface INavigationHandler
    {
        void HandleMenuClick(string href);
    }

}
