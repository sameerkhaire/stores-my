using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Transaction.Item;

public partial class TransactionItemDetailDialog : ComponentBase
{

    #region Parameters

    /// <summary>
    /// The MudDialog instance for dialog control.
    /// </summary>
    [CascadingParameter]
    public MudDialogInstance? MudDialog { get; set; }

    [Parameter]
    public TransactionItemModel TransactionItem { get; set; } = new();

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets the current responsive breakpoint used for layout decisions.
    /// </summary>
    /// <remarks>
    /// Initialized to <see cref="Breakpoint.None"/> until the first layout event updates it.
    /// </remarks>
    private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.None;

    private string GetSectionOneClass() =>
        new CssBuilder("summary-col")
            .AddClass("left", CurrentBreakpoint >= Breakpoint.Md)
            .AddClass("top", CurrentBreakpoint < Breakpoint.Md)
            .ToString();

    private string GetSectionTwoClass() =>
        new CssBuilder("summary-col")
            .AddClass("right", CurrentBreakpoint >= Breakpoint.Md)
            .AddClass("bottom", CurrentBreakpoint < Breakpoint.Md)
            .ToString();

    #endregion

    private void OnClose()
    {
        MudDialog?.Close();
    }

    /// <summary>
    /// Gets the total price for a transaction item.
    /// </summary>
    /// <returns>
    /// The total price formatted as a currency string.
    /// </returns>
    private string GetTotalPrice() =>
        (TransactionItem.Quantity * TransactionItem.Price).FormatCurrency();

    /// <summary>
    /// Handler invoked when the responsive layout breakpoint changes.
    /// Updates the local <see cref="CurrentBreakpoint"/> to reflect the new value.
    /// </summary>
    /// <param name="breakpoint">The new <see cref="Breakpoint"/> value.</param>
    private void OnBreakPointChanged(Breakpoint breakpoint)
    {
        CurrentBreakpoint = breakpoint;
    }

    #region Helper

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
            BackdropClick = true,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Medium,
            FullWidth = true,
            BackgroundClass = "background-blur-class"
        };
    }

    #endregion
}