using Common.Utility.Comparers.Events;
using Common.Utility.Models.Drawer;
using EmbeddedApiInterface.Requests;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Layouts;
using Nextended.Core.Extensions;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Services.Drawer;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout;

public partial class DrawerWidgetComponent : BaseWidgetComponent, IDisposable
{
    #region Fields

    private bool _disposed;

    private readonly LocationModelComparer _locationModelComparer = new();

    private readonly EventModelComparer _eventModelComparer = new();

    /// <summary>
    /// Service for showing dialog.
    /// </summary>
    [Inject]
    protected IDialogService? DialogService { get; set; }

    /// <summary>
    /// Application state service for tracking UI state and events.
    /// </summary>
    [Inject]
    protected IAppState? AppState { get; set; }

    /// <summary>
    /// Service for managing drawer state.
    /// </summary>
    [Inject]
    private IDrawerService? DrawerService { get; set; }

    [Parameter] public NavigationManager? NavManager { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// Holds the current drawer data including its history.
    /// </summary>
    private DrawerModel DrawerData { get; set; } = new();

    /// <summary>
    /// Holds the pre-close response data for the drawer.
    /// </summary>
    private DrawerPreCloseResponse DrawerPreCloseData { get; set; } = new();

    /// <summary>
    /// Indicates if there is an error related to the drawer.
    /// </summary>
    private bool HasDrawerError { get; set; }

    /// <summary>
    /// Stores the error message related to the drawer, if any.
    /// </summary>
    private string DrawerErrorMessage { get; set; } = string.Empty;

    /// <summary>
    /// Gets the status text for the drawer (Open/Close).
    /// </summary>
    private string DrawerStatusText =>
        DrawerData.Open ? Strings.Close : Strings.Open;

    [CascadingParameter] protected MainLayout? MainLayout { get; set; }

    /// <summary>
    /// Gets the formatted location text.
    /// </summary>
    private string LocationText =>
        !HasLocationSelection ? Strings.SelectLocation : $"Location: {SelectedLocation?.Name}";

    /// <summary>
    /// Gets the formatted event text.
    /// </summary>
    private string EventText =>
        HasEventSelection
            ? $"Event: {SelectedEvent?.Name}"
            : !HasEvents
                ? Strings.NoEvents
                : Strings.SelectEvent;

    /// <summary>
    /// Indicates whether an event is currently selected.
    /// </summary>
    private bool HasEventSelection => SelectedEvent is not null;

    /// <summary>
    /// Indicates whether there are any available events.
    /// </summary>
    private bool HasEvents => !AvailableEvents.IsEmpty();

    /// <summary>
    /// Indicates whether a location is currently selected.
    /// </summary>
    private bool HasLocationSelection => SelectedLocation is not null;

    private bool ShowLocationEvent => !string.IsNullOrWhiteSpace(DrawerData.LocationId);

    private LocationModel? _selectedLocation;

    /// <summary>
    /// Gets or sets the selected location for the drawer.
    /// </summary>
    /// <remarks>
    /// Resets the <see cref="SelectedEvent"/> and fetch the available events for the <see cref="SelectedLocation"/>.
    /// </remarks>
    private LocationModel? SelectedLocation
    {
        get => _selectedLocation;
        set
        {
            if (_locationModelComparer.Equals(_selectedLocation, value))
                return;

            _selectedLocation = value;

            _ = GetAvailableEventsAsync();
            ResetEvents();
        }
    }

    /// <summary>
    /// Gets or sets the list of available locations.
    /// </summary>
    private List<LocationModel> AvailableLocations { get; set; } = [];

    private EventModel? _selectedEvent;

    /// <summary>
    /// Gets or sets the selected event for the drawer.
    /// </summary>
    /// <remarks>
    /// Invokes <see cref="UpdateDrawerAsync"/> with the selected event if it differs from the current selection.
    /// </remarks>
    private EventModel? SelectedEvent
    {
        get => _selectedEvent;
        set
        {
            if (_eventModelComparer.Equals(_selectedEvent, value))
                return;

            _selectedEvent = value;

            if (DrawerData.EventId != _selectedEvent?.EventId)
                _ = UpdateDrawerAsync();
        }
    }

    /// <summary>
    /// Gets or sets the list of available events.
    /// </summary>
    private List<EventModel> AvailableEvents { get; set; } = [];

    private string LocationTextClass =>
        new CssBuilder("drawer-widget-location-event-text")
            .AddClass("placeholder", !HasLocationSelection)
            .ToString();

    private string EventTextClass =>
        new CssBuilder("drawer-widget-location-event-text")
            .AddClass("placeholder", !HasEventSelection)
            .ToString();

    /// <summary>
    /// Gets a value indicating whether the cash drawer is currently connected and available for use.
    /// </summary>
    public bool IsCashDrawerConnected => DrawerService?.IsCashDrawerConnected == true;

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();
        RegisterEvents();
    }

