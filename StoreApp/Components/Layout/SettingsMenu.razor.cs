using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Components.Layout
{
    public partial class SettingsMenu
    {
        [CascadingParameter] ISettingsHandleCallBack SettingsMenuService {get;set;}
        private List<string> MenuItems { get; set; } = new List<string>();

        
        private void OnMenuItemClick(string menuItem)
        {
            SettingsMenuService?.HandleClick(menuItem);
        }
       
    }
    public interface ISettingsHandleCallBack
    {
        public void HandleClick(string menuItem);
    }

}
