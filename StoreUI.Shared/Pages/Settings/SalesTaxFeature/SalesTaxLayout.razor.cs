using Common.Utility.Models.Inventory;
using EmbeddedApiInterface.Requests;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.TaxClass;
using StoreInterface.Models.TaxZone;
using StoreInterface.Models.Terminal;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Components.Tabs;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using System.Text;

namespace StoreUI.Pages.Pages.Settings.SalesTaxFeature
{
    public partial class SalesTaxLayout : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }

        [Inject] ISnackbar Snackbar { get; set; }

        private int RowsPerPage = int.MaxValue;

        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;


        /// <summary>
        /// This instance is used in the UI to unselect the item programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudTable<TaxClassModel> TaxClassGrid;

        /// <summary>
        /// This instance is used in the UI to unselect the item programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudTable<TaxZoneInfoModel> TaxZoneGrid;

        /// <summary>
        /// This param contains the basic item listing and used in UI to render the data in the field.
        /// </summary>
        private List<TaxClassModel> TaxClassList = new List<TaxClassModel>();

        /// <summary>
        /// This param contains the basic item listing and used in UI to render the data in the field.
        /// </summary>
        private List<TaxZoneInfoModel> TaxZoneList = new List<TaxZoneInfoModel>();

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This item listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private List<TaxClassModel> SelectedTaxClassFromTable = new List<TaxClassModel>();

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This item listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private List<TaxZoneInfoModel> SelectedTaxZoneFromTable = new List<TaxZoneInfoModel>();

        private BulkOperationResultHandler<TaxClassModel> _bulkOperationResultHandler = new();

        private BulkOperationResultHandler<TaxZoneModel> _taxZoneBulkOperationResultHandler = new();

        private bool includeInactiveTaxClass = false;

        private bool includeInactiveTaxZone = false;

        /// <summary>
        /// The title displayed in the screen header.
        /// </summary>
        private int SelectedTab { get; set; } = 0;

        [Parameter, SupplyParameterFromQuery(Name = "taxzone")]
        public bool IsFromTaxzone { get; set; }

        [Parameter, SupplyParameterFromQuery(Name = "inactive")]
        public bool ShowInActive { get; set; }

        private StoreTabs? StoreTabs;

        /// <summary>
        /// This method is used to get the loader visibility in the UI.
        /// </summary>
        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        /// <summary>
        /// This method is overridden to perform actions after authentication is initialized.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.SalesTax;
            }

            if (IsFromTaxzone)
            {
                includeInactiveTaxZone= ShowInActive;
                StoreTabs?.SelectTabAsync(1);
            }

            await IsBusyFor(async () =>
            {
                await GetTaxClassList();
                await GetTaxZoneList();
            });
        }

        /// <summary>
        /// This method is used to reload list of tax classes.
        /// </summary>
        private async Task ReloadTaxClass(bool value)
        {
            SetLoading();
            includeInactiveTaxClass = value;
            await GetTaxClassList();
            SetLoading(false);
        }

        /// <summary>
        /// This method is used to reload list of tax classes.
        /// </summary>
        private async Task ReloadTaxZones(bool value)
        {
            SetLoading();
            includeInactiveTaxZone = value;
            await GetTaxZoneList();
            SetLoading(false);
        }

        /// <summary>
        /// This method is used to handle tab change event.
        /// </summary>
        private void OnTabChanged(int selectedIndex)
        {
            SelectedTab = selectedIndex;
            if (selectedIndex == 1)
            {
                ResetSelectionOfTaxClass();
            } else
            {
                ResetSelectionOfTaxZone();
            }       
        }

        /// <summary>
        /// This method is used to get list of tax classes from the API.
        /// </summary>
        private async Task GetTaxClassList()
        {
            ResponseWrapper<List<TaxClassModel>> responseWrapper = await TerminalData.DataApi.TaxClassSearch(new StandardPagedRequest()
            {
                Limit = RowsPerPage,
                Order = 1,
                IncludeInactive = includeInactiveTaxClass,
            });

            if (responseWrapper != null && responseWrapper.IsSuccess)
            {

                TaxClassList.Clear();

                if (responseWrapper.Data?.Any() == true)
                {
                    TaxClassList = responseWrapper.Data.Select(item => new TaxClassModel
                    {   TaxClassId = item.TaxClassId,
                        Name = item.Name,
                        Active = item.Active,
                        Default = item.Default,
                        Description = item.Description,
                    }).ToList();

                    await InvokeAsync(StateHasChanged);
                }
            }
            else
            {
                await ShowDialog(Strings.Error, responseWrapper.Error.Errors.First().Message, Strings.Ok);
            }
        }

        /// <summary>
        /// This method is used to get list of tax zones from the API.
        /// </summary>
        private async Task GetTaxZoneList()
        {
            ResponseWrapper<List<TaxZoneInfoModel>> responseWrapper = await TerminalData.DataApi.TaxZoneSearch(new StandardPagedRequest()
            {
                Limit = RowsPerPage,
                Order = 1,
                IncludeInactive = includeInactiveTaxZone,
            });

            if (responseWrapper != null && responseWrapper.IsSuccess)
            {

                TaxZoneList.Clear();

                if (responseWrapper.Data?.Any() == true)
                {
                    TaxZoneList = responseWrapper.Data.Select(item => new TaxZoneInfoModel
                    {
                        TaxZoneId = item.TaxZoneId,
                        Name = item.Name,
                        Active = item.Active,
                        Default = item.Default,
                        Description = item.Description,
                        CarryOutStatus = item.CarryOutStatus,
                        Priority = item.Priority
                    }).ToList();

                    await InvokeAsync(StateHasChanged);
                }
            }
            else
            {
                await ShowDialog(Strings.Error, responseWrapper.Error.Errors.First().Message, Strings.Ok);
            }
        }

        /// <summary>
        /// Opens the dialog to add or edit a tax zone.
        /// </summary>
        /// <param name="taxZoneInfoModel">The tax zone to edit, or null to add a new tax zone.</param>
        private void OnAddOrEditTaxZone(TaxZoneInfoModel? taxZoneInfoModel)
        {
           
         

            var qs = $"?inactive={includeInactiveTaxZone.ToString().ToLowerInvariant()}";

            if (taxZoneInfoModel != null)
            {
                var url = Routes.SalesTax.EditSalesTaxZone
                    .Replace("{salesTaxZoneId}", taxZoneInfoModel.TaxZoneId)
                    + qs;

                NavigateTo(url);
                return;
            }

            NavigateTo(Routes.SalesTax.AddSalesTaxZone + qs);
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
        private async void OnClickOfEditTaxClassAction(TaxClassModel item)
        {
            try
            {
                Tuple<string, string>? dialogResult = await ShowAddItemDataDialog(Strings.EditTaxClass, Strings.EnterTaxClassName, Strings.AboutTaxClass, item.Name, item.Description);
                if (dialogResult != null)
                {
                    SetLoading();

                    if (!item.Name.Equals(dialogResult.Item1, StringComparison.OrdinalIgnoreCase) && await VerifyTaxClassNameExist(dialogResult.Item1))
                    {
                        SetLoading(false);
                        await ShowNameExistDialog();
                        return;
                    }

                    await UpdateTaxClass(new TaxClassModelRequest()
                    {
                        TaxClassId = item.TaxClassId,
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                        Active = item.Active,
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
                { dialog => dialog.DialogTitle, $"Duplicate {Strings.TaxClass}" },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, $" {Strings.TaxClass} name already exists"},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }


        /// <summary>
        /// This method is used to update the tax class item with api call
        /// </summary>
        /// <param name="data"></param>
        private async Task UpdateTaxClass(TaxClassModelRequest data)
        {
            ResponseWrapper<TaxClassModel> updateResult = await TerminalData.DataApi.TaxClassEdit(data);
            if (updateResult.IsSuccess)
            {
                await GetTaxClassList();
            }
            else
            {
                await ShowDialog(Strings.Error, updateResult.Error.Errors.First().Message, Strings.Ok);
            }
        }

        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon changes in the selection
        /// of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedTaxClassChanged(HashSet<TaxClassModel> items)
        {
            SelectedTaxClassFromTable = items.ToList();
        }

        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon changes in the selection
        /// of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedTaxZoneChanged(HashSet<TaxZoneInfoModel> items)
        {
            SelectedTaxZoneFromTable = items.ToList();
        }

        /// <summary>
        /// This method is bound with the +Add item button in the screen.
        /// 
        /// Upon click of the button this will navigate user to the add item screen
        /// to add the items.
        /// </summary>
        private async void OnClickOfAddTaxClass()
        {
            try
            {
                Tuple<string, string>? dialogResult = await ShowAddItemDataDialog(Strings.AddTaxClass, Strings.EnterTaxClassName, Strings.AboutTaxClass, string.Empty, string.Empty);
                if (dialogResult != null)
                {
                    SetLoading();

                    if (await VerifyTaxClassNameExist(dialogResult.Item1))
                    {
                        await ShowNameExistDialog();
                        return;
                    }
                    ResponseWrapper<TaxClassModel> addTaxClassResult = await TerminalData.DataApi.TaxClassCreate(new TaxClassModelRequest
                    {
                        Active = true,
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                    });
                    if (addTaxClassResult != null && addTaxClassResult.IsSuccess)
                    {
                        await GetTaxClassList();
                    }
                    else
                    {
                        await ShowDialog(Strings.Error, addTaxClassResult.Error.Errors.First().Message, Strings.Ok);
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
        /// This method uses the search on Tax Class list to check whether name exists or not
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        private async Task<bool> VerifyTaxClassNameExist(string name)
        {
            var taxClassExists = TaxClassList.Any(item => item?.Name != null && item.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

            return taxClassExists;
        }

        private async Task<Tuple<string, string>?> ShowAddItemDataDialog(string dialogTitle, string namePlaceHolder, string descPlaceHolder, string newFieldName, string descriptiontext)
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
                    { dialog => dialog.IsFromCategories, false},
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
           
            return SelectedTaxClassFromTable.FirstOrDefault(item => item.Active == IsSelectedItemAreActive) != null || SelectedTaxZoneFromTable.FirstOrDefault(item => item.Active == IsSelectedItemAreActive) != null;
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
            if (SelectedTab == 1)
            {
                await TaxZoneBulkActivateOrDeactivate(true);
                return;
            }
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
            if (SelectedTab == 1)
            {
                await TaxZoneBulkActivateOrDeactivate(false);
                return;
            }
            await BulkActivateOrDeactivate(false);
        }

        private async Task BulkActivateOrDeactivate(bool status)
        {
            SetLoading();
            await InvokeAsync(StateHasChanged);
            _bulkOperationResultHandler.Results.Clear();

            var itemsToUpdate = SelectedTaxClassFromTable
                .Where(item => item.Active != status)
                .ToList();

            var removeItemFromList = new List<TaxClassModel>();

            foreach (var item in itemsToUpdate)
            {
                if (item.Default)
                {
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<TaxClassModel>()
                    {
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = string.Empty,
                        IsDefault = true
                    });
                    continue;
                }
                ResponseWrapper<TaxClassModel> updateResult = await TerminalData.DataApi.TaxClassEdit(new TaxClassModelRequest()
                {
                    TaxClassId = item.TaxClassId,
                    Active = status,
                    Name = item.Name,
                    Description = item.Description,
                });
                if (updateResult.IsSuccess)
                {
                    item.Active = status;

                    if(!includeInactiveTaxClass && !status)
                    {
                        removeItemFromList.Add(item);
                    }

                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<TaxClassModel>()
                    {
                        Item = item,
                        IsSuccess = true,
                        ErrorMessage = string.Empty,
                        IsDefault = false
                    });
                }
                else
                {
                    _bulkOperationResultHandler.Results.Add(new BulkOperationModel<TaxClassModel>()
                    {
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = updateResult.Error.Message,
                        IsDefault = false
                    });
                }
            }

           if(removeItemFromList.Any())
            {
                foreach(var removeItem in removeItemFromList)
                {
                    TaxClassList.Remove(removeItem);
                }
                removeItemFromList.Clear();
            }

            SetLoading(false);
            await InvokeAsync(StateHasChanged);

            HandleBulkOperationResult(_bulkOperationResultHandler, status ? "activated" : "deactivated");
            ResetSelectionOfTaxClass();
        }
        /// <summary>
        /// This method will handle the bulk operation result
        /// </summary>
        /// <param name="bulkOperationResult"></param>

        private async void HandleBulkOperationResult(BulkOperationResultHandler<TaxClassModel> bulkOperationResult, string operation)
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
                messageBuilder.AppendLine($"Default tax class{(defaultCount > 1 ? "es" : "")} can't be {operation}.<br/>");
            }

            if (successCount > 0)
            {
                messageBuilder.AppendLine($"{successCount} tax class{(successCount > 1 ? "es" : "")} {operation} successfully.");
            }

            if (failedCount > 0)
            {
                messageBuilder.AppendLine($"{failedCount} tax class{(failedCount > 1 ? "es" : "")} not {operation}.");
            }
            if (operation == "deactivated")
            {
                messageBuilder.AppendLine(String.Format(Strings.TaxClassDeactivationNote, Strings.TaxClass.ToLower()));
            }

            string message = messageBuilder.ToString().Trim();

            await ShowDialog(Strings.UpdateTaxClass, message, Strings.Ok);
            ResetSelectionOfTaxClass();
        }


        private async Task TaxZoneBulkActivateOrDeactivate(bool status)
        {
            SetLoading();
            await InvokeAsync(StateHasChanged);
            _taxZoneBulkOperationResultHandler.Results.Clear();

            var itemsToUpdate = SelectedTaxZoneFromTable
                .Where(item => item.Active != status)
                .ToList();
            List<TaxZoneModel> taxZoneDetails = new List<TaxZoneModel>();

            foreach (var item in itemsToUpdate)
            {
                var selectedTaxZone = await GetSelectedTaxZoneAsync(item.TaxZoneId);
                if (selectedTaxZone != null)
                {
                    taxZoneDetails.Add(selectedTaxZone);
                }
            }

            var removeItemFromList = new List<TaxZoneModel>();

            foreach (var item in taxZoneDetails)
            {
                if (item.Default)
                {
                    _taxZoneBulkOperationResultHandler.Results.Add(new BulkOperationModel<TaxZoneModel>()
                    {
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = string.Empty,
                        IsDefault = true
                    });
                    continue;
                }
                ResponseWrapper<TaxZoneModel> updateResult = await TerminalData.DataApi.TaxZoneEdit(new TaxZoneCreateUpdateRequest()
                {
                    TaxZoneId = item.TaxZoneId,
                    Priority = item.Priority,
                    CarryOutStatus = item.CarryOutStatus,
                    Locations = item.Locations,
                    TaxRates = item.TaxRates,
                    Active = status,
                    Name = item.Name,
                    Description = item.Description,
                });
                if (updateResult.IsSuccess)
                {
                    item.Active = status;

                    var getTaxZoneFromList = itemsToUpdate.Find(x => x.TaxZoneId == item.TaxZoneId);
                        if (getTaxZoneFromList != null) {
                        getTaxZoneFromList.Active = status;
                    }

                    if (!includeInactiveTaxZone && !status)
                    {
                        removeItemFromList.Add(item);
                    }

                    _taxZoneBulkOperationResultHandler.Results.Add(new BulkOperationModel<TaxZoneModel>()
                    {
                        Item = item,
                        IsSuccess = true,
                        ErrorMessage = string.Empty,
                        IsDefault = false
                    });
                }
                else
                {
                    _taxZoneBulkOperationResultHandler.Results.Add(new BulkOperationModel<TaxZoneModel>()
                    {
                        Item = item,
                        IsSuccess = false,
                        ErrorMessage = updateResult.Error.Message,
                        IsDefault = false
                    });
                }
            }

            if (removeItemFromList.Any())
            {
                var idsToRemove = new HashSet<string>(removeItemFromList.Select(x => x.TaxZoneId));
                TaxZoneList.RemoveAll(x => idsToRemove.Contains(x.TaxZoneId));
                removeItemFromList.Clear();
            }

            SetLoading(false);
            await InvokeAsync(StateHasChanged);

            TaxZoneHandleBulkOperationResult(_taxZoneBulkOperationResultHandler, status ? "activated" : "deactivated");
            ResetSelectionOfTaxZone();
        }
        /// <summary>
        /// This method will handle the bulk operation result
        /// </summary>
        /// <param name="bulkOperationResult"></param>

        private async void TaxZoneHandleBulkOperationResult(BulkOperationResultHandler<TaxZoneModel> bulkOperationResult, string operation)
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
                messageBuilder.AppendLine($"Default tax zon{(defaultCount > 1 ? "es" : "e")} can't be {operation}.<br/>");
            }

            if (successCount > 0)
            {
                messageBuilder.AppendLine($"{successCount} tax zon{(successCount > 1 ? "es" : "e")} {operation} successfully.");
            }

            if (failedCount > 0)
            {
                messageBuilder.AppendLine($"{failedCount} tax zon{(failedCount > 1 ? "es" : "e")} not {operation}.");
            }
            if (operation == "deactivated")
            {
                messageBuilder.AppendLine(String.Format(Strings.TaxClassDeactivationNote, Strings.TaxZone.ToLower()));
            }

            string message = messageBuilder.ToString().Trim();

            await ShowDialog(Strings.UpdateTaxZone, message, Strings.Ok);
            ResetSelectionOfTaxZone();
        }


        /// <summary>
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 2 buttons from the
        /// bottom when any tax class is selected.
        /// </summary>
        private void ResetSelectionOfTaxClass()
        {
            SelectedTaxClassFromTable = new List<TaxClassModel>();
            TaxClassGrid?.SelectedItems?.Clear();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is used to get the display value for CarryOutStatus enum
        /// </summary>
        private string GetCarryOutStatusDisplay(object status)
        {
            // Handles both enum and string values gracefully
            var value = status?.ToString() ?? string.Empty;

            return value switch
            {
                "CarryOut" => Strings.CarryOut,
                "EatIn" => Strings.EatIn,
                "Both" => Strings.Both,
                _ => value
            };
        }

        /// <summary>
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 2 buttons from the
        /// bottom when any tax zone is selected.
        /// </summary>
        private void ResetSelectionOfTaxZone()
        {
            SelectedTaxZoneFromTable = new List<TaxZoneInfoModel>();
            TaxZoneGrid?.SelectedItems?.Clear();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This handles the toggle button change for an item
        /// </summary>
        /// <param name="value"></param>
        /// <param name="item"></param>
        private void OnTaxClassSwitchChanged(bool value, TaxClassModel item)
        {
            ResponseWrapper<TaxClassModel>? updateResult;
            item.Active = value;
            InvokeAsync(StateHasChanged);
            Task.Run(async () =>
            {
                updateResult = await TerminalData.DataApi.TaxClassEdit(new TaxClassModelRequest()
                {
                    TaxClassId = item.TaxClassId,
                    Active = value,
                    Name = item.Name,
                    Description = item.Description,

                });
                if (updateResult.IsSuccess)
                {
                    item.Active = value;

                    string message = value
                            ? string.Format(Strings.ItemActivated, 1, Strings.TaxClass)
                            : string.Format(Strings.ItemDeactivated, 1, Strings.TaxClass) +
                              string.Format(Strings.CategoryDeactivaionNote, Strings.TaxClass.ToLower());

                    _ = ShowDialog(Strings.UpdateTaxClass, message, false, Strings.Ok, null);
                    if (!includeInactiveTaxClass && !value)
                    {
                        TaxClassList.Remove(item);
                    }
                    InvokeAsync(StateHasChanged);
                }
            });
        }

        /// <summary>
        /// This handles the toggle button change for an item
        /// </summary>
        /// <param name="value"></param>
        /// <param name="item"></param>
        private void OnTaxZoneSwitchChanged(bool value, TaxZoneInfoModel item)
        {
            ResponseWrapper<TaxZoneModel>? updateResult;
            item.Active = value;
            InvokeAsync(StateHasChanged);
            Task.Run(async () =>
            {  
                var selectedTaxZone = await GetSelectedTaxZoneAsync(item.TaxZoneId);
                if (selectedTaxZone == null)
                {
                    return;
                }
                updateResult = await TerminalData.DataApi.TaxZoneEdit(new TaxZoneCreateUpdateRequest()
                {
                    TaxZoneId = item.TaxZoneId,
                    Active = value,
                    Name = selectedTaxZone.Name,
                    Description = selectedTaxZone.Description,
                    CarryOutStatus = selectedTaxZone.CarryOutStatus,
                    Default = selectedTaxZone.Default,
                    Locations = selectedTaxZone.Locations,
                    TaxRates = selectedTaxZone.TaxRates,
                    Priority = selectedTaxZone.Priority,
                });
                if (updateResult.IsSuccess)
                {
                    item.Active = value;

                    string message = value
                            ? string.Format(Strings.ItemActivated, 1, Strings.TaxZone)
                            : string.Format(Strings.ItemDeactivated, 1, Strings.TaxZone) +
                              string.Format(Strings.CategoryDeactivaionNote, Strings.TaxZone.ToLower());

                    _ = ShowDialog(Strings.UpdateTaxZone, message, false, Strings.Ok, null);
                    if (!includeInactiveTaxZone && !value)
                    {
                        TaxZoneList.Remove(item);
                    }
                   await InvokeAsync(StateHasChanged);
                }
            });
        }

        /// <summary>
        /// This method is used to get the selected tax zone details
        /// </summary>
        /// <param name="taxZoneId"></param>
        private async Task<TaxZoneModel?> GetSelectedTaxZoneAsync(string taxZoneId)
        {
            var selectedTaxZone = await TerminalData.DataApi.TaxZoneGet(
                new TaxZoneIdRequest { TaxZoneId = taxZoneId });

            if (selectedTaxZone?.IsSuccess == true)
            {
                return selectedTaxZone.Data;
            }

            return null;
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
    }
}

