using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Transaction.Item;

public partial class TransactionItemsTable : ComponentBase
{
    /// <summary>
    /// Service for showing dialogs.
    /// </summary>
    [Inject]
    protected IDialogService? DialogService { get; set; }

    #region Properties

    /// <summary>
    /// Gets or sets the list of transaction items to display.
    /// </summary>
    [Parameter]
    public List<TransactionItemModel> TransactionItems { get; set; } = [];

    #endregion

    /// <summary>
    /// Returns the full display name for a transaction item, including its attributes if present.
    /// </summary>
    /// <param name="item">The transaction item model.</param>
    /// <returns>
    /// The item name followed by a comma-separated list of attribute values, if any exist; otherwise, just the item name.
    /// </returns>
    private static string GetItemFullName(TransactionItemModel item)
    {
        var attributes = item.Attributes != null
            ? string.Join(", ", item.Attributes.Select(a => a.Value))
            : string.Empty;

        return string.IsNullOrWhiteSpace(attributes)
            ? item.Name
            : $"{item.Name}, {attributes}";
    }

    /// <summary>
    /// Gets the total price for a transaction item.
    /// </summary>
    /// <param name="item"> Transaction item </param>
    /// <returns>
    /// The total price formatted as a currency string.
    /// </returns>
    private static string GetTotalPrice(TransactionItemModel item) =>
        (item.Quantity * item.Price).FormatCurrency();

    private string GetSubTotal() =>
        TransactionItems.Sum(i => (i.Quantity * i.Price)).FormatCurrency();

    private async Task OnItemAction(TransactionItemModel item)
    {
        if (DialogService == null)
            return;

        var parameters = new DialogParameters<TransactionItemDetailDialog>
        {
            { x => x.TransactionItem, item }
        };

        await DialogService.ShowAsync<TransactionItemDetailDialog>(null, parameters,
            TransactionItemDetailDialog.DefaultDialogOptions());
    }

    /// <summary>
    /// Determines whether the specified transaction item is taxable and returns a corresponding status string.
    /// </summary>
    /// <param name="item">The transaction item to evaluate for taxability. Cannot be null.</param>
    /// <returns>A string that is "Yes" if the item is taxable; otherwise, "No".</returns>
    private static string GetTaxableStatus(TransactionItemModel item) =>
        item.Taxable ? Strings.YesText : Strings.NoText;
}