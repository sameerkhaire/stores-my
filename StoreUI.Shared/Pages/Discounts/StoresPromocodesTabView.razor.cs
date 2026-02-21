using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Discount;

namespace StoreUI.Pages.Pages.Discounts
{
    public partial class StoresPromocodesTabView
    {
        /// <summary>
        /// Gets or sets the CSS class to be applied to the component.
        /// </summary>
        /// 
        /// <param name="Class">
        /// This parameter allows you to specify additional CSS classes
        /// for custom styling of the component.
        ///  
        /// Use this parameter to control the appearance or layout of the
        /// component from the parent context.
        /// </param>
        [Parameter]
        public string Class { get; set; } = string.Empty;


        /// <summary>
        /// Gets or sets the discount details to be displayed and managed 
        ///  //in the promocodes tab view.
        /// </summary>
        /// 
        /// <param name="DiscountDetail">
        /// This parameter provides the <see cref="DiscountModel"/>
        /// instance containing all relevant information about the discount,
        /// including its codes, usage limits, and status.
        ///   
        /// It is used to populate the promocodes table and to update the 
        /// discount details when changes are made (such as toggling code status).
        /// </param>
        [Parameter]
        public DiscountModel DiscountDetail { get; set; } = new DiscountModel();

        /// <summary>
        /// Gets or sets the DiscountsApi instance used for performing 
        /// discount-related API operations.
        /// </summary>
        /// 
        /// <param name="DiscountApi">
        /// This parameter provides the <see cref="DiscountsApi"/> 
        /// instance that is used to interact with the backend API for discount management.
        /// 
        /// Use this parameter to perform actions such as updating, retrieving,
        /// or deleting discount records, as well as checking user permissions related to discounts.
        /// </param>
        [Parameter]
        public DiscountsApi DiscountApi { get; set; } = new DiscountsApi();

        /// <summary>
        /// Handles the status change of a promocode (active/inactive) when toggled via the UI.
        /// This method is called from the MudSwitch component in the promocodes table row when a user toggles the status of a promocode.
        /// It updates the 'Active' property of the given DiscountCodeValueModel and triggers an API call to persist the change.
        /// </summary>
        /// 
        /// <param name="isActive">The new active status (true for active, false for inactive) set by the user via the switch.</param>
        /// <param name="code">The DiscountCodeValueModel instance representing the promocode whose status is being changed.</param>
        private void OnCodeStatusChanged(bool isActive, DiscountCodeValueModel code)
        {
            //Todo : here, API call to update the code status...
            code.Active = isActive;
            Task.Run(async () =>
            {
                await DiscountApi.UpdateDiscount(DiscountDetail);
                _ = InvokeAsync(StateHasChanged);
            });
        }
    }
}
