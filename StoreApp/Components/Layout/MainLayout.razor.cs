using Common.Components.Layout;
using MudBlazor;

namespace StoreWeb.Components.Layout
{
    public partial class MainLayout : INavigationHandler, ISettingsHandleCallBack
    {
        private string searchText = string.Empty;
        public bool IsOpen = false;
        public string SearchText = "";
        private void ToggleDrawer()
        {
            IsOpen = !IsOpen;
        }

        private List<Common.Components.Layout.NavMenu.MenuItem> menuItems = new List<Common.Components.Layout.NavMenu.MenuItem>(){
                new Common.Components.Layout.NavMenu.MenuItem { Name = "Home", Href = "/", Icon = Icons.Material.Filled.Home },
                new Common.Components.Layout.NavMenu.MenuItem { Name = "About", Href = "/about", Icon = Icons.Material.Filled.Info }
         };
        private List<string> SetingMenu = new List<string> { "Item1", "Item2", "Item3" };


        public void HandleMenuClick(string href)
        {
            // Your logic for handling the menu click
            Console.WriteLine($"Menu clicked with href: {href}");
        }

        public void OpenSettings()
        {

        }

        public void HandleClick(string menuItem)
        {

        }
        public void OpenButtonLayoutScreen()
        {

        }
    }
}
