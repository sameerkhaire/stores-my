using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreInterface.Models.Discount;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Discounts
{
    public partial class StoresDiscountInformationTabView
    {
        /// <summary>
        /// Gets or sets the CSS class to be applied to the root MudGrid 
        /// of this component.
        /// </summary>
        /// 
        /// <param name="Class">
        /// This parameter allows the parent component to specify one or more CSS classes
        /// that will be applied to the root MudGrid element of the StoresDiscountInformationTabView.
        /// Use this parameter to customize the appearance or layout of the component
        /// when it is used in different contexts.
        /// </param>
        [Parameter]
        public string Class { get; set; } = string.Empty;


        /// <summary>
        /// Gets or sets the discount details to be displayed in the tab view.
        /// </summary>
        /// 
        /// <param name="DiscountDetail">
        /// This parameter is used to provide the details of the discount that
        ///  // will be shown in the StoresDiscountInformationTabView component.
        ///  
        /// It is used to populate the UI with information such as description, 
        ///  //value, limits, and validity period of the discount.
        /// </param>
        [Parameter]
        public DiscountModel DiscountDetail { get; set; } = new DiscountModel();


        /// <summary>
        /// Gets or sets the DiscountsApi instance used by this component.
        /// </summary>
        /// 
        /// <param name="DiscountApi">
        /// This parameter provides the API service for discount-related
        /// operations.
        ///  
        /// It is used by the component to format and display discount date/time fields
        /// and can be used for other discount data operations as needed.
        /// </param>
        [Parameter]
        public DiscountsApi DiscountApi { get; set; } = new DiscountsApi();

        /// <summary>
        /// Returns a formatted string representing the discount value
        /// based on the DiscountDetail property.
        ///  
        /// This method is used to display the discount value in the UI,
        /// specifically in the StoresDiscountInformationTabView.razor 
        /// component.
        /// 
        /// It is called from the markup of this component to show the
        /// discount value in a label-value pair.
        /// </summary>
        /// 
        /// <returns>
        /// Returns a string representing the discount value, which could 
        /// be a percentage, an amount, both, or a dash if neither is set.
        /// </returns>
        private string? GetDiscountValue()
        {
            if (DiscountDetail.Amount != default(decimal) && DiscountDetail.Percentage != default(decimal))
            {
                return $"{DiscountDetail.Percentage}% + {Utilities.GetPriceRange(DiscountDetail.Amount, null)}";
            }
            else if (DiscountDetail.Amount != default(decimal))
            {
                return Utilities.GetPriceRange(DiscountDetail.Amount, null);
            }
            else if (DiscountDetail.Percentage != default(decimal))
            {
                return $"{DiscountDetail.Percentage}%";
            }
            else
            {
                return Strings.Dash;
            }
        }
    }
}
