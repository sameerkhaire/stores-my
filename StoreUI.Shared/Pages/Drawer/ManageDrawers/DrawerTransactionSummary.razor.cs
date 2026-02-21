using Common.Utility.Utils.Busy;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Pages.CommonComponents;
using System.Text.RegularExpressions;

namespace StoreUI.Pages.Pages.Drawer.ManageDrawers;

/// <summary>
/// Presents a summarized view of drawer transaction data, combining sales (system) data and
/// recorded (manual entry) data to highlight variances such as over/short conditions.
/// </summary>
public partial class DrawerTransactionSummary : ComponentBase
{

    /// <summary>
    /// Represents a summary row for a specific payment method, including sales and recorded amounts and counts.
    /// </summary>
    /// <param name="Method">The payment method type associated with this row.</param>
    /// <param name="SalesAmount">The total sales amount recorded for the payment method.</param>
    /// <param name="RecordedAmount">The total amount actually recorded for the payment method.</param>
    /// <param name="SalesCount">The number of sales transactions for the payment method, or null if not available.</param>
    /// <param name="RecordedCount">The number of recorded transactions for the payment method, or null if not available.</param>
    private sealed record PaymentMethodRow(
        PaymentMethodType Method,
        decimal SalesAmount,
        decimal RecordedAmount,
        int? SalesCount,
        int? RecordedCount)
    {
        /// <summary>Recorded minus Sales; positive => overage, negative => shortage.</summary>
        public decimal Difference => RecordedAmount - SalesAmount;

        /// <summary>Gets whether the recorded amount exceeds sales.</summary>
        public bool IsOverage => Difference > 0m;

        /// <summary>Gets whether the recorded amount is lower than sales.</summary>
        public bool IsShortage => Difference < 0m;
    }

    #region Fields

    /// <summary>
    /// Regex used to insert spaces into PascalCase enum names for friendly labels.
    /// </summary>
    private static readonly Regex PascalSplit = new(@"(?<!^)([A-Z])", RegexOptions.Compiled);

    /// <summary>
    /// Dialog service for showing explanatory or confirmation dialogs.
    /// </summary>
    [Inject] private IDialogService? DialogService { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// Parent component (e.g. dialog) can observe <see cref="BusyState.IsBusy"/>
    /// to display loading indicators while this component fetches data.
    /// </summary>
    [CascadingParameter] public BusyState? BusyState { get; set; }

    /// <summary>
    /// 
    /// </summary>
    [Parameter, EditorRequired] public DrawerModel Drawer { get; set; } = new();

    /// <summary>
    /// Sales transactions for the current drawer.
    /// </summary>
    private List<TotalAmountModel> SalesTransactions { get; set; } = [];

    /// <summary>
    /// The collection of recorded transactions for the current drawer.
    /// </summary>
    private List<TotalAmountModel> RecordedTransactions { get; set; } = [];

    /// <summary>
    /// Gets the collection of payment method rows associated with the current drawer.
    /// </summary>
    private List<PaymentMethodRow> PaymentRows { get; } = [];

    /// <summary>
    /// Sum of all sales transaction amounts.
    /// </summary>
    private decimal SalesTotal => SalesTransactions.Sum(x => x.Amount);

    /// <summary>
    /// Sum of all recorded transaction amounts.
    /// </summary>
    private decimal RecordedTotal => RecordedTransactions.Sum(x => x.Amount);

    /// <summary>
    /// Indicates if the drawer is in an overage state.
    /// </summary>
    private bool IsOverage => (Drawer.OverShort ?? 0m) > 0m;

    /// <summary>
    /// indicates whether the drawer is in shortage state.
    /// </summary>
    private bool IsShortage => (Drawer.OverShort ?? 0m) < 0m;

    /// <summary>
    /// Recorded cash total from recorded transactions.
    /// </summary>
    private decimal RecordedCashTotal =>
        RecordedTransactions.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Cash)?.Amount ?? 0m;

