using System.Collections.Immutable;
using System.Globalization;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using StoreUI.Pages.Pages.Drawer.Components;
using StoreUI.Pages.Pages.Drawer.Denomination;
using YamlDotNet.Core.Tokens;

namespace StoreUI.Pages.Pages.Drawer.CloseDrawer;

public partial class CloseDrawerCashComponent : ComponentBase
{
    #region Properties

    /// <summary>
    /// The current view mode of the calculator. <see cref="CalculatorViewMode"/>
    /// </summary>
    [Parameter]
    public CalculatorViewMode ViewMode { get; set; } = CalculatorViewMode.Simple;

    /// <summary>
    /// Event callback invoked when the calculator view mode changes.
    /// The parameter is the new <see cref="CalculatorViewMode"/>.
    /// </summary>
    [Parameter]
    public EventCallback<CalculatorViewMode> OnViewModeChanged { get; set; }

    /// <summary>
    /// Reference to the DenominationsComponent, used when in <see cref="CalculatorViewMode.Detailed"/> mode
    /// to handle calculations based on currency denominations.
    /// </summary>
    private DenominationsComponent? _denominationsComponent;

    /// <summary>
    /// The title displayed above the <see cref="ClosingAmountDisplay"/> field.
    /// </summary>
    [Parameter]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The closing amount value
    /// </summary>
    [Parameter, EditorRequired]
    public decimal ClosingAmount { get; set; }

    /// <summary>
    /// Gets or sets the denominations for the cash drawer.
    /// Denominations are used when the calculator is in <see cref="CalculatorViewMode.Detailed"/> mode.
    /// </summary>
    [Parameter, EditorRequired]
    public ImmutableDictionary<Denominations, DenominationEntry> Denominations { get; set; }
        = ImmutableDictionary<Denominations, DenominationEntry>.Empty;

    private string _closingAmountDisplay = string.Empty;

    /// <summary>
    /// The closing amount displayed in the calculator.
    /// </summary>
    private string ClosingAmountDisplay { get; set; } = string.Empty;

    #endregion

    #region Events

    /// <summary>
    /// Event callback invoked whenever the calculator’s <see cref="ClosingAmountDisplay"/> or denomination breakdown is updated.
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

    #endregion

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // If ClosingAmount is 0, keep ClosingAmountDisplay empty to show placeholder
        if (ClosingAmount == 0)
        {
            if (ClosingAmountDisplay is "0." or "0" or "0.0")
                return;
            
            if (ClosingAmountDisplay != string.Empty)
            {
                ClosingAmountDisplay = string.Empty;
            }

            return;
        }

        // Initialize the ClosingAmountDisplay with the formatted ClosingAmount
        var formattedAmount = ClosingAmount.ToString("F2", CultureInfo.InvariantCulture);
        if (!decimal.TryParse(ClosingAmountDisplay, NumberStyles.Number, CultureInfo.InvariantCulture,
                out var oldAmount)
            || Math.Round(oldAmount, 2) != Math.Round(ClosingAmount, 2))
        {
            ClosingAmountDisplay = formattedAmount;
        }
    }

    /// <summary>
    /// The callback from the <see cref="DenominationsComponent"/>. When the denomination values changes.
    /// Updates the displayed amount based on the sum of all denominations 
    /// </summary>
    /// <param name="denominations">A dictionary containing denomination entries.</param>
    private void OnDenominationsChanged(Dictionary<Denominations, DenominationEntry> denominations)
    {
        if (ViewMode != CalculatorViewMode.Detailed)
            return;

        var sum = denominations.Values.Sum(entry => entry.Total);

        if (OnAmountChanged.HasDelegate)
            OnAmountChanged.InvokeAsync((sum, denominations));
    }

    /// <summary>
    /// Handles keypress events from the <see cref="KeyPadComponent"/>.
    /// <para>- If in Detailed mode, delegates the keypress to the DenominationsComponent.</para>
    /// <para> - If in Simple mode, updates the <see cref="ClosingAmountDisplay"/> accordingly.</para>
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    private async Task OnKeyPressed(string key)
    {
        if (ViewMode == CalculatorViewMode.Detailed)
        {
            _denominationsComponent?.HandleKeyPress(key);
            return;
        }

        var updatedValue = KeyPadComponent.ProcessKeyUpdate(ClosingAmountDisplay, key);

        ClosingAmountDisplay = updatedValue;

        var shouldUpdate = key == KeyPadComponent.BackSpace ? updatedValue != "0" : updatedValue is not ("0." or "0" or "0.0");

        if (shouldUpdate)
        {
            decimal parsedAmount = 0;

            if (!string.IsNullOrWhiteSpace(updatedValue))
            {
                decimal.TryParse(updatedValue, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
                    out parsedAmount);
            }

            // Notify the parent component about the change in amount.
            if (OnAmountChanged.HasDelegate)
            {
                await OnAmountChanged.InvokeAsync((parsedAmount, Denominations));
            }
        }
    }

    /// <summary>
    /// Toggles the calculator view mode between Simple and Detailed.
    /// Updates dialog width and layout accordingly.
    /// Changing the Calculator view also resets the <see cref="ClosingAmountDisplay"/>
    /// </summary>
    /// <param name="viewMode">The calculator mode to set <see cref="CalculatorViewMode"/>.</param>
    private async Task ToggleCalculatorView(CalculatorViewMode viewMode)
    {
        if (ViewMode == viewMode)
            return;

        if (OnViewModeChanged.HasDelegate)
            await OnViewModeChanged.InvokeAsync(viewMode);
    }

    private async Task OnAmountFieldValueChanged(string amount)
    {
        ClosingAmountDisplay = amount;

        decimal parsedAmount = 0;

        if (!string.IsNullOrWhiteSpace(amount))
        {
            decimal.TryParse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsedAmount);
        }

        if (OnAmountChanged.HasDelegate)
        {
            await OnAmountChanged.InvokeAsync((parsedAmount, Denominations));
        }
    }
}