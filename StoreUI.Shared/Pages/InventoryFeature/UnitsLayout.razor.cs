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
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using System.Text;

namespace StoreUI.Pages.Pages.InventoryFeature
{
    public partial class UnitsLayout : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }
        
        private int CurrentPage = 1;
        private int RowsPerPage = 10;
        private int NumberOfPages;
        
        /// <summary>
        /// This instance is used in the UI to unselect the item programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudTable<CustomUnitModel> UnitsList;

        /// <summary>
        /// This param contains the basic item listing and used in UI to render the data in the field.
        /// 
        /// Data will come from the API, as of now they are static and dummy data is defined in the Utilities.
        /// </summary>
        private List<CustomUnitModel> UnitsItemSource = new List<CustomUnitModel>();

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This item listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private List<CustomUnitModel> SelectedItemsFromTable = new List<CustomUnitModel>();

        private BulkOperationResultHandler<CustomUnitModel> _bulkOperationResultHandler = new();

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Inventory;
            }
            await GetUnitsList(0);
        }

        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;

        private bool IsAllSelected = false;
        /// <summary>
        /// This Method is used to fetch the list of Units with specified parameters like page,limit etc
        /// 
        /// </summary>
        /// <param name="skip"></param>
        /// <returns></returns>
        private async Task GetUnitsList(int page)
        {
            try
            {
                if (IsShowLoader) {
                   SetLoading();
                }

                page = Math.Max(0, (page - 1) * RowsPerPage);
                ResponseWrapper<List<UnitModel>> responseWrapper = await TerminalData.DataApi.UnitSearch(new UnitSearchRequest()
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
                    NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)responseWrapper.TotalCount / RowsPerPage));
                    UnitsItemSource.Clear();
                    if (responseWrapper.Data?.Any() == true)
                    {
                        UnitsItemSource = responseWrapper.Data.Select(item => new CustomUnitModel
                        {
                            IsSelected = false,
                            UnitItem = item
                        }).ToList();
                        await InvokeAsync(StateHasChanged);
                    }
                }
                else
                {
                    await DialogService.ShowMessageBox("Error", responseWrapper.Error.Errors.First().Message, "Ok");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                if (IsShowLoader) {
                  SetLoading(false);
                }
            }

        }

        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon changes in the selection
        /// of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedItemsChanged(HashSet<CustomUnitModel> items)
        {
            SelectedItemsFromTable = items.ToList();
        }
        /// <summary>
        /// This method is bound with the +Add brand button in the screen.
        /// 
        /// Upon click of the button this will navigate user to the add item screen
        /// to add the items.
        /// </summary>
        private async void OnClickOfAddUnit()
        {
            try
            {
                Tuple<string, string, string>? dialogResult = await ShowAddItemDataDialog(Strings.AddUnit, Strings.EnterUnitName, Strings.AboutUnit, string.Empty, string.Empty, Strings.AbbreviationPlaceholder, string.Empty);
                if (dialogResult != null)
                {
                    SetLoading();
                    if (await VerifyNameExist(dialogResult.Item1))
                    {
                        await ShowNameExistDialog();
                        return;
                    }
                    var requestModel = new UnitModelRequest()
                    {
                        Active = true,
                        Default = false,
                        Name = dialogResult.Item1,
                        Abbreviation = dialogResult.Item2,
                        Description = dialogResult.Item3
                    };
                    ResponseWrapper<UnitModel> addUnitResult = await TerminalData.DataApi.UnitCreate(requestModel);
                    if (addUnitResult != null && addUnitResult.IsSuccess)
                    {
                        await GetUnitsList(CurrentPage);
                    }
                    else
                    {
                        await DialogService.ShowMessageBox("Error", addUnitResult.Error.Errors.First().Message, "Ok");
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
                { dialog => dialog.DialogTitle, $"Duplicate {Strings.Unit}" },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, $" {Strings.Unit} name already exists"},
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
            var unitSearch = await TerminalData.DataApi.UnitSearch(new UnitSearchRequest()
            {
                SearchBy = $"\"{name}\"",
                IncludeInactive = true
            });
            return unitSearch.Data.Any();
        }


        private async Task OnSearchTextChanged(string searchText)
        {
            try 
            {
                SearchText = searchText;
                CurrentPage = 1;
                IsShowLoader = false;
                IsAllSelected = false;
                SelectedItemsFromTable = new List<CustomUnitModel>();
                await GetUnitsList(CurrentPage);

            } catch(Exception e) { }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task<Tuple<string, string, string>?> ShowAddItemDataDialog(string dialogTitle, string namePlaceHolder, string descPlaceHolder, string newFieldName, string descriptiontext, string abbreviationPlaceholder, string abbreviationText)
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
                    { dialog => dialog.AbbreviationPlaceholder, abbreviationPlaceholder },
                    { dialog => dialog.AbbreviationText, abbreviationText }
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
            return SelectedItemsFromTable.FirstOrDefault(item => item.UnitItem.Active == IsSelectedItemAreActive) != null;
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
            _bulkOperationResultHandler.Results.Clear();
            await InvokeAsync(StateHasChanged);

            var itemsToUpdate = SelectedItemsFromTable
             .Where(item => item.UnitItem.Active != status)
             .ToList();

            foreach (var item in itemsToUpdate)
            {
                if (item.UnitItem.Default)
                {
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomUnitModel>()
                    {
                        IsDefault = true,
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = "Default unit can't be activated/deactivated"
                    });
                    continue;
                }
                ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.UnitUpdate(new UnitModelRequest()
                {
                    UnitId = item.UnitItem.UnitId,
                    Active = status,
                    Name = item.UnitItem.Name,
                    Abbreviation = item.UnitItem.Abbreviation,
                    Description = item.UnitItem.Description,
                });
                if (updateResult.IsSuccess)
                {
                    item.UnitItem.Active = status;
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomUnitModel>()
                    {
                        IsDefault = false,
                        Item = item,
                        IsSuccess = true,
                        ErrorMessage = string.Empty
                    });
                }
                else
                {
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<CustomUnitModel>()
                    {
                        IsDefault = false,
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = updateResult.Error.Message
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
        private async void HandleBulkOperationResult(BulkOperationResultHandler<CustomUnitModel> bulkOperationResult, string operation)
        {
            var successList = bulkOperationResult.GetSuccessfulItems();
            var failedList = bulkOperationResult.GetFailedItems();
            var defaultList = bulkOperationResult.GetDefaultItems();

            // Filter out default items from failed list
            var filteredFailedList = failedList.Except(defaultList).ToList();

            int successCount = successList.Count();
            int failedCount = filteredFailedList.Count();
            int defaultCount = defaultList.Count();

            var messageBuilder = new StringBuilder();

            if (defaultCount > 0)
            {
                messageBuilder.AppendLine($"Default unit{(defaultCount > 1 ? "s" : "")} can't be {operation}.<br/>");
            }

            if (successCount > 0)
            {
                messageBuilder.AppendLine($"{successCount} unit{(successCount > 1 ? "s" : "")} {operation} successfully.");
            }

            if (failedCount > 0)
            {
                messageBuilder.AppendLine($"{failedCount} unit{(failedCount > 1 ? "s" : "")} not {operation}.");
            }
            if (operation == "deactivated")
            {
                messageBuilder.AppendLine(String.Format(Strings.CategoryDeactivaionNote, Strings.Unit.ToLower()));
            }
            string message = messageBuilder.ToString().Trim();

            await ShowDialog("Update Units", message, "Ok");
            ResetSelectionOfItems();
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
                    await DeleteUnits(SelectedItemsFromTable);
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
        /// Deletes the specified list of units by sending their UnitIds to the backend API.
        /// Removes deleted units from the listing and shows appropriate error messages if needed.
        /// </summary>
        /// <param name="items">The list of unit items to delete.</param>
        private async Task DeleteUnits(List<CustomUnitModel> items)
        {
            if (items == null || items.Count == 0)
                return;

            int defaultCount = items.Count(item => item.UnitItem.Default);

            List<CustomUnitModel> nonDefaultItems = items
            .Where(item => !item.UnitItem.Default)
            .ToList();

            var unitIds = nonDefaultItems
                .Select(item => item.UnitItem.UnitId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet();

            string? detaultCategoryMessage = null;
            if (defaultCount > 0)
            {
                detaultCategoryMessage = defaultCount == 1
                    ? string.Format(Strings.DefaultcategoryDeleteError, Strings.Unit.ToLower())
                    : string.Format(Strings.DefaultcategoryDeleteError, Strings.Units.ToLower());
            }
            if (nonDefaultItems.IsNullOrEmpty() && !detaultCategoryMessage.IsNullOrEmpty())
            {

                await ShowDialog(Strings.DeleteUnit, detaultCategoryMessage, Strings.Ok);
                return;
            }

            try
            {
                var deleteModel = new UnitDeleteRequest { UnitIds = unitIds };

                var response = await TerminalData.DataApi.UnitDelete(deleteModel);

                string? errorMessage = response?.Error?.Errors?.FirstOrDefault()?.Message;
                string? message = null;
                if (response?.IsSuccess == true)
                {
                    UnitsItemSource.RemoveRange(nonDefaultItems);

                    if (!UnitsItemSource.Any() && CurrentPage > 1)
                    {
                        CurrentPage--;
                    }
                    await GetUnitsList(CurrentPage);

                    message = nonDefaultItems.Count == 1
                       ? string.Format(Strings.ItemDeletedSuccessfully, nonDefaultItems.Count, Strings.Unit.ToLower())
                       : string.Format(Strings.ItemsDeletedSuccessfully, nonDefaultItems.Count, Strings.Units.ToLower());

                    if (detaultCategoryMessage != null)
                    {
                        message += $"<br/>{detaultCategoryMessage}";
                    }
                    await ShowDialog(Strings.DeleteUnit, message, false, Strings.Ok, null);
                }
                else
                {
                    var inUseIds = unitIds
                        .Where(id => !string.IsNullOrWhiteSpace(id) &&
                                     errorMessage?.IndexOf(id, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToHashSet();

                    var deletedItems = items
                        .Where(item => item.UnitItem.UnitId != null && !inUseIds.Contains(item.UnitItem.UnitId))
                        .ToList();

                    int inUseCount = inUseIds.Count;

                    string inUseItemNames = string.Join(", ",
                             items
                             .Where(item => !string.IsNullOrWhiteSpace(item.UnitItem.UnitId) && inUseIds.Contains(item.UnitItem.UnitId))
                             .Select(item => item.UnitItem.Name));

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
                            await ShowDialog(Strings.DeleteUnit, $"{message}<br/>{errorText}", false, Strings.Ok, null);

                        }
                        else
                        {
                            await ShowDialog(Strings.DeleteUnit, errorText, false, Strings.Ok, null);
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
            SelectedItemsFromTable = new List<CustomUnitModel>();
            foreach (var item in UnitsItemSource)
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
                { dialog => dialog.ContentText, string.Format(Strings.DeleteItemDialogMsg, isDeletingSingleItem ? Strings.SingleUnit : Strings.MultipleUnits) },
                { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, string.Format(Strings.DeleteItemDialogTitle, isDeletingSingleItem ? Strings.Unit : Strings.Units)},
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
        private async void OnClickOfEditAction(UnitModel item)
        {
            try
            {
                Tuple<string, string, string>? dialogResult = await ShowAddItemDataDialog(Strings.EditUnit, Strings.EnterUnitName, Strings.AboutUnit, item.Name, item.Description, Strings.AbbreviationPlaceholder, item.Abbreviation);
                if (dialogResult != null)
                {
                    if (!item.Name.Equals(dialogResult.Item1, StringComparison.OrdinalIgnoreCase) && await VerifyNameExist(dialogResult.Item1))
                    {
                        SetLoading(false);
                        await ShowNameExistDialog();
                        return;
                    }

                    await UpdateUnit(new UnitModelRequest()
                    {
                        UnitId = item.UnitId,
                        Name = dialogResult.Item1,
                        Abbreviation = dialogResult.Item2,
                        Description = dialogResult.Item3,
                        Active = item.Active,
                        Default = item.Default
                    });
                }
                await InvokeAsync(StateHasChanged);
            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.Message);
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
        private async Task UpdateUnit(UnitModelRequest data)
        {
            ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.UnitUpdate(data);
            if (updateResult.IsSuccess)
            {
                await GetUnitsList(CurrentPage);
            }
            else
            {
                await DialogService.ShowMessageBox("Error", updateResult.Error.Errors.First().Message, "Ok");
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
        private async void OnClickOfDeleteAction(CustomUnitModel item)
        {
            try
            {
                bool isItemConfirmedForDelete = await ShowDeleteItemDialog(true);
                if (isItemConfirmedForDelete)
                {
                    SetLoading();
                    await DeleteUnits([item]);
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
        /// This method is used to update the Active/Deactive state when switch is toggeled
        /// </summary>
        /// <param name="value"></param>
        /// <param name="item"></param>
        private void OnSwitchChanged(bool value, UnitModel item)
        {
            ResponseWrapper<MessageResponse>? updateResult;
            item.Active = value;
            InvokeAsync(StateHasChanged);
            Task.Run(async () =>
            {
                updateResult = await TerminalData.DataApi.UnitUpdate(new UnitModelRequest()
                {
                    Name = item.Name,
                    UnitId = item.UnitId,
                    Active = value,
                    Description = item.Description,
                    Abbreviation = item.Abbreviation,

                });
                if (updateResult.IsSuccess)
                {
                    item.Active = value;
                    string message = value ? string.Format(Strings.ItemActivated, 1, Strings.Unit)
                    :string.Format(Strings.ItemDeactivated, 1, Strings.Unit) +
                    string.Format(Strings.CategoryDeactivaionNote, Strings.Unit.ToLower());

                    _ = ShowDialog(Strings.UpdateUnit, message, false, Strings.Ok, null);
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
                await GetUnitsList(CurrentPage);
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
        private void HeaderCheckboxChanged(bool args)
        {
            IsAllSelected = args;

            foreach (var item in UnitsItemSource)
            {
                item.IsSelected = args;
            }
            UpdateSelectedItemsList();
            StateHasChanged();
        }

        private void ItemCheckChanged(bool args, CustomUnitModel item)
        {
            item.IsSelected = args;

            // Check if all items are selected
            IsAllSelected = UnitsItemSource.All(x => x.IsSelected);
            UpdateSelectedItemsList();
            StateHasChanged();

        }
        private void UpdateSelectedItemsList()
        {
            SelectedItemsFromTable = UnitsItemSource?
                .Where(x => x.IsSelected)
                .ToList() ?? new List<CustomUnitModel>();
        }
        internal class CustomUnitModel
        {
            public UnitModel UnitItem { get; set; }
            public bool IsSelected { get; set; }
        }
    }
}
