using Common.Utility.Models.Inventory.Item;
using Common.Utility.Models.Inventory.ManageQuantityAndPrice;
using FluentValidation.Results;
using MudBlazor;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.QuantityAndPrice;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout.ItemModifiers;
using StoreUI.Pages.Pages.InventoryFeature.Items;
using StoreUI.Pages.Pages.Transaction;
using System.Threading.Tasks;
using static Google.Rpc.Context.AttributeContext.Types;
using static MudBlazor.CategoryTypes;

namespace StoreUI.Pages.Pages.Settings.ManageQuantityAndPrice
{
    public partial class ManageQuantityAndPriceListLayout : AuthPageBase
    {
        /// <summary>
        /// What is this param:
        /// An instance of the API helper/service that encapsulates calls and data transformations
        /// related to quantity and price operations (categories, item lists, selection state, requests).
        /// 
        /// What is the use of this param:
        /// Used to fetch category and item data, build request objects for updates, manage selected items/variants,
        /// and expose helper methods for quantity/price computations and updates.
        /// 
        /// Where it is being used:
        /// Used throughout this class in methods such as <see cref="OnAuthenticatedInitializedAsync"/>,
        /// <see cref="FetchItemListData"/>, selection handlers (e.g., <see cref="OnRowCheckValueChange"/>),
        /// update methods (e.g., <see cref="UpdateSingleItemQuantityAndPrice"/> and
        /// <see cref="UpdateVariantItemQuantityAndPrice"/>), and many other helpers.
        /// </summary>
        private QuantityAndPriceApi QuantityPriceApi = new QuantityAndPriceApi();

        /// <summary>
        /// What is this param:
        /// A boolean flag that controls the visibility/state of the loader UI for this page.
        /// 
        /// What is the use of this param:
        /// Tracks whether the loader should be shown or hidden. Note: the method <see cref="GetIsShowLoader"/>
        /// returns the inverted value of this flag for UI binding.
        /// 
        /// Where it is being used:
        /// Toggled in methods like <see cref="OnAuthenticatedInitializedAsync"/>, <see cref="OnSearchTextChanged"/>,

        /// and other async flows to communicate loading state to the UI via <see cref="GetIsShowLoader"/>.
        /// </summary>
        private bool IsShowLoader = true;

        /// <summary>
        /// What is this param:
        /// The current search text entered by the user for filtering the item list.
        /// 
        /// What is the use of this param:
        /// Stored and passed to item list request builders to filter results based on user input.
        /// 
        /// Where it is being used:
        /// Set in <see cref="OnSearchTextChanged"/> and passed into <see cref="QuantityAndPriceApi.GetRequestForItemListSearch"/>
        /// when calling <see cref="FetchItemListData"/>.
        /// </summary>
        private string SearchText = string.Empty;

        /// <summary>
        /// What is this param:
        /// The currently selected page index for paginated item listing (1-based).
        /// 
        /// What is the use of this param:
        /// Controls which page of items is requested from the API and displayed in the UI.
        /// 
        /// Where it is being used:
        /// Updated in <see cref="PageChanged"/> and used when building the request in <see cref="FetchItemListData"/>.
        /// </summary>
        private int CurrentPage = 1;

        /// <summary>
        /// What is this param:
        /// Number of item rows to display per page in the paginated item list.
        /// 
        /// What is the use of this param:
        /// Influences the size of the page request sent to the backend and how selections are evaluated per page.
        /// 
        /// Where it is being used:
        /// Passed to <see cref="QuantityAndPriceApi.GetRequestForItemListSearch"/> when fetching items
        /// (see <see cref="FetchItemListData"/>). Also relates to UI paging controls.
        /// </summary>
        private int RowsPerPage = 10;

        /// <summary>
        /// What is this param:
        /// The total number of pages available for the current search and page size.
        /// 
        /// What is the use of this param:
        /// Used by pagination controls to render page numbers and bounds for navigation.
        /// 
        /// Where it is being used:
        /// Set in <see cref="FetchItemListData"/> based on the API response and consumed by UI paging components.
        /// </summary>
        private int NumberOfPages;

        /// <summary>
        /// Handles side panel open/close calls.
        /// </summary>
        private bool _isHistoryOpen = false;

        /// <summary>
        /// Idnetify isHistory is loading or loadded.
        /// </summary>
        private bool _isHistoryLoading = false;

        /// <summary>
        /// The list of quantity and price history for the selected item.
        /// </summary>
        private List<QuantityAndPriceChangeLogEntry> _qauntityAndPriceHistoryEntries { get; set; } = [];

        /// <summary>
        /// The item currently displayed in the history side panel (if any).
        /// </summary>
        private string ItemName { get; set; } = String.Empty;

