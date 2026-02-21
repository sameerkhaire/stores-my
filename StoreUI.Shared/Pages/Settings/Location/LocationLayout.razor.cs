using Common.Utility.Models.Inventory;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Common;
using StoreInterface.Models.Event;
using StoreInterface.Models.Info;
using StoreInterface.Models.Location;
using StoresUI.Shared.Controllers.Pagination;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Services;
using System.Text;

namespace StoreUI.Pages.Pages.Settings.Location
{
    public partial class LocationLayout : AuthPageBase
    {
        #region Internal State

        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }

        [Inject] private IPaginationService? PaginationService { get; set; }

        #endregion

        #region Properties

        private PaginationController<LocationModel>? _paginator;

        /// <summary>
        /// Gets the collection of location models currently available from the paginator.
        /// </summary>
        private IReadOnlyList<LocationModel> Locations => _paginator?.CurrentItems ?? [];

        /// <summary>
        /// Gets the total number of pages available in the current pagination state.
        /// </summary>
        private int TotalPages => _paginator?.State.TotalPages ?? 1;

        /// <summary>
        /// Gets the currently selected page index (1-based) in the paginator state.
        /// </summary>
        private int CurrentPage => _paginator?.State.Page ?? 1;

        /// <summary>
        /// This instance is used in the UI to unselect the item programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudTable<LocationModel> LocationList;

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This item listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private HashSet<LocationModel> SelectedItemsFromTable = [];

        private BulkOperationResultHandler<LocationModel> _bulkOperationResultHandler = new();

        /// <summary>
        /// Gets or sets the selected country for the tenant address.
        /// </summary>
        public CountryModel? SelectedCountry { get; set; }

        /// <summary>
        /// Gets the list of available countries.
        /// </summary>
        public List<CountryModel> Countries { get; set; } = new();

        /// <summary>
        /// Gets or sets the selected state.
        /// </summary>
        public StateModel? SelectedState { get; set; }

        /// <summary>
        /// Gets the list of available state.
        /// </summary>
        public List<StateModel> States { get; set; } = [];

        #endregion

