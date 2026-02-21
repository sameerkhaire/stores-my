using Blazored.SessionStorage;
using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Color;
using StoresUI.Shared;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class PageNavigationWidgetComponent: BaseWidgetComponent
    {
        /// <summary>
        /// This prop use for receive parameter from Home screen.
        /// </summary>
        [Parameter,Required]
        public string PageNavigationPath { get; set; }

        [Parameter, Required]
        public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        /// <summary>
        /// On Click event use to multiple screen and call from Home screen.
        /// 
        /// </summary>
        [Parameter,Required]
        public EventCallback<string?> OnSelectionOfConfiguration { get; set; }

        /// <summary>
        /// When user click on button then this method invoke.
        /// </summary>
        /// <returns></returns>
        public async Task OnClickOfConfiguration()
        {
            await OnSelectionOfConfiguration.InvokeAsync(PageNavigationPath);
        }

        public string GetSettingIconColor()
        {
            return Utilities.GetSettingIconColor(ScreenLayoutData);
        }


        /// <summary>
        /// Setting width and height of button.
        /// </summary>
        /// <returns></returns>
        private string GetButtonWidthHeight()
        {
            return Utilities.GetButtonWidthHeight(ScreenLayoutData);
        }

        private string GetIconStyle()
        {
            return Utilities.GetIconStyle(ScreenLayoutData);
            //$"margin-left:6px;margin-bottom:4px;color:{ScreenLayoutData.LayoutSwitchModel?.FontSelectedColor?.Value};font-size:{ScreenLayoutData.LayoutSwitchModel?.FontSize}";
        }

        protected override async Task OnInitializedAsync()
        {
            
            if (ScreenLayoutData.LayoutSwitchModel == null)
            {
                ScreenLayoutData.LayoutSwitchModel = new LayoutSwitchModel
                {
                    BackgroundSelectedColor = new ColorModel() { Name = "Deep Teal", Value = AppColors.SecondaryGreen },
                    FontSelectedColor = new ColorModel() { Name = "White", Value = AppColors.White },
                    FontSize = Utilities.GetFontSize().First()
                };
            }
            var cacheKey = $"{DashboardLayoutIdWithDeviceType}-{ScreenLayoutData.Identifier}";

            var layoutSwitchModel = await SessionStorageService!.GetItemAsync<LayoutSwitchModel>(cacheKey);

            if (layoutSwitchModel != null)
            {
                ScreenLayoutData.LayoutSwitchModel = layoutSwitchModel;
            }

        }
    }
}
