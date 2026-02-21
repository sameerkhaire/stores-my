using Common.Utility.Models.Drawer.EditDrawer;
using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.Drawer.ManageDrawers;

/// <summary>
/// Represents the cashier section of the Manage Drawers workflow.
/// </summary>
public partial class CashierSection : ComponentBase
{

    #region Private Properties

    /// <summary>
    /// Gets or sets the current till amount entered by the cashier.
    /// </summary>
    [Parameter]
    public decimal TillAmount { get; set; }

    /// <summary>
    /// Gets or sets the total of recorded checks for comparison.
    /// </summar
    [Parameter]
    public decimal? RecordedCheck { get; set; }

    /// <summary>
    /// Gets or sets the total of recorded (system) cash for comparison.
    /// </summary>
    [Parameter]
    public decimal? RecordedCash { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the cashier assignment should be retained
    /// for the next drawer session.
    /// </summary>
    [Parameter]
    public bool RetainCashier { get; set; }

    /// <summary>
    /// Gets or sets a reason provided when a variance or manual adjustment occurs.
    /// </summary>
    [Parameter]
    public string ReasonForChange { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the error message to display when the reason for change is invalid or missing.
    /// </summary>
    [Parameter]
    public string ReasonForChangeErrorMessage { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets an event callback that is invoked when the ReasonForChange value changes.
    /// </summary>
    [Parameter]
    public EventCallback<string> ReasonForChangeChanged { get; set; }

    [Parameter]
    public EventCallback<CashierState> CashierStateChanged { get; set; }

    private bool HasReasonForChangeError => !string.IsNullOrWhiteSpace(ReasonForChangeErrorMessage);

    #endregion

    private async Task NotifyCashierStateChangedAsync()
    {
        var state = new CashierState
        {
            TillAmount = TillAmount,
            RecordedCheck = RecordedCheck,
            RecordedCash = RecordedCash,
            RetainCashier = RetainCashier,
            ReasonForChange = ReasonForChange
        };

        if (CashierStateChanged.HasDelegate)
            await CashierStateChanged.InvokeAsync(state);
    }

    private async Task OnTillAmountChangedAsync(decimal value)
    {
        TillAmount = value;
        await NotifyCashierStateChangedAsync();
    }

    private async Task OnRecordedCheckChangedAsync(decimal? value)
    {
        RecordedCheck = value;
        await NotifyCashierStateChangedAsync();
    }

    private async Task OnRecordedCashChangedAsync(decimal? value)
    {
        RecordedCash = value;
        await NotifyCashierStateChangedAsync();
    }

    private async Task OnRetainCashierChangedAsync(bool value)
    {
        RetainCashier = value;
        await NotifyCashierStateChangedAsync();
    }

    private async Task OnReasonForChangeChangedAsync(string value)
    {
        ReasonForChange = value;
        await NotifyCashierStateChangedAsync();
    }
}