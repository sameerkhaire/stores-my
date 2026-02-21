using Common.Utility.Comparers.Events;
using Common.Utility.Utils.Busy;
using EmbeddedApiInterface.Validators;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.Events;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.Events;

/// <summary>
/// Specifies the mode of the event dialog.
/// </summary>
public enum EventMode
{
    /// <summary>
    /// Add a new event.
    /// </summary>
    Add,

    /// <summary>
    /// Edit an existing event.
    /// </summary>
    Edit
}

/// <summary>
/// Dialog component for adding or editing an event.
/// </summary>
public partial class AddEditEventDialog : ComponentBase
{
    #region Fields

    /// <summary>
    /// Injected BusyState service used to coordinate and track busy/loading state for the component.
    /// </summary>
    [Inject]
    private BusyState? BusyState { get; set; }

    /// <summary>
    /// The dialog service for displaying dialogs.
    /// </summary>
    [Inject]
    public IDialogService? DialogService { get; set; }

    /// <summary>
    /// The dialog service for displaying dialogs.
    /// </summary>
    [Inject]
    public IEventExpiryMonitor? DrawerEventExpiryMonitor { get; set; }

    /// <summary>
    /// Validator for the event model.
    /// </summary>
    private readonly EventModelValidator _eventModelValidator = new();

    /// <summary>
    /// Comparer for event models to check for equality.
    /// </summary>
    private readonly EventModelComparer _eventModelComparer = new();

    /// <summary>
    /// Stores the initial state of the event for change tracking.
    /// </summary>
    private EventModel _initialEvent = new();

    /// <summary>
    /// Stores the current editable state of the event.
    /// </summary>
    private EventModel _editEvent = new();

    #endregion

    #region Properties

    private LocationModelComparer _locationModelComparer = new();

    /// <summary>
    /// The MudDialog instance for dialog control.
    /// </summary>
    [CascadingParameter]
    public MudDialogInstance? MudDialog { get; set; }

    /// <summary>
    /// The mode of the dialog.
    /// </summary>
    [Parameter]
    public EventMode Mode { get; set; } = EventMode.Add;

    /// <summary>
    /// The event Id to edit.
    /// </summary>
    /// <remarks>
    /// This parameter is only used when the <see cref="Mode"/> is set to <see cref="EventMode.Edit"/>.
    /// </remarks>

    [Parameter]
    public string? EventId { get; set; }

    /// <summary>
    /// The selected tags for the event.
    /// </summary>
    private List<string> SelectedTags
    {
        get
        {
            return string.IsNullOrWhiteSpace(_editEvent.Tags)
                ? []
                : _editEvent.Tags.Split(',').Select(tag => tag.Trim()).ToList();
        }
        set
        {
            if (_editEvent.Tags.Split(',').Select(tag => tag.Trim()).SequenceEqual(value))
                return;

            _editEvent.Tags = string.Join(',', value);
            _ = InvokeAsync(StateHasChanged);
        }
    }

    // Time pickers (user-local)
    private TimeSpan? _eventStartTime;
    private TimeSpan? _eventEndTime;

    // UI errors
    private string? EventStartTimeErrorText;
    private string? EventEndTimeErrorText;

    private bool HasEventStartTimeError => !string.IsNullOrWhiteSpace(EventStartTimeErrorText);

    private bool HasEventEndTimeError => !string.IsNullOrWhiteSpace(EventEndTimeErrorText);

    private void ClearTimeErrors()
    {
        EventStartTimeErrorText = null;
        EventEndTimeErrorText = null;
    }

    private static DateTime Combine(DateTime date, TimeSpan time) => date.Date + time;