        protected override void OnInitialized()
        {
            base.OnInitialized();

            //setup paginator
            _paginator = PaginationService?.Create(FetchAsync, pageSize: int.MaxValue);
        }

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Inventory;
            }

            // Initial load
            if (_paginator != null)
                await _paginator.LoadAsync();

            await FetchCountryCodes();
        }

        protected override void RegisterEvents()
        {
            base.RegisterEvents();

            if (_paginator != null)
            {
                _paginator.Changed += StateHasChanged;
            }
        }

        protected override void UnregisterEvents()
        {
            base.UnregisterEvents();
            if (_paginator != null)
            {
                _paginator.Changed -= StateHasChanged;
            }
        }

        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;

        /// <summary>
        /// Asynchronously retrieves a paginated list of locations based on the specified page request parameters.
        /// </summary>
        /// <param name="req">The page request containing pagination and filtering information for the location search. Must not be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a paginated result of location
        /// models matching the search criteria. If an error occurs, the result will contain an empty list and a total
        /// count of zero.</returns>
        private async Task<PaginatedResult<LocationModel>> FetchAsync(PageRequest req)
        {
            return await IsBusyFor(async () =>
            {
                //request
                var request = new LocationTreeRequest()
                {
                    Embed = "detail",
                    IncludeInactive = true,
                    ReloadCache = true
                };

                //response
                var response = await TerminalData.DataApi.LocationTree(request, returnDetail: true);

                // error
                if (response.IsError)
                {
                    await ShowDialog(title: Strings.Error,
                        contentText: response.Error?.Message ?? Strings.UnknownError,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);

                    // Graceful empty result
                    return PaginatedResult<LocationModel>.Create([], 0, req.PageNumber, req.PageSize);
                }

                var locations = response.Data ?? [];

                // Determine total count:
                var total = response.TotalCount > 0
                        ? (response.TotalCount ?? 0)
                        : locations.Count;

                return PaginatedResult<LocationModel>.Create(locations, total, req.PageNumber, req.PageSize);
            });
        }

        public async void OnBackClick()
        {
            await JSRuntime.InvokeVoidAsync("history.back");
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
        private void OnSelectedItemsChanged(HashSet<LocationModel> items)
        {
            SelectedItemsFromTable = items;
        }

        /// <summary>
        /// This method is bound with the +Add brand button in the screen.
        /// 
        /// Upon click of the button this will navigate user to the add item screen
        /// to add the items.
        /// </summary>
        private async void OnClickOfAddLocation()
        {
            try
            {
                LocationModelRequest locationModelRequest = await ShowAddItemDataDialog(Strings.AddNewLocation, Strings.EnterLocationName, Strings.EnterDescription, string.Empty, string.Empty, Strings.EnterTags, new());
                if (locationModelRequest != null)
                {
                    await IsBusyFor(async () =>
                    {
                        if (await VerifyNameExist(locationModelRequest.Name))
                        {
                            await ShowNameExistDialog();
                            return;
                        }
                        locationModelRequest.Active = true;
                        ResponseWrapper<LocationModel> addLocationResult = await TerminalData.DataApi.LocationCreate(locationModelRequest);
                        if (addLocationResult != null && addLocationResult.IsSuccess && _paginator != null)
                        {
                            await _paginator.RefreshAsync();
                        }
                        else
                        {
                            await ShowDialog(title: Strings.Error,
                                            contentText: addLocationResult?.Error?.Message ?? Strings.UnknownError,
                                            showNegativeButton: false,
                                            positiveBtnText: Strings.Ok,
                                            negativeBtnText: null);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }

        /// <summary>
        /// Fetches the list of country codes from the API.
        /// </summary>
        private async Task FetchCountryCodes()
        {
            var responseWrapper = await TerminalData.DataApi.CountryGet();
            if (responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                Countries.Clear();
                Countries.AddRange(responseWrapper.Data);
            }
            else
            {
                var errorMessage = responseWrapper?.Error?.Message;
                if (string.IsNullOrEmpty(errorMessage))
                {
                    errorMessage = Strings.UnknownError;
                }
                _ = ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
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
                { dialog => dialog.DialogTitle, $"Duplicate {Strings.Location}" },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, $" {Strings.Location} name already exists"},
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
            var locationSearch = await TerminalData.DataApi.LocationSearch(new LocationSearchRequest()
            {
                SearchBy = $"\"{name}\"",
                IncludeInactive = true
            });
            return locationSearch.Data.Any();
        }

        /// <summary>
        /// Handles changes to the search text, updates the current page, disables loader during search,
        /// and fetches the filtered list of locations.
        /// </summary>
        /// <param name="searchText">The search text entered by the user.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                IsShowLoader = false;
                SearchText = searchText;
                if (_paginator != null)
                    await _paginator.ResetAndReloadAsync();
            }
            finally
            {
                IsShowLoader = true;
            }
        }

        /// <summary>
        /// Shows the Add Location dialog with provided placeholders and tags, returning entered values.
        /// </summary>
        /// <param name="dialogTitle">The title for the dialog window.</param>
        /// <param name="namePlaceHolder">The placeholder text for the name input.</param>
        /// <param name="descPlaceHolder">The placeholder text for the description input.</param>
        /// <param name="newFieldName">The initial value for the name input.</param>
        /// <param name="descriptiontext">The initial value for the description input.</param>
        /// <param name="locationTagsPlaceholder">The placeholder for the location tags input.</param>
        /// <param name="locationTags">The initial list of tags for the location.</param>
        /// <returns>
        /// A <see cref="Tuple{T1,T2,T3}"/> with name, tag list, and description if not canceled; otherwise, <c>null</c>.
        /// </returns>
        private async Task<LocationModelRequest> ShowAddItemDataDialog(
            string dialogTitle,
            string namePlaceHolder,
            string descPlaceHolder,
            string newFieldName,
            string descriptiontext,
            string locationTagsPlaceholder,
            List<string> locationTags,
            AddressModel? address = null,
            string parentLocationId = "")
        {
            try
            {
                var parameters = new DialogParameters<AddLocationDialog>
                {
                    { dialog => dialog.Title, dialogTitle },
                    { dialog => dialog.NamePlaceholder, namePlaceHolder },
                    { dialog => dialog.DescriptionPlaceholder, descPlaceHolder},
                    { dialog => dialog.NameText, newFieldName},
                    { dialog => dialog.DescriptionText, descriptiontext},
                    { dialog => dialog.LocationTagsPlaceholder, locationTagsPlaceholder },
                    { dialog => dialog.LocationTags, locationTags },
                    { dialog => dialog.Address, address ?? new() },
                    { dialog => dialog.Countries, Countries },
                    { dialog => dialog.ParentLocationId, parentLocationId },
                };
                var dialog = await DialogService.ShowAsync<AddLocationDialog>(null, parameters, AddLocationDialog.Options);
                var result = await dialog.Result;
                if (result != null && !result.Canceled)
                {
                    var returnData = result.Data as LocationModelRequest;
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
            return SelectedItemsFromTable.FirstOrDefault(item => item.Active == IsSelectedItemAreActive) != null;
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
            await IsBusyFor(async () =>
            {
                _bulkOperationResultHandler.Results.Clear();

                // Filter the selected items based on the desired status
                var itemsToUpdate = SelectedItemsFromTable
                 .Where(item => item.Active != status)
                 .ToList();

                var results = await ThrottleService.RunThrottledAsync(
                items: itemsToUpdate,
                maxDegreeOfParallelism: 8,
                async item =>
                {
                    //request
                    var request = new LocationModelRequest(item)
                    {
                        Active = status,
                    };

                    //response
                    var response = await TerminalData.DataApi.LocationUpdate(request);

                    return new BulkOperationModel<LocationModel>
                    {
                        Item = item,
                        IsSuccess = response?.IsSuccess ?? false,
                        ErrorMessage = response?.Error?.Message ?? string.Empty,
                        IsDefault = false
                    };
                });

                _bulkOperationResultHandler.Results.AddRange(results);

            });

            await InvokeAsync(StateHasChanged);

            HandleBulkOperationResult(_bulkOperationResultHandler, status ? "activated" : "deactivated");
            ResetSelectionOfItems();
            await Refresh();
        }

        /// <summary>
        /// This method will handle the bulk operation result
        /// </summary>
        /// <param name="bulkOperationResult"></param>
        private async void HandleBulkOperationResult(BulkOperationResultHandler<LocationModel> bulkOperationResult, string operation)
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
                messageBuilder.AppendLine($"Default location{(defaultCount > 1 ? "s" : "")} can't be {operation}.<br/>");
            }

            if (successCount > 0)
            {
                messageBuilder.AppendLine($"{successCount} location{(successCount > 1 ? "s" : "")} {operation} successfully.");
            }

            if (failedCount > 0)
            {
                messageBuilder.AppendLine($"{failedCount} location{(failedCount > 1 ? "s" : "")} not {operation}.");
            }
            string message = messageBuilder.ToString().Trim();

            await ShowDialog(Strings.UpdateLocations, message, Strings.Ok);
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
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 3 buttons from the
        /// bottom when any item is selected.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            SelectedItemsFromTable = [];
            InvokeAsync(StateHasChanged);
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
        private async void OnClickOfEditAction(LocationModel item)
        {

            var locationTags = Utilities.ToStringList(item.Tags);
            LocationModelRequest locationModelRequest = await ShowAddItemDataDialog(
                Strings.EditLocation,
                Strings.EnterLocationName,
                Strings.EnterDescription,
                item.Name,
                item.Description,
                Strings.EnterTags,
                locationTags,
                item.Address,
                item.ParentId);

            await IsBusyFor(async () =>
            {
                if (locationModelRequest != null)
                {
                    if (!item.Name.Equals(locationModelRequest.Name, StringComparison.OrdinalIgnoreCase) && await VerifyNameExist(locationModelRequest.Name))
                    {
                        SetLoading(false);
                        await ShowNameExistDialog();
                        return;
                    }

                    locationModelRequest.LocationId = item.LocationId;
                    locationModelRequest.Active = item.Active;
                    await UpdateLocation(locationModelRequest);
                }
            });
        }

        private async Task OnAddLocationWithParent(LocationModel location)
        {
            try
            {
                var request = await ShowAddItemDataDialog(
                    Strings.AddNewLocation,
                    Strings.EnterLocationName,
                    Strings.EnterDescription,
                    string.Empty,
                    string.Empty,
                    Strings.EnterTags,
                    locationTags: [],
                    parentLocationId: location.LocationId);

                if (request != null)
                {
                    await IsBusyFor(async () =>
                    {
                        if (await VerifyNameExist(request.Name))
                        {
                            await ShowNameExistDialog();
                            return;
                        }

                        request.Active = true;

                        var addLocationResult = await TerminalData.DataApi.LocationCreate(request);
                        if (addLocationResult != null && addLocationResult.IsSuccess)
                        {
                            await Refresh();
                        }
                        else
                        {
                            await ShowDialog(title: Strings.Error,
                                            contentText: addLocationResult?.Error?.Message ?? Strings.UnknownError,
                                            showNegativeButton: false,
                                            positiveBtnText: Strings.Ok,
                                            negativeBtnText: null);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }

        /// <summary>
        /// This method is used to call the update api to update the selected item
        /// </summary>
        /// <param name="data"></param>
        private async Task UpdateLocation(LocationModelRequest data)
        {
            ResponseWrapper<LocationModel> updateResult = await TerminalData.DataApi.LocationUpdate(data);
            if (updateResult.IsSuccess)
            {
                await Refresh();
            }
            else
            {
                await ShowDialog(title: Strings.Error,
                                            contentText: updateResult.Error?.Message ?? Strings.UnknownError,
                                            showNegativeButton: false,
                                            positiveBtnText: Strings.Ok,
                                            negativeBtnText: null);
            }
        }

        /// <summary>
        /// This method is used to update the Active/Deactive state when switch is toggeled
        /// </summary>
        /// <param name="value"></param>
        /// <param name="item"></param>
        private async Task OnSwitchChanged(bool value, LocationModel item)
        {
            await IsBusyFor(async () =>
            {
                ResponseWrapper<LocationModel>? updateResult;

                //request
                var request = new LocationModelRequest(item)
                {
                    Active = value,
                };

                //response
                updateResult = await TerminalData.DataApi.LocationUpdate(request);

                if (updateResult.IsSuccess)
                {
                    //item.Active = updateResult?.Data?.Active ?? false;
                    string message = value
                            ? string.Format(Strings.ItemActivated, 1, Strings.Location)
                            : string.Format(Strings.ItemDeactivated, 1, Strings.Location);

                    _ = ShowDialog(Strings.UpdateLocation, message, false, Strings.Ok, null);

                    await Refresh();
                }
                else
                {
                    await ShowDialog(title: Strings.Error,
                                    contentText: updateResult?.Error?.Message ?? Strings.UnknownError,
                                    showNegativeButton: false,
                                    positiveBtnText: Strings.Ok,
                                    negativeBtnText: null);
                }

                await InvokeAsync(StateHasChanged);
            });
        }

        private async Task Refresh()
        {
            if (_paginator != null)
                await _paginator.RefreshAsync();
        }
    }
}