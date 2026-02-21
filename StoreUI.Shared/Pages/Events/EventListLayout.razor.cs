using Common.Utility.Comparers.Events;
using Common.Utility.Models.Inventory;
using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoresUI.Shared.Controllers.Pagination;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;
using StoreUI.Pages.Services;


namespace StoreUI.Pages.Pages.Events
{
    public partial class EventListLayout : AuthPageBase
    {

        [Inject] IDialogService DialogService { get; set; }

        [Inject] private IPaginationService? PaginationService { get; set; }

        private LocationModelComparer _locationModelComparer = new();

        private PaginationController<EventModel>? _paginator;

        /// <summary>
        /// Gets the collection of event models currently available from the paginator.
        /// </summary>
        private IReadOnlyList<EventModel> Events => _paginator?.CurrentItems ?? [];

        /// <summary>
        /// Gets the total number of pages available in the current pagination state.
        /// </summary>
        private int TotalPages => _paginator?.State.TotalPages ?? 1;

        /// <summary>
        /// Gets the currently selected page index (1-based) in the paginator state.
        /// </summary>
        private int CurrentPage => _paginator?.State.Page ?? 1;

        /// <summary>
        /// Reference to the MudTable for programmatic selection management of events.
        /// </summary>
        private MudTable<EventModel> UserGrid;

        /// <summary>
        /// List of selected events from the table. Cleared after delete or unselecting all.
        /// </summary>
        private List<EventModel> SelectedItemsFromTable = [];

        private List<LocationModel> locationModels = [];

        /// <summary>
        /// List of locations fetched from the API, used for event location filter.
        /// </summary>
        public List<LocationModel> LocationModels
        {
            get => locationModels;
            set => locationModels = value;
        }

        /// <summary>
        /// This is temporary list used to handle bulk operation
        /// </summary>
        // Bulk operation result handler for events
        private BulkOperationResultHandler<EventModel> _eventBulkOperationResultHandler = new();

        /// <summary>
        /// This will trigger refresh on header component when any event is updated
        /// </summary>
        [Inject] protected IWidgetState? WidgetState { get; set; }

        public string GetDateRange(DateTime? startTime, DateTime? endTime)
        {
            var startDate = GetLocalDateTime(startTime);
            var endDate = GetLocalDateTime(endTime);

            if (startDate.HasValue() && endDate.HasValue())
            {
                return $"{startDate} to {endDate}";
            }

            if (startDate.HasValue() && !endDate.HasValue())
            {
                return $"From {startDate}";
            }


            if (!startDate.HasValue() && endDate.HasValue())
            {
                return $"Till {endDate}";
            }

            return Strings.Dash;
        }

        public string GetTimeDuration(TimeOnly? start, TimeOnly? end)
        {
            if (start != null && end != null)
            {
                return $"{start} to {end}";
            }

            if (start != null && end == null)
            {
                return $"From {start}";
            }

            if (start != null && end == null)
            {
                return $"End {end}";
            }

            return Strings.Dash;
        }

        public string GetLocalTime(TimeOnly time)
        {
            DateOnly dateOnly = DateOnly.FromDateTime(DateTime.Now);
            var dateTime = dateOnly.ToDateTime(time);
            return GetLocalDateTime(dateTime, "hh:mm a");
        }

        private string GetLocalDateTime(DateTime? date, string format = "MM/dd/yyyy hh:mm tt")
        {
            if (date != null)
            {
                var localDateAndTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(date);
                return localDateAndTime != null ? localDateAndTime?.ToString(format) : Strings.Dash;
            }
            else
            {
                return string.Empty;
            }
        }

        private LocationModel? selectedLocationModel;

        private async Task OnClickToGetLocation(EventModel eventModel)
        {
            var updatedEvent = await Task.Run(() => TerminalData.DataApi.EventGet(new EventIdRequest()
            {
                EventId = eventModel.EventId
            }));

            if (updatedEvent.IsSuccess && updatedEvent.Data != null)
            {
                eventModel.Locations = updatedEvent.Data.Locations?.CloneDeep() ?? [];
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await ShowDialog("Error", updatedEvent.Error?.Errors?.First().Message ?? Strings.SomethingWentWrong, false, "Ok", null);
            }
        }

