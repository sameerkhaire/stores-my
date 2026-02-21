
using Bogus;
using Common.Utility.Models.Inventory;
using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using System.Text;

namespace StoreUI.Pages.Pages.InventoryFeature
{
    public partial class BrandsLayout : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }
        [Inject] ISnackbar Snackbar { get; set; }
        
        private int CurrentPage = 1; //Initial Page Selection
        private int RowsPerPage = 10; //Indicating rows count perpage
        private int NumberOfPages; // Total Number of pages for pagination


        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;

        /// <summary>
        /// This instance is used in the UI to unselect the item programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudTable<CustomBrandModel> BrandList;
        /// <summary>
        /// This param contains the basic item listing and used in UI to render the data in the field.
        /// 
        /// Data will come from the API, as of now they are static and dummy data is defined in the Utilities.
        /// </summary>
        private List<CustomBrandModel> BrandItemSource = new List<CustomBrandModel>();

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This item listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private List<CustomBrandModel> SelectedItemsFromTable = new List<CustomBrandModel>();

        private bool IsAllSelected = false;
        /// <summary>
        /// This is temporary list used to handle bulk operation
        /// </summary>
        //private BrandBulkOperation _bulkOperationHandler = new BrandBulkOperation();

        private BulkOperationResultHandler<CustomBrandModel> _bulkOperationResultHandler = new ();

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Inventory;
            }
            await GetBrandsList(0);
        }
        /// <summary>
        /// This Method is used to fetch the list of brands with specified parameters like page,limit etc
        /// 
        /// </summary>
        /// <param name="skip"></param>
        /// <returns></returns>
        private async Task GetBrandsList(int page)
        {
            try
            {
                if (IsShowLoader) {
                   SetLoading();
                }
                page = Math.Max(0, (page - 1) * RowsPerPage);
                ResponseWrapper<List<BrandModel>> responseWrapper = await TerminalData.DataApi.BrandSearch(new BrandSearchRequest()
                {
                    Offset = page,
                    ReturnCount = true,
                    Limit = RowsPerPage,
                    Order = 1,
                    IncludeInactive = true,
                    SearchBy = SearchText
                });

                if (responseWrapper.IsSuccess)
                {
                    BrandItemSource.Clear();
                    NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)responseWrapper.TotalCount / RowsPerPage));
                    if (responseWrapper.Data?.Any() == true)
                    {
                        
                        BrandItemSource = responseWrapper.Data.Select(item => new CustomBrandModel
                        {
                            IsSelected = false,
                            BrandItem = item
                        }).ToList();                       
                        await InvokeAsync(StateHasChanged);
                    }
                }
                else
                {
                    await ShowDialog("Error", responseWrapper.Error.Errors.First().Message, "Ok");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                if (IsShowLoader)
                {
                    SetLoading(false);
                }
            }
        }

        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }


        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                SearchText = searchText;
                CurrentPage = 1;
                IsShowLoader = false;
                IsAllSelected = false;
                SelectedItemsFromTable = new List<CustomBrandModel>();
                await GetBrandsList(CurrentPage);
            }
            catch (Exception e) { }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        public async void OnBackClick()
        {
            await JSRuntime.InvokeVoidAsync("history.back");
        }
        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon changes in the selection
        /// of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedItemsChanged(HashSet<CustomBrandModel> items)
        {
            SelectedItemsFromTable = items.ToList();
        }
        /// <summary>
        /// This method is bound with the +Add brand button in the screen.
        /// 
        /// Upon click of the button this will navigate user to the add item screen
        /// to add the items.
        /// </summary>
        private async void OnClickOfAddBrand()
        {
            try
            {
                Tuple<string, string>? dialogResult = await ShowAddItemDataDialog(Strings.AddBrand, Strings.EnterBrandName, Strings.AboutBrand, string.Empty, string.Empty);
                if (dialogResult != null)
                {
                    SetLoading();
                    if (await VerifyNameExist(dialogResult.Item1))
                    {
                        SetLoading(false);
                        await ShowNameExistDialog();
                        return;
                    }
                    var requestModel = new BrandModelRequest()
                    {
                        BrandId = Guid.NewGuid().ToString(),
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                    };
                    ResponseWrapper<BrandModel> addBrandResult = await TerminalData.DataApi.BrandCreate(requestModel);
                    if (addBrandResult != null && addBrandResult.IsSuccess)
                    {
                        await GetBrandsList(CurrentPage);
                    }
                    else
                    {
                        await ShowDialog("Error", addBrandResult.Error.Errors.First().Message, "Ok");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                SetLoading(false);
            }
        }

        /// <summary>
        /// This method shows popup when the name already exists in the db 
        /// </summary>
        /// <returns></returns>
        private async Task ShowNameExistDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, $"Duplicate {Strings.Brand}" },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, $" {Strings.Brand} name already exists"},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }
        /// <summary>
        /// This method uses the search api to check whether name exists or not
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        private async Task<bool> VerifyNameExist(string name)
        {
            var brandSearch = await TerminalData.DataApi.BrandSearch(new BrandSearchRequest()
            {
                SearchBy = $"\"{name}\"",
                IncludeInactive = true
            });
            return brandSearch.Data.Any();
        }
        private async Task<Tuple<string, string>?> ShowAddItemDataDialog(string dialogTitle, string namePlaceHolder, string descPlaceHolder, string newFieldName, string descriptiontext)
        {
            try
            {
                var parameters = new DialogParameters<AddEntityDialog>
                {
                    { dialog => dialog.Title, dialogTitle },
                    { dialog => dialog.NamePlaceholder, namePlaceHolder },
                    { dialog => dialog.DescriptionPlaceholder, descPlaceHolder},
                    { dialog => dialog.NameText, newFieldName},
                    { dialog => dialog.DescriptionText, descriptiontext},
                };
                var options = new DialogOptions
                {
                    NoHeader = false,
                    FullWidth = true,
                    CloseButton = false,
                    BackdropClick = false,
                    CloseOnEscapeKey = false,
                    MaxWidth = MaxWidth.Small,
                    BackgroundClass = "background-blur-class"
                };
                var dialog = await DialogService.ShowAsync<AddEntityDialog>(null, parameters, options);
                var result = await dialog.Result;
                if (result != null && !result.Canceled)
                {
                    var returnData = result.Data as Tuple<string, string>;
                    return returnData;
                }
                else
                {
                    return null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }

        }
        /// <summary>
        /// This method is being used from the UI to identify the inactive items.
        /// 
        /// If there are any inactive items are there, the activate button will enable, 
        /// other wise deactivate button will be enabled for the user.
        /// 
        /// In case if chosen item has both active and inactive item in the list, both 
        /// buttons i.e. Acitvate and Deactivate buttons will be enabled for user.
        /// </summary>
        /// <param name="IsSelectedItemAreActive">
        /// True : If wanted to check for Deactivate button as it will check for any already active item.
        /// True : If wanted to check for Activate button as it will check for any already inactive item.
        /// </param>
        /// 
        /// <returns></returns>
        private bool CheckForActiveOrInactiveItem(bool IsSelectedItemAreActive)
        {
            return SelectedItemsFromTable.FirstOrDefault(item => item.BrandItem.Active == IsSelectedItemAreActive) != null;
        }
        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the activate button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Activate button, this method will set the flag in the list IsItemActive
        /// to True, marking the items as selected and turning ON the switch in UI.
        /// </summary>
        private async void OnClickOfActivateSelected()
        {
            await BulkActivateOrDeactivate(true);
        }

        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the Deactivate button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Deactivate button, this method will set the flag in the list IsItemActive
        /// to False, marking the items as Unselected and turning OFF the switch in UI.
        /// </summary>
        private async void OnClickOfDeactivateSelected()
        {
            await BulkActivateOrDeactivate(false);
        }

        private async Task BulkActivateOrDeactivate(bool status)
        {
            SetLoading();
            await InvokeAsync(StateHasChanged);
            _bulkOperationResultHandler.Results.Clear();

            var itemsToUpdate = SelectedItemsFromTable
              .Where(item => item.BrandItem.Active != status)
              .ToList();

            foreach (var item in itemsToUpdate)
            {
                ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.BrandUpdate(new BrandModelRequest()
                {
                    BrandId = item.BrandItem.BrandId,
                    Active = status,
                    Name = item.BrandItem.Name,
                    Description = item.BrandItem.Description,
                });
                if (updateResult.IsSuccess)
                {
                    item.BrandItem.Active = status;
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomBrandModel>()
                    {
                        Item = item,
                        IsSuccess = true,
                        ErrorMessage = string.Empty,
                        IsDefault = false
                    });
                }
                else
                {
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomBrandModel>()
                    {
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = updateResult.Error.Message,
                        IsDefault = false
                    });
                }
            }
            
            SetLoading(false);
            await InvokeAsync(StateHasChanged);

            HandleBulkOperationResult(_bulkOperationResultHandler, status ? "activated" : "deactivated");
            ResetSelectionOfItems();
        }

        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the Delete button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Delete button, this method will Call upon the DeleteItem method to remove
        /// the selected items from the table.
        /// 
        /// This method will work on multiple items delete.
        /// </summary>
        private async void OnClickOfDeleteSelected()
        {
            try
            {
                bool isItemConfirmedForDelete = await ShowDeleteItemDialog(SelectedItemsFromTable.Count == 1);
                if (isItemConfirmedForDelete)
                {
                    SetLoading();
                    await DeleteBrands(SelectedItemsFromTable);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            finally
            {
                SetLoading(false);
                ResetSelectionOfItems();
            }
        }
        /// <summary>
        /// This method will handle the bulk operation result
        /// </summary>
        /// <param name="bulkOperationResult"></param>
        private async void HandleBulkOperationResult(BulkOperationResultHandler<CustomBrandModel> bulkOperationResult, string operation)
        {
            var successList = bulkOperationResult.GetSuccessfulItems();
            var failedList = bulkOperationResult.GetFailedItems();
            var defaultList = bulkOperationResult.GetDefaultItems();

            // Remove default items from failed list
            var filteredFailedList = failedList.Except(defaultList).ToList();

            int successCount = successList.Count();
            int failedCount = filteredFailedList.Count();
            int defaultCount = defaultList.Count();

            var messageBuilder = new StringBuilder();

            if (defaultCount > 0)
            {
                messageBuilder.AppendLine($"Default brand{(defaultCount > 1 ? "s" : "")} can't be {operation}.");
            }

            if (successCount > 0)
            {
                messageBuilder.AppendLine($"{successCount} brand{(successCount > 1 ? "s" : "")} {operation} successfully.");
            }

            if (failedCount > 0)
            {
                messageBuilder.AppendLine($"{failedCount} brand{(failedCount > 1 ? "s" : "")} not {operation}.");
            }

            string message = messageBuilder.ToString().Trim();

            await ShowDialog("Update Brands", message, "Ok");
            ResetSelectionOfItems();
        }
        /// <summary>
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 3 buttons from the
        /// bottom when any item is selected.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            SelectedItemsFromTable = new List<CustomBrandModel>();
            foreach (var item in BrandItemSource)
            {
                item.IsSelected = false;
            }
            IsAllSelected = false;
            UpdateSelectedItemsList();
            InvokeAsync(StateHasChanged);
        }
        /// <summary>
        /// This method is for showing the delete confirmation dialog on click
        /// of either delete icon in the action column or Delete button from bottom
        /// 3 button section.
        /// 
        /// This method confirms and delete operation with user.
        /// </summary>
        /// 
        /// <param name="isDeletingSingleItem">
        /// True : User is going for single item delete resulting in setting the text
        /// message accordingly.
        /// False : User is going for Multiple items delete resulting in setting the text
        /// message accordingly.
        /// </param>
        /// 
        /// <returns>
        /// True : If user confirms the delete operation.
        /// Flase: If user rejects the delete operation.
        /// </returns>
        private async Task<bool> ShowDeleteItemDialog(bool isDeletingSingleItem)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, string.Format(Strings.DeleteItemDialogMsg, isDeletingSingleItem ? Strings.SingleBrand : Strings.MultipleBrands) },
                { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, string.Format(Strings.DeleteItemDialogTitle, isDeletingSingleItem ? Strings.Brand : Strings.Brands)},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
        }
        /// <summary>
        /// This method is for editing the item.
        /// 
        /// Upon click of the edit icon present in the table, this will navigate the user to the 
        /// Add item screen with prefilled data (Edit flow).
        /// 
        /// This method will operate on single item only.
        /// </summary>
        /// <param name="item"></param>
        private async void OnClickOfEditAction(BrandModel item)
        {
            try
            {
                Tuple<string, string>? dialogResult = await ShowAddItemDataDialog(Strings.EditBrand, Strings.EnterBrandName, Strings.AboutBrand, item.Name, item.Description);
                if (dialogResult != null)
                {
                    SetLoading();
                    if (!item.Name.Equals(dialogResult.Item1, StringComparison.OrdinalIgnoreCase))
                    {
                        if (await VerifyNameExist(dialogResult.Item1))
                        {
                            SetLoading(false);
                            await ShowNameExistDialog();
                            return;
                        }
                    }
                    

                   await UpdateBrand(new BrandModelRequest()
                    {
                        BrandId = item.BrandId,
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                        Active = item.Active,
                    });
                }
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex) 
            {
                Console.WriteLine(ex.Message);
            }
            finally
            {
                SetLoading(false);
            }
            
        }

        /// <summary>
        /// Deletes the specified list of brands by sending their BrandIds to the backend API.
        /// Removes deleted brands from the listing and shows appropriate error messages if needed.
        /// </summary>
        /// <param name="items">The list of brand items to delete.</param>
        private async Task DeleteBrands(List<CustomBrandModel> items)
        {
            if (items == null || items.Count == 0)
                return;

            var itemIds = items
                .Select(item => item.BrandItem.BrandId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet();

            try
            {
                var deleteModel = new BrandDeleteRequest { BrandIds = itemIds };

                var response = await TerminalData.DataApi.BrandDelete(deleteModel);

                string? errorMessage = response?.Error?.Errors?.FirstOrDefault()?.Message;
                string? message = null;
                if (response?.IsSuccess == true)
                {
                    BrandItemSource.RemoveRange(items);
                    if (!BrandItemSource.Any() && CurrentPage > 1)
                    {
                        Console.WriteLine("CurrentPage : " + CurrentPage);
                        CurrentPage--;
                    }
                    await GetBrandsList(CurrentPage);
                    message = items.Count == 1
                        ? string.Format(Strings.ItemDeletedSuccessfully, items.Count, Strings.Brand.ToLower())
                        : string.Format(Strings.ItemsDeletedSuccessfully, items.Count, Strings.Brands.ToLower());

                    await ShowDialog(Strings.DeleteBrand, message, false, Strings.Ok, null);
                }
                else
                {
                    var inUseIds = itemIds
                        .Where(id => !string.IsNullOrWhiteSpace(id) &&
                                     errorMessage?.IndexOf(id, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToHashSet();

                    var deletedItems = items
                        .Where(item => item.BrandItem.BrandId != null && !inUseIds.Contains(item.BrandItem.BrandId))
                        .ToList();

                    int inUseCount = inUseIds.Count;

                    string inUseItemNames = string.Join(", ",
                            items
                            .Where(item => !string.IsNullOrWhiteSpace(item.BrandItem.BrandId) && inUseIds.Contains(item.BrandItem.BrandId))
                            .Select(item => item.BrandItem.Name));

                    if (inUseCount > 0)
                    {
                        string errorText = inUseCount == 1
                              ? string.Format(Strings.ItemInUseError, inUseItemNames, Strings.Is)
                              : string.Format(Strings.ItemsInUseError, inUseItemNames, Strings.Are);

                        if (message != null)
                        {
                            await ShowDialog(Strings.DeleteBrand, $"{message}<br/>{errorText}", false, Strings.Ok, null);

                        }
                        else
                        {
                            await ShowDialog(Strings.DeleteBrand, errorText, false, Strings.Ok, null);
                        }


                    }
                    else if (!string.IsNullOrWhiteSpace(errorMessage))
                    {
                        await ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("DeleteItem Exception: " + ex.Message);
            }
        }

        /// <summary>
        /// This method will be called upon click of the delete icon action button.
        /// 
        /// Upon click, the method shows the dialog to the user for the confirmation about
        /// the item delete, upon positive response, the item will be deleted from the list.
        /// 
        /// This method is for single item delete procedure and not for the bulk delete option.
        /// </summary>
        /// <param name="item"></param>
        private async void OnClickOfDeleteAction(CustomBrandModel item)
        {
            try
            {
                bool isItemConfirmedForDelete = await ShowDeleteItemDialog(true);
                if (isItemConfirmedForDelete)
                {
                    SetLoading();
                    await DeleteBrands([item]);

                }
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                SetLoading(false);
            }

        }
        /// <summary>
        /// This method is used to call the update api to update the selected item
        /// </summary>
        /// <param name="data"></param>
        private async Task UpdateBrand(BrandModelRequest data)
        {
            ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.BrandUpdate(data);
            if (updateResult.IsSuccess)
            {
                await GetBrandsList(CurrentPage);
            }
            else
            {
                await ShowDialog("Error", updateResult.Error.Errors.First().Message, "Ok");
            }
        }
        /// <summary>
        /// This method is used to update the Active/Deactive state when switch is toggeled
        /// </summary>
        /// <param name="value"></param>
        /// <param name="item"></param>
        private void OnSwitchChanged(bool value, BrandModel item)
        {
            ResponseWrapper<MessageResponse>? updateResult;
            item.Active = value;
            InvokeAsync(StateHasChanged);
            Task.Run(async () =>
            {
                updateResult = await TerminalData.DataApi.BrandUpdate(new BrandModelRequest()
                {
                    Name = item.Name,
                    BrandId = item.BrandId,
                    Active = value,
                    Description = item.Description,
                });
                if (updateResult.IsSuccess)
                {
                    item.Active = value;

                    string message = value
                  ? string.Format(Strings.ItemActivated, 1, Strings.Brand)
                  : string.Format(Strings.ItemDeactivated, 1, Strings.Brand);

                    _ = ShowDialog(Strings.UpdateBrand, message, false, Strings.Ok, null);
                }
            });
        }
        /// <summary>
        /// This method is used to load the data based on the selected page number
        /// </summary>
        /// <param name="i"></param>
        private async void PageChanged(int i)
        {
            try
            {
                SetLoading();
                CurrentPage = i;
                await GetBrandsList(CurrentPage);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
            }

        }

        private async Task ShowDialog(string title, string message,string buttonText)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title },
                { dialog => dialog.PositiveBtnTxt, buttonText },
                { dialog => dialog.ContentText, message},
                { dialog => dialog.VariantData, Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }


        private void HeaderCheckboxChanged(bool args)
        {
            IsAllSelected = args;

            foreach (var item in BrandItemSource)
            {
                item.IsSelected = args;
            }
            UpdateSelectedItemsList();
            StateHasChanged();
        }

        private void ItemCheckChanged(bool args, CustomBrandModel item)
        {
            item.IsSelected = args;

            // Check if all items are selected
            IsAllSelected = BrandItemSource.All(x => x.IsSelected);
            UpdateSelectedItemsList();
            StateHasChanged();

        }
        private void UpdateSelectedItemsList()
        {
            SelectedItemsFromTable = BrandItemSource?
                .Where(x => x.IsSelected)
                .ToList() ?? new List<CustomBrandModel>();
        }
        internal class CustomBrandModel
        {
            public bool IsSelected { get; set; }
            public BrandModel BrandItem { get; set; }
        }
    }

    

}
