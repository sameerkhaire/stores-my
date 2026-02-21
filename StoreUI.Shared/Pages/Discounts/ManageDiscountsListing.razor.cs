using MudBlazor;
using StoreInterface.Models.Discount;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Layouts;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Discounts
{
    public partial class ManageDiscountsListing : AuthPageBase
    {

        /// <summary>
        /// API client for managing discount-related operations.
        /// 
        /// What is use of this param:
        /// - Provides methods to interact with the backend for discount management.
        /// - Used to fetch, create, update, and delete discount records.
        /// - Centralizes all discount API calls for this page.
        /// </summary>
        private DiscountsApi DiscountApi { get; set; } = new DiscountsApi();

        /// <summary>
        /// This param is bound with the search field loader.
        /// 
        /// triggered when search is in progress.
        /// </summary>
        private bool IsShowLoader = true;

        /// <summary>
        /// Stores the current search text entered by the user for 
        /// discounts listing.
        /// 
        /// Use of this param:
        /// - Holds the value typed in the search field for filtering 
        /// discounts records.
        /// - Passed to API requests to fetch discounts matching 
        /// the search criteria.
        /// - Controls the display of filtered results based on user 
        /// input.
        /// </summary>
        private string SearchText = string.Empty;

        /// <summary>
        /// Stores the current page number for the discounts listing.
        /// 
        /// Use of this param:
        /// - Tracks which page of discounts records is currently 
        /// being displayed.
        /// - Used to fetch the correct subset of discounts from 
        /// the API when paginating.
        /// - Controls the pagination UI and navigation between pages.
        /// - Reset to 1 when filters or search criteria are changed 
        /// to show results from the first page.
        /// </summary>
        private int CurrentPage = 1;

        /// <summary>
        /// Stores the number of rows to display per page in the 
        /// discounts listing.
        /// 
        /// Use of this param:
        /// - Controls the pagination size for discounts records.
        /// - Determines how many discounts are shown on each page.
        /// - Passed to API requests to fetch the correct subset 
        /// of discounts.
        /// - Can be adjusted to allow users to view more or fewer 
        /// records per page.
        /// </summary>
        private int RowsPerPage = 10;

        /// <summary>
        /// Stores the total number of pages available for the discounts 
        /// listing.
        /// 
        /// Use of this param:
        /// - Tracks the total number of pages based on the current
        /// filter and search criteria.
        /// - Used to control pagination UI and navigation between 
        /// pages.
        /// - Updated whenever discount records are fetched from 
        /// the API.
        /// - Ensures correct display of page numbers and enables/disables 
        /// pagination controls.
        /// </summary>
        private int NumberOfPages;

        /// <summary>
        /// Initialized method called when launched the screen.
        /// </summary>
        /// <returns></returns>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Transactions;
            }
            await IsBusyFor(async () =>
            {
                await FetchAllDiscountRecords();
            });
        }

        /// <summary>
        /// Returns the inverse value of the <c>IsShowLoader</c> flag to 
        /// indicate whether the loader should be displayed in the discounts
        /// listing UI.
        /// 
        /// What is use of this method:
        /// - This method is used to determine the visibility of the 
        /// loader/spinner in the discounts listing page.
        /// - It provides a convenient way to bind the loader state to 
        /// UI elements, ensuring the loader is shown or hidden based on
        /// ongoing operations.
        /// 
        /// From where it is being called:
        /// - Called from the discounts listing page's UI, typically bound 
        /// to loader visibility logic in the .razor file.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="bool"/> indicating whether the loader
        /// should be shown (true) or hidden (false).
        /// </summary>
        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        /// <summary>
        /// Handles the logic for adding a new discount record.
        /// 
        /// What is use of this param:
        /// - Initiates the process to add a new discount by calling
        /// the API.
        /// - Prepares a discount model and sends it to the backend
        /// for creation.
        /// - Refreshes the discount listing after successful creation.
        /// 
        /// From where it is being called:
        /// - Called from the discounts listing page's UI, typically 
        /// bound to the "Add Discount" button click event.
        /// </summary>
        private async Task OnClickOfAddDiscount()
        {
            await OpenDiscountPopup();
         }

        private async Task OpenDiscountPopup(DiscountModel data = null)
        {
            var parameters = new DialogParameters<AddEditDiscountPopup>
            {
                { dialog => dialog.DiscountData, data },
            };
            var options = new DialogOptions()
            {
                BackdropClick = true,
                CloseButton = false,
                NoHeader = true,
                MaxWidth = MaxWidth.Medium,
                CloseOnEscapeKey = true,
                FullWidth = true,
                BackgroundClass = "my-custom-class"
            };
            var dialog = await DialogService.ShowAsync<AddEditDiscountPopup>(string.Empty, parameters, options);
            var result = await dialog.Result;
            if (result != null && !result.Canceled)
            {
                await FetchAllDiscountRecords();
            }
        }

        /// <summary>
        /// Handles the logic for viewing a discount's details in a 
        /// dialog.
        /// 
        /// What is use of this param:
        /// - Opens a dialog to display the details of the selected 
        /// discount.
        /// - Allows the user to view, and potentially delete, the 
        /// discount from the dialog.
        /// - If the dialog returns a positive result, triggers the 
        /// deletion of the discount record.
        /// 
        /// From where it is being called:
        /// - Called from the discounts listing page's UI, typically 
        /// bound to the "View" button or action for a discount record.
        /// 
        /// <param name="discount">
        /// The discount model representing the discount to be viewed and potentially deleted.
        /// </param>
        private async void OnClickOfViewDiscount(DiscountModel discount)
        {
            var parameters = new DialogParameters<DiscountDetailsViewDialog>
            {
                {dialog => dialog.DiscountId, discount.DiscountId},
                {dialog => dialog.DiscountApi, DiscountApi},
            };
            var options = new DialogOptions()
            {
                BackdropClick = true,
                CloseButton = false,
                NoHeader = true,
                MaxWidth = MaxWidth.Medium,
                CloseOnEscapeKey = true,
                FullWidth = true,
                BackgroundClass = "my-custom-class"
            };
            var dialog = await DialogService.ShowAsync<DiscountDetailsViewDialog>(string.Empty, parameters, options);
            var result = await dialog.Result;
            if (result != null && !result.Canceled)
            {
                var returnedResult = await dialog.GetReturnValueAsync<bool>();
                if (returnedResult)
                {
                    await IsBusyFor(async () =>
                    {
                        await DiscountApi.DeleteDiscount(discount, CurrentPage, RowsPerPage, SearchText);
                    });
                }
                else
                {
                    await OnClickOfEditDiscount(discount);
                }
            }
        }

        /// <summary>
        /// Handles the logic for editing a discount record.
        /// 
        /// What is use of this param:
        /// - Initiates the process to edit an existing discount by opening the discount popup dialog.
        /// - Passes the selected discount model to the popup for editing.
        /// - After editing, the discount listing can be refreshed if changes are made.
        /// 
        /// From where it is being called:
        /// - Called from the discounts listing page's UI, typically bound to the "Edit" button or action for a discount record.
        /// 
        /// <param name="discount">
        /// The discount model representing the discount to be edited.
        /// </param>
        private async Task OnClickOfEditDiscount(DiscountModel discount)
        {
            await OpenDiscountPopup(discount);
        }

        /// <summary>
        /// Handles the logic for deleting a discount record.
        /// 
        /// What is use of this param:
        /// - Initiates the process to delete a discount by showing a 
        /// confirmation dialog to the user.
        /// - If the user confirms, calls the API to delete the selected
        /// discount record.
        /// - Used to remove a discount from the listing and backend.
        /// 
        /// From where it is being called:
        /// - Called from the discounts listing page's UI, typically bound
        /// to the "Delete" button or action for a discount record.
        /// 
        /// <param name="discount">
        /// The discount model representing the discount to be deleted.
        /// </param>
        private async Task OnClickOfDeleteDiscount(DiscountModel discount)
        {
            var isConfirmedByUserForDelete = await ShowDialog(
                Strings.DeleteDiscount,
                Strings.DeleteDiscountMsg,
                true,
                Strings.Delete,
                Strings.Cancel
            );
            if (isConfirmedByUserForDelete)
            {
                await IsBusyFor(async () => 
                { 
                    await DiscountApi.DeleteDiscount(discount, CurrentPage, RowsPerPage, SearchText);
                });
            }
        }

        /// <summary>
        /// Handles the logic for toggling the active status of a discount 
        /// record.
        /// 
        /// What is use of this param:
        /// - Updates the 'Active' status of the given discount model when
        /// the user toggles the switch.
        /// - Fetches the latest discount details from the backend and updates
        /// the record accordingly.
        /// - Ensures the UI reflects the updated status after the operation.
        /// 
        /// From where it is being called:
        /// - Called from the discounts listing page's UI, typically bound to 
        /// the switch control for activating or deactivating a discount.
        /// 
        /// <param name="isActive">
        /// The new active status (true for active, false for inactive) set by 
        /// the user.
        /// </param>
        /// <param name="discount">
        /// The discount model whose active status is being changed.
        /// </param>
        private void OnDiscountSwitchChange(bool isActive, DiscountModel discount)
        {
            discount.Active = isActive;
            Task.Run(async () =>
            {
                var discountDetails = await DiscountApi.GetDiscountDetails(discount.DiscountId);
                if (discountDetails != null)
                {
                    discountDetails.Active = discount.Active;
                    await DiscountApi.UpdateDiscount(discountDetails);
                    _ = InvokeAsync(StateHasChanged);
                }
            });
        }

        
        /// <summary>
        /// Handles the logic when the search text is changed in the discounts listing page.
        /// 
        /// What is use of this param:
        /// - Updates the search text used to filter discount records.
        /// - Resets the current page to 1 to show results from the beginning.
        /// - Triggers fetching of discount records based on the new search criteria.
        /// 
        /// From where it is being called:
        /// - Called from the discounts listing page's UI, typically bound to the search field's text changed event.
        /// 
        /// <param name="searchText">
        /// The new search text entered by the user for filtering discount records.
        /// </param>
        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                IsShowLoader = false;
                SearchText = searchText;
                CurrentPage = 1;
                await FetchAllDiscountRecords();
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error in OnSearchTextChanged: {e.StackTrace}");
            }
            finally
            {
                IsShowLoader = true;
            }
        }

        /// <summary>
        /// Fetches all discount records based on the current page, rows per page,
        /// and search text.
        /// 
        /// What is use of this param:
        /// - Retrieves the list of discounts from the backend using the current 
        /// pagination and search criteria.
        /// - Updates the total number of pages available for the discounts listing.
        /// - Ensures the UI reflects the latest discount data and pagination state.
        /// 
        /// From where it is being called:
        /// - Called internally from this page's logic, such as during initialization,
        /// after creating, updating, or deleting a discount, and when search or pagination 
        /// changes.
        /// 
        /// <returns>
        /// Returns a <see cref="Task"/> representing the asynchronous operation.
        /// </returns>
        /// </summary>
        private async Task FetchAllDiscountRecords()
        {
            var request = DiscountApi.GetDiscountSearchRequest(CurrentPage, RowsPerPage, SearchText);
            NumberOfPages = await DiscountApi.GetAllDiscountRecords(request);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Handles the page change event for the transaction listing.
        /// 
        /// What is use of this method:
        /// - This method is used to update the current page number and 
        /// fetch the corresponding transaction records from the API.
        /// - It ensures that the transaction list is refreshed according 
        /// to the selected page in the pagination UI.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically 
        /// bound to the pagination control's page change event.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="i"/>: The new page number selected by the user.
        /// </summary>
        private async void PageChanged(int i)
        {
            await IsBusyFor(async () =>
            {
                try
                {
                    CurrentPage = i;
                    await IsBusyFor(async () =>
                    {
                        await FetchAllDiscountRecords();
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.ToString());
                }
                finally
                {
                    await InvokeAsync(StateHasChanged);
                }
            });
        }

        /// <summary>
        /// This method contains the general implementation of the dialog 
        /// which is used in multiple places.
        /// 
        /// This dialog shows the informative dialog to the user. As StoreGeneralDialog
        /// this method is userful for showing any warning, updates or any information to
        /// the user.
        /// </summary>
        /// 
        /// <param name="title">
        /// This param contains the title of the dialog to be visible when dialog is open.
        /// </param>
        /// 
        /// <param name="contentText">
        /// This param contains the dialog text to be shown in the dialog.
        /// </param>
        /// 
        /// <param name="showNegativeButton">
        /// This param asks whether there shall be the negative button or not.
        /// </param>
        /// 
        /// <param name="positiveBtnText">
        /// This param asks for the text to be shown on the positive button.
        /// </param>
        /// 
        /// <param name="negativeBtnText">
        /// This param asks for the text to be shown on the negative button.
        /// </param>
        /// 
        /// <returns>
        /// True : If user has given positive response.
        /// False : If user has given negative response.
        /// </returns>
        private async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton, string positiveBtnText, string? negativeBtnText)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, contentText },
                { dialog => dialog.PositiveBtnTxt, positiveBtnText },
                { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, showNegativeButton},
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
        }
    }

    public enum DiscountDetailStatusEnum
    {
        Close,
        Delete,
        Edit
    }
}
