using System.Globalization;
using Common.Utility.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Transaction;

/// <summary>
/// Represents the sections available in the transaction detail view.
/// </summary>
public enum TransactionSection
{
    TransactionSummary,
    TransactionDetails,
    PaymentInformation,
    TechnicalDetails,
    CustomerInformation,
    Items
}

public partial class TransactionDetail : AuthPageBase
{
    #region Properties

    [Inject] private IPrintService? PrintService { get; set; }

    /// <summary>
    /// The transaction ID to display.
    /// </summary>
    [Parameter]
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// The transaction model containing all transaction data.
    /// </summary>
    private TransactionModel Transaction { get; set; } = new();

    /// <summary>
    /// The current responsive breakpoint.
    /// </summary>
    private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.Always;

    /// <summary>
    /// Indicates if the transaction is valid.
    /// </summary>
    private bool IsValidTransaction { get; set; }

    #endregion

    protected override async Task OnAuthenticatedInitializedAsync()
    {
        if (MainLayout != null)
        {
            MainLayout.AppBarTitle = Strings.Transactions;
        }

        await base.OnAuthenticatedInitializedAsync();

        await IsBusyFor(LoadTransactionAsync);
    }

    #region Commands

    /// <summary>
    /// Navigates back in browser history.
    /// </summary>
    private async Task Back()
    {
        if (JS == null)
            return;

        await JS.InvokeVoidAsync("history.back");
    }

    private Task VoidAsync()
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Prints the transaction summary using the <see cref="PrintService"/>.
    /// </summary>
    private async Task PrintSummary()
    {
        if (PrintService == null)
            return;

        try
        {
            await PrintService.PrintAsync();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);

            await ShowDialog(title: Strings.PrintError,
                contentText: $"${e.Message}",
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
        }
    }

    /// <summary>
    /// Opens the email receipt dialog for the current transaction.
    /// </summary>
    private async Task EmailReceipt()
    {
        if (DialogService == null)
            return;

        var parameters = new DialogParameters<EmailReceiptDialog>
        {
            { x => x.TransactionId, TransactionId },
        };

        await DialogService.ShowAsync<EmailReceiptDialog>(null, parameters, EmailReceiptDialog.DefaultDialogOptions());
    }

    /// <summary>
    /// Prints the transaction receipt as HTML using the PrintService.
    /// </summary>
    /// <remarks>
    /// This method requests the receipt data for the current transaction,
    /// and sends the HTML content to the PrintService for printing.
    /// </remarks>
    private async Task PrintReceipt()
    {
        _ = await ShowManagePrinterDialog(Transaction.TransactionId);
    }

    /// <summary>
    /// Handles changes to the responsive breakpoint.
    /// </summary>
    /// <param name="breakpoint">The new breakpoint.</param>
    private async Task OnBreakpointChanged(Breakpoint breakpoint)
    {
        CurrentBreakpoint = breakpoint;
        await InvokeAsync(StateHasChanged);
    }

    #endregion

