using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreInterface.Models.Discount;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Pages.CommonComponents.Dialog;

namespace StoreUI.Pages.Pages.Discounts
{
    public partial class DiscountDetailsViewDialog
    {
        [Inject] protected IDialogService DialogService { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the discount 
        /// whose details are to be displayed in the dialog.
        /// </summary>
        /// 
        /// <param name="DiscountId">
        /// The unique identifier of the discount to be viewed.
        /// This parameter is used to fetch and display the details
        /// of the specific discount in the dialog.
        /// </param>
        [Parameter, Required]
        public string DiscountId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the API service used for performing discount-related operations,
        /// such as fetching, updating, or deleting discount records.
        /// </summary>
        /// 
        /// <param name="DiscountApi">
        /// This parameter provides the instance of <see cref="DiscountsApi"/> used by the dialog
        /// to interact with the backend for all discount management actions.
        /// 
        /// It enables the dialog to retrieve discount details, update discounts, and perform
        /// other discount-related API operations as required.
        /// </param>
        [Parameter, Required]
        public DiscountsApi DiscountApi { get; set; } = new DiscountsApi();

        /// <summary>
        /// Gets or sets the details of the discount to be displayed in the dialog.
        /// </summary>
        /// 
        /// <remarks>
        /// This property holds the <see cref="DiscountModel"/> instance 
        /// representing the details of the discount being viewed in the dialog. 
        /// It is populated when the dialog is initialized and is used to display
        /// all relevant information about the selected discount to the user.
        /// </remarks>
        /// 
        /// <param name="DiscountDetails">
        /// This parameter is used to store and access the details of the discount that is currently
        /// being viewed in the dialog. It allows the UI to bind to the discount's properties and
        /// present them to the user.
        /// </param>
        public DiscountModel DiscountDetails { get; set; } = new DiscountModel();

        /// <summary>
        /// Cacading param of muddialog for dialog view operations.
        /// </summary>
        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        /// <summary>
        /// Indicates whether the discount details are currently being loaded.
        /// </summary>
        /// 
        /// <param name="IsLoading">
        /// This parameter is used to track the loading state of the dialog.
        /// It is set to <c>true</c> when an asynchronous operation, such as
        /// fetching discount details from the API, is in progress.
        /// The UI can bind to this parameter to display loading indicators
        /// or disable user interactions while data is being loaded.
        /// </param>
        private bool IsLoading = false;

        /// <summary>
        /// Indicates whether the discount has been edited in the current dialog session.
        /// </summary>
        /// <param name="IsDiscountEdited">
        /// This parameter is used to track if any changes have been made to the discount details
        /// during the dialog session. It helps determine the appropriate dialog result when closing,
        /// such as whether to signal that an update has occurred or not.
        /// </param>
        private bool IsDiscountEdited = false;

        /// <summary>
        /// Gets the CSS style string for the discount information box.
        /// </summary>
        /// <remarks>
        /// This property returns a string containing the CSS classes used to style the discount information box in the dialog.
        /// </remarks>
        /// <value>
        /// The CSS style string for the discount info box.
        /// </value>
        /// <param name="DiscountInfoBoxStyle">
        /// This parameter is used to provide a consistent set of CSS classes for styling the discount information box.
        /// It ensures that the box has the correct padding, margin, and border styles applied, resulting in a uniform appearance across the UI.
        /// </param>
        private string DiscountInfoBoxStyle =>
            new CssBuilder()
                .AddClass("box-border-style")
                .AddClass("px-4")
                .AddClass("py-2")
                .AddClass("ml-0")
                .AddClass("mb-4")
                .ToString();
                
        /// <summary>
        /// InitializedAsync method.
        /// </summary>
        /// <returns></returns>
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            await FetchDiscountDetails();
        }

        /// <summary>
        /// Closes the discount details dialog.
        /// </summary>
        /// 
        /// <remarks>
        /// This method is used to close the currently open discount
        /// details dialog.
        /// It is called from the UI when the user clicks the close
        /// button on the dialog.
        /// There are no parameters accepted by this method.
        /// </remarks>
        private void OnClickOfClose()
        {
            MudDialog.Close(DialogResult.Cancel());
        }

        /// <summary>
        /// Triggers the edit flow for the discount details dialog.
        /// 
        /// This method is called from the UI when the user clicks 
        /// the edit button on the dialog.
        /// 
        /// It is used to initiate the process of editing the 
        /// currently viewed discount.
        /// </summary>
        private async Task OnClickOfEditDiscount()
        {
            MudDialog.Close(DialogResult.Ok(false));
        }

        /// <summary>
        /// Handles the delete discount action by showing a confirmation
        /// dialog to the user.
        /// 
        /// This method is called from the UI when the user clicks the 
        /// delete button in the discount details dialog.
        /// 
        /// It prompts the user for confirmation before proceeding with
        /// the delete operation.
        /// </summary>
        private async void OnClickOfDeleteDiscount()
        {
            var confirmedByUser = await StoreCommonDialog.ShowDialog(
                DialogService,
                Strings.DeleteDiscount,
                Strings.DeleteDiscountMsg,
                true,
                Strings.Delete,
                Strings.Cancel
            );
            if (confirmedByUser)
            {
                MudDialog.Close(DialogResult.Ok(true));
            }
        }

        /// <summary>
        /// Fetches the details of a specific discount using the DiscountId
        /// parameter.
        /// 
        /// This method is called from the OnInitializedAsync lifecycle method 
        /// to load the discount details when the dialog is initialized.
        /// </summary>
        /// 
        /// <param name="none"></param>
        /// 
        /// This method does not accept any parameters.
        /// 
        /// It returns a Task representing the asynchronous operation of
        /// fetching and updating the discount details.
        private async Task FetchDiscountDetails()
        {
            IsLoading = true;
            var discountModel = await DiscountApi.GetDiscountDetails(DiscountId);
            if (discountModel != null)
            {
                DiscountDetails = discountModel;
            }
            await InvokeAsync(StateHasChanged);
            IsLoading = false;
        }
    }
}
