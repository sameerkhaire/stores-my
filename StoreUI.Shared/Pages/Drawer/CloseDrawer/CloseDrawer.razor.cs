using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using Nextended.Core.DeepClone;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Components.Stepper;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.Drawer.Denomination;
using StoreUI.Pages.Pages.Drawer.ManageDrawers;

namespace StoreUI.Pages.Pages.Drawer.CloseDrawer;

public partial class CloseDrawer : AuthPageBase
{
    #region Fields

    private StoreStepper? _stepper;

    [Inject] private IPrintService? PrintService { get; set; }

    #endregion

    #region Parameters

    /// <summary>
    /// The Id of the drawer to be closed, passed as a route parameter.
    /// </summary>
    [Parameter]
    public string DrawerId { get; set; } = string.Empty;

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets the current step in the close drawer process.
    /// </summary>
    private int CurrentStep { get; set; } = 1;

    /// <summary>
    /// Stores the initial state of the drawer data for comparison to detect unsaved changes.
    /// </summary>
    private CloseDrawerDataState InitialCloseDrawerDataState { get; set; } = new();

    /// <summary>
    /// Gets the current state of the close drawer data.
    /// </summary>
    private CloseDrawerDataState CloseDrawerDataState { get; } = new();

    /// <summary>
    /// The formatted value of the grand total for UI purpose.
    /// </summary>
    private string DrawerTotalDisplay => CloseDrawerDataState.RecordedTotal.FormatCurrency();

    /// <summary>
    /// Gets the title for the current step.
    /// </summary>
    private string Title => CurrentStep == 1 ? Strings.CloseDrawer : Strings.PreviewCloseDrawer;

    /// <summary>
    /// Gets or sets the current drawer model.
    /// </summary>
    private DrawerModel CurrentDrawer { get; set; } = new();

    /// <summary>
    /// Indicates whether the next step button should be shown.
    /// </summary>
    private bool ShowNextStep => _stepper?.CanGoToNextStep ?? false;

    /// <summary>
    /// Indicates whether the previous step button should be shown.
    /// </summary>
    private bool ShowPrevStep => _stepper?.CanGoToPreviousStep ?? false;

    /// <summary>
    /// Indicates whether the complete button should be shown instead of next.
    /// </summary>
    private bool ShowCompleteInsteadOfNext => _stepper?.ShowCompleteInsteadOfNext ?? false;

    /// <summary>
    /// Gets the formatted location text.
    /// </summary>
    private string LocationText => $"Location: {CurrentDrawer.LocationName}";

    /// <summary>
    /// Indicates whether the drawer has a location.
    /// </summary>
    private bool HasLocation => !string.IsNullOrEmpty(CurrentDrawer.LocationName);

    /// <summary>
    /// Gets the formatted event text.
    /// </summary>
    private string EventText => $"Event: {CurrentDrawer.EventName}";

    /// <summary>
    /// Indicates whether the drawer has an event.
    /// </summary>
    private bool HasEvent => !string.IsNullOrEmpty(CurrentDrawer.EventName);

    #endregion

    /// <inheritdoc/>
    protected override async Task OnAuthenticatedInitializedAsync()
    {
        if (MainLayout != null)
        {
            MainLayout.AppBarTitle = Strings.Transactions;
        }

        var initialized = await FetchAndInitializeAsync();

        if (initialized)
            OpenDrawerHardware();
    }

    #region Commands

