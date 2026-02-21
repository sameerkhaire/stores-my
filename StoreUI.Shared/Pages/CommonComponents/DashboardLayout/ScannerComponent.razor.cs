using Blazored.SessionStorage;
using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Color;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using System.ComponentModel.DataAnnotations;


namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class ScannerComponent: BaseWidgetComponent
    {
        public string ScannerIcon { get; set; } = AppStrings.HomeScanner;

        /// <summary>
        /// On Click event use to multiple screen and call from Home screen.
        /// 
        /// </summary>
        [Parameter, Required]
        public EventCallback OnClickOfScannerButton { get; set; }

        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        /// <summary>
        /// This parameter contains the dashboard layout id which is associated with [ScreenLayoutDetailsModel]
        /// </summary>
        [Parameter, Required]
        public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

        /// <summary>
        /// This method used for call back functionality.
        /// </summary>
        /// <param name="screenLayoutListModel"></param>
        /// <returns></returns>
        private async Task OnClickOfScanner()
        {
            await OnClickOfScannerButton.InvokeAsync();
        }

        /// <summary>
        /// Setting width and height of switch button.
        /// </summary>
        /// <returns></returns>
        private string GetButtonWidthHeight()
        {
            return  Utilities.GetButtonWidthHeight(ScreenLayoutData);
        }

        private string GetIconStyle()
        {
            return Utilities.GetIconStyle(ScreenLayoutData);
                //$"margin-left:6px;margin-bottom:4px;color:{ScreenLayoutData.LayoutSwitchModel?.FontSelectedColor?.Value};font-size:{ScreenLayoutData.LayoutSwitchModel?.FontSize}";
        }


        /// <summary>
        /// This will return the style for the settings icon
        /// </summary>
        /// <returns></returns>
        private string GetSettingIconColor()
        {
            return Utilities.GetSettingIconColor(ScreenLayoutData);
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