        private string[]? GetTags(string? tags)
        {
            if (tags.IsNullOrWhiteSpace())
            {
                return [];
            }
            if (tags.HasValue() && tags.Contains(","))
            {
                return tags.Split(",");
            }

            return new string[] { tags };
        }

        public LocationModel? SelectedLocationModel
        {
            get => selectedLocationModel;
            set
            {
                if (selectedLocationModel != value)
                {
                    selectedLocationModel = value;

                    if (_paginator != null)
                        _ = _paginator.ResetAndReloadAsync();
                }
            }
        }

        private string SearchText = string.Empty;
        // Used to manage loader visibility during event search operations.
        private bool IsShowLoader = true;

        protected override void OnInitialized()
        {
            base.OnInitialized();

            //setup paginator
            _paginator = PaginationService?.Create(FetchAsync);
        }

        /// <summary>
        /// Called when the component is initialized and authenticated. Sets up the page title, loads all event roles, and fetches the event list.
        /// </summary>
        /// <returns></returns>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Settings;
            }

            // Load locations
            await GetLocations();

            // Initial load
            if (_paginator != null)
                await _paginator.LoadAsync();
        }

        /// <summary>
        /// Registers event handlers.
        /// </summary>
        protected override void RegisterEvents()
        {
            base.RegisterEvents();

            if (_paginator != null)
                _paginator.Changed += StateHasChanged;
        }

        /// <summary>
        /// Unsubscribes from registered events.
        /// </summary>
        protected override void UnregisterEvents()
        {
            base.UnregisterEvents();

            if (_paginator != null)
                _paginator.Changed -= StateHasChanged;
        }

        /// <summary>
        /// Fetches the list of locations.
        /// </summary>
        private async Task GetLocations()
        {
            await IsBusyFor(async () =>
            {
                //request
                var request = new LocationTreeRequest()
                {
                    Embed = "detail"
                };

                //response
                var response = await TerminalData.DataApi.LocationTree(request, returnDetail: true);

                LocationModels = response.Data ?? [];
            });
        }

        /// <summary>
        /// Handles changes to the search text for events. Resets pagination and fetches the filtered event list.
        /// </summary>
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
        /// Indicates whether the loader should be shown during event list operations.
        /// </summary>
        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        /// <summary>
        /// Asynchronously retrieves a paginated list of locations based on the specified page request parameters.
        /// </summary>
        /// <param name="req">The page request containing pagination and filtering information for the location search. Must not be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a paginated result of location
        /// models matching the search criteria. If an error occurs, the result will contain an empty list and a total
        /// count of zero.</returns>
        private async Task<PaginatedResult<EventModel>> FetchAsync(PageRequest req)
        {
            return await IsBusyFor(async () =>
            {
                //request
                var request = new EventSearchRequest()
                {
                    ReturnCount = true,
                    Order = 1,
                    Limit = req.Take,
                    Offset = req.Skip,
                    IncludeInactive = true,
                    SearchBy = SearchText,
                    LocationId = selectedLocationModel?.LocationId ?? string.Empty,
                    Embed = "firstLocation"
                };

                //response
                var response = await TerminalData.DataApi.EventSearch(request);

                // error
                if (response.IsError)
                {
                    await ShowDialog(title: Strings.Error,
                        contentText: response.Error?.Message ?? Strings.UnknownError,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);

                    // Graceful empty result
                    return PaginatedResult<EventModel>.Create([], 0, req.PageNumber, req.PageSize);
                }

                var events = response.Data ?? [];

                // Determine total count:
                var total = response.TotalCount > 0
                        ? (response.TotalCount ?? 0)
                        : events.Count;

                return PaginatedResult<EventModel>.Create(events, total, req.PageNumber, req.PageSize);
            });
        }

        /// <summary>
        /// this method is bound with the UI component of the Add Event.
        /// 
        /// On click of Add Event button this method will be called.
        /// This method will pop the dialog to the Event and provide the 
        /// provision to add the new Event.
        /// </summary>
        private async void OnClickOfAddEvent()
        {

            var dialog = await DialogService!.ShowAsync<AddEditEventDialog>(null, AddEditEventDialog.DefaultDialogOptions());

            var result = await dialog.Result;
            if (result is { Canceled: false } && _paginator != null)
            {
                await _paginator.RefreshAsync();
            }
        }

        /// <summary>
        /// Handles the delete action for a single Event. Shows a confirmation dialog and deletes the Event if confirmed.
        /// </summary>
        /// <param name="eventModel">The Event to delete.</param>
        private async void OnClickOfDeleteEvent(EventModel eventModel)
        {
            bool isEventConfirmedForDelete = await ShowDialog
            (
                string.Format(Strings.DeleteDialogTitle, Strings.Event),
                string.Format(Strings.DeleteDialogMsg, Strings.ThisEvent),
                true,
                Strings.Delete,
                Strings.Cancel
            );
            if (isEventConfirmedForDelete)
            {
                await IsBusyFor(async () =>
                {
                    await DeleteEvent(eventModel);
                    WidgetState?.TriggerEvent("HeaderEventInfoRefresh");
                });

            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Opens the dialog to edit an existing Event. Refreshes the Event list after a successful edit.
        /// </summary>
        /// <param name="eventModel">The Event to edit.</param>
        private async void OnClickOfEditEvent(EventModel eventModel)
        {

            var parameters = new DialogParameters<AddEditEventDialog>
            {
                { x => x.Mode, EventMode.Edit },
                {x => x.EventId,eventModel.EventId }
            };

            var dialog = await DialogService!.ShowAsync<AddEditEventDialog>(null, parameters, AddEditEventDialog.DefaultDialogOptions());

            var result = await dialog.Result;
            if (result is { Canceled: false })
            {
                if (_paginator != null)
                    await _paginator.RefreshAsync();

                WidgetState?.TriggerEvent("HeaderEventInfoRefresh");
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Handles the activation/deactivation switch for an Event. Updates the Event's active status and persists the change via API.
        /// </summary>
        /// <param name="active">The new active status.</param>
        /// <param name="eventModel">The Event being updated.</param>
        private async Task OnEventActivationSwitchChange(bool active, EventModel eventModel)
        {
            await IsBusyFor(async () =>
            {
                var eventRequest = new EventIdRequest
                {
                    EventId = eventModel.EventId
                };

                var eventResponse = await TerminalData.DataApi.EventGet(eventRequest);

                if (eventResponse.IsError)
                {
                    await ShowDialog(title: Strings.EventError,
                        contentText: eventResponse.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                var newEventModel = eventResponse.Data ?? new EventModel();
                newEventModel.Active = active;

                var updatedEvent = await TerminalData.DataApi.EventUpdate(new EventModelRequest(newEventModel));
                _eventBulkOperationResultHandler.Results.Clear();

                if (updatedEvent.IsSuccess)
                {
                    eventModel.Active = active;
                    _eventBulkOperationResultHandler.Results.Add(new BulkOperationModel<EventModel>
                    {
                        Item = eventModel,
                        IsSuccess = true,
                        ErrorMessage = string.Empty,
                        IsDefault = false
                    });
                }
                else
                {
                    _eventBulkOperationResultHandler.Results.Add(new BulkOperationModel<EventModel>
                    {
                        Item = eventModel,
                        IsSuccess = false,
                        ErrorMessage = string.Empty,
                        IsDefault = false
                    });
                }

                HandleBulkOperationResult(_eventBulkOperationResultHandler, active ? "activated" : "deactivated");
            });
        }

        private async Task HandleBulkDeleteEvent(EventModel eventModel)
        {
            try
            {
                await Task.Run(async () =>
                  {
                      var deleteModel = new EventDeleteRequest()
                      {
                          EventId = eventModel.EventId,
                      };

                      ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.EventDelete(deleteModel);
                      if (updateResult.IsSuccess)
                      {
                          _eventBulkOperationResultHandler.Results.Add(new BulkOperationModel<EventModel>
                          {
                              Item = eventModel,
                              IsSuccess = true,
                              ErrorMessage = string.Empty,
                              IsDefault = false
                          });
                      }
                      else
                      {
                          _eventBulkOperationResultHandler.Results.Add(new BulkOperationModel<EventModel>
                          {
                              Item = eventModel,
                              IsSuccess = false,
                              ErrorMessage = updateResult.Error.Message,
                              IsDefault = false
                          });
                      }
                  });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        /// <summary>
        /// Removes the specified Event from the Event list and deletes it via API.
        /// </summary>
        /// <param name="eventModel">The Event to delete.</param>
        private async Task DeleteEvent(EventModel eventModel)
        {
            try
            {

                var deleteModel = new EventDeleteRequest
                {
                    EventId = eventModel.EventId,
                };

                var updateResult = await TerminalData.DataApi.EventDelete(deleteModel);

                if (updateResult.IsSuccess)
                {
                    _eventBulkOperationResultHandler.Results.Clear();
                    _eventBulkOperationResultHandler.Results.Add(new BulkOperationModel<EventModel>
                    {
                        Item = eventModel,
                        IsSuccess = true,
                        ErrorMessage = string.Empty,
                        IsDefault = false
                    });

                    HandleBulkOperationResult(_eventBulkOperationResultHandler, "deleted");
                }
                else
                {
                    await ShowDialog("Error", updateResult.Error.Errors.First().Message, false, "Ok", null);
                }

                if (_paginator == null)
                    return;

                var shouldGoToPrevPage =
                        Events.Count <= 1 &&
                        _paginator.State.Page > 1;

                await (shouldGoToPrevPage
                    ? _paginator.GoToAsync(_paginator.State.Page - 1)
                    : _paginator.RefreshAsync());

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        /// <summary>
        /// Updates the list of selected events in the table.
        /// </summary>
        /// <param name="items">The set of selected events.</param>
        private void OnSelectedItemsChanged(HashSet<EventModel> items)
        {
            SelectedItemsFromTable = items.ToList();
        }

        /// <summary>
        /// Handles a page change request.
        /// </summary>
        /// <param name="page">The 1-based index of the page to navigate to.</param>
        private async void PageChanged(int page)
        {
            if (_paginator is null)
                return;

            await _paginator.GoToAsync(page);

        }

        /// <summary>
        /// Checks if any selected events are active or inactive. Used to enable or disable bulk action buttons.
        /// </summary>
        /// <param name="IsSelectedItemAreActive">True to check for active events, false for inactive.</param>
        /// 
        /// <returns></returns>
        private bool CheckForActiveOrInactiveItem(bool IsSelectedItemAreActive)
        {
            return SelectedItemsFromTable.FirstOrDefault(item => item.Active == IsSelectedItemAreActive) != null;
        }

        /// <summary>
        /// Resets the selection of events in the table.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            SelectedItemsFromTable = new List<EventModel>();
            UserGrid.SelectedItems.Clear();
            InvokeAsync(StateHasChanged);
        }


        /// <summary>
        /// Deletes all selected Events after confirmation. Refreshes the Event list and resets selection.
        /// </summary>
        private async void OnClickOfDeleteSelected(EventModel? eventModel)
        {
            if (eventModel != null)
            {
                SelectedItemsFromTable.Add(eventModel);
            }
            bool isDeletingSingleEvent = SelectedItemsFromTable.Count == 1;
            bool isEventConfirmedForDelete = await ShowDialog
            (
                string.Format(Strings.DeleteDialogTitle, isDeletingSingleEvent ? Strings.Event : Strings.Events),
                string.Format(Strings.DeleteDialogMsg, isDeletingSingleEvent ? Strings.ThisEvent : Strings.TheseEvent),
                true,
                Strings.Delete,
                Strings.Cancel
            );
            if (isEventConfirmedForDelete)
            {
                await IsBusyFor(async () =>
                {
                    await InvokeAsync(StateHasChanged);
                    _eventBulkOperationResultHandler.Results.Clear();

                    foreach (var item in SelectedItemsFromTable)
                    {
                        await HandleBulkDeleteEvent(item); //Replace this with the multi delete API call.
                    }

                    HandleBulkOperationResult(_eventBulkOperationResultHandler, "deleted");

                    if (_paginator == null)
                    {
                        ResetSelectionOfItems();
                        return;
                    }

                    var shouldGoToPrevPage =
                        SelectedItemsFromTable.Count == Events.Count &&
                        _paginator.State.Page > 1;

                    await (shouldGoToPrevPage
                        ? _paginator.GoToAsync(_paginator.State.Page - 1)
                        : _paginator.RefreshAsync());

                    ResetSelectionOfItems();
                });
            }
        }

        public async void OnClickOfBulkActivate(bool isActive, EventModel? eventModel)
        {
            if (eventModel != null)
            {
                SelectedItemsFromTable.Add(eventModel);
            }
            await BulkActivateOrDeactivate(isActive);
        }

        /// <summary>
        /// Bulk activates or deactivates selected events and shows the result summary.
        /// </summary>
        private async Task BulkActivateOrDeactivate(bool status)
        {
            SetLoading();
            _eventBulkOperationResultHandler.Results.Clear();

            var itemsToUpdate = SelectedItemsFromTable
                .Where(item => item.Active != status)
                .ToList();

            // Create parallel tasks for each item
            var results = await ThrottleService.RunThrottledAsync(
                itemsToUpdate,
                maxDegreeOfParallelism: 10,
                async item =>
                {
                    // Fetch the event to get associated locations
                    var eventResponse = await TerminalData.DataApi.EventGet(new EventIdRequest
                    {
                        EventId = item.EventId
                    });

                    var eventModel = eventResponse.Data ?? new EventModel();
                    var modifiedEvent = Utilities.Clone(eventModel) ?? new EventModel();
                    modifiedEvent.Active = status;

                    // update the event
                    var updateResult = await TerminalData.DataApi.EventUpdate(new EventModelRequest(modifiedEvent));

                    if (updateResult.IsSuccess)
                    {
                        item.Active = status;
                        return new BulkOperationModel<EventModel>
                        {
                            Item = modifiedEvent,
                            IsSuccess = true,
                            ErrorMessage = string.Empty,
                            IsDefault = false
                        };
                    }

                    return new BulkOperationModel<EventModel>
                    {
                        Item = eventModel,
                        IsSuccess = false,
                        ErrorMessage = updateResult.Error.Message,
                        IsDefault = false
                    };
                });

            _eventBulkOperationResultHandler.Results.AddRange(results);

            SetLoading(false);
            await InvokeAsync(StateHasChanged);
            HandleBulkOperationResult(_eventBulkOperationResultHandler, status ? "activated" : "deactivated");
            ResetSelectionOfItems();
        }

        /// <summary>
        /// Handles the result of bulk operations and shows a summary dialog.
        /// </summary>
        private async void HandleBulkOperationResult(BulkOperationResultHandler<EventModel> bulkOperationResult, string operation)
        {
            var successList = bulkOperationResult.GetSuccessfulItems();
            var failedList = bulkOperationResult.GetFailedItems();
            // var defaultList = bulkOperationResult.GetDefaultItems();

            // Remove default items from failed list
            //var filteredFailedList = failedList.Except(defaultList).ToList();

            int successCount = successList.Count();
            int failedCount = failedList.Count();
            // int defaultCount = defaultList.Count();

            var messageBuilder = new System.Text.StringBuilder();

            /* if (defaultCount > 0)
             {
                 messageBuilder.AppendLine($"Default event{(defaultCount > 1 ? "s" : "")} can't be {operation}.");
             }*/

            if (successCount > 0)
            {
                messageBuilder.AppendLine($"{successCount} event{(successCount > 1 ? "s" : "")} {operation} successfully.");
            }

            if (failedCount > 0)
            {
                messageBuilder.AppendLine($"{failedCount} event{(failedCount > 1 ? "s" : "")} not {operation}.");
            }

            string message = messageBuilder.ToString().Trim();

            await ShowDialog("Update Events", message, false, Strings.Ok, null);
            ResetSelectionOfItems();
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
        public async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton, string positiveBtnText, string? negativeBtnText)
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
}

