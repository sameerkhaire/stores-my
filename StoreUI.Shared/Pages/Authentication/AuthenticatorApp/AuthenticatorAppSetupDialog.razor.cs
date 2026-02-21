using Common.Utility.Utils.Busy;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreApi.Code;
using StoreInterface.Models.User;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Components.Stepper;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.Authentication.AuthenticatorApp;

public partial class AuthenticatorAppSetupDialog
{
    #region Injects

    [CascadingParameter]
    private MudDialogInstance? MudDialog { get; set; }

    [Inject]
    private IDialogService? DialogService { get; set; }

    [Inject]
    private BusyState? BusyState { get; set; }

    /// <summary>
    /// Injected clipboard service for copying data to the clipboard.
    /// </summary>
    [Inject] public IClipboardService? ClipboardService { get; set; }

    #endregion

    #region Private Fields

    private StoreStepper? _stepper;

    #endregion

    #region Properties

    private string SetupKey { get; set; } = string.Empty;

    private string QrCodeBase64 { get; set; } = string.Empty;

    private string VerificationCode { get; set; } = string.Empty;

    private bool IsLoading => BusyState?.IsBusy ?? false;

    private string VerificationCodeError { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether the previous step button should be shown.
    /// </summary>
    private bool ShowPrevStep => _stepper?.CanGoToPreviousStep ?? false;

    /// <summary>
    /// Indicates whether the complete button should be shown instead of next.
    /// </summary>
    private bool IsCompleted => _stepper?.IsCompleted ?? false;

    #endregion

    protected override async Task OnInitializedAsync()
    {
        await InitializeAuthentictorApp();
    }

    /// <summary>
    /// Closes the dialog.
    /// </summary>
    private void CloseDialog()
    {
        MudDialog?.Close();
    }

    /// <summary>
    /// Cancels the dialog.
    /// </summary>
    private void CancelDialog()
    {
        MudDialog?.Cancel();
    }

    private async Task CopySetupKey()
    {
        if (ClipboardService != null)
            await ClipboardService.SetTextAsync(SetupKey);
    }

    private async Task NextAsync()
    {
        if (_stepper is null)
            return;

        // Reset before navigating to page 2
        if (_stepper.ActiveStepIndex == 0)
            await Reset();

        // Perform verification on step 2
        if (_stepper.ActiveStepIndex == 1)
        {
            await VerifyAuthentictorCode();
            return;
        }

        // Move to the next step
        await _stepper.NextStepAsync();
    }

    private async Task PreviousAsync()
    {
        await Reset();

        if (_stepper is not null)
            await _stepper.PreviousStepAsync();
    }

    private async Task InitializeAuthentictorApp()
    {
        await BusyExtension.IsBusyFor(BusyState, async () =>
        {
            var response = await TerminalData.DataApi.UserAuthenticatorInitialize();

            if (response.IsError)
            {
                await ShowDialog(title: "Authenticator Initialization Error", 
                    contentText: response.Error?.Message ?? string.Empty, 
                    showNegativeButton: false, 
                    positiveBtnText: Strings.Ok, 
                    negativeBtnText: null);
                return;
            }

            SetupKey = response.Data?.ManualEntryKey ?? string.Empty;

            QrCodeBase64 = response.Data?.QrCodeUrl ?? string.Empty;
        });
    }

    private async Task VerifyAuthentictorCode()
    {
        if (!await Validate())
            return;

        await BusyExtension.IsBusyFor(BusyState, async () =>
        {
            var request = new UserAuthenticatorConfirmRequest
            {
                ValidationCode = VerificationCode
            };

            var response = await TerminalData.DataApi.UserAuthenticatorConfirm(request);

            if (response.IsError)
            {
                VerificationCodeError = response.Error?.Message ?? "An error occurred during verification.";
                _stepper?.ActiveStep?.SetHasErrorAsync(true);

                return;
            }

            // Success
            _stepper?.ActiveStep?.SetCompletedAsync(true);
        });
    }

    private async Task<bool> Validate()
    {
        VerificationCodeError = string.Empty;
        _stepper?.ActiveStep?.SetHasErrorAsync(false);

        var hasError = false;

        if (string.IsNullOrWhiteSpace(VerificationCode))
        {
            VerificationCodeError = "Please enter a verification code.";
            hasError = true;
        }

        _stepper?.ActiveStep?.SetHasErrorAsync(hasError);
       
        await InvokeAsync(StateHasChanged);

        return !hasError;
    }

    private async Task Reset()
    {
        VerificationCode = string.Empty;
        VerificationCodeError = string.Empty;

        foreach(var step in _stepper?.Steps ?? [])
            await step.SetHasErrorAsync(false);

        await InvokeAsync(StateHasChanged);
    }

    #region Helpers

    // <summary>
    /// Gets the default dialog options for the event dialog.
    /// </summary>
    /// <returns>The default <see cref="DialogOptions"/>.</returns>
    public static DialogOptions DefaultDialogOptions()
    {
        return new DialogOptions
        {
            NoHeader = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Medium,
            BackgroundClass = "background-blur-class"
        };
    }

    /// <summary>
    /// Shows a dialog with the specified parameters.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="contentText">The dialog content text.</param>
    /// <param name="showNegativeButton">Whether to show the negative button.</param>
    /// <param name="positiveBtnText">The positive button text.</param>
    /// <param name="negativeBtnText">The negative button text.</param>
    /// <returns>True if the positive button was clicked; otherwise, false.</returns>
    private async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton,
        string positiveBtnText, string? negativeBtnText)
    {
        if (DialogService == null)
            return false;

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
            await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

        var result = await confirmationDialog.Result;
        return result is { Canceled: false };
    }

    #endregion
}