        /// <summary>
        /// Public tri-state property used by the UI to represent and control the "select all" checkbox.
        /// Setting to true selects all items on the current page; setting to false clears selection; null indicates
        /// a partial selection state. The setter preserves the existing logic that delegates to selection helpers.
        /// 
        /// What is this param:
        /// A nullable boolean backing field that represents the tri-state selection of items on the current page:
        /// - true  => all items (and their variants) on the current page are selected,
        /// - false => no items are selected,
        /// - null  => a partial selection exists (some items selected, others not).
        /// 
        /// What is the use of this param:
        /// Maintains the UI and internal tri-state for the "select all" checkbox. The property's setter invokes
        /// selection helpers so changing this field drives the selection behavior:
        /// - setting true triggers adding all current-page items/variants to the selection,
        /// - setting false clears all selections,
        /// - leaving it null indicates a mixed selection state and does not directly modify selections.
        /// 
        /// Where it is being used:
        /// - Bound to the UI selection checkbox via the public `AllItemsSelection` property.
        /// - Written to by selection handling logic in this class (e.g., `HandleAllItemSelections`, `AddAllItemsAsSelected`,
        ///   `RemoveAllItemsAsSelected`, and `ResetSelectionOfItems`).
        /// - Read by selection checks such as `IsAnyItemSelected`.
        /// - Indirectly affects bulk actions (e.g., `OnClickOfBulkAdjust`) that depend on which items are selected.
        /// </summary>
        private bool? allItemsSelection = false;


        public bool? AllItemsSelection
        {
            get
            {
                return allItemsSelection;
            }
            set
            {
                if (value == true)
                {
                    AddAllItemsAsSelected();
                }
                else if (value == false)
                {
                    RemoveAllItemsAsSelected();
                }
                allItemsSelection = value;
            }
        }

        /// <summary>
        /// Builds a CSS class string used for rendering the item status text chip.
        /// </summary>
        /// <param name="isInStock">
        /// What is this param:
        /// A boolean indicating whether the item is currently in stock (true) or out of stock (false).
        /// What is the use of this param:
        /// Controls which CSS class is applied to the status chip: a green styled class when the item is in stock,
        /// or a red styled class when the item is not in stock. Also keeps base classes for font and wrapping.
        /// Where it is being used:
        /// Supplied by the UI when rendering item rows/status chips on the Manage Quantity and Price page to visually
        /// indicate the stock state of an item.
        /// </param>
        /// <returns>A CSS class string to be applied to the status text element.</returns>
        private string ItemStatusTextStyle(bool isInStock) => new CssBuilder("font-12-weight-600")
            .AddClass("light-green-back-dark-text-chip", isInStock)
            .AddClass("light-red-back-dark-text-chip", !isInStock)
            .AddClass("wrap-text")
            .ToString();

        /// <summary>
        /// Maintains a list of item IDs for which there are validation errors in
        /// the price field.
        /// 
        /// What is the use of it:
        /// Used to track and display validation errors for item price fields, 
        /// enabling the UI to highlight or indicate items with invalid price input.
        /// </summary>
        private List<string> ErrorListForPriceField = [];
        