    /// <summary>
    /// Loads the transaction data based on <see cref="TransactionId"/>.
    /// </summary>
    private async Task LoadTransactionAsync()
    {
        if (string.IsNullOrEmpty(TransactionId))
            return;

        var transactionIdRequest = new TransactionIdRequest
        {
            TransactionId = TransactionId
        };

        var response = await TerminalData.DataApi.TransactionGet(req: transactionIdRequest);

        IsValidTransaction = response.IsSuccess;

        if (response.IsError)
        {
            await ShowDialog(title: "Transaction Error",
                contentText: response.Error?.Message ?? string.Empty,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
            return;
        }

        //success
        Transaction = response.Data ?? new TransactionModel();

        await InvokeAsync(StateHasChanged);
    }

    private List<SectionItem> GetPaymentInformationItems()
    {
        var items = new List<SectionItem>
        {
            new() { Label = "Card Holder Name", Value = Transaction.BillingAddress?.ToFullName() ?? string.Empty },
            new() { Label = "Billing Address", Value = Transaction.BillingAddress?.ToFullAddress() ?? string.Empty },
            new() { Label = "Payment Type", Value = Transaction.PaymentMethod.ToPascalSplit() },
            new() { Label = "Payment Sub Type", Value = Transaction.PaymentSubType.ToString().ToPascalSplit() },
            new() { Label = "Last 4 Digits", Value = Transaction.LastFour },
            new()
            {
                Label = "Card Expiration",
                Value = Transaction is { ExpirationMonth: not null, ExpirationYear: not null }
                    ? $"{Transaction.ExpirationMonth:00}/{Transaction.ExpirationYear % 100:00}"
                    : string.Empty
            },
            new() { Label = "Bin", Value = Transaction.Bin },
            new() { Label = "AVS Response", Value = Transaction.AvsResponse },
            new() { Label = "CVV Response", Value = Transaction.CvvResponse },
            new() { Label = "Check Number", Value = Transaction.CheckNumber }
        };

        return items.Where(x =>
                !string.IsNullOrEmpty(x.Value) && !x.Value.Equals("Unknown", StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Gets the technical details items for display.
    /// </summary>
    /// <returns>List of technical details section items.</returns>
    private List<SectionItem> GetTechnicalDetailsItems()
    {
        var items = new List<SectionItem>
        {
            new() { Label = "Location", Value = Transaction.Location },
            new() { Label = "Entry", Value = Transaction.Entry },
            new()
            {
                Label = "Host Response Code", 
                Value = Transaction.HostResponseCode,
                ValueStyle = "word-break: break-all;"
            },
            new() { Label = "Host Response Message", Value = Transaction.HostResponseMessage },
            new() { Label = "Sequence Number", Value = Transaction.SequenceNumber },
            new() { Label = "Approval Number", Value = Transaction.ApprovalNumber },
            new() { Label = "Ticket Number", Value = Transaction.TicketNumber },
            new() { Label = "Crypto", Value = Transaction.Crypto },
            new()
            {
                Label = "Application Identifier", 
                Value = Transaction.ApplicationKey,
                ValueStyle = "word-break: break-all;"
            },
            new() { Label = "Application Label", Value = Transaction.ApplicationLabel }
        };
        return items.Where(x => !string.IsNullOrEmpty(x.Value)).ToList();
    }

    /// <summary>
    /// Gets the transaction details items for display.
    /// </summary>
    /// <returns>List of transaction details section items.</returns>
    private List<SectionItem> GetTransactionDetailsItems()
    {
        var transactionDate = TerminalData.DataApi.StoreUser.TimeUtcToUser(Transaction.TransactionDate);

        var statusDate = TerminalData.DataApi.StoreUser.TimeUtcToUser(Transaction.StatusDate);

        var items = new List<SectionItem>
        {
            new()
            {
                Label = Strings.Terminal, 
                Value = Transaction.TerminalName
            },
            new()
            {
                Label = Strings.User,
                Value = Transaction.UserName ?? "--",
                ValueStyle = "word-break: break-all;"
            },
            new()
            {
                Label = "Transaction ID", 
                Value = Transaction.TransactionId,
                ValueStyle = "word-break: break-all;"
            },
            new()
            {
                Label = "Status Date",
                Value = statusDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
                IsDividerAfter = true
            },
            new()
            {
                Label = "Transaction Date",
                Value = transactionDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
            },
            new()
            {
                Label = "Transaction Time",
                Value = transactionDate.ToString("hh:mm:ss tt", CultureInfo.InvariantCulture),
                IsDividerAfter = true
            },
            new() { Label = "Merchant Account", Value = Transaction.MerchantName },
            new()
            {
                Label = "Merchant ID", 
                Value = Transaction.MerchantKey,
                ValueStyle = "word-break: break-all;"
            },
            new() { Label = Strings.Location, Value = Transaction.LocationName },
            new() { Label = Strings.Event, Value = Transaction.EventName },
            new()
            {
                Label = "Burton ID",
                Value = Transaction.BurtonId,
                IsDividerAfter = true,
                ValueStyle = "word-break: break-all;"
            },
        };

        return items.Where(x => !string.IsNullOrEmpty(x.Value)).ToList();
    }

    /// <summary>
    /// Gets the customer information items for display.
    /// </summary>
    /// <returns>List of customer information section items.</returns>
    private List<SectionItem> GetCustomerInformationItems()
    {
        var items = new List<SectionItem>
        {
            new() { Label = "Customer Name", Value = Transaction.BillingAddress?.ToFullName() ?? string.Empty },
            new() { Label = "E-mail Address", Value = Transaction.CustomerEmail },
            new() { Label = "Phone Number", Value = Transaction.CustomerPhone }
        };
        return items.Where(x => !string.IsNullOrEmpty(x.Value)).ToList();
    }

    /// <summary>
    /// Determines if a section should be shown in a specific column based on the current breakpoint.
    /// </summary>
    /// <param name="section">The section to check.</param>
    /// <param name="column">The column number.</param>
    /// <returns>True if the section should be shown in the column; otherwise, false.</returns>
    private bool ShouldShowInColumn(TransactionSection section, int column)
    {
        switch (CurrentBreakpoint)
        {
            // 1 Column Layout (Xs)
            case Breakpoint.Xs:
                return column == 1;

            // 2 Column Layout (Sm)
            case Breakpoint.Sm:
            case Breakpoint.Md:
            case Breakpoint.Lg:
                return (column == 1 && section is TransactionSection.TransactionSummary
                           or TransactionSection.Items
                           or TransactionSection.TechnicalDetails)
                       || (column == 2 && section is TransactionSection.TransactionDetails
                           or TransactionSection.PaymentInformation
                           or TransactionSection.CustomerInformation);

            // 3 Column Layout (Xl and up)
            case >= Breakpoint.Xl:
                return (column == 1 && section is TransactionSection.TransactionSummary
                           or TransactionSection.Items)
                       || (column == 2 && section is TransactionSection.PaymentInformation
                           or TransactionSection.TechnicalDetails)
                       || (column == 3 && section is TransactionSection.TransactionDetails
                           or TransactionSection.CustomerInformation);
            default:
                return false;
        }
    }

    /// <summary>
    /// Gets the display order of a section for the current breakpoint.
    /// </summary>
    /// <param name="section">The section to check.</param>
    /// <returns>The order index.</returns>
    private int GetSectionOrder(TransactionSection section)
    {
        switch (CurrentBreakpoint)
        {
            case Breakpoint.Xs:
                return section switch
                {
                    TransactionSection.TransactionSummary => 1,
                    TransactionSection.TransactionDetails => 2,
                    TransactionSection.Items => 3,
                    TransactionSection.PaymentInformation => 4,
                    TransactionSection.TechnicalDetails => 5,
                    TransactionSection.CustomerInformation => 6,
                    _ => 0
                };
            case Breakpoint.Sm:
            case Breakpoint.Md:
            case Breakpoint.Lg:
                return section switch
                {
                    TransactionSection.TransactionSummary => 1,
                    TransactionSection.Items => 2,
                    TransactionSection.TechnicalDetails => 3,
                    TransactionSection.TransactionDetails => 1,
                    TransactionSection.PaymentInformation => 2,
                    TransactionSection.CustomerInformation => 3,
                    _ => 0
                };
            // Md and up
            default:
                return section switch
                {
                    TransactionSection.TransactionSummary => 1,
                    TransactionSection.Items => 2,
                    TransactionSection.PaymentInformation => 1,
                    TransactionSection.TechnicalDetails => 2,
                    TransactionSection.TransactionDetails => 1,
                    TransactionSection.CustomerInformation => 2,
                    _ => 0
                };
        }
    }

    /// <summary>
    /// Gets the number of internal columns for a section based on the current breakpoint.
    /// </summary>
    /// <param name="section">The section to check.</param>
    /// <returns>The number of columns.</returns>
    private int GetSectionInternalColumns(TransactionSection section)
    {
        switch (CurrentBreakpoint)
        {
            case Breakpoint.Xs:
                return section switch
                {
                    TransactionSection.TransactionSummary => 2,
                    TransactionSection.TransactionDetails => 2,
                    TransactionSection.PaymentInformation => 2,
                    TransactionSection.TechnicalDetails => 2,
                    TransactionSection.CustomerInformation => 2,
                    _ => 0
                };
            case Breakpoint.Sm:
            case Breakpoint.Md:
            case Breakpoint.Lg:
                return section switch
                {
                    TransactionSection.TransactionSummary => 2,
                    TransactionSection.TechnicalDetails => 2,
                    TransactionSection.TransactionDetails => 2,
                    TransactionSection.PaymentInformation => 2,
                    TransactionSection.CustomerInformation => 2,
                    _ => 0
                };
            // lg and up
            default:
                return section switch
                {
                    TransactionSection.TransactionSummary => 2,
                    TransactionSection.PaymentInformation => 2,
                    TransactionSection.TechnicalDetails => 2,
                    TransactionSection.TransactionDetails => 1,
                    TransactionSection.CustomerInformation => 1,
                    _ => 0
                };
        }
    }

    private static string GetSectionClass(TransactionSection section) =>
        new CssBuilder($"section-{section.ToString()}")
            .ToString();
}