    /// <summary>
    /// Updates the cash data in the drawer when the cash amount or denominations change.
    /// </summary>
    /// <param name="cash">The updated cash amount and denominations.</param>
    private async Task OnCashDataChanged(
        (decimal Amount, IReadOnlyDictionary<Denominations, DenominationEntry> Denominations) cash)
    {
        CloseDrawerDataState.UpdateRecordedData(oldData =>
        {
            var cashAmount = oldData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Cash);
            if (cashAmount != null)
            {
                cashAmount.Amount = cash.Amount;
            }

            oldData.Cash = cash.Denominations;
        });

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Updates the selected state of checks in the drawer based on user selection.
    /// </summary>
    /// <param name="checks">The set of selected checks.</param>
    private async Task OnCheckSelections(HashSet<CheckDrawerModel> checks)
    {
        CloseDrawerDataState.UpdateRecordedData(oldData =>
        {
            var checkAmount = oldData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Check);
            if (checkAmount != null)
            {
                checkAmount.Amount = checks.Sum(x => x.Amount);
            }

            oldData.Checks = checks.ToList();
        });
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Closes the drawer after performing permission checks and handling the close drawer process.
    /// </summary>
    private async Task CloseDrawerAsync(MouseEventArgs arg)
    {
        // Permission check
        var tanentNow = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
        var todayDrawer = CurrentDrawer.DrawerDate == DateOnly.FromDateTime(tanentNow);

        var hasClosePermission = todayDrawer
            ? TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerClose)
            : TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerCloseOther);

        if (!hasClosePermission)
        {
            await ShowDialog(title: Strings.PermissionDenied,
                contentText: string.Format(Strings.DoNotHavePermission, "close drawer"),
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
            return;
        }

        await IsBusyFor(async () =>
        {
            if (string.IsNullOrEmpty(CurrentDrawer.DrawerId))
            {
                await ShowDialog(title: Strings.DrawerError,
                    contentText: Strings.DrawerIdNotAvailable,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            var closeDrawerRequest = new DrawerCloseRequest
            {
                DrawerId = CurrentDrawer.DrawerId ?? string.Empty,
                CloseAmount = CloseDrawerDataState.CashCheckRecordedTotal,
                OverShort = CloseDrawerDataState.OverShort,
                CloseCash = CloseDrawerDataState.RecordedCashTotal,
                CloseCheck = CloseDrawerDataState.RecordedChecksTotal,
                Cash = CloseDrawerDataState.RecordedCloseDrawerData.Cash
                    .Where(kvp => kvp.Value.Count > 0)
                    .ToDictionary(
                        kvp => kvp.Key.ToApiString(),
                        kvp => kvp.Value.Count
                    )
            };

            var closeDrawerResponse = await TerminalData.DataApi.DrawerClose(closeDrawerRequest);

            if (closeDrawerResponse.IsError)
            {
                await ShowDialog(title: Strings.DrawerError,
                    contentText: closeDrawerResponse.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            var drawer = closeDrawerResponse.Data;
            var isOpen = drawer?.Open ?? false;
            if (!isOpen)
                DrawerService?.Clear();

            SetLoading(false);

            if (!isOpen && CloseDrawerDataState.PrintCloseDrawerReport)
            {
                await PrintDrawerAsync();
            }
        });

        NavigateCoditionally();
    }

    /// <summary>
    /// Navigates back to the appropriate page based on the navigation state.
    /// </summary>
    private void NavigateCoditionally()
    {
        var state = NavigationState?.GetState<ManageDrawerPageState>(nameof(ManageDrawerPageState));

        var url = state?.DefaultReturnUrl ?? Routes.NavRoutes.Home;

        NavigationManager?.NavigateTo(url, replace: true);
    }

    /// <summary>
    /// Handles the cancel action, checking for unsaved changes before navigating back.
    /// </summary>
    private async Task CancelAsync()
    {
        if (!CloseDrawerDataState.Equals(InitialCloseDrawerDataState))
        {
            await ShowUnsavedChangesDialog();
        }
        else
        {
            await NavigateBack();
        }
    }

    /// <summary>
    /// Moves to the next step in the stepper.
    /// </summary>
    private async Task NextStepAsync()
    {
        if (_stepper is not null)
        {
            await _stepper.NextStepAsync();
        }
    }

    /// <summary>
    /// Moves to the previous step in the stepper.
    /// </summary>
    private async Task PreviousStepAsync()
    {
        if (_stepper is not null)
        {
            await _stepper.PreviousStepAsync();
        }
    }

    /// <summary>
    /// Handles changes in the cash calculator view mode and resets denominations if needed.
    /// </summary>
    /// <param name="viewMode">The new calculator view mode.</param>
    private async Task OnCashCalculatorViewModeChanged(CalculatorViewMode viewMode)
    {
        CloseDrawerDataState.ViewMode = viewMode;

        //Resetting the Denominations when the view mode changes.
        CloseDrawerDataState.UpdateRecordedData(data =>
        {
            if (!CloseDrawerDataState.HasRecordedCash)
                return;

            var cashAmount = data.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Cash);
            if (cashAmount != null)
            {
                cashAmount.Amount = 0.00m;
            }

            data.Cash = new Dictionary<Denominations, DenominationEntry>();
        });
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Prints the drawer report if printing is enabled.
    /// </summary>
    private async Task PrintDrawerAsync()
    {
        if (PrintService is null) return;

        try
        {
            await PrintService.PrintAsync();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);

            await ShowDialog(title: Strings.UnableToPrint,
                contentText: $"${e.Message}",
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
        }
    }

    #endregion

    /// <summary>
    /// Fetches the drawer data based on the route parameter and initializes the close drawer state.
    /// </summary>
    private async Task<bool> FetchAndInitializeAsync()
    {
        // Fetch drawer by route param if present; otherwise use last open drawer
        var drawer = !string.IsNullOrWhiteSpace(DrawerId)
            ? await FetchDrawerByIdAsync(DrawerId)
            : await FetchLastOpenDrawerAsync();

        CurrentDrawer = drawer ?? new DrawerModel();

        if (string.IsNullOrWhiteSpace(CurrentDrawer.DrawerId) || !CurrentDrawer.Open)
        {
            await ShowDialog(title: Strings.DrawerError,
                contentText: Strings.NoOpenDrawerFoundToClose,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
            return false;
        }

        // Fetch pre-close data and initialize recorded state

        var preCloseOk = await FetchPreCloseDrawerAsync(CurrentDrawer.DrawerId);
        if (!preCloseOk)
            return false;

        // Initialize recorded totals after sales data is set
        CloseDrawerDataState.UpdateRecordedData(InitializeRecordedPaymentsFromSales);
        InitialCloseDrawerDataState = CloseDrawerDataState.CloneDeep();

        await InvokeAsync(StateHasChanged);

        return true;
    }

    /// <summary>
    /// Fetches the pre-close drawer data.
    /// </summary>
    private async Task<bool> FetchPreCloseDrawerAsync(string drawerId)
    {
        return await IsBusyFor(async () =>
        {
            var request = new DrawerIdRequest
            {
                DrawerId = drawerId
            };

            var response = await TerminalData.DataApi.DrawerPreClose(request);

            if (response.IsError)
            {
                await ShowDialog(title: Strings.DrawerError,
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return false;
            }

            CloseDrawerDataState.SalesCloseDrawerData = response.Data ?? new DrawerPreCloseResponse();

            // Ensure Cash entry exists for preview UI
            if (!CloseDrawerDataState.HasSalesCash)
            {
                CloseDrawerDataState.SalesCloseDrawerData.TotalAmounts.Add(new TotalAmountModel
                {
                    PaymentMethod = PaymentMethodType.Cash,
                    Amount = 0m,
                    Count = 0
                });
            }

            return true;
        });
    }

    /// <summary>
    /// Fetches the drawer by its ID.
    /// </summary>
    /// <param name="drawerId">The ID of the drawer to fetch.</param>
    /// <returns>The fetched drawer model or null if not found.</returns>
    private async Task<DrawerModel?> FetchDrawerByIdAsync(string drawerId)
    {
        return await IsBusyFor(async () =>
        {
            var request = new DrawerIdRequest
            {
                DrawerId = drawerId
            };

            var response = await TerminalData.DataApi.DrawerGet(request);

            if (response.IsError)
            {
                await ShowDialog(title: Strings.DrawerError,
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return null;
            }

            var model = response.Data;
            return (model is { Open: true }) ? model : null;
        });
    }

    /// <summary>
    /// Fetches the last open drawer.
    /// </summary>
    /// <returns>The last open drawer model or null if not found.</returns>
    private async Task<DrawerModel?> FetchLastOpenDrawerAsync()
    {
        return await IsBusyFor(async () =>
        {
            var response = await TerminalData.DataApi.DrawerGetCurrentOpen();

            if (response.IsError)
            {
                await ShowDialog(title: Strings.DrawerError,
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return null;
            }

            // Assuming one open drawer; take the latest
            return response.Data?.LastOrDefault();
        });
    }

    /// <summary>
    /// Opens the hardware drawer.
    /// </summary>
    private void OpenDrawerHardware()
    {
        _ = Task.Run(async () =>
        {
            await Task.Delay(1000);
            DrawerService?.OpenCashDrawerHardware();
        });
    }

    /// <summary>
    /// Initializes the recorded payment data based on the provided sales data, following specific business rules:
    /// <list type="bullet">
    /// <item><description>Always adds a <see cref="PaymentMethodType.Cash"/> entry with zero amount and count.</description></item>
    /// <item><description>Adds a <see cref="PaymentMethodType.Check"/> entry with zero amount and count only if check payments exist in the sales data.</description></item>
    /// <item><description>Copies all other payment methods from the sales data with their actual amounts and counts.</description></item>
    /// </list>
    /// </summary>
    /// <param name="recordedData">The recorded data object to initialize.</param>
    private void InitializeRecordedPaymentsFromSales(CloseDrawerRecordedData recordedData)
    {
        recordedData.TotalAmounts.Clear();

        // 1. Always add Cash
        recordedData.TotalAmounts.Add(new TotalAmountModel
        {
            PaymentMethod = PaymentMethodType.Cash,
            Amount = 0m,
            Count = 0
        });

        // 2. Conditionally add Check if it exists in sales
        if (CloseDrawerDataState.HasSalesChecks)
        {
            recordedData.TotalAmounts.Add(new TotalAmountModel
            {
                PaymentMethod = PaymentMethodType.Check,
                Amount = 0m,
                Count = 0
            });
        }

        // 3. Add other methods with actual sales amounts
        var otherPayments = CloseDrawerDataState.SalesCloseDrawerData.TotalAmounts
            .Where(x => x.PaymentMethod != PaymentMethodType.Cash &&
                        x.PaymentMethod != PaymentMethodType.Check);

        recordedData.TotalAmounts.AddRange(otherPayments
            .Select(payment => new TotalAmountModel
            {
                PaymentMethod = payment.PaymentMethod,
                Amount = payment.Amount,
                Count = payment.Count
            }));
    }

    #region Helper

    /// <summary>
    /// Displays a dialog to warn the user about unsaved changes and provides options to discard or keep editing.
    /// </summary>
    private async Task ShowUnsavedChangesDialog()
    {
        var parameters = new DialogParameters<StoreGeneralDialog>
        {
            { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
            { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
            { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges },
            { dialog => dialog.Color, Color.Error },
            { dialog => dialog.IsShowNegativeButton, true },
            { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle },
            { dialog => dialog.VariantData, Variant.Text }
        };

        var confirmationDialog = await DialogService!.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        var result = await confirmationDialog.Result;

        if (result is { Canceled: true })
        {
            confirmationDialog.Close();
            await NavigateBack();
        }
        else
        {
            confirmationDialog.Close();
        }
    }

    #endregion
}