        /// <summary>
        /// Initializes page data that must be loaded once the user is authenticated and the store is initialized.
        /// 
        /// Use:
        /// Loads the category list and the initial paginated item list required by the Manage Quantity and Price page.
        /// 
        /// From where it is being called:
        /// Called by the page lifecycle after authentication/store initialization. Specifically, this
        /// method is invoked as part of the authenticated initialization flow on the page derived from
        /// <see cref="AuthPageBase"/> (the base lifecycle will call <c>OnAuthenticatedInitializedAsync</c>
        /// after successful authentication and store initialization).
        /// 
        /// Return:
        /// Returns a <see cref="Task"/> representing the asynchronous operation. The task completes when
        /// both the category list and item list have been fetched.
        /// </summary>
        /// <returns>A <see cref="Task"/> that completes when category and item list loading is finished.</returns>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            await IsBusyFor(async () =>
            {
                await QuantityPriceApi.GetCategoryList();
                await FetchItemListData();
            });
        }

        /// <summary>
        /// Handles changes to the search input and refreshes the displayed item list.
        /// 
        /// What is use of this method:
        /// Updates the page's search state, resets paging and selection, triggers a fetch of the filtered item list,
        /// and requests a UI refresh while showing/hiding the page loader appropriately.
        /// 
        /// From where it is being called:
        /// Invoked by the UI when the search input value changes (for example, bound to a search textbox change event).
        /// It may also be called by other internal flows that need to programmatically change the search text.
        /// 
        /// <param name="searchText">The new search string entered by the user.</param>
        /// add return value detail after &lt;param&gt; tag line.
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation. The task completes when the item list
        /// fetch and UI update (StateHasChanged) have finished.
        /// </returns>
        /// </summary>
        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                IsShowLoader = false;
                SearchText = searchText;
                CurrentPage = 1;
                ResetSelectionOfItems();
                await FetchItemListData();
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception e)
            {
                Console.WriteLine("Error => " + e.StackTrace);
            }
            finally
            {
                IsShowLoader = true;
            }
        }

        /// <summary>
        /// Returns the effective loader visibility value used by the UI.
        /// 
        /// What is use of this method:
        /// This method exposes the inverted value of the internal <c>IsShowLoader</c> flag so UI bindings that expect
        /// "show loader" semantics receive the correct boolean.
        /// From where it is being called:
        /// Called by the Razor component markup and other UI logic to determine whether the page loader/spinner should be shown.
        /// </summary>
        /// <returns>True when the loader should be shown in the UI; false when it should be hidden.</returns>
        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }


        /// <summary>
        /// Handles changes to the quantity and price history's open state and updates the component accordingly.
        /// </summary>
        /// <param name="open">A value indicating whether the quantity and price history should be open.</param>
        private async Task OnQuantityAndPriceHisotryOpenChanged(bool open)
        {
            _isHistoryOpen = open;

            if (!open)
            {
                _qauntityAndPriceHistoryEntries.Clear();
                _isHistoryLoading = false;
                ItemName = String.Empty;
            }

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Handler invoked to show the history side-panel for a given item.
        /// </summary>
        /// <param name="itemInfo">The item whose history should be displayed.</param>
        private async Task OnQuantityAndPriceHistory(ItemInfo itemInfo)
        {
            _isHistoryOpen = true;
            ItemName = itemInfo.Name;

            _qauntityAndPriceHistoryEntries.Clear();          
            _isHistoryLoading = true; 
            await InvokeAsync(StateHasChanged);

            try
            {
                var qtyReq = new ItemQuantitySearch { 
                    ItemId = itemInfo.ItemId,
                    Limit = int.MaxValue
                };
                var priceReq = new ItemPriceSearch { 
                    ItemId = itemInfo.ItemId,
                    Limit = int.MaxValue
                };

                var qtyRespTask = TerminalData.DataApi.ItemQuantitySearch(qtyReq);
                var priceRespTask = TerminalData.DataApi.ItemPriceSearch(priceReq);

                await Task.WhenAll(qtyRespTask, priceRespTask);

                var qtyResp = await qtyRespTask;
                var priceResp = await priceRespTask;

                var qtyList = qtyResp?.Data ?? new List<ItemQuantityInfo>();
                var priceList = priceResp?.Data ?? new List<ItemPriceInfo>();

                _qauntityAndPriceHistoryEntries = qtyList
                    .Select(QuantityAndPriceChangeLogEntry.FromQuantity)
                    .Concat(priceList.Select(QuantityAndPriceChangeLogEntry.FromPrice))
                    .OrderByDescending(x => x.TimeStamp)
                    .ThenBy(x => x.ChangeType)
                    .ToList();
            }
            finally
            {
                _isHistoryLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Formats a CategoryModel for display.
        /// 
        /// What is use of this method:
        /// Provides a safe display string for category selection controls and UI elements by returning the category name
        /// or an empty string when the category is null.
        /// From where it is being called:
        /// Used by UI bindings (for example select/display functions in dropdowns or autocomplete components) to render category text.
        /// </summary>
        /// <param name="category">The category model to display; may be null.</param>
        /// <returns>The category's name when <paramref name="category"/> is not null; otherwise an empty string.</returns>
        private string DisplayFunc(CategoryModel? category) => category != null ? category.Name : string.Empty; // <- for future

        /// <summary>
        /// What is use of this method:
        /// Builds and returns a display name for a specific item variant by combining the base item name
        /// with the variant attribute values.
        /// From where it is being called:
        /// Called by the UI when rendering variant rows, labels, or selection lists to present a human readable variant name.
        /// </summary>
        /// <param name="itemName">The base name of the item.</param>
        /// <param name="attributes">A dictionary of attribute key/value pairs representing the variant's attributes.</param>
        /// add return value detail after <param> tag line.
        /// <returns>A formatted string in the form "ItemName (attrValue1-attrValue2-...)" representing the variant name.</returns>
        private string GetVariantName(string itemName, Dictionary<string, string> attributes)
        {
            return $"{itemName} ({string.Join("-", attributes.Select(item => item.Value).ToList())})";
        }

        /// <summary>
        /// What is use of this method:
        /// Toggles the inline edit mode for a given item, enabling or disabling editing UI for that item.
        /// From where it is being called:
        /// Invoked by the UI when a user clicks the edit control/button for an item row.
        /// </summary>
        /// <param name="itemInfo">The item whose edit mode should be toggled.</param>
        private void OnItemDataEditClick(ItemInfo itemInfo)
        {
            itemInfo.IsEditModeActive = !itemInfo.IsEditModeActive;
        }

        /// <summary>
        /// What is use of this method:
        /// Validates the provided item's reason for quantity/price update, applies or rejects changes,
        /// and triggers appropriate API update flows (single item or variant updates). Also updates the cached
        /// old/new lists to reflect persisted changes and requests a UI refresh.
        /// From where it is being called:
        /// Called by the UI when a user clicks the save action for an item's inline edit form.
        /// </summary>
        /// <param name="itemInfo">The item containing updated quantity/price and reason information to validate and save.</param>
        /// add return value detail after <param> tag line.
        /// <returns>A Task representing the asynchronous save operation; completes when validation and any API calls finish.</returns>
        private async Task OnItemDataSaveClick(ItemInfo itemInfo)
        {
            var result = await GetValidationResult(itemInfo);
            ClearValidationsForThisItem(itemInfo);
            if (!result.IsNull() && result.Errors.Any())
            {
                CheckValidationResultForReason(result, itemInfo);
                CheckValidationResultForItemPrice(result);
                CheckValidationResultForVariantPrice(result, itemInfo);
            }
            else
            {
                itemInfo.IsEditModeActive = !itemInfo.IsEditModeActive;
                if (itemInfo.ItemAttributes.IsNullOrEmpty())
                {
                    await UpdateSingleItemQuantityAndPrice(itemInfo);
                }
                else
                {
                    await UpdateVariantItemQuantityAndPrice(itemInfo);
                }
                itemInfo.Reason = string.Empty; //<-- this is required as reason needs to be reset post save.
                QuantityPriceApi.UpdateOldListModelWithNew(itemInfo.ItemId);
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Cancels the save operation for an item's inline edit mode and reverts the item data to its previous state.
        /// 
        /// What is use of this method:
        /// This method is used to exit the edit mode for an item without saving changes, reverting the item data to its original state.
        /// 
        /// From where it is being called:
        /// This method is invoked by the UI when the user clicks the cancel button during inline editing of an item.
        /// </summary>
        /// <param name="itemInfo">The item whose edit mode is being canceled and data reverted.</param>
        private void OnClickOfCancelSave(ItemInfo itemInfo)
        {
            itemInfo.IsEditModeActive = !itemInfo.IsEditModeActive;
            QuantityPriceApi.UpdateNewListModelWithOld(itemInfo.ItemId);
            ClearValidationsForThisItem(itemInfo);
            InvokeAsync(StateHasChanged);
        }   

        /// <summary>
        /// Opens the Bulk Adjust Quantity and Price dialog for selected items.
        /// 
        /// What is use of this method:
        /// This method is used to open a dialog that allows bulk adjustment of quantity and price for selected items.
        /// It ensures that the dialog is only opened if there are selected items and handles the dialog result to reset selections and refresh the item list.
        /// 
        /// From where it is being called:
        /// This method is invoked by the UI when the user clicks the "Bulk Adjust" button.
        /// </summary>
        private async void OnClickOfBulkAdjust()
        {
            if (IsAnyItemSelected())
            {
                var parameters = new DialogParameters<BulkAdjustQuantityAndPriceDialog>
                {
                    { dialog => dialog.QuantityPriceApi, QuantityPriceApi },
                };
                var options = new DialogOptions()
                {
                    BackdropClick = false,
                    CloseButton = false,
                    NoHeader = true,
                    MaxWidth = MaxWidth.Small,
                    CloseOnEscapeKey = false,
                    FullWidth = true,
                    BackgroundClass = "my-custom-class"
                };
                var dialog = await DialogService.ShowAsync<BulkAdjustQuantityAndPriceDialog>(string.Empty, parameters, options);
                var result = await dialog.Result;
                if (result != null && !result.Canceled)
                {
                    ResetSelectionOfItems();
                    await IsBusyFor(async () =>
                    {
                        await FetchItemListData();
                    });
                }
            }
        }

        /// <summary>
        /// Validates the provided <see cref="ItemInfo"/> for quantity and price update reasons.
        /// What is the use of it:
        /// Used to perform asynchronous validation on the item data, ensuring that required fields and business rules are satisfied before processing updates.
        /// </summary>
        private async Task<ValidationResult> GetValidationResult(ItemInfo itemInfo)
        {
            var validator = new QuantityAndPriceUpdateReasonValidator();
            var result = await validator.ValidateAsync(itemInfo);
            return result;
        }

        /// <summary>
        /// Checks the validation result for errors in the item's price field and updates the error tracking list.
        /// What is the use of it:
        /// Used to track and manage validation errors for item price fields, enabling the UI to highlight items with invalid price input.
        /// </summary>
        private void CheckValidationResultForItemPrice(ValidationResult result)
        {
            var priceFieldItemId = result.GetErrorForProperty(nameof(ItemInfo.Price));
            if (!priceFieldItemId.IsNullOrEmpty())
            {
                if (!ErrorListForPriceField.Contains(priceFieldItemId))
                {
                    ErrorListForPriceField.Add(priceFieldItemId);
                }
            }
            else
            {
                if (ErrorListForPriceField.Contains(priceFieldItemId))
                {
                    ErrorListForPriceField.Remove(priceFieldItemId);
                }
            }
        }

        /// <summary>
        /// Checks the validation result for errors in the item's reason field and updates the item error state.
        /// What is the use of it:
        /// Used to set error messages and flags for the reason field, allowing the UI to display validation feedback for update reasons.
        /// </summary>
        private void CheckValidationResultForReason(ValidationResult result, ItemInfo itemInfo)
        {
            itemInfo.ErrorMsgForProperReason = result.GetErrorForProperty(nameof(ItemInfo.Reason));
            itemInfo.IsErrorForProperReason = !itemInfo.ErrorMsgForProperReason.IsNullOrEmpty();
        }

        /// <summary>
        /// Checks the validation result for errors in item variant price fields and updates the error tracking list.
        /// What is the use of it:
        /// Used to track and manage validation errors for item variant price fields, enabling the UI to highlight variants with invalid price input.
        /// </summary>
        private void CheckValidationResultForVariantPrice(ValidationResult result, ItemInfo itemInfo)
        {
            if (itemInfo.ItemAttributes != null)
            {
                var errorList = result.Errors.Where(error => error.PropertyName != nameof(ItemInfo.Price) || error.PropertyName != nameof(ItemInfo.Reason)).ToList().Select(error => error.ErrorMessage).ToList();

                itemInfo.ItemAttributes.ForEach(attr => 
                { 
                    if (errorList.Contains(attr.ItemId))
                    {
                        if (!ErrorListForPriceField.Contains(attr.ItemId))
                        {
                            ErrorListForPriceField.Add(attr.ItemId);
                        }
                    }
                    else
                    {
                        if (ErrorListForPriceField.Contains(attr.ItemId))
                        {
                            ErrorListForPriceField.Remove(attr.ItemId);
                        }
                    }
                });
            }
        }

        /// <summary>
        /// Clears validation errors for the specified item and its attributes.
        /// What is the use of it:
        /// Used to reset error states and remove item and variant IDs from the error tracking list, ensuring the UI reflects the latest validation state.
        /// </summary>
        private void ClearValidationsForThisItem(ItemInfo itemInfo)
        {
            itemInfo.IsErrorForProperReason = false;
            if (ErrorListForPriceField.Contains(itemInfo.ItemId))
            {
                ErrorListForPriceField.Remove(itemInfo.ItemId);
            }

            if (!itemInfo.ItemAttributes.IsNullOrEmpty())
            {
                itemInfo.ItemAttributes.ForEach(attr => 
                { 
                    if (ErrorListForPriceField.Contains(attr.ItemId))
                    {
                        ErrorListForPriceField.Remove(attr.ItemId);
                    }
                });
            }
        }

        /// <summary>
        /// Updates the selected categories in the Quantity and Price API and triggers a UI refresh.
        /// 
        /// What is use of this method:
        /// This method is used to update the selected categories in the Quantity and Price API whenever the user changes the category selection.
        /// It ensures that the UI reflects the updated category selection.
        /// 
        /// From where it is being called:
        /// This method is invoked by the UI when the user selects or deselects categories in the category filter.
        /// </summary>
        /// <param name="categories">The list of categories selected by the user.</param>
        private void OnChangeOfSelectedCategories(List<CategoryModel> categories) // <- for future
        {
            QuantityPriceApi.SelectedCategories = categories;
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Determines whether a specific item is selected in the current table view.
        /// 
        /// What is use of this method:
        /// This method checks if a given item is part of the selected items in the table.
        /// It is used to maintain the selection state of rows in the table.
        /// 
        /// From where it is being called:
        /// This method is called by the UI to determine the selection state of a row in the item table.
        /// </summary>
        /// <param name="itemInfo">The item to check for selection.</param>
        /// <returns>True if the item is selected; otherwise, false.</returns>
        private bool GetRowSelectionValue(ItemInfo itemInfo)
        {
            var item = QuantityPriceApi.SelectedItemsFromTable.FirstOrDefault(item => item.ItemId == itemInfo.ItemId);
            return item != null;
        }

        /// <summary>
        /// Handles the selection or deselection of a row in the item table.
        /// 
        /// What is use of this method:
        /// This method updates the selection state of an item in the table based on user interaction.
        /// It adds the item to the selected list if selected, or removes it if deselected.
        /// 
        /// From where it is being called:
        /// This method is called by the UI when a user interacts with the checkbox for a row in the item table.
        /// </summary>
        /// <param name="isSelected">Indicates whether the row is selected (true) or deselected (false).</param>
        /// <param name="itemInfo">The item information for the row being selected or deselected.</param>
        private void OnRowCheckValueChange(bool isSelected, ItemInfo itemInfo)
        {
            if (isSelected)
            {
                QuantityPriceApi.SelectedItemsFromTable.Add(itemInfo);
            }
            else
            {
                QuantityPriceApi.SelectedItemsFromTable = QuantityPriceApi.SelectedItemsFromTable
                    .Where(item => item.ItemId != itemInfo.ItemId)
                    .ToList();
            }
            HandleAllItemSelections(isSelected);
        }

        /// <summary>
        /// Determines whether a specific item attribute row is selected in the table.
        /// 
        /// What is use of this method:
        /// This method checks if a given item attribute is part of the selected variants in the table.
        /// 
        /// From where it is being called:
        /// This method is called by the UI to determine the selection state of an attribute row in the item table.
        /// </summary>
        /// <param name="itemInfo">The item attribute to check for selection.</param>
        /// <returns>True if the item attribute is selected; otherwise, false.</returns>
        private bool GetAttributeRowSelectionValue(ItemAttributeModel itemInfo)
        {
            var item = QuantityPriceApi.SelectedVariantsFromTable.FirstOrDefault(item => item.ItemId == itemInfo.ItemId);
            return item != null;
        }

        /// <summary>
        /// Handles the selection or deselection of a row in the item attribute table.
        /// 
        /// What is use of this method:
        /// This method updates the selection state of an item attribute in the table based on user interaction.
        /// It adds the attribute to the selected list if selected, or removes it if deselected.
        /// 
        /// From where it is being called:
        /// This method is called by the UI when a user interacts with the checkbox for a row in the item attribute table.
        /// </summary>
        /// <param name="isSelected">Indicates whether the row is selected (true) or deselected (false).</param>
        /// <param name="attribute">The item attribute information for the row being selected or deselected.</param>
        private void OnAttributeRowCheckValueChange(bool isSelected, ItemAttributeModel attribute)
        {
            if (isSelected)
            {
                QuantityPriceApi.SelectedVariantsFromTable.Add(attribute);
            }
            else
            {
                QuantityPriceApi.SelectedVariantsFromTable = QuantityPriceApi.SelectedVariantsFromTable
                    .Where(item => item.ItemId != attribute.ItemId)
                    .ToList();
            }
            HandleAllItemSelections(isSelected);
        }

        /// <summary>
        /// Updates the "select all" checkbox state based on the current selection of items and attributes.
        /// 
        /// What is use of this method:
        /// This method determines the state of the "select all" checkbox (true, false, or null) based on the selection
        /// of items and attributes in the table. It ensures the checkbox reflects the current selection state.
        /// 
        /// From where it is being called:
        /// This method is called internally whenever an item or attribute is selected or deselected.
        /// </summary>
        /// <param name="isSelected">Indicates whether an item or attribute was selected (true) or deselected (false).</param>
        private void HandleAllItemSelections(bool isSelected)
        {
            if (isSelected)
            {
                if (QuantityPriceApi.SelectedItemsFromTable.Count == 10 && QuantityPriceApi.SelectedVariantsFromTable.Count == QuantityPriceApi.ItemAttributeCountPerPage)
                {
                    AllItemsSelection = true;
                }
                else
                {
                    AllItemsSelection = null;
                }
            }
            else
            {
                if (QuantityPriceApi.SelectedItemsFromTable.Count > 0 || QuantityPriceApi.SelectedVariantsFromTable.Count > 0)
                {
                    AllItemsSelection = null;
                }
                else
                {
                    AllItemsSelection = false;
                }
            }
        }

        /// <summary>
        /// Adds all items and their variants from the current item listing to the selected items list.
        /// 
        /// What is use of this method:
        /// This method is used to select all items and their variants in the current item listing.
        /// It clears any existing selections and adds all items and their variants to the selected lists.
        /// 
        /// From where it is being called:
        /// This method is called internally when the "select all" checkbox is checked in the UI.
        /// </summary>
        private void AddAllItemsAsSelected()
        {
            QuantityPriceApi.SelectedItemsFromTable.Clear();
            QuantityPriceApi.SelectedVariantsFromTable.Clear();

            QuantityPriceApi.SelectedItemsFromTable = QuantityPriceApi.ItemListing.Clone();
            QuantityPriceApi.SelectedItemsFromTable.ForEach(item => 
            { 
                if (!item.ItemAttributes.IsNullOrEmpty())
                {
                    QuantityPriceApi.SelectedVariantsFromTable.AddRange(item.ItemAttributes ?? [] );
                }
            });
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Removes all items and their variants from the selected items list.
        /// 
        /// What is the use of this method:
        /// This method is used to clear all selected items and their variants from the selection lists.
        /// 
        /// From where it is being called:
        /// This method is called internally when the "select all" checkbox is unchecked in the UI.
        /// </summary>
        private void RemoveAllItemsAsSelected()
        {
            QuantityPriceApi.SelectedItemsFromTable.Clear();
            QuantityPriceApi.SelectedVariantsFromTable.Clear();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Checks if any item or variant is currently selected.
        /// 
        /// What is use of this method:
        /// This method is used to determine whether any item or variant is selected in the current selection state.
        /// 
        /// From where it is being called:
        /// This method is called internally to check the selection state before performing actions like bulk adjustments.
        /// </summary>
        /// <returns>True if any item or variant is selected; otherwise, false.</returns>
        private bool IsAnyItemSelected()
        {
            return AllItemsSelection != false;
        }

        /// <summary>
        /// Updates the quantity value for a specific item in the item listing.
        /// 
        /// What is use of this method:
        /// This method is used to update the quantity of an item in the item listing when the user modifies the quantity value.
        /// 
        /// From where it is being called:
        /// This method is called by the UI when the quantity value of an item is changed.
        /// </summary>
        /// <param name="itemData">The item whose quantity is being updated.</param>
        /// <param name="newQuantityValue">The new quantity value to be set for the item.</param>
        private void OnQuantityValueChange(ItemInfo? itemData, int newQuantityValue)
        {
            if (itemData == null)
                return;
            var itemDetail = QuantityPriceApi.ItemListing.FirstOrDefault(item => item.ItemId == itemData.ItemId);
            if (itemDetail != null)
            {
                itemDetail.Quantity = newQuantityValue;
            }
        }

        /// <summary>
        /// Updates the quantity value for a specific item variant in the item listing.
        /// 
        /// What is use of this method:
        /// This method is used to update the quantity of a specific item variant in the item listing when the user modifies the quantity value.
        /// 
        /// From where it is being called:
        /// This method is called by the UI when the quantity value of an item variant is changed.
        /// </summary>
        /// <param name="itemInfo">The item whose variant's quantity is being updated.</param>
        /// <param name="itemAttributeModel">The specific variant of the item whose quantity is being updated.</param>
        /// <param name="newQuantityValue">The new quantity value to be set for the item variant.</param>
        private void OnVariantQuantityValueChange(ItemInfo itemInfo, ItemAttributeModel itemAttributeModel, int newQuantityValue)
        {
            var itemDetail = QuantityPriceApi.ItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId);
            if (itemDetail != null && itemDetail.ItemAttributes != null)
            {
                var itemAttribute = itemDetail.ItemAttributes.FirstOrDefault(attribute => attribute.ItemId == itemAttributeModel.ItemId);
                if (itemAttribute != null)
                {
                    itemAttribute.Quantity = newQuantityValue;
                }
            }
        }

        /// <summary>
        /// Updates the price value for a specific item in the item listing.
        /// 
        /// What is use of this method:
        /// This method is used to update the price of an item in the item listing when the user modifies the price value.
        /// 
        /// From where it is being called:
        /// This method is called by the UI when the price value of an item is changed.
        /// </summary>
        /// <param name="itemData">The item whose price is being updated.</param>
        /// <param name="newPriceValue">The new price value to be set for the item.</param>
        private async Task OnPriceValueChange(ItemInfo? itemData, decimal newPriceValue)
        {
            if (itemData == null || newPriceValue < 0)
                return;

            //CheckValidationResultForItemPrice(await GetValidationResult(itemData));

            var itemDetail = QuantityPriceApi.ItemListing.FirstOrDefault(item => item.ItemId == itemData.ItemId);
            if (itemDetail != null)
            {
                if (!itemDetail.ItemAttributes.IsNullOrEmpty())
                {
                    itemDetail.ItemAttributes?.ForEach(attribute => 
                    { 
                        if (attribute.Price == itemDetail.Price)
                        {
                            OnVariantPriceValueChange(itemData, attribute, newPriceValue);
                        }
                    });
                }
                itemDetail.Price = Math.Round(newPriceValue, 2);
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Updates the price value for a specific item variant in the item listing.
        /// 
        /// What is use of this method:
        /// This method is used to update the price of a specific item variant in the item listing when the user modifies the price value.
        /// 
        /// From where it is being called:
        /// This method is called by the UI when the price value of an item variant is changed.
        /// </summary>
        /// <param name="itemInfo">The item whose variant's price is being updated.</param>
        /// <param name="itemAttributeModel">The specific variant of the item whose price is being updated.</param>
        /// <param name="newPriceValue">The new price value to be set for the item variant.</param>
        private async Task OnVariantPriceValueChange(ItemInfo itemInfo, ItemAttributeModel itemAttributeModel, decimal? newPriceValue)
        {
            var itemDetail = QuantityPriceApi.ItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId);
            if (itemDetail != null && itemDetail.ItemAttributes != null)
            {
                var itemAttribute = itemDetail.ItemAttributes.FirstOrDefault(attribute => attribute.ItemId == itemAttributeModel.ItemId);
                if (itemAttribute != null)
                {
                    if (newPriceValue == null || newPriceValue < 0)
                    {
                        itemAttribute.Price = null;
                    }
                    else
                    {
                        itemAttribute.Price = Math.Round(newPriceValue ?? default, 2);
                    }
                }
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Updates the reason text for a specific item in the item listing.
        /// 
        /// What is use of this method:
        /// This method is used to update the reason text for an item in the item listing when the user modifies the reason value.
        /// 
        /// From where it is being called:
        /// This method is called by the UI when the reason text of an item is changed.
        /// </summary>
        /// <param name="itemData">The item whose reason text is being updated.</param>
        /// <param name="newReasonValue">The new reason text to be set for the item.</param>
        private void OnReasonTextChange(ItemInfo itemData, string newReasonValue)
        {
            if (itemData == null)
                return;
            var itemDetail = QuantityPriceApi.ItemListing.FirstOrDefault(item => item.ItemId == itemData.ItemId);
            if (itemDetail != null)
            {
                itemDetail.Reason = newReasonValue;
            }
        }

        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon changes in the
        /// selection of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedItemsChanged(HashSet<ItemInfo> items)
        {
            QuantityPriceApi.SelectedItemsFromTable = items.ToList();
        }

        /// <summary>
        /// Updates the selected item attributes in the Quantity and Price API.
        /// 
        /// What is use of this method:
        /// This method is used to update the selected item attributes in the Quantity and Price API whenever the user changes the selection.
        /// It ensures that the UI reflects the updated selection of item attributes.
        /// 
        /// From where it is being called:
        /// This method is invoked by the UI when the user selects or deselects item attributes in the table.
        /// </summary>
        /// <param name="itemAttributeModels">The set of item attributes selected by the user.</param>
        private void OnSelectedItemAttributesChanged(HashSet<ItemAttributeModel> itemAttributeModels)
        {
            QuantityPriceApi.SelectedVariantsFromTable = itemAttributeModels.ToList();
        }

        /// <summary>
        /// Handles the page change event and fetches the data for the selected page.
        /// 
        /// What is use of this method:
        /// This method is used to handle pagination in the item list. It updates the current page, resets the selection, and fetches the data for the selected page.
        /// 
        /// From where it is being called:
        /// This method is invoked by the UI when the user navigates to a different page using the pagination controls.
        /// </summary>
        /// <param name="i">The index of the page to navigate to.</param>
        private async void PageChanged(int i)
        {
            await IsBusyFor(async () =>
            {
                try
                {
                    CurrentPage = i;
                    ResetSelectionOfItems();
                    await FetchItemListData();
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
        /// Fetches the item list data based on the current search and pagination state.
        /// 
        /// What is use of this method:
        /// This method is used to fetch the item list data from the API based on the current search text, page index, and rows per page.
        /// It updates the total number of pages and handles any errors returned by the API.
        /// 
        /// From where it is being called:
        /// This method is called internally by other methods such as <see cref="PageChanged"/> and <see cref="OnSearchTextChanged"/>.
        /// </summary>
        private async Task FetchItemListData()
        {
            await IsBusyFor(async () =>
            {
                var request = QuantityPriceApi.GetRequestForItemListSearch(CurrentPage, RowsPerPage, SearchText);
                var response = await QuantityPriceApi.GetItemList(request);
                if (response.Item2.IsNullOrEmpty())
                {
                    NumberOfPages = response.Item1;
                }
                else
                {
                    await ShowDialog(Strings.Error, response.Item2, false, Strings.Ok, null);
                }
            });
        }

        /// <summary>
        /// Updates the quantity and price for a single item.
        /// 
        /// What is use of this method:
        /// This method is used to validate and update the quantity and price for a single item. It sends the update request to the API and handles any errors.
        /// 
        /// From where it is being called:
        /// This method is called internally when saving changes for a single item in the inline edit mode.
        /// </summary>
        /// <param name="itemInfo">The item whose quantity and price are being updated.</param>
        /// add return value detail after <param> tag line.
        /// <returns>A Task representing the asynchronous update operation; completes when the API calls finish.</returns>
        private async Task UpdateSingleItemQuantityAndPrice(ItemInfo itemInfo)
        {
            var changesInQuantityAndPrice = QuantityPriceApi.GetItemChangesInQuantityOrPrice(itemInfo);
            if (changesInQuantityAndPrice.Item1)
            {
                var oldQuantity = QuantityPriceApi.OldItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId)?.Quantity;
                var newQuantity = QuantityPriceApi.ItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId)?.Quantity;

                var request = QuantityPriceApi.GetRequestForQuantityUpdate(oldQuantity, newQuantity, itemInfo.Reason, itemInfo.ItemId);
                var errorResponse = await QuantityPriceApi.ApiCallForQuantityUpdate(request);
                if (!errorResponse.IsNullOrEmpty())
                {
                    await ShowDialog(Strings.Error, errorResponse ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                }
            }
            if (changesInQuantityAndPrice.Item2)
            {
                var itemTuple = await QuantityPriceApi.ApiCallForItemGet(itemInfo.ItemId);
                if (itemTuple.Item2.IsNullOrEmpty())
                {
                    var request = QuantityPriceApi.GetRequestForItemPriceUpdate(itemTuple.Item1, itemInfo);
                    var errorResponse = await QuantityPriceApi.ApiCallForItemPriceUpdate(request);
                    if (!errorResponse.IsNullOrEmpty())
                    {
                        await ShowDialog(Strings.Error, errorResponse ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                    }
                }
                else
                {
                    await ShowDialog(Strings.Error, itemTuple.Item2 ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                }
                   
            }
        }

        /// <summary>
        /// Updates the quantity and price for item variants.
        /// 
        /// What is use of this method:
        /// This method is used to validate and update the quantity and price for item variants. It sends the update requests to the API and handles any errors.
        /// 
        /// From where it is being called:
        /// This method is called internally when saving changes for item variants in the inline edit mode.
        /// </summary>
        /// <param name="itemInfo">The item whose variants' quantity and price are being updated.</param>
        /// add return value detail after <param> tag line.
        /// <returns>A Task representing the asynchronous update operation; completes when the API calls finish.</returns>
        private async Task UpdateVariantItemQuantityAndPrice(ItemInfo itemInfo)
        {
            List<ItemQuantityUpdateRequest> listOfUpdatedQuantities = QuantityPriceApi.GetRequestForVariantsQuantityUpdate(itemInfo);
            var isChangesPresentForPrice = QuantityPriceApi.IsPriceUpdatedForItemVariants(itemInfo);

            await Task.Run(async () =>
            {
                if (!listOfUpdatedQuantities.IsNullOrEmpty())
                {
                    var errorText = string.Empty;
                    var isErrorOccurred = false;
                    listOfUpdatedQuantities.ForEach(async (request) =>
                    {
                        errorText += await QuantityPriceApi.ApiCallForQuantityUpdate(request);
                    });

                    if (isErrorOccurred)
                    {
                        await ShowDialog(Strings.Error, errorText ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                    }
                }
                if (isChangesPresentForPrice)
                {
                    var itemTuple = await QuantityPriceApi.ApiCallForItemGet(itemInfo.ItemId);
                    if (itemTuple.Item2.IsNullOrEmpty())
                    {
                        var request = QuantityPriceApi.GetRequestForItemPriceUpdate(itemTuple.Item1, itemInfo);
                        var errorResponse = await QuantityPriceApi.ApiCallForItemPriceUpdate(request);
                        if (!errorResponse.IsNullOrEmpty())
                        {
                            await ShowDialog(Strings.Error, errorResponse ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                        }
                    }
                    else
                    {
                        await ShowDialog(Strings.Error, itemTuple.Item2 ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                    }
                }
            });
        }

        /// <summary>
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 3 buttons from the
        /// bottom when any searchedItem is selected.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            QuantityPriceApi.SelectedItemsFromTable = new List<ItemInfo>();
            QuantityPriceApi.SelectedVariantsFromTable = new List<ItemAttributeModel>();
            AllItemsSelection = false;
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Determines if the specified item has a validation error in its price field.
        /// What is the use of it:
        /// Used to check whether the given item's ID is present in the error list for price validation,
        /// enabling the UI to highlight or indicate items with invalid price input.
        /// </summary>
        private bool GetErrorFlagForPriceOfItem(string itemId) => ErrorListForPriceField.Contains(itemId);
    }
}
