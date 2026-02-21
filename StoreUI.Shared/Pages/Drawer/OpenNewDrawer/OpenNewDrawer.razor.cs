using System.Collections.Immutable;
using Common.Utility.Comparers.Events;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.Drawer.Denomination;

namespace StoreUI.Pages.Pages.Drawer.OpenNewDrawer;

/// <summary>
/// Component for opening a new drawer, allowing the user to select location, event, and enter till amount.
/// </summary>
public partial class OpenNewDrawer : AuthPageBase
{
    #region Fields

    /// <summary>
    /// Stores the denominations and their entries for the detailed calculator view.
    /// </summary>
    private ImmutableDictionary<Denominations, DenominationEntry> _denominations
        = ImmutableDictionary<Denominations, DenominationEntry>.Empty;

    /// <summary>
    /// Represents the initial till amount used to track changes.
    /// This value is compared with the current <see cref="TillAmount"/> to determine if updates were made.
    /// </summary>
    private const decimal InitialTillAmount = 0.0m;

    private readonly Dictionary<string, List<EventModel>> _eventCache = new();

    private readonly LocationModelComparer _locationModelComparer = new();

    private readonly EventModelComparer _eventModelComparer = new();

    /// <summary>
    /// This param is used to convey the object from other screen in the form of Json format.
    /// </summary>
    [Parameter, SupplyParameterFromQuery(Name = "date")]
    public string OpeningDrawerDate { get; set; } = string.Empty;

    #endregion

    #region Properties

    /// <summary>
    /// The title displayed at the top of the Open New Drawer dialog.
    /// Default is "Open a New Drawer".
    /// </summary>
    [Parameter]
    public string Title { get; set; } = Strings.OpenANewDrawer;

    /// <summary>
    /// The date for which the drawer is being opened. Defaults to the user's current day and timezone.
    /// </summary>
    [Parameter]
    public DateOnly DrawerDate { get; set; } = new(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);

    /// <summary>
    /// Indicates whether the drawer date should be shown in the dialog UI.
    /// </summary>
    [Parameter]
    public bool ShowDrawerDate { get; set; }

    /// <summary>
    /// The current view mode of the calculator. <see cref="CalculatorViewMode"/>
    /// </summary>
    private CalculatorViewMode ViewMode { get; set; } = CalculatorViewMode.Simple;

    /// <summary>
    /// The numeric till amount.
    /// </summary>
    private decimal TillAmount { get; set; }

    /// <summary>
    /// Gets the breakpoint for the drawer action button based on the view mode.
    /// </summary>
    private int DrawerActionButtonSmBreakPoint => ViewMode == CalculatorViewMode.Detailed ? 3 : 6;

    /// <summary>
    /// The current responsive breakpoint for the UI.
    /// </summary>
    private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.Always;

    private LocationModel? _selectedLocation;

