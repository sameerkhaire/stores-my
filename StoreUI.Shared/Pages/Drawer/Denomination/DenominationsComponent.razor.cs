using System.Collections.Immutable;
using System.Globalization;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using StoreUI.Pages.Pages.Drawer.Components;

namespace StoreUI.Pages.Pages.Drawer.Denomination;

public partial class DenominationsComponent : ComponentBase
{
    #region Properties

    /// <summary>
    /// Holds the currently focused denomination, if any.
    /// </summary>
    private Denominations? _focusedDenomination;

    /// <summary>
    /// Stores the list of <see cref="Denominations"/> and their corresponding <see cref="DenominationEntry"/>.
    /// </summary>
    [Parameter, EditorRequired]
    public ImmutableDictionary<Denominations, DenominationEntry> Denominations { get; set; } =
        ImmutableDictionary<Denominations, DenominationEntry>.Empty;


    private const int MaxCountLength = 5;

    #endregion

    #region Events

    /// <summary>
    /// Event callback triggered when a denomination's value is updated.
    /// </summary>
    [Parameter]
    public EventCallback<Dictionary<Denominations, DenominationEntry>> OnDenominationChanged { get; set; }

    #endregion

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (Denominations.IsEmpty)
        {
            InitializeDenominations();
        }
    }

    /// <summary>
    /// Initializes the <see cref="Denominations"/> dictionary with default values.
    /// Each denomination is set with an initial count of zero.
    /// </summary>
    private void InitializeDenominations()
    {
        var updatedDenominations = Denominations.ToBuilder();
        foreach (var denomination in Enum.GetValues<Denominations>())
        {
            updatedDenominations[denomination] = new DenominationEntry(denomination);
        }

        Denominations = updatedDenominations.ToImmutable();
    }

    /// <summary>
    /// Sets the currently focused denomination.
    /// This allows keypress events to modify the count of the selected denomination.
    /// </summary>
    private async Task SetFocus(Denominations? denomination)
    {
        _focusedDenomination = denomination;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Updates the count of a denomination when the denomination value changes.
    /// This method is called by event handlers.
    /// </summary>
    /// <param name="entry"><see cref="DenominationEntry"/></param>
    private async Task UpdateDenominationValue(DenominationEntry entry)
    {
        await UpdateDenominationValue(entry.Denomination, entry.Count);
    }

    /// <summary>
    /// Updates the count of a specific denomination and triggers the <see cref="OnDenominationChanged"/> event.
    /// </summary>
    /// <param name="denominations">The denomination being updated.</param>
    /// <param name="count">The new count of the denomination.</param>
    private async Task UpdateDenominationValue(Denominations denominations, int count)
    {
        var newEntry = new DenominationEntry(denominations)
        {
            Count = count
        };

        //Do not update the Denomination Directly instead pass it to the parent component.
        var updatedDenominations = Denominations.SetItem(denominations, newEntry);

        if (OnDenominationChanged.HasDelegate)
        {
            await OnDenominationChanged.InvokeAsync(updatedDenominations.ToDictionary());
        }
    }

    /// <summary>
    /// Handles keypress input when a denomination field is focused.
    /// Updates the count of the focused denomination accordingly.
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    public async Task HandleKeyPress(string key)
    {
        if (_focusedDenomination.HasValue)
        {
            var denomination = _focusedDenomination.Value;
            var currentCount = Denominations[denomination].Count;

            var updatedCount = KeyPadComponent.ProcessKeyUpdate(currentCount.ToString(), key);

            if (updatedCount.Length > MaxCountLength)
                return;

            var updatedCountValue = 0;
            if (!string.IsNullOrEmpty(updatedCount) && int.TryParse(updatedCount, NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,
                    out var parsedValue))
            {
                updatedCountValue = parsedValue;
            }

            await UpdateDenominationValue(denomination, updatedCountValue);
        }
    }
}