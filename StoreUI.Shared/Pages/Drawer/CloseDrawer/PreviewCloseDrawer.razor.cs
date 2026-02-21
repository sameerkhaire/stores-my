using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreInterface.Enums;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.Drawer.CloseDrawer;

internal class PaymentSummary
{
    public PaymentMethodType PaymentMethod { get; set; } = PaymentMethodType.Unknown;
    public decimal SalesAmount { get; set; }
    public decimal RecordedAmount { get; set; }

    public int? SalesCount { get; set; }

    public int? RecordedCount { get; set; }
}

public partial class PreviewCloseDrawer : ComponentBase
{
    #region Fields

    private static readonly Regex PascalSplit = new(@"(?<!^)([A-Z])", RegexOptions.Compiled);
    
    [Inject] private IDialogService? DialogService { get; set; }

    #endregion
    
    #region Properties

    [Parameter] public CloseDrawerDataState CloseDrawerDataState { get; set; } = new();

    private List<PaymentSummary> PaymentSummaries { get; } = [];

    private decimal TillAmount => CloseDrawerDataState.SalesCloseDrawerData.OpenAmount;

    private decimal OverShortAbs => Math.Abs(CloseDrawerDataState.OverShort);

    #endregion

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        LoadPaymentSummary();
    }

    private void LoadPaymentSummary()
    {
        PaymentSummaries.Clear();
        foreach (var methods in CloseDrawerDataState.SalesCloseDrawerData.TotalAmounts.OrderBy(x => x.PaymentMethod.ToString()))
        {
            //retrieve the recorded amount for the payment method
            var recordedAmount = CloseDrawerDataState.RecordedCloseDrawerData.TotalAmounts
                .FirstOrDefault(x => x.PaymentMethod == methods.PaymentMethod)?.Amount ?? 0.00m;

            PaymentSummaries.Add(new PaymentSummary
            {
                PaymentMethod = methods.PaymentMethod,
                SalesAmount = methods.Amount,
                RecordedAmount = recordedAmount,
                SalesCount = GetSalesPaymentCount(methods.PaymentMethod),
                RecordedCount = GetRecordedPaymentCount(methods.PaymentMethod)
            });
        }
    }
    private static string GetSalesLabel(PaymentMethodType method)
    {
        var raw = method.ToString();
        var spaced = PascalSplit.Replace(raw, " $1");
        return $"{spaced} Sales";
    }
    
    private static string GetRecordedLabel(PaymentMethodType method)
    {
        var raw = method.ToString();
        var spaced = PascalSplit.Replace(raw, " $1");
        return $"Recorded {spaced}";
    }

    private int? GetSalesPaymentCount(PaymentMethodType paymentMethod)
    {
        return paymentMethod switch
        {
            PaymentMethodType.Cash => null,
            _ => CloseDrawerDataState.SalesCloseDrawerData.TotalAmounts
                .FirstOrDefault(x => x.PaymentMethod == paymentMethod)
                ?.Count ?? 0
        };
    }

    private int? GetRecordedPaymentCount(PaymentMethodType paymentMethod)
    {
        return paymentMethod switch
        {
            PaymentMethodType.Check => CloseDrawerDataState.RecordedCloseDrawerData.Checks.Count,
            PaymentMethodType.Cash => null,
            _ => CloseDrawerDataState.SalesCloseDrawerData.TotalAmounts
                .FirstOrDefault(x => x.PaymentMethod == paymentMethod)
                ?.Count ?? 0
        };
    }
    
    /// <summary>
    /// Handles the event when the till amount info is requested.
    /// </summary>
    private async Task OnTillAmountInfo()
    {
        await ShowDialog(title: Strings.TillAmount,
            contentText: Strings.TillAmountTooltip,
            showNegativeButton: false,
            positiveBtnText: Strings.Ok,
            negativeBtnText: null);
    }

    #region Helpers
    
    /// <summary>
    /// Displays a general dialog with the specified parameters.
    /// </summary>
    /// <param name="title">The title of the dialog.</param>
    /// <param name="contentText">The content text to display in the dialog.</param>
    /// <param name="showNegativeButton">Whether to show the negative (cancel) button.</param>
    /// <param name="positiveBtnText">The text for the positive (OK) button.</param>
    /// <param name="negativeBtnText">The text for the negative (cancel) button. If null, uses the default cancel string.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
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

    #endregion
}