    /// <summary>
    /// Gets or sets the selected location for the drawer.
    /// </summary>
    private LocationModel? SelectedLocation
    {
        get => _selectedLocation;
        set
        {
            if (_locationModelComparer.Equals(_selectedLocation, value))
                return;

            _selectedLocation = value;

            ResetEvents();
            _ = GetAvailableEventsAsync();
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
    private EventModel? SelectedEvent
    {
        get => _selectedEvent;
        set
        {
            if (_eventModelComparer.Equals(_selectedEvent, value))
                return;

            _selectedEvent = value;
        }
    }

    /// <summary>
    /// Gets or sets the list of available events.
    /// </summary>
    private List<EventModel> AvailableEvents { get; set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether there is a location error.
    /// </summary>
    private bool HasLocationError { get; set; }

    /// <summary>
    /// Gets the CSS class for the title label.
    /// </summary>
    private string TitleLabelClass =>
        new CssBuilder()
            .AddClass("title-style")
            .AddClass("mt-2")
            .AddClass("xs", CurrentBreakpoint == Breakpoint.Xs)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the simple calculator tab button.
    /// </summary>
    private string SimpleCalculatorTabButtonClass =>
        new CssBuilder()
            .AddClass("calculator-button-style")
            .AddClass("xs", CurrentBreakpoint == Breakpoint.Xs)
            .AddClass("active", ViewMode == CalculatorViewMode.Simple)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the detailed calculator tab button.
    /// </summary>
    private string DetailCalculatorTabButtonClass =>
        new CssBuilder()
            .AddClass("calculator-button-style")
            .AddClass("xs", CurrentBreakpoint == Breakpoint.Xs)
            .AddClass("active", ViewMode == CalculatorViewMode.Detailed)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the calculator tabs.
    /// </summary>
    private string CalculatorTabClass =>
        new CssBuilder()
            .AddClass("calculator-tabs-style")
            .AddClass("xs", CurrentBreakpoint == Breakpoint.Xs)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the filled button.
    /// </summary>
    private string FilledButtonClass =>
        new CssBuilder()
            .AddClass("positive-green-enabled-button")
            .AddClass("xs", CurrentBreakpoint == Breakpoint.Xs)
            .AddClass("ms-1")
            .ToString();

    /// <summary>
    /// Gets the CSS class for the negative filled button.
    /// </summary>
    private string NegativeFilledButtonClass =>
        new CssBuilder()
            .AddClass("negative-gray-enabled-button")
            .AddClass("xs", CurrentBreakpoint == Breakpoint.Xs)
            .AddClass("me-1")
            .ToString();

    #endregion

    #region Commands

    /// <summary>
    /// Toggles the calculator view mode between Simple and Detailed.
    /// Updates dialog width and layout accordingly.
    /// Changing the Calculator view also resets the <see cref="TillAmount"/>
    /// </summary>
    /// <param name="viewMode">The calculator mode to set <see cref="CalculatorViewMode"/>.</param>
    private async Task ToggleCalculatorView(CalculatorViewMode viewMode)
    {
        ViewMode = viewMode;
        Reset();
        await InvokeAsync(StateHasChanged);
    }

    /// <inheritdoc/>
    protected override async Task OnAuthenticatedInitializedAsync()
    {
        if (MainLayout != null)
        {
            MainLayout.AppBarTitle = Strings.Drawer;
        }

        if (!string.IsNullOrEmpty(OpeningDrawerDate))
        {
            if (long.TryParse(OpeningDrawerDate, out var millis))
            {
                ShowDrawerDate = true;
                var dateAndTime = DateTimeOffset.FromUnixTimeMilliseconds(millis).UtcDateTime;
                DrawerDate = DateOnly.FromDateTime(dateAndTime);
                Title = Strings.NewOtherDayDrawer;
            }
        }

        await GetAvailableLocationsAsync();

        OpenDrawerHardware();
    }

    /// <summary>
    /// Cancels the drawer opening process, showing a dialog if there are unsaved changes.
    /// </summary>
    private async Task Cancel()
    {
        if (!TillAmount.Equals(InitialTillAmount))
        {
            await ShowUnsavedChangesDialog();
        }
        else
        {
            await NavigateBack();
        }
    }

    /// <summary>
    /// Handles the location selection change event.
    /// </summary>
    /// <param name="location">The newly selected location.</param>
    private void OnLocationChanged(LocationModel? location)
    {
        SelectedLocation = location;
    }

    /// <summary>
    /// Handles the event selection change event.
    /// </summary>
    /// <param name="events">The newly selected event.</param>
    private void OnEventChanged(EventModel? events)
    {
        SelectedEvent = events;
    }

    #endregion

    /// <summary>
    /// Shows a dialog to confirm discarding unsaved changes.
    /// </summary>
    private async Task ShowUnsavedChangesDialog()
    {
        var parameters = new DialogParameters<StoreGeneralDialog>
        {
            { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
            { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
            { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges },
            { dialog => dialog.Color, Color.Error },
            { dialog => dialog.IsShowNegativeButton, true },
            { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle },
            { dialog => dialog.VariantData, Variant.Text }
        };

        var confirmationDialog = await DialogService!.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        var result = await confirmationDialog.Result;

        if (result is { Canceled: false })
        {
            confirmationDialog.Close();
        }
        else
        {
            await NavigateBack();
        }
    }

    /// <summary>
    /// Opens the drawer for today with the current <see cref="TillAmount"/>.
    /// </summary>
    private async Task OpenDrawer()
    {
        // Permission check
        var tanentNow = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
        var todayDrawer = DrawerDate == DateOnly.FromDateTime(tanentNow);

        var hasOpenPermission = todayDrawer
            ? TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerOpen)
            : TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerOpenOtherDate);

        if (!hasOpenPermission)
        {
            await ShowDialog(title: Strings.PermissionDenied,
                contentText: string.Format(Strings.DoNotHavePermission, "open a new drawer"),
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
            return;
        }

        if (!Validate())
            return;

        await IsBusyFor(async () =>
        {
            var request = new DrawerOpenRequest
            {
                OpenAmount = TillAmount,
                DrawerDate = DrawerDate,
                Cash = _denominations
                    .Where(kvp => kvp.Value.Count > 0)
                    .ToDictionary(
                        kvp => kvp.Key.ToApiString(),
                        kvp => kvp.Value.Count
                    ),
                LocationId = SelectedLocation?.LocationId ?? string.Empty,
                EventId = SelectedEvent?.EventId ?? string.Empty
            };

            var response = await TerminalData.DataApi.DrawerOpen(request);

            if (response.IsError)
            {
                //show dialog
                await ShowDialog(title: Strings.DrawerError,
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);

                return;
            }

            DrawerService?.ApplyServerState(response.Data);
        });

        NavigationManager?.NavigateTo(Routes.NavRoutes.Home, false, true);
    }

    /// <summary>
    /// Opens the hardware drawer.
    /// </summary>
    private void OpenDrawerHardware()
    {
        _ = Task.Run(async () =>
        {
            await Task.Delay(1000);
            DrawerService?.OpenCashDrawerHardware();
        });
    }

    /// <summary>
    /// Validates the current state before opening the drawer.
    /// </summary>
    /// <returns>True if valid, otherwise false.</returns>
    private bool Validate() => !(HasLocationError = SelectedLocation is null);

    /// <summary>
    /// Handles the amount changed event from the simple calculator.
    /// </summary>
    /// <param name="amount">The new amount.</param>
    private void OnSimpleAmountChanged(decimal amount)
    {
        TillAmount = amount;
    }

    /// <summary>
    /// Updates the <see cref="TillAmount"/> and <see cref="_denominations"/>.
    /// </summary>
    /// <param name="cash">The updated cash amount and denominations.</param>
    private void OnDenominationAmountChanged(
        (decimal Amount, IReadOnlyDictionary<Denominations, DenominationEntry> Denominations) cash)
    {
        TillAmount = cash.Amount;
        _denominations = cash.Denominations.ToImmutableDictionary();
    }

    /// <summary>
    /// Resets the calculator state to its initial values.
    /// </summary>
    private void Reset()
    {
        TillAmount = 0;
        _denominations = ImmutableDictionary<Denominations, DenominationEntry>.Empty;
    }

    /// <summary>
    /// Retrieves the available locations asynchronously.
    /// </summary>
    private async Task GetAvailableLocationsAsync()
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

            if (response is { IsError: true })
            {
                await ShowDialog(title: Strings.Error,
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            AvailableLocations = response.Data?.ToList() ?? [];

            // pre-selecting the terminal default location
            var defaultLocationId = TerminalData.DataApi.StoreUser.Terminal.TerminalConfig.DefaultLocationId;
            SelectedLocation = AvailableLocations.FirstOrDefault(l => l.LocationId == defaultLocationId);
        });
    }

    /// <summary>
    /// Retrieves the available events for the selected location asynchronously.
    /// </summary>
    private async Task GetAvailableEventsAsync()
    {
        var locationId = SelectedLocation?.LocationId ?? string.Empty;

        if (string.IsNullOrWhiteSpace(locationId))
            return;

        // Serve from cache if available
        if (_eventCache.TryGetValue(locationId, out var cached) && cached.Count > 0)
        {
            AvailableEvents = cached;
            await InvokeAsync(StateHasChanged);
            return;
        }

        //var tenantTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);

        await IsBusyFor(async () =>
        {
            var request = new EventSearchRequest
            {
                Limit = int.MaxValue,
                LocationId = locationId,
                DateTime = DateTime.UtcNow
            };

            var response = await TerminalData.DataApi.EventSearch(request);

            if (response is { IsError: true })
            {
                await ShowDialog(title: Strings.Error,
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            var events = response.Data?.ToList() ?? [];
            AvailableEvents = events;
            _eventCache[locationId] = events;
        });
    }

    /// <summary>
    /// Resets the selected event and available events list.
    /// </summary>
    private void ResetEvents()
    {
        SelectedEvent = null;
        AvailableEvents = [];
    }

    #region UI Size Handler

    /// <summary>
    /// Handles the breakpoint change event for responsive UI.
    /// </summary>
    /// <param name="breakpoint">The new breakpoint.</param>
    private void OnBreakPointChanged(Breakpoint breakpoint)
    {
        CurrentBreakpoint = breakpoint;
    }

    /// <summary>
    /// Gets the small size for side columns based on the view mode.
    /// </summary>
    private int GetSmSizeForSides()
    {
        return ViewMode != CalculatorViewMode.Detailed ? 2 : 0;
    }

    /// <summary>
    /// Gets the small size for content columns based on the view mode.
    /// </summary>
    private int GetSmSizeForContent()
    {
        return ViewMode != CalculatorViewMode.Detailed ? 8 : 12;
    }

    /// <summary>
    /// Gets the medium size for side columns based on the view mode.
    /// </summary>
    private int GetMdSizeForSides()
    {
        return ViewMode != CalculatorViewMode.Detailed ? 3 : 1;
    }

    /// <summary>
    /// Gets the medium size for content columns based on the view mode.
    /// </summary>
    private int GetMdSizeForContent()
    {
        return ViewMode != CalculatorViewMode.Detailed ? 6 : 10;
    }

    /// <summary>
    /// Gets the large size for side columns based on the view mode.
    /// </summary>
    private int GetLgSizeForSides()
    {
        return ViewMode != CalculatorViewMode.Detailed ? 4 : 2;
    }

    /// <summary>
    /// Gets the large size for content columns based on the view mode.
    /// </summary>
    private int GetLgSizeForContent()
    {
        return ViewMode != CalculatorViewMode.Detailed ? 4 : 8;
    }

    #endregion
}