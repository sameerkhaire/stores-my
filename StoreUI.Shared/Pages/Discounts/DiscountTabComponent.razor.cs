using Microsoft.AspNetCore.Components;
using StoresUI.Shared;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.Discounts
{
    public partial class DiscountTabComponent
    {
        [Parameter] public bool IsDiscountTabSelected { get; set; } = false;
        [Parameter, Required]
        public EventCallback<int> OnTabChanged { get; set; }

        private void OnTabSelected(int index)
        {
            OnTabChanged.InvokeAsync(index);
        }

        private string GetButtonStyle(bool IsSelected)
        {
            if (IsSelected)
            {
                return $"text-transform:none; padding-left: 4px; padding-right: 4px; padding-top: 2px; padding-bottom: 2px; color: {AppColors.SecondaryGreen}; background-color: {AppColors.SecondaryGreenHighTranparent}; width: 100%; ";
            }
            else
            {
                return $"text-transform:none; padding-left: 4px; padding-right: 4px; padding-top: 2px; padding-bottom: 2px; color: {AppColors.HintGray}; background-color: {AppColors.FullTransparent}; width: 100%;";
            }
        }
    }
}