    /// <summary>
    /// Handles changes to the event start time selected in the time picker.
    /// Updates the backing <c>_startTime</c> (user-local), performs inline validation,
    /// and triggers a UI refresh.
    /// </summary>
    /// <param name="t">
    /// The newly selected time-of-day; <c>null</c> when the time is cleared.
    /// </param>
    /// <remarks>
    /// Validation rules:
    /// <list type="bullet">
    ///   <item>
    ///     <description>
    /// If a start time is selected while <c>_editEvent.StartDate</c> is not set,
    /// sets <c>StartDateErrorText</c> to <see cref="Strings.EventStartDateRequiredWhenTimeSelected"/>.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <description>Clears <c>StartTimeErrorText</c> when time changes.</description>
    ///   </item>
    /// </list>
    /// Note: This method does not convert to UTC; conversion happens during save.
    /// </remarks>
    /// <returns>A completed task.</returns>
    private Task OnEventStartHoursChanged(TimeSpan? t)
    {
        _eventStartTime = t;

        // If time chosen but date not chosen -> error on date
        if (_eventStartTime.HasValue && !_editEvent.StartDate.HasValue)
            StartDateErrorText = Strings.EventStartDateRequiredWhenTimeSelected;
        else
            StartDateErrorText = string.Empty;

        // clear time error if any
        EventStartTimeErrorText = null;

        _ = InvokeAsync(StateHasChanged);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Handles changes to the event end time selected in the time picker.
    /// Updates the backing <c>_endTime</c> (user-local), performs inline validation,
    /// and triggers a UI refresh.
    /// </summary>
    /// <param name="t">
    /// The newly selected time-of-day; <c>null</c> when the time is cleared.
    /// </param>
    /// <remarks>
    /// Validation rules:
    /// <list type="bullet">
    ///   <item>
    ///     <description>
    /// If an end time is selected while <c>_editEvent.EndDate</c> is not set,
    /// sets <c>EndDateErrorText</c> to <see cref="Strings.EventEndDateRequiredWhenTimeSelected"/>.
    ///     </description>
    ///     </item>
    ///   <item>
    ///     <description>Clears <c>EndTimeErrorText</c> whenever the time changes.</description>
    ///   </item>
    /// </list>
    /// Note: No UTC conversion here; conversion happens during save.
    /// </remarks>
    /// <returns>A completed task.</returns>
    private Task OnEventEndHoursChanged(TimeSpan? t)
    {
        _eventEndTime = t;

        if (_eventEndTime.HasValue && !_editEvent.EndDate.HasValue)
            EndDateErrorText = Strings.EventEndDateRequiredWhenTimeSelected;
        else
            EndDateErrorText = string.Empty;

        EventEndTimeErrorText = null;

        _ = InvokeAsync(StateHasChanged);
        return Task.CompletedTask;
    }

    /// <summary>
    /// The selected locations for the event.
    /// </summary>
    private IReadOnlyCollection<LocationModel> SelectedLocations
    {
        get => _editEvent.Locations ?? [];
        set
        {
            _editEvent.Locations = value.ToList();
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// The list of available locations.
    /// </summary>
    private List<LocationModel> AvailableLocations { get; set; } = [];

    /// <summary>
    /// Gets the title of the dialog based on the mode.
    /// </summary>
    private string Title => Mode switch
    {
        EventMode.Add => Strings.AddNewEvent,
        EventMode.Edit => Strings.EditEvent,
        _ => "Event"
    };

    /// <summary>
    /// Gets or sets a value indicating whether the dialog is loading.
    /// </summary>
    private bool IsLoading => BusyState?.IsBusy ?? false;

    /// <summary>
    /// The error text for the event name.
    /// </summary>
    private string NameErrorText { get; set; } = string.Empty;

    private bool HasNameError => !string.IsNullOrWhiteSpace(NameErrorText);

    /// <summary>
    /// The error text for the end date.
    /// </summary>
    private string EndDateErrorText { get; set; } = string.Empty;

    private bool HasEndDateError => !string.IsNullOrWhiteSpace(EndDateErrorText);

    private string StartDateErrorText { get; set; } = string.Empty;

    private bool HasStartDateError => !string.IsNullOrWhiteSpace(StartDateErrorText);

    /// <summary>
    /// The error text for the end time.
    /// </summary>
    private string EndTimeErrorText { get; set; } = string.Empty;

    private bool HasEndTimeError => !string.IsNullOrWhiteSpace(EndTimeErrorText);

    private string StartTimeErrorText { get; set; } = string.Empty;

    private bool HasStartTimeError => !string.IsNullOrWhiteSpace(StartTimeErrorText);

    private string _tagErrorText = string.Empty;

    private string TagErrorText
    {
        get => _tagErrorText;
        set
        {
            if (_tagErrorText == value)
                return;

            _tagErrorText = value;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    //Locations

    private bool HasAllLocationPermission => TerminalData.DataApi.StoreUser.HasAllLocations;

    private bool IsLocationSelectionRequired => !HasAllLocationPermission;

    private string LocationLabelClass =>
        new CssBuilder("event-dialog-label")
        .AddClass("required", IsLocationSelectionRequired)
        .ToString();

    private string LocationErrorText { get; set; } = string.Empty;

    private bool HasLocationError => !string.IsNullOrWhiteSpace(LocationErrorText);

    private string LocationPlaceholder =>
        SelectedLocations.IsNullOrEmpty() ? Strings.AllLocations : Strings.SelectLocations;

    #endregion

    /// <summary>
    /// Loads an existing event for editing and initializes the dialog state.
    /// </summary>
    /// <remarks>
    /// Runs only when <see cref="Mode"/> is <see cref="EventMode.Edit"/> and <see cref="EventId"/> is not null/empty.
    /// Workflow:
    /// <list type="number">
    ///   <item>
    ///     <description>Fetches the event via <c>TerminalData.DataApi.EventGet</c> using <see cref="EventId"/>.</description>
    ///   </item>
    ///   <item>
    ///     <description>Converts <c>StartDate</c> and <c>EndDate</c> from UTC to user time using
    ///     <c>TerminalData.DataApi.StoreUser.TimeUtcToUser</c> for correct local display.</description>
    ///   </item>
    ///   <item>
    ///     <description>Assigns the converted model to <see cref="_editEvent"/> and <see cref="_initialEvent"/>.</description>
    ///   </item>
    ///   <item>
    ///     <description>Seeds the time pickers by setting <see cref="_startTime"/> and <see cref="_endTime"/> from the converted
    ///     <c>StartDate</c>/<c>EndDate</c> <c>TimeOfDay</c>.</description>
    ///   </item>
    ///   <item>
    ///     <description>Initializes related UI state (e.g., <see cref="SelectedTags"/>, <see cref="SelectedLocations"/>), then calls
    ///     <see cref="StateHasChanged"/>.</description>
    ///   </item>
    ///   <item>
    ///     <description>On failure, shows an error via <see cref="ShowDialog"/>. Always toggles <see cref="IsLoading"/> appropriately.</description>
    ///   </item>
    /// </list>
    /// </remarks>
    /// <returns>A task that represents the asynchronous load operation.</returns>
    private async Task GetEvent()
    {
        if (Mode != EventMode.Edit || EventId.IsNullOrWhiteSpace()) return;

        await BusyExtension.IsBusyFor(BusyState, async () =>
        {
            var eventResponse = await TerminalData.DataApi.EventGet(new EventIdRequest { EventId = EventId });

            if (eventResponse is { IsSuccess: true, Data: not null })
            {
                var cloned = eventResponse.Data;

                // UTC -> user local for display
                cloned.StartDate = TerminalData.DataApi.StoreUser.TimeUtcToUser(cloned.StartDate);
                cloned.EndDate = TerminalData.DataApi.StoreUser.TimeUtcToUser(cloned.EndDate);

                _editEvent = cloned;
                _initialEvent = cloned;

                // Seed time pickers from loaded datetimes
                _eventStartTime = _editEvent.StartDate?.TimeOfDay;
                _eventEndTime = _editEvent.EndDate?.TimeOfDay;

                if (!string.IsNullOrWhiteSpace(_editEvent.Tags))
                    SelectedTags = [.. _editEvent.Tags.Split(',')];


                // Create lookup for quick access
                var availableLocationMap = AvailableLocations
                    .ToDictionary(x => x.LocationId);

                // Resolve selected locations
                SelectedLocations = (_editEvent.Locations ?? [])
                    .Select(eventLoc =>
                        availableLocationMap.TryGetValue(eventLoc.LocationId, out var location)
                            ? location
                            : new LocationModel
                            {
                                LocationId = eventLoc.LocationId,
                                Name = eventLoc.Name
                            })
                    .ToList();

                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await ShowDialog("Error", eventResponse.Error?.Errors?.First().Message ?? Strings.SomethingWentWrong,
                    false, "Ok", null);
            }
        });
    }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await GetAvailableLocationsAsync();
        await GetEvent();
        await InvokeAsync(StateHasChanged);
    }

    #region Commands

    /// <summary>
    /// Handles the save event action.
    /// </summary>
    private async Task OnSaveEvent()
    {
        if (Validate())
            await SaveEventAsync();
    }

    /// <summary>
    /// Handles the cancel action.
    /// </summary>
    /// <remarks>
    /// Checks if the event has unsaved changes.
    /// If there are unsaved changes, it prompts the user with a dialog to confirm cancellation.
    /// </remarks>
    private async Task Cancel()
    {
        if (!_eventModelComparer.Equals(_editEvent, _initialEvent))
            await ShowUnsavedChangesDialog();
        else
            MudDialog!.Cancel();
    }

    /// <summary>
    /// Handles changes to the end time.
    /// </summary>
    /// <param name="endTime">The new end time.</param>
    private async Task OnEndHoursChanged(TimeSpan? endTime)
    {
        if (endTime != null)
            _editEvent.EndTime = TimeOnly.FromTimeSpan(endTime.Value);
        else
            _editEvent.EndTime = null;

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles changes to the start time.
    /// </summary>
    /// <param name="startTime">The new start time.</param>
    private async Task OnStartHoursChanged(TimeSpan? startTime)
    {
        if (startTime != null)
        {
            _editEvent.StartTime = TimeOnly.FromTimeSpan(startTime.Value);

            // Ensure that EndTime is set if it is not already set
            _editEvent.EndTime ??= _editEvent.StartTime.Value.AddHours(1);
        }
        else
            _editEvent.StartTime = null;

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles changes to the end date.
    /// </summary>
    /// <param name="endDate">The new end date.</param>
    private async Task OnEndDateChanged(DateTime? endDate)
    {
        _editEvent.EndDate = endDate;

        if (!endDate.HasValue && _eventEndTime.HasValue)
            EndDateErrorText = Strings.EventEndDateRequiredWhenTimeSelected;
        else
            EndDateErrorText = string.Empty;

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles changes to the start date.
    /// </summary>
    /// <param name="startDate">The new start date.</param>
    private async Task OnStartDateChanged(DateTime? startDate)
    {
        _editEvent.StartDate = startDate;

        // If date cleared but time exists -> error; otherwise clear
        if (!startDate.HasValue && _eventStartTime.HasValue)
            StartDateErrorText = Strings.EventStartDateRequiredWhenTimeSelected;
        else
            StartDateErrorText = string.Empty;

        // Keep your existing behavior
        _editEvent.EndDate ??= startDate?.AddDays(1);

        await InvokeAsync(StateHasChanged);
    }

    private bool OnTagValidation(string tag)
    {
        var isValid = BuiltInValidators.IsValidTag(tag);

        TagErrorText = !isValid ? Strings.EnterValidTagMessage : string.Empty;

        return isValid;
    }

    #endregion

    /// <summary>
    /// Saves the event based on the <see cref="Mode"/>.
    /// </summary>
    /// <remarks>
    /// This method checks if an event with the same name already exists.
    /// </remarks>
    private async Task SaveEventAsync()
    {
        await BusyExtension.IsBusyFor(BusyState, async () =>
        {
            // If a time is selected but its date is missing, show date errors and block save.
            var hasBlockingDateError = false;

            if (_eventStartTime.HasValue && !_editEvent.StartDate.HasValue)
            {
                StartDateErrorText = Strings.EventStartDateRequiredWhenTimeSelected;
                hasBlockingDateError = true;
            }

            if (_eventEndTime.HasValue && !_editEvent.EndDate.HasValue)
            {
                EndDateErrorText = Strings.EventEndDateRequiredWhenTimeSelected;
                hasBlockingDateError = true;
            }

            if (_editEvent.StartDate?.Date == _editEvent.EndDate?.Date && _eventEndTime <= _eventStartTime)
            {
                EventEndTimeErrorText = Strings.EventEndTimeMustAfter;
                hasBlockingDateError = true;
            }

            if (hasBlockingDateError)
            {
                await InvokeAsync(StateHasChanged);
                return;
            }

            EventStartTimeErrorText = null;
            EventEndTimeErrorText = null;

            var startDate = _editEvent.StartDate;
            var endDate = _editEvent.EndDate;

            // Times are mandatory iff both dates are selected (per requirement)
            if (startDate.HasValue && endDate.HasValue)
            {
                if (!_eventStartTime.HasValue)
                {
                    var errorText = string.Format(Strings.PleaseSelect, string.Format(Strings.SelectAsBothDatesAreSelected, Strings.StartTime));
                    EventStartTimeErrorText = errorText;
                }

                if (!_eventEndTime.HasValue)
                {
                    var errorText = string.Format(Strings.PleaseSelect, string.Format(Strings.SelectAsBothDatesAreSelected, Strings.EndTime));
                    EventEndTimeErrorText = errorText;
                }

                if (!string.IsNullOrWhiteSpace(EventStartTimeErrorText) ||
                    !string.IsNullOrWhiteSpace(EventEndTimeErrorText))
                {
                    await InvokeAsync(StateHasChanged);
                    return;
                }
            }

            static DateTime? Combine(DateTime? d, TimeSpan? t)
                => d.HasValue
                    ? d.Value.Date + new TimeSpan((t?.Hours ?? 0), (t?.Minutes ?? 0), 0)
                    : (DateTime?)null;


            var userStart = (startDate.HasValue && _eventStartTime.HasValue)
                ? Combine(startDate, _eventStartTime)
                : startDate;
            var userEnd = (endDate.HasValue && _eventEndTime.HasValue) ? Combine(endDate, _eventEndTime) : endDate;

            if (userStart.HasValue && userEnd.HasValue && userEnd.Value < userStart.Value)
            {
                EventEndTimeErrorText = Strings.EndDateAfterStartDateErrorMessage;
                await InvokeAsync(StateHasChanged);
                return;
            }

            DateTime? ToUtc(DateTime? userDt)
            {
                if (!userDt.HasValue) return null;

                var unspecified = DateTime.SpecifyKind(userDt.Value, DateTimeKind.Unspecified);
                var utc = TerminalData.DataApi.StoreUser.TimeUserToUtc(unspecified);
                return utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            }

            _editEvent.StartDate = ToUtc(userStart);
            _editEvent.EndDate = ToUtc(userEnd);

            var eventExists = await EventExistsAsync(_editEvent.Name, _editEvent.EventId);
            if (eventExists)
            {
                await ShowDialog(
                    title: Strings.DupliacateEventName,
                    contentText: Strings.EventNameAlreadyExist,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null
                );
                return;
            }

            var result = Mode switch
            {
                EventMode.Add => await CreateEventAsync(),
                EventMode.Edit => await UpdateEventAsync(),
                _ => throw new ArgumentOutOfRangeException()
            };

            if (result && MudDialog != null)
            {
                DrawerEventExpiryMonitor?.RefreshAsync();
                MudDialog.Close();
            }
        });
    }


    /// <summary>
    /// Creates a new event asynchronously.
    /// </summary>
    /// <returns>True if the event was created successfully; otherwise, false.</returns>
    private async Task<bool> CreateEventAsync()
    {
        var request = new EventModelRequest(_editEvent);

        var response = await TerminalData.DataApi.EventCreate(request);

        if (response is { IsError: true })
        {
            await ShowDialog(title: Strings.AddEventError,
                contentText: response.Error?.Message ?? string.Empty,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
        }

        return response.IsSuccess;
    }

    /// <summary>
    /// Updates an existing event asynchronously.
    /// </summary>
    /// <returns>True if the event was updated successfully; otherwise, false.</returns>
    private async Task<bool> UpdateEventAsync()
    {
        var request = new EventModelRequest(_editEvent);

        var response = await TerminalData.DataApi.EventUpdate(request);

        if (response is { IsError: true })
        {
            await ShowDialog(title: Strings.EditEventError,
                contentText: response.Error?.Message ?? string.Empty,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
        }

        return response.IsSuccess;
    }

    /// <summary>
    /// Validates the event model.
    /// </summary>
    /// <returns>True if the model is valid; otherwise, false.</returns>
    private bool Validate()
    {
        ResetValidationErrors();

        var context = new ValidationContext<EventModel>(_editEvent);
        context.RootContextData[EventModelValidator.LocationSelectionRequiredContextKey] = IsLocationSelectionRequired;

        var validationResult = _eventModelValidator.Validate(context);

        if (validationResult == null)
            return false;

        if (!validationResult.IsValid)
        {
            NameErrorText = validationResult.GetErrorForProperty(nameof(_editEvent.Name));
            StartDateErrorText = validationResult.GetErrorForProperty(nameof(_editEvent.StartDate));
            StartTimeErrorText = validationResult.GetErrorForProperty(nameof(_editEvent.StartTime));
            EndDateErrorText = validationResult.GetErrorForProperty(nameof(_editEvent.EndDate));
            EndTimeErrorText = validationResult.GetErrorForProperty(nameof(_editEvent.EndTime));
            TagErrorText = validationResult.GetErrorForProperty(nameof(_editEvent.Tags));
            LocationErrorText = validationResult.GetErrorForProperty(nameof(_editEvent.Locations));
        }

        return validationResult.IsValid;
    }

    private void ResetValidationErrors()
    {
        NameErrorText = string.Empty;
        EndDateErrorText = string.Empty;
        EndTimeErrorText = string.Empty;
        StartDateErrorText = string.Empty;
        StartTimeErrorText = string.Empty;
        TagErrorText = string.Empty;
    }

    /// <summary>
    /// Retrieves the available locations asynchronously.
    /// </summary>
    private async Task GetAvailableLocationsAsync()
    {
        await BusyExtension.IsBusyFor(BusyState, async () =>
        {
            var request = new LocationSearchRequest
            {
                Limit = int.MaxValue,
            };

            var response = await TerminalData.DataApi.LocationSearch(request);

            if (response is { IsError: true })
            {
                await ShowDialog(title: Strings.Error,
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);

                return;
            }

            AvailableLocations = response.Data ?? [];
        });
    }

    /// <summary>
    /// Checks if an event with the specified name already exists.
    /// </summary>
    /// <param name="eventName">The name of the event to check for existence.</param>
    /// <param name="eventId">The id of the event to check for existence.</param>
    /// <returns>
    /// <c>true</c> if an event with the given name exists; otherwise, <c>false</c>.
    /// </returns>
    private static async Task<bool> EventExistsAsync(string eventName, string eventId)
    {
        var request = new EventSearchRequest
        {
            SearchBy = $"\"{eventName}\"",
            IncludeInactive = true
        };

        var response = await TerminalData.DataApi.EventSearch(request);

        var existingEvents = response.Data?
            .Where(e => e.EventId != eventId)
            .ToList() ?? [];

        return existingEvents.Count > 0;
    }

    #region Helpers

    /// <summary>
    /// Gets the default dialog options for the event dialog.
    /// </summary>
    /// <returns>The default <see cref="DialogOptions"/>.</returns>
    public static DialogOptions DefaultDialogOptions()
    {
        return new DialogOptions
        {
            NoHeader = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Small,
            BackgroundClass = "background-blur-class"
        };
    }

    /// <summary>
    /// Shows a dialog with the specified parameters.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="contentText">The dialog content text.</param>
    /// <param name="showNegativeButton">Whether to show the negative button.</param>
    /// <param name="positiveBtnText">The positive button text.</param>
    /// <param name="negativeBtnText">The negative button text.</param>
    /// <returns>True if the positive button was clicked; otherwise, false.</returns>
    private async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton,
        string positiveBtnText, string? negativeBtnText)
    {
        if (DialogService == null)
            return false;

        var parameters = new DialogParameters<StoreGeneralDialog>
        {
            { dialog => dialog.ContentText, contentText },
            { dialog => dialog.PositiveBtnTxt, positiveBtnText },
            { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel },
            { dialog => dialog.IsShowNegativeButton, showNegativeButton },
            { dialog => dialog.DialogTitle, title },
            { dialog => dialog.VariantData, Variant.Text }
        };

        var confirmationDialog =
            await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

        var result = await confirmationDialog.Result;
        return result is { Canceled: false };
    }

    /// <summary>
    /// Displays a dialog to warn the user about unsaved changes and provides options to discard or keep editing.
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

        var confirmationDialog =
            await DialogService!.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        var result = await confirmationDialog.Result;

        if (result is { Canceled: true })
        {
            confirmationDialog.Close();
            MudDialog!.Cancel();
        }
        else
        {
            confirmationDialog.Close();
        }
    }

    #endregion
}