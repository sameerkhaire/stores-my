using System.Collections.Immutable;
using System.Globalization;
using Common.Utility.Comparers.Events;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using StoreApi;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.Drawer.Components;
using StoreUI.Pages.Pages.Drawer.Denomination;

namespace StoreUI.Pages.Pages.Drawer.OpenNewDrawer;

public partial class DetailedCalculator : ComponentBase
{
    #region Fields

    private readonly LocationModelComparer _locationModelComparer = new();

    private readonly EventModelComparer _eventModelComparer = new();

    private readonly Dictionary<string, List<EventModel>> _eventCache = new();

    #endregion

    #region Properties

    private ImmutableDictionary<Denominations, DenominationEntry> _denominations
        = ImmutableDictionary<Denominations, DenominationEntry>.Empty;

    /// <summary>
    /// Reference to the DenominationsComponent, used when in <see cref="CalculatorViewMode.Detailed"/> mode
    /// to handle calculations based on currency denominations.
    /// </summary>
    private DenominationsComponent? _denominationsComponent;

    /// <summary>
    /// Gets or sets a value indicating whether there is a location error.
    /// </summary>
    [Parameter]
    public bool HasLocationError { get; set; }

    private string _amount = string.Empty;

    /// <summary>
    /// The current amount displayed in the calculator.
    /// </summary>
    private string Amount
    {
        get => _amount;
        set
        {
            if (_amount == value)
                return;

            _amount = value;

            //Setting the parseAmount to 0 if the value parse fails.
            decimal parsedAmount = 0;

            if (!string.IsNullOrWhiteSpace(value))
            {
                decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsedAmount);
            }

            OnAmountChanged.InvokeAsync((parsedAmount, _denominations));
        }
    }

    private LocationModel? _selectedLocation;

    /// <summary>
    /// Gets or sets the selected location for the drawer.
    /// </summary>
    [Parameter, EditorRequired]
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
    /// Event callback invoked whenever the calculator’s <see cref="Amount"/> or denomination breakdown is updated.
    /// The callback parameter is a tuple containing:
    /// <list type="bullet">
    ///   <item>
    ///     <term>Amount</term>
    ///     <description>The formatted amount string.</description>
    ///   </item>
    ///   <item>
    ///     <term>Denominations</term>
    ///     <description>
    ///       A read-only dictionary mapping each <see cref="Denominations"/> key to its
    ///       corresponding <see cref="DenominationEntry"/>.
    ///     </description>
    ///   </item>
    /// </list>
    /// </summary>
    [Parameter]
    public EventCallback<(decimal Amount, IReadOnlyDictionary<Denominations, DenominationEntry> Denominations)>
        OnAmountChanged { get; set; }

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
    /// The callback from the <see cref="DenominationsComponent"/>. When the denomination values changes.
    /// Updates the displayed amount based on the sum of all denominations 
    /// </summary>
    /// <param name="denominations">A dictionary containing denomination entries.</param>
    private void OnDenominationsChanged(Dictionary<Denominations, DenominationEntry> denominations)
    {
        _denominations = denominations.ToImmutableDictionary();

        var sum = denominations.Values.Sum(entry => entry.Total);
        Amount = sum == 0 ? string.Empty : sum.ToString("F2");
    }

    /// <summary>
    /// Handles keypress events from the <see cref="KeyPadComponent"/>.
    /// <para>- If in Detailed mode, delegates the keypress to the DenominationsComponent.</para>
    /// <para> - If in Simple mode, updates the <see cref="Amount"/> accordingly.</para>
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    private void OnKeyPressed(string key)
    {
        _denominationsComponent?.HandleKeyPress(key);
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