    protected override async Task OnInitializedAsync()
    {
        await GetDrawer();
    }

    /// <summary>
    /// Registers event handlers for widget.
    /// </summary>
    private void RegisterEvents()
    {
        WidgetState?.RegisterEvent("CartRefresh", OnCartRefreshed);

        if (DrawerService != null)
        {
            DrawerService.DrawerStateChanged += OnDrawerChanged;
            DrawerService.PrinterStateChanged += OnPrinterStateChanged;
        }
    }

    private void OnDrawerChanged(DrawerStateChangeArgs args)
    {
        if (args.IsOpen)
            _ = GetDrawer();
    }

    /// <summary>
    /// Event handler for cart refresh events.
    /// Reloads the drawer data.
    /// </summary>
    private async Task OnCartRefreshed()
    {
        await GetDrawer();
    }

    /// <summary>
    /// Loads the current drawer data and its pre-close state from the API.
    /// Handles errors and updates UI state accordingly.
    /// </summary>
    private async Task GetDrawer()
    {
        try
        {
            IsLoading = true;

            var openDrawerRequest = new StandardRequest
            {
                Embed = "history"
            };

            var response = await TerminalData.DataApi.DrawerGetCurrentOpen(req: openDrawerRequest);

            //showing the dialog if error is other than not found
            if (response.IsError)
            {
                HasDrawerError = response.IsError;
                DrawerErrorMessage = response.Error?.Message ?? string.Empty;
                return;
            }

            DrawerData = response.Data?.LastOrDefault() ?? new DrawerModel();

            //Pre Close Drawer
            var drawerIdRequest = new DrawerIdRequest
            {
                DrawerId = DrawerData.DrawerId
            };

            var preCloseResponse = await TerminalData.DataApi.DrawerPreClose(drawerIdRequest);

            if (preCloseResponse.IsError)
            {
                HasDrawerError = response.IsError;
                DrawerErrorMessage = response.Error?.Message ?? string.Empty;
                return;
            }

            DrawerPreCloseData = preCloseResponse.Data ?? new DrawerPreCloseResponse();

            await LoadDrawerRelatedDataAsync();

            await InvokeAsync(StateHasChanged);
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Loads all data related to the drawer location and events
    /// </summary>
    private async Task LoadDrawerRelatedDataAsync()
    {
        // If location is not set for the drawer do nothing.
        if (!ShowLocationEvent)
            return;

        // If the drawer has a location ID but no selected location, fetch the selected location.
        if (SelectedLocation is null)
            await FetchSelectedLocationAsync(DrawerData.LocationId);

        // If the drawer has a location and the selected location is set, fetch available events.
        else
            await GetAvailableEventsAsync();
    }

    /// <summary>
    /// Close the Drawer.
    /// </summary>
    private void CloseDrawer()
    {
        NavManager?.NavigateTo(Routes.Drawers.CloseDrawer);
    }

    /// <summary>
    /// Reopens the drawer if allowed.
    /// </summary>
    private async Task ReOpenDrawer()
    {
        if (!DrawerData.CanReOpen())
            return;

        IsLoading = true;

        var request = new DrawerIdRequest
        {
            DrawerId = DrawerData.DrawerId
        };

        var reOpenResponse = await TerminalData.DataApi.DrawerReOpen(request);

        if (reOpenResponse.IsError)
        {
            IsLoading = false;
            return;
        }

        DrawerService?.ApplyServerState(reOpenResponse.Data);
        IsLoading = false;
    }

    #region Commands

    /// <summary>
    /// Handles the main drawer action (close or reopen) based on the current drawer state.
    /// </summary>
    private async Task OnDrawerAction()
    {
        if (DrawerData.CanClose())
        {
            CloseDrawer();
        }
        else if (DrawerData.CanReOpen())
        {
            await ReOpenDrawer();
        }
    }

    /// <summary>
    /// Refreshes the drawer data.
    /// </summary>
    private async Task OnRefresh()
    {
        await GetDrawer();
    }

    private void OnLocationSelection(LocationModel location)
    {
        SelectedLocation = location;
    }

    private void OnEventSelection(EventModel events)
    {
        SelectedEvent = events;
        //WidgetState?.TriggerEvent("HeaderEventInfoRefresh");
    }

    #endregion

    private async Task FetchSelectedLocationAsync(string locationId)
    {
        try
        {
            IsLoading = true;

            var request = new LocationIdRequest
            {
                LocationId = locationId
            };

            var response = await TerminalData.DataApi.LocationGet(request);

            if (response.IsError)
            {
                HasDrawerError = response.IsError;
                DrawerErrorMessage = response.Error?.Message ?? string.Empty;
                return;
            }

            SelectedLocation = response.Data;
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Retrieves the available locations asynchronously.
    /// </summary>
    private async Task GetAvailableLocationsAsync()
    {
        try
        {
            IsLoading = true;
            var request = new LocationSearchRequest
            {
                Limit = int.MaxValue,
            };

            var response = await TerminalData.DataApi.LocationSearch(request);

            if (response is { IsError: true })
            {
                HasDrawerError = response.IsError;
                DrawerErrorMessage = response.Error?.Message ?? string.Empty;
                return;
            }

            AvailableLocations = response.Data?.ToList() ?? [];
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Retrieves the available events for the <see cref="SelectedLocation"/> asynchronously.
    /// </summary>
    /// <remarks>
    /// If the <see cref="SelectedLocation"/> is not set or empty, this method does nothing.
    /// </remarks>
    private async Task GetAvailableEventsAsync()
    {
        var locationId = SelectedLocation?.LocationId ?? string.Empty;

        if (string.IsNullOrWhiteSpace(locationId))
            return;

        try
        {
            IsLoading = true;
            var request = new EventSearchRequest
            {
                Limit = int.MaxValue,
                LocationId = locationId,
                DateTime = DateTime.UtcNow
            };

            var response = await TerminalData.DataApi.EventSearch(request);

            if (response is { IsError: true })
            {
                HasDrawerError = response.IsError;
                DrawerErrorMessage = response.Error?.Message ?? string.Empty;
                return;
            }

            var events = response.Data?.ToList() ?? [];
            AvailableEvents = events;

            await PreselectEventFromDrawer();
            await InvokeAsync(StateHasChanged);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task EnsureDrawerEventPresentAsync()
    {
        var drawerEventId = DrawerData.EventId;
        if (string.IsNullOrWhiteSpace(drawerEventId))
        {
            SelectedEvent = null;
            return;
        }

        var getRes = await TerminalData.DataApi.EventGet(new EventIdRequest { EventId = drawerEventId });
        if (getRes.IsError || getRes.Data == null)
            return;

        SelectedEvent = getRes.Data;
    }

    /// <summary>
    /// Preselects the event from the drawer data if it matches any available events.
    /// </summary>
    private async Task PreselectEventFromDrawer()
    {
        var currentEventId = DrawerData.EventId;
        if (string.IsNullOrWhiteSpace(currentEventId))
        {
            SelectedEvent = null;
            return;
        }

        var match = AvailableEvents.FirstOrDefault(e => e.EventId == currentEventId);
        if (match is not null)
            SelectedEvent = match;
        else
            await EnsureDrawerEventPresentAsync();
    }

    private async Task UpdateDrawerAsync()
    {
        try
        {
            IsLoading = true;
            var request = new DrawerUpdateLocationRequest
            {
                EventId = SelectedEvent?.EventId ?? string.Empty
            };

            var response = await TerminalData.DataApi.DrawerUpdateCurrent(request);

            if (response.IsError)
            {
                HasDrawerError = response.IsError;
                DrawerErrorMessage = response.Error?.Message ?? string.Empty;
                return;
            }

            if (response.Data is not null)
            {
                DrawerData = response.Data;
                DrawerService?.ApplyServerState(response.Data);
                await InvokeAsync(StateHasChanged);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Opens the hardware drawer.
    /// </summary>
    private void OpenDrawerHardware() => DrawerService?.OpenCashDrawerHardware();

    /// <summary>
    /// Resets the selected event and available events list.
    /// </summary>
    private void ResetEvents()
    {
        SelectedEvent = null;
        AvailableEvents = [];
    }

    private void OnPrinterStateChanged(object? sender, PrinterStateEventArgs e) => InvokeAsync(StateHasChanged);

    /// <summary>
    /// Unregisters event handlers for widget.
    /// </summary>
    private void UnregisterEvents()
    {
        WidgetState?.UnregisterEvent("CartRefresh", OnCartRefreshed);

        if (DrawerService != null)
        {
            DrawerService.PrinterStateChanged -= OnPrinterStateChanged;
            DrawerService.DrawerStateChanged -= OnDrawerChanged;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        UnregisterEvents();
    }
}