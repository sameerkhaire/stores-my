using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreInterface.Enums;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.Transaction;

public partial class TransactionSummary : ComponentBase
{
    #region Properties

    /// <summary>
    /// The transaction model containing all transaction data.
    /// </summary>
    [Parameter]
    public TransactionModel Transaction { get; set; } = new();

    /// <summary>
    /// Gets or sets the current responsive breakpoint used for layout decisions.
    /// </summary>
    /// <remarks>
    /// Initialized to <see cref="Breakpoint.None"/> until the first layout event updates it.
    /// </remarks>
    private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.None;

    /// <summary>
    /// Indicates whether the transaction contains a non-empty status message.
    /// </summary>
    private bool ShowStatusMessage => !string.IsNullOrWhiteSpace(Transaction.StatusMessage);

    /// <summary>
    /// Indicates whether the transaction contains a non-empty cart note.
    /// </summary>
    private bool ShowCartNoteMessage => !string.IsNullOrEmpty(Transaction.Note);

    /// <summary>
    /// Determines the grid column span for the cart note area based on whether a status message is shown.
    /// </summary>
    /// <remarks>
    /// Returns 6 when a status message is displayed to reserve space; otherwise returns 12.
    /// </remarks>
    private int CartNoteBreakPoint => ShowStatusMessage ? 6 : 12;
    
    /// <summary>
    /// Determines the grid column span for the status message area based on whether a cart note is shown.
    /// </summary>
    /// <remarks>
    /// Returns 6 when a cart note is displayed to reserve space; otherwise returns 12.
    /// </remarks>
    private int StatusMessageBreakPoint => ShowCartNoteMessage ? 6 : 12;

    #endregion

    /// <summary>
    /// Returns the icon name corresponding to the current transaction status.
    /// </summary>
    /// <returns>
    /// A string representing the icon name for the transaction status.
    /// </returns>
    private string GetStatusIcon()
    {
        return Transaction.Status switch
        {
            TransactionStatus.Pending => AppIcons.Outlined.Clock,
            TransactionStatus.Success => AppIcons.Outlined.Check,
            TransactionStatus.Void => AppIcons.Outlined.Slash,
            TransactionStatus.Error => AppIcons.Outlined.AlertOnly,
            _ => string.Empty
        };
    }

    /// <summary>
    /// Builds and returns the CSS class string for the transaction status chip.
    /// </summary>
    /// <returns>
    /// A string containing the CSS classes for the status chip.
    /// </returns>
    private string GetStatusClass()
    {
        return new CssBuilder("transaction-detail-status-chip-style")
            .AddClass(Transaction.Status.ToString().ToLower())
            .AddClass("px-3")
            .ToString();
    }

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
    
    /// <summary>
    /// Gets the discount amount as a non-positive value.
    /// Returns the negative absolute value of <see cref="Transaction.DiscountAmount"/>
    /// </summary>
    private decimal DiscountAmount => -Math.Abs(Transaction.DiscountAmount);

    /// <summary>
    /// Calculates the item total for the transaction by summing the product of
    /// item quantity and item price
    /// </summary>
    /// <returns>The computed item total as a <see cref="decimal"/>.</returns>
    private decimal? GetItemTotal() => Transaction.Items.Sum(x => x.Quantity * x.Price);

    /// <summary>
    /// Handler invoked when the responsive layout breakpoint changes.
    /// Updates the local <see cref="CurrentBreakpoint"/> to reflect the new value.
    /// </summary>
    /// <param name="breakpoint">The new <see cref="Breakpoint"/> value.</param>
    private void OnBreakPointChanged(Breakpoint breakpoint)
    {
        CurrentBreakpoint = breakpoint;
    }
}