using System.ComponentModel;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Drawer.CloseDrawer;

public partial class CloseDrawerComponent : ComponentBase, IDisposable
{
    #region Properties

    [CascadingParameter] private CloseDrawerDataState CloseDrawerDataState { get; set; } = new();

    #endregion

    #region Events

    /// <summary>
    /// Event triggered when the cash data is updated, providing the updated amount and denominations.
    /// </summary>
    [Parameter]
    public EventCallback<(decimal Amount, IReadOnlyDictionary<Denominations, DenominationEntry> Denominations)>
        OnCashDataChanged { get; set; }

    /// <summary>
    /// Event triggered when the selection of checks is updated, providing the set of selected checks.
    /// </summary>
    [Parameter]
    public EventCallback<HashSet<CheckDrawerModel>> OnCheckSelections { get; set; }

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();
        CloseDrawerDataState.PropertyChanged += OnCloseDrawerStateChanged;
    }

    private void OnCloseDrawerStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Gets the formatted total cash amount for display.
    /// </summary>
    private string GetRecordedCashTotal() => CloseDrawerDataState.RecordedCashTotal.FormatCurrency();

    /// <summary>
    /// Gets the formatted total amount of selected checks for display.
    /// </summary>
    private string GetRecordedChecksTotal() => CloseDrawerDataState.RecordedChecksTotal.FormatCurrency();

    /// <summary>
    /// Gets the formatted total amount of card transactions for display.
    /// </summary>
    private string GetSalesCardsTotal() => CloseDrawerDataState.SalesCardsTotal.FormatCurrency();

    /// <summary>
    /// Gets the formatted total amount of source account transactions for display.
    /// </summary>
    private string GetSalesSourceAccountTotal() => CloseDrawerDataState.SalesSourceAccountTotal.FormatCurrency();

    public void Dispose()
    {
        CloseDrawerDataState.PropertyChanged -= OnCloseDrawerStateChanged;
    }
}