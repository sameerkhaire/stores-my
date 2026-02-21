using System.Globalization;
using Common.Utility.Comparers.Events;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoreUI.Pages.Pages.Drawer.Components;

namespace StoreUI.Pages.Pages.Drawer.OpenNewDrawer;

/// <summary>
/// A calculator component for entering and managing the opening amount and selecting location/event for a new drawer.
/// </summary>
public partial class SimpleCalculator : ComponentBase
{
    #region Fields

    private readonly LocationModelComparer _locationModelComparer = new();

    private readonly EventModelComparer _eventModelComparer = new();

    private readonly Dictionary<string, List<EventModel>> _eventCache = new();

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets a value indicating whether there is a location error.
    /// </summary>
    [Parameter]
    public bool HasLocationError { get; set; }

    private string _amount = string.Empty;

    /// <summary>
    /// Gets or sets the current amount displayed in the calculator.
    /// </summary>
    private string Amount
    {
        get => _amount;
        set
        {
            if (_amount == value)
                return;

            _amount = value;

            // Setting the parseAmount to 0 if the value parse fails.
            decimal parsedAmount = 0;

            if (!string.IsNullOrWhiteSpace(value))
            {
                decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsedAmount);
            }

            OnAmountChanged.InvokeAsync(parsedAmount);
        }
    }

    private LocationModel? _selectedLocation;

    /// <summary>
    /// Gets or sets the selected location for the drawer.
    /// </summary>
    [Parameter]
    public LocationModel? SelectedLocation { get; set; }

    /// <summary>
    /// Gets or sets the list of available locations.
    /// </summary>
    [Parameter, EditorRequired]
    public List<LocationModel> Locations { get; set; } = [];

    private EventModel? _selectedEvent;

    /// <summary>
    /// Gets or sets the selected event for the drawer.
    /// </summary>

    [Parameter]
    public EventModel? SelectedEvent { get; set; }

    /// <summary>
    /// Gets or sets the list of available events.
    /// </summary>
    [Parameter, EditorRequired]
    public List<EventModel> Events { get; set; } = [];

    #endregion

    #region Events

    /// <summary>
    /// Occurs when the amount is changed.
    /// </summary>
    [Parameter]
    public EventCallback<decimal> OnAmountChanged { get; set; }

    /// <summary>
    /// Occurs when the selected event is changed.
    /// </summary>
    [Parameter]
    public EventCallback<EventModel?> SelectedEventChanged { get; set; }

    /// <summary>
    /// Occurs when the selected location is changed.
    /// </summary>
    [Parameter]
    public EventCallback<LocationModel?> SelectedLocationChanged { get; set; }

    #endregion
    
    /// <inheritdoc/>
    protected override void OnParametersSet()
    {
        if (!_locationModelComparer.Equals(_selectedLocation, SelectedLocation))
            _selectedLocation = SelectedLocation;

        if (!_eventModelComparer.Equals(_selectedEvent, SelectedEvent))
            _selectedEvent = SelectedEvent;
    }

    /// <summary>
    /// Handles keypress events from the <see cref="KeyPadComponent"/> and updates the <see cref="Amount"/> accordingly.
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    private void OnKeyPressed(string key)
    {
        var updatedValue = KeyPadComponent.ProcessKeyUpdate(Amount, key);
        Amount = updatedValue;
    }

    /// <summary>
    /// Handles the change of the selected location.
    /// Invokes the <see cref="SelectedLocationChanged"/> event callback.
    /// </summary>
    /// <param name="value">The newly selected <see cref="LocationModel"/> or null.</param>
    private async Task OnLocationSelectionChanged(LocationModel? value)
    {
        if (_locationModelComparer.Equals(_selectedLocation, value))
            return;
    
        _selectedLocation = value;
    
        if (SelectedLocationChanged.HasDelegate)
            await SelectedLocationChanged.InvokeAsync(value);
    }
    
    /// <summary>
    /// Handles the change of the selected event.
    /// Invokes the <see cref="SelectedEventChanged"/> event callback.
    /// </summary>
    /// <param name="value">The newly selected <see cref="EventModel"/> or null.</param>
    private async Task OnEventSelectionChanged(EventModel? value)
    {
        if (_eventModelComparer.Equals(_selectedEvent, value))
            return;
    
        _selectedEvent = value;
    
        if (SelectedEventChanged.HasDelegate)
            await SelectedEventChanged.InvokeAsync(value);
    }
}