    /// <summary>
    /// Recorded checks total from recorded transactions.
    /// </summary>
    private decimal RecordedChecksTotal =>
        RecordedTransactions.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Check)?.Amount ?? 0m;

    /// <summary>
    /// Initial till amount (open amount) captured at drawer open time.
    /// </summary>
    private decimal TillAmount => Drawer.OpenAmount;

    /// <summary>
    /// Absolute value of the over/short variance.
    /// </summary>
    private decimal OverShortAbs => Math.Abs(Drawer.OverShort ?? 0m);

    /// <summary>
    /// Combined recorded cash + recorded checks total.
    /// </summary>
    private decimal CashCheckRecordedTotal => RecordedCashTotal + RecordedChecksTotal;

    /// <summary>
    /// Tracks current responsive breakpoint for layout adjustments.
    /// </summary>
    private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.None;

    /// <summary>
    /// Gets the CSS class list for the payment method section responsive container.
    /// </summary>
    private string PaymentMethodSectionClass =>
        new CssBuilder("payment-method-container")
            .AddClass("flex-grow-1")
            .AddClass("top", (CurrentBreakpoint is Breakpoint.Xs || CurrentBreakpoint is Breakpoint.Sm))
            .AddClass("left", !(CurrentBreakpoint is Breakpoint.Xs || CurrentBreakpoint is Breakpoint.Sm))
            .ToString();

    /// <summary>
    /// Gets the CSS class list for the overall summary section responsive container.
    /// </summary>
    private string OverallSummarySectionClass =>
        new CssBuilder("overall-summary-container")
            .AddClass("flex-grow-1")
            .AddClass("bottom", (CurrentBreakpoint is Breakpoint.Xs || CurrentBreakpoint is Breakpoint.Sm))
            .AddClass("right", !(CurrentBreakpoint is Breakpoint.Xs || CurrentBreakpoint is Breakpoint.Sm))
            .ToString();

    #endregion

    protected override async Task OnInitializedAsync()
    {
        await LoadPaymentDataBasedOnDrawerStatus();
    }

    /// <summary>
    /// Generates a friendly sales label for a payment method.
    /// </summary>
    private static string GetSalesLabel(PaymentMethodType method)
    {
        var raw = method.ToString();
        var spaced = PascalSplit.Replace(raw, " $1");
        return $"{spaced} Sales";
    }

    /// <summary>
    /// Generates a friendly recorded label for a payment method.
    /// </summary>
    private static string GetRecordedLabel(PaymentMethodType method)
    {
        var raw = method.ToString();
        var spaced = PascalSplit.Replace(raw, " $1");
        return $"Recorded {spaced}";
    }

    /// <summary>
    /// Handles breakpoint change events from a responsive observer component.
    /// </summary>
    private void BreakpointChanged(Breakpoint breakpoint)
    {
        CurrentBreakpoint = breakpoint;
    }

    /// <summary>
    /// Shows informational dialog describing the Till Amount concept.
    /// </summary>
    private async Task OnTillAmountInfo()
    {
        await ShowDialog(title: Strings.TillAmount,
            contentText: Strings.TillAmountTooltip,
            showNegativeButton: false,
            positiveBtnText: Strings.Ok,
            negativeBtnText: null);
    }

    /// <summary>
    /// Builds and updates the collection of payment rows to reflect the current sales and recorded transactions grouped
    /// by payment method.
    /// </summary>
    private void BuildPaymentRows()
    {
        PaymentRows.Clear();

        EnsurePaymentRows();

        var methods = SalesTransactions.Select(x => x.PaymentMethod)
            .Concat(RecordedTransactions.Select(x => x.PaymentMethod))
            .Distinct()
            .OrderBy(m => m.ToString());

        foreach (var method in methods)
        {
            var salesEntry = SalesTransactions.FirstOrDefault(x => x.PaymentMethod == method);
            var recordedEntry = RecordedTransactions.FirstOrDefault(x => x.PaymentMethod == method);

            var salesAmount = salesEntry?.Amount ?? 0m;
            var recordedAmount = recordedEntry?.Amount ?? 0m;

            int? salesCount = method == PaymentMethodType.Cash ? null : salesEntry?.Count ?? 0;
            int? recordedCount = method == PaymentMethodType.Cash ? null : recordedEntry?.Count ?? 0;

            PaymentRows.Add(new PaymentMethodRow(
                method,
                salesAmount,
                recordedAmount,
                salesCount,
                recordedCount));
        }
    }

    /// <summary>
    /// Ensures that payment rows are initialized in the recorded transactions when the drawer is open and no
    /// transactions have been recorded.
    /// </summary>
    private void EnsurePaymentRows()
    {
        if (Drawer.Open && RecordedTransactions.IsEmpty())
        {
            foreach (var sales in SalesTransactions)
            {
                RecordedTransactions.Add(new TotalAmountModel
                {
                    Amount = 0m,
                    PaymentMethod = sales.PaymentMethod
                });
            }
        }
    }

    /// <summary>
    /// Loads payment data according to the current status of the drawer, retrieving data for either an open or closed
    /// drawer as appropriate.
    /// </summary>
    private async Task LoadPaymentDataBasedOnDrawerStatus()
    {
        if (Drawer.Open)
            await LoadPaymentDataForOpenDrawer();
        else
            await LoadPaymentDataForCloseDrawer();

        BuildPaymentRows();
    }

    /// <summary>
    /// Fetches the pre-close drawer data and initializes the state for the close drawer process.
    /// </summary>
    private async Task LoadPaymentDataForOpenDrawer()
    {
        await BusyExtension.IsBusyFor(BusyState, async () =>
        {
            //Pre Close Drawer
            var drawerIdRequest = new DrawerIdRequest
            {
                DrawerId = Drawer.DrawerId
            };

            var preCloseResponse = await TerminalData.DataApi.DrawerPreClose(drawerIdRequest);

            if (preCloseResponse.IsError)
            {
                await ShowDialog(title: "Drawer Error",
                    contentText: preCloseResponse.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            SalesTransactions.Clear();
            SalesTransactions.AddRange(preCloseResponse?.Data?.TotalAmounts ?? []);
            EnsurePaymentTypeExists(SalesTransactions,
                [
                    PaymentMethodType.Cash,
                    PaymentMethodType.Check
                ]);
        });

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Fetches the payment data for a closed drawer to display recorded amounts and variances.
    /// </summary>
    /// <returns></returns>
    private async Task LoadPaymentDataForCloseDrawer()
    {
        var closeDrawerHistory = Drawer.History.FirstOrDefault(h => !h.Open) ?? new DrawerHistoryModel();

        // Sales Transactions (source data)
        SalesTransactions.Clear();
        SalesTransactions.AddRange(closeDrawerHistory.TotalAmounts.CloneDeep() ?? []);
        EnsurePaymentTypeExists(SalesTransactions,
        [
            PaymentMethodType.Cash,
            PaymentMethodType.Check
        ]);

        // Recorded Transactions
        RecordedTransactions.Clear();
        RecordedTransactions.AddRange(SalesTransactions.CloneDeep());

        var recordedCheck = closeDrawerHistory.CloseCheck ?? 0m;
        var recordedCash = closeDrawerHistory.CloseCash ?? 0m;

        UpdateTotalAmount(RecordedTransactions, PaymentMethodType.Check, recordedCheck);
        UpdateTotalAmount(RecordedTransactions, PaymentMethodType.Cash, recordedCash);

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Ensures that the specified payment type exists in the collection of total amounts. If the payment type is not
    /// present, adds a new entry with an amount of zero.
    /// </summary>
    /// <param name="totalAmounts">The list of total amount models to check and potentially update. Cannot be null.</param>
    /// <param name="paymentType">The payment method type to ensure exists in the collection.</param>
    private static void EnsurePaymentTypeExists(List<TotalAmountModel> totalAmounts, PaymentMethodType paymentType)
    {
        if (!totalAmounts.Any(ta => ta.PaymentMethod == paymentType))
        {
            totalAmounts.Add(new TotalAmountModel
            {
                PaymentMethod = paymentType,
                Amount = 0m
            });
        }
    }

    /// <summary>
    /// Ensures that each specified payment type exists in the provided collection of total amounts.
    /// </summary>
    /// <param name="totalAmounts">The list of total amount models to be checked and updated to include the specified payment types. Cannot be
    /// null.</param>
    /// <param name="paymentTypes">The collection of payment types to ensure are present in the total amounts list. Cannot be null.</param>
    private static void EnsurePaymentTypeExists(List<TotalAmountModel> totalAmounts, IEnumerable<PaymentMethodType> paymentTypes)
    {
        foreach (var paymentType in paymentTypes)
        {
            EnsurePaymentTypeExists(totalAmounts, paymentType);
        }
    }

    /// <summary>
    /// Updates the amount for the specified payment method in the provided collection of total amounts.
    /// </summary>
    /// <remarks>If the collection does not contain a model for the specified payment method, no changes are
    /// made.</remarks>
    /// <param name="totalAmounts">The list of total amount models to update. Cannot be null.</param>
    /// <param name="paymentType">The payment method type whose amount will be updated.</param>
    /// <param name="amount">The new amount to set for the specified payment method.</param>
    private static void UpdateTotalAmount(List<TotalAmountModel> totalAmounts, PaymentMethodType paymentType, decimal amount)
    {
        var totalAmountModel = totalAmounts.FirstOrDefault(ta => ta.PaymentMethod == paymentType);
        if (totalAmountModel != null)
        {
            totalAmountModel.Amount = amount;
        }
    }

    /// <summary>
    /// Central helper to show a simple dialog using standard dialog component.
    /// </summary>
    private async Task ShowDialog(string title, string contentText, bool showNegativeButton,
        string positiveBtnText, string? negativeBtnText)
    {
        if (DialogService is null) return;

        var parameters = new DialogParameters<StoreGeneralDialog>
        {
            { dialog => dialog.ContentText, contentText },
            { dialog => dialog.PositiveBtnTxt, positiveBtnText },
            { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel },
            { dialog => dialog.IsShowNegativeButton, showNegativeButton },
            { dialog => dialog.DialogTitle, title },
            { dialog => dialog.VariantData, Variant.Text }
        };

        var confirmationDialog =
            await DialogService!.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

        await confirmationDialog.Result;
    }
}