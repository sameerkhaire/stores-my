using Common.Utility.Models.Inventory;
using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using SharpCompress;
using StoreApi;
using StoreInterface.Models.Item;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using System.Text;

namespace StoreUI.Pages.Pages.InventoryFeature
{
    public partial class CategoriesLayout : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }

        [Inject] ISnackbar Snackbar { get; set; }


        private bool IsAllSelected = false;

        private int CurrentPage = 1;
        private int RowsPerPage = 10;
        private int NumberOfPages;

        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;

        private List<CustomCategoryModel> CustomCategoryList = new();
        /// <summary>
        /// This instance is used in the UI to unselect the item programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudTable<CustomCategoryModel> CategoryGrid;

        /// <summary>
        /// This param contains the basic item listing and used in UI to render the data in the field.
        /// 
        /// Data will come from the API, as of now they are static and dummy data is defined in the Utilities.
        /// </summary>
        private List<CategoryModel> CategoryList = new List<CategoryModel>();

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This item listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private List<CustomCategoryModel> SelectedItemsFromTable = new List<CustomCategoryModel>();

        private BulkOperationResultHandler<CustomCategoryModel> _bulkOperationResultHandler = new();

        /// <summary>
        /// This list contains the merchants list for the tenant
        /// </summary>
        private List<TenantMerchantModel> MerchantList = new List<TenantMerchantModel>();

        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                SearchText = searchText;
                CurrentPage = 1;
                IsShowLoader = false;
                IsAllSelected = false;
                SelectedItemsFromTable = new List<CustomCategoryModel>();
                await GetCategoryList(CurrentPage);

            }
            catch (Exception e) { }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }
        private string GetRowCheckboxLabel(CategoryModel item)
        {
            return $"Select row for order {item.CategoryId}";
        }

        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Inventory;
            }
            await IsBusyFor(async () =>
            {
                await GetCategoryList(0);
                await GetMerchantsList();
            });
        }
        private async Task GetCategoryList(int page)
        {
            page = Math.Max(0, (page - 1) * RowsPerPage);
            ResponseWrapper<List<CategoryModel>> responseWrapper = await TerminalData.DataApi.CategorySearch(new CategorySearchRequest()
            {
                Limit = RowsPerPage,
                ReturnCount = true,
                Offset = page,
                Order = 1,
                IncludeInactive = true,
                SearchBy = SearchText
            });

            if (responseWrapper != null && responseWrapper.IsSuccess)
            {
                NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)responseWrapper.TotalCount / RowsPerPage));

                CustomCategoryList.Clear();

                if (responseWrapper.Data?.Any() == true)
                {
                    CustomCategoryList = responseWrapper.Data.Select(item => new CustomCategoryModel
                    {
                        IsSelected = false,
                        CategoryItem = new CategoryModel()
                        {
                            CategoryId = item.CategoryId,
                            Name = item.Name,
                            Active = item.Active,
                            Default = item.Default,
                            Description = item.Description,
                            MerchantKey = item.MerchantKey
                        }
                    }).ToList();

                    await InvokeAsync(StateHasChanged);
                }
            }
            else
            {
                await ShowDialog("Error", responseWrapper.Error.Errors.First().Message, "Ok");
            }
        }

        public async void OnBackClick()
        {
            await JSRuntime.InvokeVoidAsync("history.back");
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
        private async void OnClickOfEditAction(CustomCategoryModel item)
        {
            try
            {
                Tuple<string, string, string>? dialogResult = await ShowAddItemDataDialog(Strings.EditCategory, Strings.EnterCategoryName, Strings.AboutCategory, item.CategoryItem.Name, item.CategoryItem.Description, item.CategoryItem.MerchantKey);
                if (dialogResult != null)
                {
                    SetLoading();

                    if (!item.CategoryItem.Name.Equals(dialogResult.Item1, StringComparison.OrdinalIgnoreCase) && await VerifyNameExist(dialogResult.Item1))
                    {
                        SetLoading(false);
                        await ShowNameExistDialog();
                        return;
                    }

                    await UpdateCategory(new CategoryModelRequest()
                    {
                        CategoryId = item.CategoryItem.CategoryId,
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                        Active = item.CategoryItem.Active,
                        Default = item.CategoryItem.Default,
                        MerchantKey = dialogResult.Item3,
                    });
                }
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
        private async Task ShowNameExistDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, $"Duplicate {Strings.Category}" },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, $" {Strings.Category} name already exists"},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }


        /// <summary>
        /// This method is used to update the category item with api call
        /// </summary>
        /// <param name="data"></param>
        private async Task UpdateCategory(CategoryModelRequest data)
        {
            ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.CategoryUpdate(data);
            if (updateResult.IsSuccess)
            {
                await GetCategoryList(CurrentPage);
            }
            else
            {
                await ShowDialog("Error", updateResult.Error.Errors.First().Message, "Ok");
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
        private async void OnClickOfDeleteAction(CustomCategoryModel item)
        {
            bool isItemConfirmedForDelete = await ShowDeleteItemDialog(true);
            if (isItemConfirmedForDelete)
            {
                await DeleteCategories([item]);
            }
            await InvokeAsync(StateHasChanged);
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
                { dialog => dialog.ContentText, string.Format(Strings.DeleteItemDialogMsg, isDeletingSingleItem ? Strings.SingleCategory : Strings.MultipleCategories) },
                { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, string.Format(Strings.DeleteItemDialogTitle, isDeletingSingleItem ? Strings.Category : Strings.Categories)},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
        }

        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon changes in the selection
        /// of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedItemsChanged(HashSet<CustomCategoryModel> items)
        {
            SelectedItemsFromTable = items.ToList();
        }

        /// <summary>
        /// This method is bound with the +Add item button in the screen.
        /// 
        /// Upon click of the button this will navigate user to the add item screen
        /// to add the items.
        /// </summary>
        private async void OnClickOfAddItem()
        {
            try
            {
                Tuple<string, string, string>? dialogResult = await ShowAddItemDataDialog(Strings.AddCategory, Strings.EnterCategoryName, Strings.AboutCategory, string.Empty, string.Empty, string.Empty);
                if (dialogResult != null)
                {
                    SetLoading();

                    if (await VerifyNameExist(dialogResult.Item1))
                    {
                        await ShowNameExistDialog();
                        return;
                    }
                    ResponseWrapper<CategoryModel> addCategoryResult = await TerminalData.DataApi.CategoryCreate(new CategoryModelRequest()
                    {
                        Active = true,
                        Default = false,
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                        MerchantKey = dialogResult.Item3,
                    });
                    if (addCategoryResult != null && addCategoryResult.IsSuccess)
                    {
                        await GetCategoryList(CurrentPage);
                    }
                    else
                    {
                        await ShowDialog("Error", addCategoryResult.Error.Errors.First().Message, "Ok");
                    }
                }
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
        /// This method obtains the list of merchants from the API.
        /// </summary>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        private async Task GetMerchantsList()
        {
            var response = await TerminalData.DataApi.TenantMerchantSearch(new StoreInterface.Models.Tenant.TenantMerchantSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
                TenantId = TerminalData.LocalTerminalConfig.TenantId,
            });
            MerchantList.Clear();
            MerchantList = response?.Data ?? new();

            var defaultMerchant = MerchantList.FirstOrDefault(merchant => merchant.Default);

            if (defaultMerchant is not null)
            {
                var tenantdefaultMerchant = defaultMerchant.Clone();
                tenantdefaultMerchant.MerchantName = $"{tenantdefaultMerchant.MerchantName}{Strings.TenantDefault}";
                tenantdefaultMerchant.Default = false;
                tenantdefaultMerchant.MerchantKey = string.Empty;
                MerchantList.Insert(0, tenantdefaultMerchant);
            }

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method retrieves the merchant name based on the provided merchant key.
        /// </summary>
        private string GetMerchantName(string merchantKey)
        {
            if (!merchantKey.IsNullOrEmpty())
            {
                var merchant = MerchantList.FirstOrDefault(merchant => merchant.MerchantKey.Equals(merchantKey));
                return merchant != null ? merchant.MerchantName : (MerchantList?.FirstOrDefault()?.MerchantName ?? string.Empty);
            }
            else
            {
                return MerchantList?.FirstOrDefault()?.MerchantName ?? string.Empty;
            }
        }

        /// <summary>
        /// This method uses the search api to check whether name exists or not
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        private async Task<bool> VerifyNameExist(string name)
        {
            var categorySearch = await TerminalData.DataApi.CategorySearch(new StoreInterface.Models.Item.CategorySearchRequest()
            {
                SearchBy = $"\"{name}\"",
                IncludeInactive = true
            });
            return categorySearch.Data.Any();
        }

        private async Task<Tuple<string, string, string>?> ShowAddItemDataDialog(string dialogTitle, string namePlaceHolder, string descPlaceHolder, string newFieldName, string descriptiontext, string merchantKey)
        {
            try
            {
                var parameters = new DialogParameters<AddEntityDialog>
                {
                    { dialog => dialog.Title, dialogTitle },
                    { dialog => dialog.NameText, newFieldName},
                    { dialog => dialog.DescriptionText, descriptiontext},
                    { dialog => dialog.NamePlaceholder, namePlaceHolder },
                    { dialog => dialog.DescriptionPlaceholder, descPlaceHolder},
                    { dialog => dialog.MerchantList, MerchantList},
                    { dialog => dialog.MerchantKey, merchantKey},
                    { dialog => dialog.IsFromCategories, true},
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
                    var returnData = result.Data as Tuple<string, string, string>;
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
            return SelectedItemsFromTable.FirstOrDefault(item => item.CategoryItem.Active == IsSelectedItemAreActive) != null;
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
                .Where(item => item.CategoryItem.Active != status)
                .ToList();

            foreach (var item in itemsToUpdate)
            {
                if (item.CategoryItem.Default)
                {
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomCategoryModel>()
                    {
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = string.Empty,
                        IsDefault = true
                    });
                    continue;
                }
                ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.CategoryUpdate(new CategoryModelRequest()
                {
                    CategoryId = item.CategoryItem.CategoryId,
                    Active = status,
                    Name = item.CategoryItem.Name,
                    Description = item.CategoryItem.Description,
                });
                if (updateResult.IsSuccess)
                {
                    item.CategoryItem.Active = status;
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomCategoryModel>()
                    {
                        Item = item,
                        IsSuccess = true,
                        ErrorMessage = string.Empty,
                        IsDefault = false
                    });
                }
                else
                {
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomCategoryModel>()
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
        /// This method will handle the bulk operation result
        /// </summary>
        /// <param name="bulkOperationResult"></param>

        private async void HandleBulkOperationResult(BulkOperationResultHandler<CustomCategoryModel> bulkOperationResult, string operation)
        {
            var successList = bulkOperationResult.GetSuccessfulItems();
            var failedList = bulkOperationResult.GetFailedItems();
            var defaultList = bulkOperationResult.GetDefaultItems();

            var filteredFailedList = failedList.Except(defaultList).ToList();

            int successCount = successList.Count();
            int failedCount = filteredFailedList.Count();
            int defaultCount = defaultList.Count();

            var messageBuilder = new StringBuilder();

            if (defaultCount > 0)
            {
                messageBuilder.AppendLine($"Default categor{(defaultCount > 1 ? "ies" : "y")} can't be {operation}.<br/>");
            }

            if (successCount > 0)
            {
                messageBuilder.AppendLine($"{successCount} categor{(successCount > 1 ? "ies" : "y")} {operation} successfully.");
            }

            if (failedCount > 0)
            {
                messageBuilder.AppendLine($"{failedCount} categor{(failedCount > 1 ? "ies" : "y")} not {operation}.");
            }
            if (operation == "deactivated")
            {
                messageBuilder.AppendLine(String.Format(Strings.CategoryDeactivaionNote, Strings.Category.ToLower()));
            }

            string message = messageBuilder.ToString().Trim();

            await ShowDialog("Update Categories", message, "Ok");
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
                    await InvokeAsync(StateHasChanged);
                    await DeleteCategories(SelectedItemsFromTable);
                    ResetSelectionOfItems();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            finally
            {
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Deletes the specified list of items by sending their ItemIds to the backend API.
        /// Removes deleted categories from the listing and shows appropriate error messages if needed.
        /// </summary>
        /// <param name="items">The list of category items to delete.</param>
        private async Task DeleteCategories(List<CustomCategoryModel> items)
        {
            if (items == null || items.Count == 0)
                return;

            int defaultCount = items.Count(item => item.CategoryItem.Default);

            List<CustomCategoryModel> nonDefaultItems = items
            .Where(item => !(item.CategoryItem.Default))
            .ToList();

            var categoryIds = nonDefaultItems
                .Select(item => (item.CategoryItem.CategoryId))
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet();

            string? detaultCategoryMessage = null;
            if (defaultCount > 0)
            {
                detaultCategoryMessage = defaultCount == 1
                    ? string.Format(Strings.DefaultcategoryDeleteError, Strings.Category.ToLower())
                    : string.Format(Strings.DefaultcategoryDeleteError, Strings.Categories.ToLower());
            }
            if (nonDefaultItems.IsNullOrEmpty() && !detaultCategoryMessage.IsNullOrEmpty())
            {

                await ShowDialog(Strings.DeleteCategory, detaultCategoryMessage, Strings.Ok);
                return;
            }

            try
            {
                var deleteModel = new CategoryDeleteRequest { CategoryIds = categoryIds };

                var response = await TerminalData.DataApi.CategoryDelete(deleteModel);

                string? errorMessage = response?.Error?.Errors?.FirstOrDefault()?.Message;
                string? message = null;
                if (response?.IsSuccess == true)
                {
                    CustomCategoryList.RemoveRange(nonDefaultItems);

                    if (!CustomCategoryList.Any() && CurrentPage > 1)
                    {
                        CurrentPage--;
                    }
                    await GetCategoryList(CurrentPage);

                    message = nonDefaultItems.Count == 1
                       ? string.Format(Strings.ItemDeletedSuccessfully, nonDefaultItems.Count, Strings.Category.ToLower())
                       : string.Format(Strings.ItemsDeletedSuccessfully, nonDefaultItems.Count, Strings.Categories.ToLower());

                    if (detaultCategoryMessage != null)
                    {
                        message += $"<br/>{detaultCategoryMessage}";
                    }
                    await ShowDialog(Strings.DeleteCategory, message, false, Strings.Ok, null);
                }
                else
                {
                    var inUseIds = categoryIds
                        .Where(id => !string.IsNullOrWhiteSpace(id) &&
                                     errorMessage?.IndexOf(id, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToHashSet();

                    var deletedItems = items
                        .Where(item =>  (item.CategoryItem.CategoryId) != null && !inUseIds.Contains((item.CategoryItem.CategoryId)))
                        .ToList();

                    int inUseCount = inUseIds.Count;

                    string inUseItemNames = string.Join(", ",
                              items
                              .Where(item => !string.IsNullOrWhiteSpace((item.CategoryItem.CategoryId)) && inUseIds.Contains(item.CategoryItem.CategoryId))
                              .Select(item => item.CategoryItem.Name));

                    if (inUseCount > 0)
                    {
                        string errorText = inUseCount == 1
                             ? string.Format(Strings.ItemInUseError, inUseItemNames, Strings.Is)
                             : string.Format(Strings.ItemsInUseError, inUseItemNames, Strings.Are);

                        if (detaultCategoryMessage != null)
                        {
                            errorText += $"<br/>{detaultCategoryMessage}";
                        }

                        if (message != null)
                        {
                            await ShowDialog(Strings.DeleteCategory, $"{message}<br/>{errorText}", false, Strings.Ok, null);

                        }
                        else
                        {
                            await ShowDialog(Strings.DeleteCategory, errorText, false, Strings.Ok, null);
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
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 3 buttons from the
        /// bottom when any item is selected.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            SelectedItemsFromTable = new List<CustomCategoryModel>();
            foreach (var item in CustomCategoryList)
            {
                item.IsSelected = false;
            }
            UpdateSelectedItemsList();
            IsAllSelected = false;
            InvokeAsync(StateHasChanged);
        }
        /// <summary>
        /// This handles the toggle button change for an item
        /// </summary>
        /// <param name="value"></param>
        /// <param name="item"></param>
        private void OnSwitchChanged(bool value, CustomCategoryModel item)
        {
            ResponseWrapper<MessageResponse>? updateResult;
            item.CategoryItem.Active = value;
            InvokeAsync(StateHasChanged);
            Task.Run(async () =>
            {
                updateResult = await TerminalData.DataApi.CategoryUpdate(new CategoryModelRequest()
                {
                    CategoryId = item.CategoryItem.CategoryId,
                    Active = value,
                    Name = item.CategoryItem.Name,
                    Default = item.CategoryItem.Default,
                    Description = item.CategoryItem.Description,

                });
                if (updateResult.IsSuccess)
                {
                    item.CategoryItem.Active = value;

                    string message = value
                            ? string.Format(Strings.ItemActivated, 1, Strings.Category)
                            : string.Format(Strings.ItemDeactivated, 1, Strings.Category) +
                              string.Format(Strings.CategoryDeactivaionNote, Strings.Category.ToLower());

                    _ = ShowDialog(Strings.UpdateCategory, message, false, Strings.Ok, null);
                }
            });
        }
        /// <summary>
        /// This method handles the pagination change
        /// </summary>
        /// <param name="i"></param>
        private async void PageChanged(int i)
        {
            try
            {
                SetLoading();
                CurrentPage = i;
                await GetCategoryList(CurrentPage);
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
        private async Task ShowDialog(string title, string message, string buttonText)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title },
                { dialog => dialog.PositiveBtnTxt, buttonText },
                { dialog => dialog.ContentText, message},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }
        private void HeaderCheckboxChanged(bool args)
        {
            IsAllSelected = args;

            foreach (var item in CustomCategoryList)
            {
                item.IsSelected = args;
            }
            UpdateSelectedItemsList();
            StateHasChanged();
        }

        private void ItemCheckChanged(bool args, CustomCategoryModel item)
        {
            item.IsSelected = args;

            // Check if all items are selected
            IsAllSelected = CustomCategoryList.All(x => x.IsSelected);
            UpdateSelectedItemsList();
            StateHasChanged();

        }
        private void UpdateSelectedItemsList()
        {
            SelectedItemsFromTable = CustomCategoryList?
                .Where(x => x.IsSelected)
                .ToList() ?? new List<CustomCategoryModel>();
        }
    }

    public class CustomCategoryModel
    {
        public CategoryModel CategoryItem { get; set; }
        public bool IsSelected { get; set; }
    }
}

