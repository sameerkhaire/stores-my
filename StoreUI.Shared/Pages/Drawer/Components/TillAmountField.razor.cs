using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.Drawer.Components;

public partial class TillAmountField : ComponentBase
{
    #region Properties

    /// <summary>
    /// The title displayed above the <see cref="Amount"/> field.
    /// </summary>
    [Parameter]
    public string Title { get; set; } = string.Empty;

    private decimal ParsedAmount { get; set; }

    private string _lastAmount = string.Empty;

    /// <summary>
    /// The current amount displayed in the calculator.
    /// </summary>
    [Parameter]
    public string Amount { get; set; } = string.Empty;

    [Parameter] public EventCallback<decimal> AmountChanged { get; set; }

    [Parameter] public bool Disabled { get; set; }

    [Parameter] public bool ReadOnly { get; set; }

    #endregion

    protected override void OnParametersSet()
    {
        if (_lastAmount == Amount) 
            return;
        
        _lastAmount = Amount;

        if (!string.IsNullOrWhiteSpace(Amount) &&
            decimal.TryParse(Amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed))
        {
            ParsedAmount = parsed;
        }
        else
        {
            ParsedAmount = 0;
        }
        
        AmountChanged.InvokeAsync(ParsedAmount);
    }
}