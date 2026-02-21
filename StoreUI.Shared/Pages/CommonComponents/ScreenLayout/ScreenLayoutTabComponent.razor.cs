using Microsoft.AspNetCore.Components;
using StoresUI.Shared;
using StoresUI.Shared.Utils;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.CommonComponents.ScreenLayout
{
    public partial class ScreenLayoutTabComponent
    {

        /// <summary>
        /// On Click event for Mobile tab click by user.
        /// 
        /// </summary>
        [Parameter]
        public EventCallback<ScreenLayoutDeviceTypeEnum> OnSelectionOfTab { get; set; }




        /// <summary>
        /// This param is used to identify the type of the device is selected from the tab
        /// 
        /// Using this, it would be easy to identify the view whether it is web, mobile or 
        /// tablet is selected.
        /// 
        /// This enum contains 3 values.
        /// 
        /// Web = 0
        /// Mobile = 1
        /// Tablet = 2
        /// 
        /// </summary>
        private ScreenLayoutDeviceTypeEnum _deviceTypeEnum;
        public ScreenLayoutDeviceTypeEnum CurrentSelectedDeviceTypeEnum
        {
            get
            {
                return _deviceTypeEnum;
            }
            set
            {
                this._deviceTypeEnum = value;
            }
        }




        /// <summary>
        /// This function will be called to fetch the latest styling of the button.
        /// 
        /// Depending upon the current selected tab enum, this method returns respective
        /// style for the button.
        /// </summary>
        /// <param name="screenLayoutDeviceType">
        /// This method requires int value indicating the Enum instance bound to an Int value.
        /// </param>
        /// <returns>
        /// As a return type is string, it returns entire string of style value back to the 
        /// component to provide the dynamic string.
        /// </returns>
        private string GetButtonStyle(int screenLayoutDeviceType)
        {
            if (screenLayoutDeviceType == (int)CurrentSelectedDeviceTypeEnum)
            {
                return $"text-transform:none; padding-left: 8px; padding-right: 8px; padding-top: 4px; padding-bottom: 4px; color: {AppColors.SecondaryGreen}; background-color: {AppColors.SecondaryGreenHighTranparent}; width: 215px; font-weight: 500;";
            }
            else
            {
                return $"text-transform:none; padding-left: 8px; padding-right: 8px; padding-top: 4px; padding-bottom: 4px; color: {AppColors.HintGray}; background-color: {AppColors.White}; width: 215px; font-weight: 500;";
            }
        }




        /// <summary>
        /// This method for web tab.
        /// </summary>
        public async void OnClickOfWebTab()
        {
            CurrentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Web;
            await OnSelectionOfTab.InvokeAsync(CurrentSelectedDeviceTypeEnum);
        }




        /// <summary>
        /// This method use for mobile tab.
        /// </summary>
        public async void OnClickOfMobileTab()
        {
            CurrentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Mobile;
            await OnSelectionOfTab.InvokeAsync(CurrentSelectedDeviceTypeEnum);
        }




        /// <summary>
        /// This method used for tablet tab.
        /// </summary>
        public async void OnClickOfTabletTab()
        {
            CurrentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Tablet;
            await OnSelectionOfTab.InvokeAsync(CurrentSelectedDeviceTypeEnum);
        }
    }
}
