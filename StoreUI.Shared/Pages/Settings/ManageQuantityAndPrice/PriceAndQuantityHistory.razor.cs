using Common.Utility.Models.Inventory.ManageQuantityAndPrice;
using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.Settings.ManageQuantityAndPrice;

public partial class PriceAndQuantityHistory : ComponentBase
{
    #region Parameters

    /// <summary>
    /// The item whose history should be displayed inside the side drawer.
    /// </summary>
    [Parameter]
    public List<QuantityAndPriceChangeLogEntry> QuantityAndPriceChangeLogModel { get; set; } = new();

    /// <summary>
    /// The item name should be displayed inside the side drawer.
    /// </summary>
    [Parameter]
    public string ItemName { get; set; } = String.Empty;

    /// <summary>
    /// Flag indicating whether the side drawer is currently open (<c>true</c>) or closed (<c>false</c>).
    /// </summary>
    [Parameter]
    public bool Open { get; set; }

    [Parameter] public bool IsLoading { get; set; }

    /// <summary>
    /// Callback invoked when the open state changes. Parents should handle this to synchronize state.
    /// The callback receives the new open state as a <see cref="bool"/> (true = open, false = closed).
    /// </summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    #endregion

    /// <summary>
    /// Requests that the side drawer be closed by invoking the <see cref="OpenChanged"/> callback with <c>false</c>.
    /// </summary>
    private async Task Close()
    {
        if (OpenChanged.HasDelegate)
        {
            await OpenChanged.InvokeAsync(false);
        }
    }
}